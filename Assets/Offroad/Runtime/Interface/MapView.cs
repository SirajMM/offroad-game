using System;
using System.Collections.Generic;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The land on the map page: its picture, the roads, the places with their names, the way to the goal and the truck. Fingers move it
    /// and make it larger. It shows and tells what was touched; what that means decides the page.
    /// </summary>
    public class MapView
    {
        private const float Around = 30f;            // m shown beyond the roads at first
        private const float Closer = 5f, Step = 1.6f; // times larger than at first at most, and for one press
        private const float Close = 2f;              // points for one metre that can always be reached, on a large map too
        private const float Reach = 28f;             // points from what a finger means, at most
        private const float RoadWide = 6.6f, RimWide = 10.4f; // m, a little more than the roads in the picture, which these lines cover
        private const float Spot = 10f, Sign = 28f, Post = 24f, Tag = 20f, Bar = 16f, BarWide = 2.5f; // points
        private const float Under = 8f; // m shown below the lowest road, above the line that explains the map

        private class Mark
        {
            public Stop Stop;
            public Vector2 At; // points from the top left of the land
            public Image Rim, Spot, Post, Sign, Ring, Icon, Plate;
            public TMP_Text Name;
            public Rect Label;
        }

        private readonly RouteMap _map;
        private readonly DeliveryRun _run;
        private readonly Land _land;
        private readonly RectTransform _frame, _touch, _all;
        private readonly RawImage _picture;
        private readonly MapLines _lines;
        private readonly Mark[] _marks;
        private readonly Image[] _tags;
        private readonly TMP_Text[] _numbers;
        private readonly Vector2[][] _roads;
        private readonly Vector2 _low, _high; // of all roads and places, m
        private readonly RectTransform _truck, _arrow;
        private readonly TrailerSign _trailer, _stuck;
        private readonly Image _trailerPlate, _stuckPlate;
        private readonly TMP_Text _trailerName, _stuckName;
        private readonly Image _legend;
        private readonly TMP_Text _legendText;
        private readonly Press _larger, _smaller;
        private readonly Image[] _plus, _minus;
        private readonly List<Rect> _taken = new List<Rect>();

        private Vector2 _size, _middle; // points; m that lie in the middle of it
        private float _scale, _text = 1f, _foot; // points for one metre; points at the lower edge that the explanation needs
        private bool _seen;
        private Vector2[] _way;
        private Vector2 _truckAt;
        private Stop _from, _to;
        private int _road = -1;

        public event Action<Stop> PlaceTouched;
        public event Action<int> RoadTouched;

        public MapView(Transform parent, RouteMap map, DeliveryRun run)
        {
            _map = map;
            _run = run;
            _land = map.land;
            _frame = Ui.Child("Land frame", parent);
            _frame.gameObject.AddComponent<RectMask2D>();
            Image touch = Ui.Draw(_frame, Shape.Fill, Look.Nothing, "Land");
            touch.raycastTarget = true;
            _touch = touch.rectTransform;
            var fingers = touch.gameObject.AddComponent<MapTouch>();
            fingers.Moved += Fingers;
            fingers.Touched += Touched;

            _all = Ui.Child("Moving", _touch);
            _picture = Ui.Child("Picture", _all).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _picture.color = new Color(0.60f, 0.63f, 0.62f); // quiet enough for roads and names
            _lines = Ui.Child("Roads", _all).gameObject.AddComponent<MapLines>();
            _lines.raycastTarget = false;

            Route[] routes = _land.Routes;
            _roads = new Vector2[routes.Length][];
            _tags = new Image[routes.Length];
            _numbers = new TMP_Text[routes.Length];
            _low = Vector2.one * float.MaxValue;
            _high = -_low;
            for (int i = 0; i < routes.Length; i++)
            {
                Route route = routes[i];
                _roads[i] = new Vector2[(route.Count + 1) / 2 + 1];
                for (int k = 0; k < _roads[i].Length; k++)
                {
                    int p = Mathf.Min(k * 2, route.Count - 1);
                    Include(ref _low, ref _high, _roads[i][k] = new Vector2(route.X[p], route.Z[p]));
                }
                _tags[i] = Ui.Draw(_all, Shape.Disc, RouteColors.Of(i), "Road " + (i + 1));
                _numbers[i] = Ui.Head(_tags[i].transform, (i + 1).ToString(), 13f, Look.OnSignal, TextAlignmentOptions.Capline);
                _numbers[i].characterSpacing = 0f;
            }
            _marks = new Mark[run.jobs.Stops.Length];
            for (int i = 0; i < _marks.Length; i++)
            {
                Stop stop = run.jobs.Stops[i];
                Include(ref _low, ref _high, new Vector2(stop.X, stop.Z));
                var m = _marks[i] = new Mark { Stop = stop };
                m.Post = Ui.Draw(_all, Shape.Fill, Look.Signal, "Post");
                m.Rim = Ui.Draw(_all, Shape.Fill, Look.Ground, "Place rim");
                m.Spot = Ui.Draw(_all, Shape.Fill, Look.Text, stop.Name);
                m.Plate = Ui.Draw(_all, Shape.Panel, Look.Panel, stop.Name + " plate");
                m.Name = Ui.Head(m.Plate.transform, stop.Name, 13f, Look.Text, TextAlignmentOptions.Capline);
                m.Name.characterSpacing = 2f;
                m.Sign = Ui.Draw(_all, Shape.Disc, Look.Ground, "Sign");
                m.Ring = Ui.Draw(m.Sign.transform, Shape.Ring, Look.Signal);
                m.Icon = Ui.Draw(m.Sign.transform, Shape.Box, Look.Signal);
            }
            _stuckName = Plate("Stuck truck plate", out _stuckPlate);
            _stuck = TrailerSign.OfStuck(map, _all, Sign);
            _trailerName = Plate("Trailer plate", out _trailerPlate);
            _trailer = TrailerSign.OfTrailer(run, _all, Sign);
            Image under = Ui.Draw(_all, Shape.Disc, Look.Ground, "Truck");
            Ui.Draw(under.transform, Shape.Ring, Look.Text);
            _truck = under.rectTransform;
            _arrow = Ui.Draw(_truck, Shape.Pointer, Look.Text).rectTransform;

            _larger = Zoom(Texts.Larger, 2, Step, out _plus);
            _smaller = Zoom(Texts.Smaller, 1, 1f / Step, out _minus);
            _legend = Ui.Draw(_touch, Shape.Panel, new Color(Look.Panel.r, Look.Panel.g, Look.Panel.b, 1f), "Legend");
            _legendText = Ui.Write(_legend.transform, Texts.MapLegend, 11f, Look.Quiet, TextAlignmentOptions.Center);
        }

        private TMP_Text Plate(string name, out Image plate)
        {
            plate = Ui.Draw(_all, Shape.Panel, Look.Panel, name);
            TMP_Text text = Ui.Head(plate.transform, "", 13f, Look.Text, TextAlignmentOptions.Capline);
            text.characterSpacing = 2f;
            return text;
        }

        /// <param name="bars">One for a minus, two for a plus.</param>
        private Press Zoom(string name, int bars, float times, out Image[] sign)
        {
            Press press = Press.Make(_touch, name, PressLook.Plate);
            sign = new Image[bars];
            for (int i = 0; i < bars; i++) sign[i] = Ui.Draw(press.transform, Shape.Fill, Look.Text, "Bar");
            press.Marks(sign);
            press.Pressed += () => Larger(times);
            return press;
        }

        private static void Include(ref Vector2 low, ref Vector2 high, Vector2 p)
        {
            low = Vector2.Min(low, p);
            high = Vector2.Max(high, p);
        }

        // For the tests.
        public RectTransform Touch => _touch;
        public float Scale => _scale;
        public Vector2 Middle => _middle;
        public Vector2 Truck => _truckAt;
        public bool ShowsWay => _way != null;
        public Vector2 WayEnds => _way[_way.Length - 1];
        public TrailerSign Trailer => _trailer;
        public TrailerSign Stuck => _stuck;
        public RectTransform TrailerPlate => _trailerPlate.rectTransform;
        /// <summary>A place on the land, m, as a share of the piece fingers touch, from its lower left.</summary>
        public Vector2 Share(Vector2 metres) => new Vector2(0.5f, 0.5f) + (metres - _middle) * _scale / _size;
        /// <summary>What a place is marked with: none, picked up here, brought here, or the goal of the job under way.</summary>
        public Shape? SignOf(Stop stop)
        {
            Mark m = Array.Find(_marks, x => x.Stop == stop);
            return m.Sign.gameObject.activeSelf ? Of(m.Stop) : (Shape?)null;
        }

        private float Usual => Mathf.Min(_size.x / (_high.x - _low.x + Around * 2f), (_size.y - _foot) / (_high.y - _low.y + Around + Under));
        private float Least => Fit(new Vector2(_land.MinX, _land.MinZ), new Vector2(_land.MaxX, _land.MaxZ));
        private float Fit(Vector2 low, Vector2 high) => Mathf.Min(_size.x / (high.x - low.x), _size.y / (high.y - low.y));

        /// <summary>Reads what may have changed since the map was last open.</summary>
        public void Fill()
        {
            _picture.texture = _map.Picture;
            Transform truck = _run.truck.transform;
            _truckAt = new Vector2(truck.position.x, truck.position.z);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, -truck.eulerAngles.y);
            List<Jobs.Way> way = _run.Delivery.Goal == null ? null : _run.Way;
            _way = way == null || way.Count < 2 ? null : new Vector2[way.Count];
            for (int i = 0; _way != null && i < _way.Length; i++) _way[i] = new Vector2(way[i].X, way[i].Z);
            Draw();
        }

        /// <summary>What is chosen in the list: a job with the place it begins and ends at, or a road.</summary>
        public void Choose(Stop from, Stop to, int road)
        {
            _from = from;
            _to = to;
            _road = road;
            Draw();
            if (_scale <= 0f) return;
            Vector2 low = Vector2.one * float.MaxValue, high = -low;
            if (from != null) Include(ref low, ref high, new Vector2(from.X, from.Z));
            if (to != null) Include(ref low, ref high, new Vector2(to.X, to.Z));
            if (road >= 0) foreach (Vector2 p in _roads[road]) Include(ref low, ref high, p);
            if (low.x > high.x) return;
            Bring(low - Vector2.one * Around * 0.5f, high + Vector2.one * Around * 0.5f);
        }

        /// <summary>Moves no more than needed to have this part of the land in the picture, and makes it smaller only when it does not fit.</summary>
        private void Bring(Vector2 low, Vector2 high)
        {
            float fits = Fit(low, high);
            if (fits < _scale) Size(fits);
            Vector2 half = _size / _scale * 0.5f, at = _middle;
            for (int i = 0; i < 2; i++)
            {
                if (low[i] < at[i] - half[i]) at[i] = low[i] + half[i];
                if (high[i] > at[i] + half[i]) at[i] = high[i] - half[i];
            }
            if (at != _middle) MoveTo(at);
        }

        /// <param name="place">Inside the safe area, points.</param>
        /// <param name="left">How much further the picture reaches at each side, points.</param>
        public void Arrange(Rect place, float left, float top, float right, float bottom, float text)
        {
            bool first = !_seen || (place.size - _size).sqrMagnitude > 1f;
            _seen = true;
            _size = place.size;
            _text = text;
            Ui.At(_frame, place.x - left, place.y - top, place.width + left + right, place.height + top + bottom);
            Ui.At(_touch, left, top, place.width, place.height);
            float y = place.height - 48f - 10f;
            Ui.At(_smaller.Rect, 10f, y, 48f, 48f);
            Ui.At(_larger.Rect, 10f, y - 54f, 48f, 48f);
            foreach (Image[] sign in new[] { _plus, _minus })
                for (int i = 0; i < sign.Length; i++) Ui.Middle(sign[i].rectTransform, 24f, 24f, i == 0 ? Bar : BarWide, i == 0 ? BarWide : Bar);
            _legendText.fontSize = 11f * text;
            float wide = _legendText.GetPreferredValues(Texts.MapLegend).x + 16f, high = 19f * text;
            _foot = high + 14f;
            Ui.At(_legend, 68f, place.height - 10f - high, wide, high);
            Ui.At(_legendText, 0f, 0f, wide, high);
            if (first)
            {
                _scale = Usual;
                _middle = (_low + _high + new Vector2(0f, Around - Under - _foot / _scale)) * 0.5f;
            }
            Size(_scale);
        }

        // Moving

        private void Fingers(Vector2 from, Vector2 to, float times)
        {
            Vector2 land = Land(from), at = Land(to);
            float before = _scale;
            if (times != 1f) Size(_scale * times, false);
            // What was under the fingers is under them again: seen from there, everything grew by this much.
            MoveTo(land - (at - _middle) * (before / _scale));
        }

        private void Larger(float times) => Size(_scale * times);

        /// <summary>A place on the screen as one on the land, m.</summary>
        private Vector2 Land(Vector2 screen)
        {
            Canvas canvas = _lines.canvas;
            Camera through = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_touch, screen, through, out Vector2 p);
            return _middle + (p - _touch.rect.center) / _scale;
        }

        private void Size(float scale, bool move = true)
        {
            _scale = Mathf.Clamp(scale, Least, Mathf.Max(Usual * Closer, Close));
            Draw();
            if (move) MoveTo(_middle);
        }

        private void MoveTo(Vector2 middle)
        {
            Vector2 half = _size / _scale * 0.5f, low = new Vector2(_land.MinX, _land.MinZ), high = new Vector2(_land.MaxX, _land.MaxZ);
            for (int i = 0; i < 2; i++) middle[i] = high[i] - low[i] <= half[i] * 2f ? (low[i] + high[i]) * 0.5f : Mathf.Clamp(middle[i], low[i] + half[i], high[i] - half[i]);
            _middle = middle;
            Ui.At(_all, _size.x * 0.5f - (middle.x - low.x) * _scale, _size.y * 0.5f - (high.y - middle.y) * _scale, (high.x - low.x) * _scale, (high.y - low.y) * _scale);
        }

        // Drawing: only when the size or what is chosen changes. Moving takes everything along.

        /// <summary>Points from the top left of the land.</summary>
        private Vector2 On(Vector2 metres) => new Vector2(metres.x - _land.MinX, _land.MaxZ - metres.y) * _scale;

        private Shape? Of(Stop stop) => stop == _from ? Shape.Box : stop == _to ? Shape.Flag : stop == _run.Delivery.Goal ? Shape.Pin : (Shape?)null;

        private bool Chosen(int road) => road == _road || (_from != null && _from.Route == road) || (_to != null && _to.Route == road);

        private void Draw()
        {
            if (_scale <= 0f) return;
            _lines.Clear(new Vector2(_land.MinX, _land.MinZ), _scale);
            float road = Mathf.Max(3.5f, RoadWide * _scale), rim = Mathf.Max(3f, (RimWide - RoadWide) * _scale);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < _roads.Length; i++)
                    if (Chosen(i) == (pass == 1)) _lines.Add(_roads[i], pass == 1 ? RouteColors.Of(i) : Color.Lerp(RouteColors.Of(i), Look.Ground, 0.35f), pass == 1 ? Mathf.Max(7f, road) : road, rim);
            if (_way != null) _lines.Add(_way, Color.white, 2.4f, 2.4f);

            _taken.Clear();
            Vector2 truck = On(_truckAt);
            Ui.Middle(_truck, truck.x, truck.y, 26f, 26f);
            Ui.Middle(_arrow, 13f, 13f, 17f, 17f);
            _taken.Add(Square(truck, 26f));
            for (int i = 0; i < _tags.Length; i++)
            {
                Route route = _land.Routes[i];
                Vector2 at = On(new Vector2(route.X[2], route.Z[2]));
                Ui.Middle(_tags[i].rectTransform, at.x, at.y, Tag, Tag);
                Ui.At(_numbers[i], 0f, 0f, Tag, Tag);
                _taken.Add(Square(at, Tag));
            }
            foreach (Mark m in _marks)
            {
                m.At = On(new Vector2(m.Stop.X, m.Stop.Z));
                Shape? sign = Of(m.Stop);
                bool goal = m.Stop == _run.Delivery.Goal;
                Ui.Middle(m.Rim.rectTransform, m.At.x, m.At.y, Spot + 5f, Spot + 5f);
                Ui.Middle(m.Spot.rectTransform, m.At.x, m.At.y, Spot, Spot);
                m.Spot.color = goal || m.Stop == _from || m.Stop == _to ? Look.Signal : Look.Text;
                m.Sign.gameObject.SetActive(sign != null);
                m.Post.gameObject.SetActive(sign != null);
                _taken.Add(Square(m.At, Spot + 5f));
                if (sign == null) continue;
                m.Icon.sprite = Look.Of(sign.Value);
                Ui.At(m.Post, m.At.x - 1f, m.At.y - Post, 2f, Post);
                Ui.Middle(m.Sign.rectTransform, m.At.x, m.At.y - Post, Sign, Sign);
                Ui.Middle(m.Icon.rectTransform, Sign * 0.5f, Sign * 0.5f, 16f, 16f);
                _taken.Add(Square(m.At - new Vector2(0f, Post), Sign));
            }
            _trailer.Changed();
            _stuck.Changed();
            Show(_trailer, _trailerPlate, _trailerName, _trailer.Loaded ? Texts.TrailerWithCargo : Texts.Trailer);
            Show(_stuck, _stuckPlate, _stuckName, Texts.Stuck);
            foreach (Mark m in _marks) Name(m);
        }

        /// <summary>Where the trailer stands when it is not on the hook, and the truck to pull out. Their names come before those of the places: they are what the player looks for.</summary>
        private void Show(TrailerSign sign, Image plate, TMP_Text name, string text)
        {
            plate.gameObject.SetActive(sign.Shown);
            if (!sign.Shown) return;
            Vector2 at = On(sign.At);
            sign.Put(at);
            _taken.Add(Square(at, Sign));
            name.text = text;
            name.fontSize = 13f * _text;
            float wide = name.GetPreferredValues(text).x + 12f, high = 19f * _text, side = Sign * 0.5f + 3f;
            Rect spot = default;
            for (int i = 0; i < 4; i++) // right, left, below, above
            {
                var here = new Rect(at.x + (i == 0 ? side : i == 1 ? -side - wide : -wide * 0.5f), at.y + (i < 2 ? -high * 0.5f : i == 2 ? side : -side - high), wide, high);
                if (i == 0) spot = here;
                if (!OnLand(here) || Covers(here)) continue;
                spot = here;
                break;
            }
            _taken.Add(spot);
            Ui.At(plate, spot.x, spot.y, wide, high);
            Ui.At(name, 0f, 0f, wide, high);
        }

        private static Rect Square(Vector2 middle, float size) => new Rect(middle.x - size * 0.5f, middle.y - size * 0.5f, size, size);

        /// <summary>Puts the name where it covers nothing: right, left, below or above of its place.</summary>
        private void Name(Mark m)
        {
            m.Name.fontSize = 13f * _text;
            float wide = m.Name.GetPreferredValues(m.Stop.Name).x + 12f, high = 19f * _text, off = Spot * 0.5f + 6f, side = Sign * 0.5f + 3f;
            bool sign = m.Sign.gameObject.activeSelf;
            Rect best = default;
            for (int n = 0; n < 12; n++) // first where it covers no road either
            {
                int i = n % 6;
                float x = i == 0 ? off : i == 1 ? -off - wide : i == 4 ? side : i == 5 ? -side - wide : -wide * 0.5f;
                float y = i < 2 ? -high * 0.5f : i == 2 ? off : i == 3 ? -(sign ? Post + Sign * 0.5f + 3f : off) - high : -Post - high * 0.5f;
                var spot = new Rect(m.At.x + x, m.At.y + y, wide, high);
                if (n == 0) best = spot;
                if (!OnLand(spot) || Covers(spot) || (n < 6 && OnRoad(spot))) continue;
                best = spot;
                break;
            }
            _taken.Add(m.Label = best);
            Ui.At(m.Plate, best.x, best.y, wide, high);
            Ui.At(m.Name, 0f, 0f, wide, high);
        }

        /// <summary>No further out than what is seen of the land when the map opens.</summary>
        private bool OnLand(Rect spot)
        {
            Vector2 a = On(new Vector2(_low.x - Around, _high.y + Around)), b = On(new Vector2(_high.x + Around, _low.y - Around));
            return spot.xMin >= a.x && spot.xMax <= b.x && spot.yMin >= a.y && spot.yMax <= b.y;
        }

        private bool OnRoad(Rect spot)
        {
            float wide = Mathf.Max(7f, RoadWide * _scale) * 0.5f + 1f;
            var near = Rect.MinMaxRect(spot.xMin - wide, spot.yMin - wide, spot.xMax + wide, spot.yMax + wide);
            foreach (Vector2[] road in _roads) foreach (Vector2 p in road) if (near.Contains(On(p))) return true;
            return false;
        }

        private bool Covers(Rect spot)
        {
            foreach (Rect other in _taken) if (other.Overlaps(spot)) return true;
            return false;
        }

        // Touching

        private void Touched(Vector2 screen)
        {
            Vector2 land = Land(screen), at = On(land);
            float near = Reach;
            Stop stop = null;
            foreach (Mark m in _marks)
            {
                float far = Mathf.Min(Vector2.Distance(m.At, at), Beside(m.Label, at));
                if (m.Sign.gameObject.activeSelf) far = Mathf.Min(far, Vector2.Distance(m.At - new Vector2(0f, Post), at));
                if (far < near) { near = far; stop = m.Stop; }
            }
            if (stop != null) { PlaceTouched?.Invoke(stop); return; }
            int road = -1;
            for (int i = 0; i < _roads.Length; i++)
            {
                float far = Vector2.Distance(_tags[i].rectTransform.anchoredPosition * new Vector2(1f, -1f), at);
                foreach (Vector2 p in _roads[i]) far = Mathf.Min(far, Vector2.Distance(p, land) * _scale); // they lie 4 m apart
                if (far < near) { near = far; road = i; }
            }
            if (road >= 0) RoadTouched?.Invoke(road);
        }

        private static float Beside(Rect r, Vector2 p) => Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax)));
    }
}
