using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The land round the truck at the top right, north up, with the way to the goal. A tap opens the whole map.</summary>
    public class SmallMap
    {
        private const float Shown = 170f; // m from left to right

        private readonly TruckController _truck;
        private readonly RouteMap _map;
        private readonly DeliveryRun _run;
        private readonly RawImage _picture;
        private readonly RectTransform _arrow, _goal;
        private readonly Image _goalImage;
        private readonly TrailerSign _trailer, _stuck;
        private readonly WayLine _way;
        private Vector2 _size, _at;
        private float _turn = 999f;
        private List<Jobs.Way> _shownWay;

        public readonly Press Press;

        public SmallMap(TruckController truck, RouteMap map, DeliveryRun run, Transform still, Transform moving)
        {
            _truck = truck;
            _map = map;
            _run = run;
            Press = Press.Make(still, "Map", PressLook.Plate);
            RectTransform frame = Ui.Child("Map picture", moving);
            frame.gameObject.AddComponent<RectMask2D>();
            _picture = Ui.Child("Land", frame).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _picture.color = new Color(0.82f, 0.86f, 0.84f); // a little quieter than the picture of the full map
            _way = Ui.Child("Way", frame).gameObject.AddComponent<WayLine>();
            _way.raycastTarget = false;
            _way.color = Color.white;
            _goalImage = Ui.Draw(frame, Shape.Pin, Look.Signal);
            _goal = _goalImage.rectTransform;
            _stuck = TrailerSign.OfStuck(map, frame, 20f);
            _trailer = TrailerSign.OfTrailer(run, frame, 20f);
            _arrow = Ui.Draw(frame, Shape.Pointer, Look.Text).rectTransform;
            Ui.Draw(frame, Shape.Edge, Look.StrongBorder);
            Frame = frame;
        }

        public RectTransform Frame { get; }

        public void Arrange(float x, float y, float width, float height)
        {
            Ui.At(Press.Rect, x, y, width, height);
            Ui.At(Frame, x, y, width, height);
            _size = new Vector2(width, height);
            Ui.Middle(_arrow, width * 0.5f, height * 0.5f, 22f, 22f);
            _at = new Vector2(1e6f, 0f);
        }

        public void Show()
        {
            if (_picture.texture == null) _picture.texture = _map.Picture;
            Vector3 p = _truck.transform.position;
            float turn = _truck.transform.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(turn, _turn)) > 0.5f)
            {
                _turn = turn;
                _arrow.localRotation = Quaternion.Euler(0f, 0f, -turn);
            }
            var at = new Vector2(p.x, p.z);
            if (!(_trailer.Changed() | _stuck.Changed()) && (at - _at).sqrMagnitude < 0.2f * 0.2f && _shownWay == _run.Way) return;
            _at = at;
            _shownWay = _run.Way;
            Land land = _map.land;
            float w = land.MaxX - land.MinX, h = land.MaxZ - land.MinZ, high = Shown * _size.y / _size.x, points = _size.x / Shown;
            _picture.uvRect = new Rect((p.x - Shown * 0.5f - land.MinX) / w, (p.z - high * 0.5f - land.MinZ) / h, Shown / w, high / h);
            _way.Follow(_shownWay, at, points);
            Vector2 Inside(float x, float z, float edge) => new Vector2(_size.x * 0.5f + Mathf.Clamp((x - p.x) * points, edge - _size.x * 0.5f, _size.x * 0.5f - edge), _size.y * 0.5f - Mathf.Clamp((z - p.z) * points, edge - _size.y * 0.5f, _size.y * 0.5f - edge));
            if (_trailer.Shown) _trailer.Put(Inside(_trailer.At.x, _trailer.At.y, 12f));
            if (_stuck.Shown) _stuck.Put(Inside(_stuck.At.x, _stuck.At.y, 12f));
            Stop goal = _run.LeftBehind ? null : _run.Delivery.Goal; // then the way leads to the trailer
            if (_goal.gameObject.activeSelf != (goal != null)) _goal.gameObject.SetActive(goal != null);
            if (goal == null) return;
            Vector2 pin = Inside(goal.X, goal.Z, 10f);
            Ui.Middle(_goal, pin.x, pin.y, 18f, 18f);
        }
    }

    /// <summary>The way to the goal as one line on the small map.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class WayLine : MaskableGraphic
    {
        private const float Wide = 2.4f;
        private List<Jobs.Way> _way;
        private Vector2 _middle;
        private float _points;

        /// <param name="middle">What lies in the middle of the map, m.</param>
        /// <param name="points">For one metre.</param>
        public void Follow(List<Jobs.Way> way, Vector2 middle, float points)
        {
            _way = way;
            _middle = middle;
            _points = points;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_way == null) return;
            Rect r = rectTransform.rect;
            Vector2 reach = r.size * 0.5f + Vector2.one * 4f;
            for (int i = 1; i < _way.Count; i++)
            {
                Vector2 a = (new Vector2(_way[i - 1].X, _way[i - 1].Z) - _middle) * _points, b = (new Vector2(_way[i].X, _way[i].Z) - _middle) * _points;
                if (Mathf.Min(a.x, b.x) > reach.x || Mathf.Max(a.x, b.x) < -reach.x || Mathf.Min(a.y, b.y) > reach.y || Mathf.Max(a.y, b.y) < -reach.y) continue;
                Vector2 along = (b - a).normalized * Wide * 0.5f, side = new Vector2(-along.y, along.x);
                a += r.center - along;
                b += r.center + along;
                int n = mesh.currentVertCount;
                mesh.AddVert(a - side, color, Vector2.zero);
                mesh.AddVert(a + side, color, Vector2.zero);
                mesh.AddVert(b + side, color, Vector2.zero);
                mesh.AddVert(b - side, color, Vector2.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
                mesh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
