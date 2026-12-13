using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class DoorTransitionGraphic : MaskableGraphic
    {
        private float _progress;

        public float Progress
        {
            get => _progress;
            set
            {
                _progress = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float height = Mathf.Min(rect.height * 0.64f, rect.width * 0.80f);
            float width = height * 0.45f;
            Vector2 center = rect.center + Vector2.up * (height * 0.035f);
            Vector2 origin = center - new Vector2(width, height) * 0.5f;
            float edge = height * 0.022f;
            float opacity = 1f - Mathf.InverseLerp(0.86f, 1f, _progress);

            Rectangle(mesh, origin - Vector2.one * (edge * 1.65f),
                origin + new Vector2(width, height) + Vector2.one * (edge * 1.65f),
                new Color(0.095f, 0.061f, 0.046f, opacity));
            Rectangle(mesh, origin - Vector2.one * edge,
                origin + new Vector2(width, height) + Vector2.one * edge,
                new Color(0.27f, 0.17f, 0.118f, opacity));
            Rectangle(mesh, origin, origin + new Vector2(width, height),
                new Color(0.016f, 0.013f, 0.016f, opacity));

            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.85f, _progress));
            float angle = turn * 1.5f;
            float depth = Mathf.Sin(angle);
            float openWidth = width * Mathf.Cos(angle) / (1f + depth * 0.28f);
            Vector2 leftBottom = origin;
            Vector2 leftTop = origin + Vector2.up * height;
            Vector2 rightBottom = origin + new Vector2(openWidth, height * depth * 0.10f);
            Vector2 rightTop = origin + new Vector2(openWidth, height * (1f - depth * 0.13f));

            Vector2 Point(float x, float y)
            {
                return Vector2.Lerp(Vector2.Lerp(leftBottom, rightBottom, x), Vector2.Lerp(leftTop, rightTop, x), y);
            }

            void Panel(float x0, float y0, float x1, float y1, Color tint)
            {
                tint.a = opacity;
                Quad(mesh, Point(x0, y0), Point(x1, y0), Point(x1, y1), Point(x0, y1), tint);
            }

            Panel(0f, 0f, 1f, 1f, Color.Lerp(new Color(0.43f, 0.25f, 0.17f), new Color(0.21f, 0.11f, 0.075f), turn));
            Panel(0.10f, 0.09f, 0.88f, 0.45f, new Color(0.31f, 0.17f, 0.11f));
            Panel(0.15f, 0.12f, 0.83f, 0.41f, new Color(0.38f, 0.21f, 0.14f));
            Panel(0.10f, 0.54f, 0.88f, 0.91f, new Color(0.31f, 0.17f, 0.11f));
            Panel(0.15f, 0.58f, 0.83f, 0.88f, new Color(0.38f, 0.21f, 0.14f));
            Panel(0.76f, 0.48f, 0.91f, 0.51f, new Color(0.73f, 0.56f, 0.30f));
        }

        private static void Rectangle(VertexHelper mesh, Vector2 min, Vector2 max, Color color)
        {
            Quad(mesh, min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y), color);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int vertex = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
            mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
        }
    }
}
