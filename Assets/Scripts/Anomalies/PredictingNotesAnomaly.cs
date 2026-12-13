using System;
using Rooms;
using UnityEngine;
using Zenject;

namespace Anomalies
{
    public sealed class PredictingNotesAnomaly : Anomaly
    {
        private const int Width = 24;
        private const int Height = 32;
        private static readonly Color32 Paper = new Color32(204, 187, 150, 255);
        private static readonly Color32 Border = new Color32(112, 89, 70, 255);
        private static readonly Color32 Trail = new Color32(46, 34, 57, 255);
        private static readonly Color32 Cross = new Color32(174, 36, 45, 255);

        [SerializeField] private SpriteRenderer _notes;
        [SerializeField] private Room _room;
        [SerializeField] private Vector2 _mapMin = new Vector2(-6.2f, -4.1f);
        [SerializeField] private Vector2 _mapMax = new Vector2(4.1f, 1.1f);

        private readonly Color32[] _map = new Color32[Width * Height];
        private readonly Color32[] _frame = new Color32[Width * Height];
        private Character _player;
        private Sprite _original;
        private Sprite _mapSprite;
        private Texture2D _texture;
        private Vector2 _lastPosition;
        private bool _tracking;
        private float _nextSampleTime;

        [Inject]
        private void Construct(Character player) => _player = player;

        protected override void OnActivated()
        {
            _original = _notes.sprite;
            _tracking = false;
            _nextSampleTime = 0f;
            if (_mapSprite == null)
            {
                _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point
                };
                _mapSprite = Sprite.Create(_texture, new Rect(0, 0, Width, Height),
                    _original.pivot / _original.rect.size, Width / _original.bounds.size.x);
            }

            Array.Fill(_map, new Color32(0, 0, 0, 0));
            for (int y = 1; y < Height - 1; y++)
            {
                for (int x = 1; x < Width - 1; x++)
                {
                    bool edge = x == 1 || x == Width - 2 || y == 1 || y == Height - 2;
                    _map[y * Width + x] = edge ? Border : Paper;
                }
            }
            Vector2Int[] outline =
            {
                ToPixel(new Vector2(-6.13f, -1.02f)), ToPixel(new Vector2(0f, -4.01f)),
                ToPixel(new Vector2(4f, -2.02f)), ToPixel(new Vector2(-2.08f, 1.02f))
            };
            for (int i = 0; i < outline.Length; i++)
            {
                DrawLine(_map, outline[i], outline[(i + 1) % outline.Length], Border);
            }
            DrawFrame(null);
            _notes.sprite = _mapSprite;
        }

        private void Update()
        {
            if (!IsActive || _player == null)
            {
                return;
            }
            if (_player.IsTeleporting || _player.CurrentRoom != _room)
            {
                _tracking = false;
                return;
            }
            if (Time.time < _nextSampleTime)
            {
                return;
            }
            _nextSampleTime = Time.time + 0.10f;

            Vector2 position = _room.transform.InverseTransformPoint(_player.transform.position);
            if (!_tracking)
            {
                _lastPosition = position;
                _tracking = true;
                SetPixel(_map, ToPixel(position), Trail);
                DrawFrame(null);
                return;
            }

            Vector2 movement = position - _lastPosition;
            if (movement.sqrMagnitude < 0.025f * 0.025f)
            {
                return;
            }
            DrawLine(_map, ToPixel(_lastPosition), ToPixel(position), Trail);
            Vector2Int prediction = ToPixel(position + movement.normalized * 0.72f);
            DrawFrame(prediction);
            _lastPosition = position;
        }

        private Vector2Int ToPixel(Vector2 position)
        {
            return new Vector2Int(
                3 + Mathf.RoundToInt(Mathf.InverseLerp(_mapMin.x, _mapMax.x, position.x) * (Width - 7)),
                3 + Mathf.RoundToInt(Mathf.InverseLerp(_mapMin.y, _mapMax.y, position.y) * (Height - 7)));
        }

        private void DrawFrame(Vector2Int? prediction)
        {
            Array.Copy(_map, _frame, _map.Length);
            if (prediction is Vector2Int center)
            {
                DrawLine(_frame, center - Vector2Int.one, center + Vector2Int.one, Cross);
                var diagonal = new Vector2Int(1, -1);
                DrawLine(_frame, center - diagonal, center + diagonal, Cross);
            }
            _texture.SetPixels32(_frame);
            _texture.Apply(false);
        }

        private static void DrawLine(Color32[] pixels, Vector2Int from, Vector2Int to, Color32 color)
        {
            int steps = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y), 1);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float)steps);
                SetPixel(pixels, Vector2Int.RoundToInt(point), color);
            }
        }

        private static void SetPixel(Color32[] pixels, Vector2Int point, Color32 color)
        {
            pixels[point.y * Width + point.x] = color;
        }

        protected override void OnDeactivated() => _notes.sprite = _original;

        private void OnDestroy()
        {
            Destroy(_mapSprite);
            Destroy(_texture);
        }
    }
}
