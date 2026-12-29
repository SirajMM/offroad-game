using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Lines over the picture of the land: the roads, sharp at any size, and the way to the goal. Each has a dark rim. Moving the map does not draw them again.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapLines : MaskableGraphic
    {
        public struct Line
        {
            /// <summary>m on the land.</summary>
            public Vector2[] Points;
            public Color Color;
            /// <summary>Points on the screen, and the rim on both sides together.</summary>
            public float Wide, Rim;
        }

        private readonly List<Line> _lines = new List<Line>();
        private Vector2 _corner;
        private float _scale;

        /// <param name="corner">Of the land in the south-west, m.</param>
        /// <param name="scale">Points for one metre.</param>
        public void Clear(Vector2 corner, float scale)
        {
            _lines.Clear();
            _corner = corner;
            _scale = scale;
            SetVerticesDirty();
        }

        /// <summary>Later ones lie on top.</summary>
        public void Add(Vector2[] points, Color color, float wide, float rim) => _lines.Add(new Line { Points = points, Color = color, Wide = wide, Rim = rim });

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float soft = 1.2f / Mathf.Max(0.1f, canvas == null ? 1f : canvas.scaleFactor); // one pixel to fade out, so that edges are smooth
            foreach (Line line in _lines)
            {
                Strip(mesh, line.Points, line.Wide + line.Rim, Look.Ground, soft);
                Strip(mesh, line.Points, line.Wide, line.Color, soft);
            }
        }

        private void Strip(VertexHelper mesh, Vector2[] points, float wide, Color color, float soft)
        {
            Vector2 low = rectTransform.rect.min;
            Color clear = color;
            clear.a = 0f;
            int first = mesh.currentVertCount, n = points.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 into = Along(points, i - 1), on = Along(points, i);
                if (into == Vector2.zero) into = on;
                if (on == Vector2.zero) on = into;
                Vector2 way = (into + on).normalized;
                if (way == Vector2.zero) way = on;
                var side = new Vector2(-way.y, way.x);
                side /= Mathf.Max(0.6f, Vector2.Dot(side, new Vector2(-on.y, on.x))); // as wide in a corner as on the straight
                Vector2 at = low + (points[i] - _corner) * _scale;
                float half = wide * 0.5f;
                mesh.AddVert(at - side * (half + soft), clear, Vector2.zero);
                mesh.AddVert(at - side * half, color, Vector2.zero);
                mesh.AddVert(at + side * half, color, Vector2.zero);
                mesh.AddVert(at + side * (half + soft), clear, Vector2.zero);
                if (i == 0) continue;
                int b = first + i * 4, a = b - 4;
                for (int k = 0; k < 3; k++)
                {
                    mesh.AddTriangle(a + k, a + k + 1, b + k + 1);
                    mesh.AddTriangle(a + k, b + k + 1, b + k);
                }
            }
        }

        private static Vector2 Along(Vector2[] points, int from) => from < 0 || from + 1 >= points.Length ? Vector2.zero : (points[from + 1] - points[from]).normalized;
    }
}
