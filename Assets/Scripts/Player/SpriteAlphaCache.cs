using System.Collections.Generic;
using UnityEngine;

namespace Player
{
    internal sealed class SpriteAlphaCache
    {
        private readonly Dictionary<Sprite, Mask> _sprites = new();
        private readonly Dictionary<Texture2D, byte[]> _textures = new();

        public Mask GetMask(Sprite sprite)
        {
            if (sprite == null)
            {
                return null;
            }

            if (!_sprites.TryGetValue(sprite, out Mask mask))
            {
                Texture2D texture = sprite.texture;
                ushort[] triangles = sprite.triangles;
                if (texture == null || triangles.Length < 3)
                {
                    return null;
                }

                if (!_textures.TryGetValue(texture, out byte[] alpha))
                {
                    alpha = ReadAlpha(texture);
                    _textures.Add(texture, alpha);
                }

                mask = new Mask(sprite, texture.width, texture.height, alpha, triangles);
                _sprites.Add(sprite, mask);
            }

            return mask;
        }

        private static byte[] ReadAlpha(Texture2D texture)
        {
            Color32[] pixels;
            if (texture.isReadable)
            {
                pixels = texture.GetPixels32();
            }
            else
            {
                // Most room textures are imported without CPU access. Read each texture once.
                RenderTexture previous = RenderTexture.active;
                RenderTexture target = RenderTexture.GetTemporary(texture.width, texture.height, 0,
                    RenderTextureFormat.ARGB32);
                Texture2D readback = null;
                try
                {
                    Graphics.Blit(texture, target);
                    RenderTexture.active = target;
                    readback = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                    readback.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0, false);
                    pixels = readback.GetPixels32();
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                    if (readback != null)
                    {
                        Object.Destroy(readback);
                    }
                }
            }

            var alpha = new byte[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                alpha[i] = pixels[i].a;
            }

            return alpha;
        }

        internal sealed class Mask
        {
            private readonly byte[] _alpha;
            private readonly int _width;
            private readonly int _height;
            private readonly Vector2 _origin;
            private readonly Vector2 _uvOrigin;
            private readonly Vector2 _localToU;
            private readonly Vector2 _localToV;
            private readonly Vector2 _uvMin;
            private readonly Vector2 _uvMax;
            private readonly Vector2 _pivot;
            private readonly Vector2 _size;
            private readonly float _pixelsPerUnit;
            private Vector2[] _opaquePoints;
            private Vector2[] _verticalEdges;

            public Mask(Sprite sprite, int width, int height, byte[] alpha, ushort[] triangles)
            {
                _alpha = alpha;
                _width = width;
                _height = height;
                _pivot = sprite.pivot;
                _size = sprite.rect.size;
                _pixelsPerUnit = sprite.pixelsPerUnit;

                // A sprite triangle gives the transform from sprite-local points to texture UVs.
                Vector2[] vertices = sprite.vertices;
                Vector2[] uv = sprite.uv;
                int first = triangles[0];
                int second = triangles[1];
                int third = triangles[2];
                _origin = vertices[first];
                _uvOrigin = uv[first];
                Vector2 a = vertices[second] - _origin;
                Vector2 b = vertices[third] - _origin;
                Vector2 uvA = uv[second] - _uvOrigin;
                Vector2 uvB = uv[third] - _uvOrigin;
                float determinant = a.x * b.y - a.y * b.x;
                _localToU = new Vector2(uvA.x * b.y - uvB.x * a.y, uvB.x * a.x - uvA.x * b.x) / determinant;
                _localToV = new Vector2(uvA.y * b.y - uvB.y * a.y, uvB.y * a.x - uvA.y * b.x) / determinant;
                _uvMin = _uvOrigin;
                _uvMax = _uvOrigin;
                foreach (Vector2 vertexUv in uv)
                {
                    _uvMin = Vector2.Min(_uvMin, vertexUv);
                    _uvMax = Vector2.Max(_uvMax, vertexUv);
                }
            }

            public bool IsOpaque(Vector2 point)
            {
                Vector2 offset = point - _origin;
                float u = _uvOrigin.x + Vector2.Dot(_localToU, offset);
                float v = _uvOrigin.y + Vector2.Dot(_localToV, offset);
                if (u < _uvMin.x || u >= _uvMax.x || v < _uvMin.y || v >= _uvMax.y)
                {
                    return false;
                }

                int x = Mathf.FloorToInt(u * _width);
                int y = Mathf.FloorToInt(v * _height);
                return x >= 0 && x < _width && y >= 0 && y < _height && _alpha[y * _width + x] >= 128;
            }

            public bool TryGetBottomEdge(float localX, bool flipY, out float bottom)
            {
                if (_verticalEdges == null)
                {
                    CacheVerticalEdges();
                }

                int column = Mathf.FloorToInt(localX * _pixelsPerUnit + _pivot.x);
                if (column >= 0 && column < _verticalEdges.Length)
                {
                    Vector2 edges = _verticalEdges[column];
                    bottom = flipY ? -edges.y : edges.x;
                    return !float.IsPositiveInfinity(bottom);
                }

                bottom = 0f;
                return false;
            }

            private void CacheVerticalEdges()
            {
                _verticalEdges = new Vector2[Mathf.CeilToInt(_size.x)];
                float halfPixel = 0.5f / _pixelsPerUnit;
                for (int x = 0; x < _verticalEdges.Length; x++)
                {
                    float localX = (x + 0.5f - _pivot.x) / _pixelsPerUnit;
                    float bottom = float.PositiveInfinity;
                    float top = float.NegativeInfinity;
                    for (int y = 0; y < _size.y; y++)
                    {
                        float localY = (y + 0.5f - _pivot.y) / _pixelsPerUnit;
                        if (!IsOpaque(new Vector2(localX, localY)))
                        {
                            continue;
                        }

                        if (float.IsPositiveInfinity(bottom))
                        {
                            bottom = localY - halfPixel;
                        }

                        top = localY + halfPixel;
                    }

                    _verticalEdges[x] = new Vector2(bottom, top);
                }
            }

            public Vector2[] GetOpaquePoints()
            {
                if (_opaquePoints != null)
                {
                    return _opaquePoints;
                }

                var points = new List<Vector2>();
                for (int y = 0; y < _size.y; y++)
                {
                    for (int x = 0; x < _size.x; x++)
                    {
                        Vector2 point = (new Vector2(x + 0.5f, y + 0.5f) - _pivot) / _pixelsPerUnit;
                        if (IsOpaque(point))
                        {
                            points.Add(point);
                        }
                    }
                }

                _opaquePoints = points.ToArray();
                return _opaquePoints;
            }
        }
    }
}
