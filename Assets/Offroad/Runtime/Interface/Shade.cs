using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>A soft edge of darkness over the picture, so that text on it can be read. Drawn from a few corners, without a picture.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class Shade : MaskableGraphic
    {
        private const int Parts = 14;
        private Vector2 _from, _to = Vector2.right;

        /// <summary>The direction in which it fades away, across the piece from 0 to 1. It is darkest from the edge behind it to the first one.</summary>
        public static Shade Make(Transform parent, Color color, Vector2 from, Vector2 to)
        {
            var shade = Ui.Child("Shade", parent).gameObject.AddComponent<Shade>();
            shade.color = color;
            shade.raycastTarget = false;
            shade._from = from;
            shade._to = to;
            return shade;
        }

        /// <summary>The same direction, but between other places.</summary>
        public void Between(Vector2 from, Vector2 to)
        {
            if (from == _from && to == _to) return;
            _from = from;
            _to = to;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            bool along = Mathf.Abs(_to.x - _from.x) > Mathf.Abs(_to.y - _from.y);
            float edge = along ? _from.x < _to.x ? 0f : 1f : _from.y < _to.y ? 0f : 1f;
            for (int i = -1; i <= Parts; i++)
            {
                float t = Mathf.Max(0f, i / (float)Parts), at = i < 0 ? edge : along ? Mathf.Lerp(_from.x, _to.x, t) : Mathf.Lerp(_from.y, _to.y, t);
                Color c = color;
                c.a *= (1f - t) * (1f - t) * (1f + 2f * t); // no edge can be seen at either end
                Vector3 a = along ? new Vector3(Mathf.Lerp(r.xMin, r.xMax, at), r.yMin) : new Vector3(r.xMin, Mathf.Lerp(r.yMin, r.yMax, at));
                Vector3 b = along ? new Vector3(a.x, r.yMax) : new Vector3(r.xMax, a.y);
                mesh.AddVert(a, c, Vector2.zero);
                mesh.AddVert(b, c, Vector2.zero);
                if (i < 0) continue;
                int n = (i + 1) * 2;
                mesh.AddTriangle(n - 2, n - 1, n + 1);
                mesh.AddTriangle(n - 2, n + 1, n);
            }
        }
    }
}
