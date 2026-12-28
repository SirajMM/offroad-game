using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Small map in the corner and a full map with the routes. Choosing a route shows the way along it, and
    /// "Go to start" puts the truck there. The game waits while the full map is open.
    /// </summary>
    public class RouteMap : MonoBehaviour
    {
        public static readonly Color[] Colors = { new Color(0.25f, 0.65f, 1f), new Color(1f, 0.33f, 0.25f), new Color(0.95f, 0.40f, 0.85f), new Color(1f, 0.68f, 0.15f) };
        private const float Pixel = 1.5f; // m

        public TruckController truck;
        public Winch winch;
        public Land land;
        public DeliveryRun run;

        private Texture2D _map, _arrow;
        private int _chosen = -1, _on = -1;
        private float _along, _furthest;
        private bool _finished, _jobs;

        public bool Open { get; private set; }
        public Texture2D Picture => _map;

        private void Start()
        {
            _map = Draw();
            _arrow = Arrow();
        }

        public void Toggle()
        {
            Open = !Open;
            Time.timeScale = Open ? 0f : 1f;
        }

        /// <summary>Opens the map at the list of jobs, or closes it.</summary>
        public void OpenJobs()
        {
            if (!Open || _jobs) Toggle();
            _jobs = true;
        }

        public void Choose(int route)
        {
            _chosen = route;
            _furthest = 0f;
            _finished = false;
        }

        /// <summary>The chosen route or -1, how far of it was driven, m, and whether to its end.</summary>
        public int Chosen => _chosen;
        public float Driven => _furthest;
        public bool Finished => _finished;

        /// <summary>Goes on with a route from an earlier session.</summary>
        public void Resume(int route, float driven, bool finished)
        {
            _chosen = route;
            _furthest = driven;
            _finished = finished;
        }

        /// <summary>Puts the truck at the start of a route, facing along it.</summary>
        public void GoTo(int route)
        {
            Choose(route);
            if (winch != null) winch.Unhook();
            land.Routes[route].Sample(6f, out float x, out _, out float z, out float dx, out float dz);
            if (run != null) run.Moved();
            truck.MoveTo(new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            Vector3 p = truck.transform.position;
            Place place = land.At(p.x, p.z);
            _on = place.Road > 0f ? place.Route : -1;
            _along = place.Along;
            if (_on < 0 || _on != _chosen) return;
            // Progress only counts when it is driven, not when the far end is simply close by.
            if (_along > _furthest && _along < _furthest + 25f) _furthest = _along;
            if (_furthest > land.Routes[_chosen].Length - 12f) _finished = true;
        }

        // Drawing the map itself.

        private Texture2D Draw()
        {
            int w = Mathf.RoundToInt((land.MaxX - land.MinX) / Pixel), h = Mathf.RoundToInt((land.MaxZ - land.MinZ) / Pixel);
            var heights = new float[(w + 1) * (h + 1)];
            for (int i = 0; i < heights.Length; i++) heights[i] = land.Natural(land.MinX + i % (w + 1) * Pixel, land.MinZ + i / (w + 1) * Pixel);
            var pixels = new Color32[w * h];
            for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                int i = z * (w + 1) + x;
                float here = heights[i], east = heights[i + 1], north = heights[i + w + 1];
                float light = Mathf.Clamp(0.86f + ((east - here) - (north - here)) * 0.42f / Pixel, 0.35f, 1.25f); // lit from the north-west
                Color low = new Color(0.45f, 0.55f, 0.34f), high = new Color(0.62f, 0.56f, 0.42f);
                Color c = Color.Lerp(low, high, here / 45f);
                float px = land.MinX + x * Pixel, pz = land.MinZ + z * Pixel;
                if (px > land.FlatMinX && px < land.FlatMaxX && pz > land.FlatMinZ && pz < land.FlatMaxZ) c = new Color(0.66f, 0.58f, 0.45f);
                c = Color.Lerp(c, new Color(0.95f, 0.96f, 1f), Land.Snow(px, here, pz));
                bool major = Mathf.Floor(here / 25f) != Mathf.Floor(east / 25f) || Mathf.Floor(here / 25f) != Mathf.Floor(north / 25f);
                bool line = Mathf.Floor(here / 5f) != Mathf.Floor(east / 5f) || Mathf.Floor(here / 5f) != Mathf.Floor(north / 5f);
                c *= light * (major ? 0.62f : line ? 0.82f : 1f);
                c.a = 1f;
                pixels[z * w + x] = c;
            }

            void Dot(float x, float z, float radius, Color color)
            {
                float cx = (x - land.MinX) / Pixel, cz = (z - land.MinZ) / Pixel;
                for (int pz = Mathf.Max(0, (int)(cz - radius)); pz <= Mathf.Min(h - 1, (int)(cz + radius)); pz++)
                for (int px = Mathf.Max(0, (int)(cx - radius)); px <= Mathf.Min(w - 1, (int)(cx + radius)); px++)
                    if ((px - cx) * (px - cx) + (pz - cz) * (pz - cz) <= radius * radius) pixels[pz * w + px] = color;
            }
            foreach (WinchAnchor anchor in WinchAnchor.All)
                Dot(anchor.transform.position.x, anchor.transform.position.z, 1.3f, anchor.radius > 0f ? new Color(0.16f, 0.30f, 0.16f) : new Color(0.38f, 0.36f, 0.34f));
            foreach (MudField mud in FindObjectsByType<MudField>(FindObjectsSortMode.None))
            {
                Vector3 size = mud.GetComponent<BoxCollider>().size;
                for (float a = -size.z * 0.5f; a < size.z * 0.5f; a += 1f)
                for (float b = -size.x * 0.5f; b < size.x * 0.5f; b += 1f)
                {
                    Vector3 p = mud.transform.TransformPoint(b, 0f, a);
                    Dot(p.x, p.z, 0.8f, new Color(0.36f, 0.24f, 0.14f));
                }
            }
            foreach (float radius in new[] { 3.1f, 1.9f }) // dark edge first, colour on top
                for (int r = 0; r < land.Routes.Length; r++)
                    for (int i = 0; i < land.Routes[r].Count; i++)
                        Dot(land.Routes[r].X[i], land.Routes[r].Z[i], radius, radius > 2f ? new Color(0.10f, 0.09f, 0.08f) : Colors[r % Colors.Length]);

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D Arrow()
        {
            const int n = 48;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n; // a pointed shape with a notch behind
                float half = (1f - v) * 0.78f, notch = 0.30f * (1f - Mathf.Abs(u));
                bool inside = Mathf.Abs(u) < half && v > notch;
                bool core = Mathf.Abs(u) < half - 0.16f && v > notch + 0.10f;
                texture.SetPixel(x, y, core ? Color.white : inside ? new Color(0.1f, 0.1f, 0.1f) : Color.clear);
            }
            texture.Apply();
            return texture;
        }

        // On screen, on a page 720 high.

        private static float Scale => Screen.height / 720f;
        private static float PageWidth => Screen.width / Scale;
        private static Rect Corner => new Rect(Pad.Left / Scale + 16f, 250f, 190f, 190f);

        public bool Owns(Vector2 gui) => Open || Corner.Contains(gui / Scale);

        public bool HideCorner { get; set; }

        private void OnGUI()
        {
            if (_map == null) return;
            Matrix4x4 page = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Scale);
            GuiStyles.Prepare();
            if (Open) Full();
            else
            {
                if (!HideCorner) Small();
                Progress();
            }
            GUI.matrix = page;
        }

        private void Small()
        {
            const float span = 170f; // m shown
            Vector3 p = truck.transform.position;
            float w = land.MaxX - land.MinX, h = land.MaxZ - land.MinZ;
            var part = new Rect((p.x - span * 0.5f - land.MinX) / w, (p.z - span * 0.5f - land.MinZ) / h, span / w, span / h);
            GuiStyles.Fill(new Rect(Corner.x - 3f, Corner.y - 3f, Corner.width + 6f, Corner.height + 6f), new Color(0.07f, 0.08f, 0.09f, 0.9f));
            GUI.DrawTextureWithTexCoords(Corner, _map, part);
            if (run != null && run.Way != null)
            {
                Vector2 Near(float x, float z) => new Vector2(Corner.center.x + (x - p.x) * Corner.width / span, Corner.center.y - (z - p.z) * Corner.height / span);
                Trail(Near, Corner, 5f);
                Stop goal = run.Delivery.Goal;
                Vector2 at = Near(goal.X, goal.Z);
                at.x = Mathf.Clamp(at.x, Corner.x + 7f, Corner.xMax - 7f);
                at.y = Mathf.Clamp(at.y, Corner.y + 7f, Corner.yMax - 7f);
                Spot(at, 12f, run.Tint(goal));
            }
            Marker(Corner.center, 24f);
            if (Pad.Button(Corner, "", GUIStyle.none)) Toggle();
        }

        /// <summary>The way to the goal as a row of white dots.</summary>
        private void Trail(System.Func<float, float, Vector2> on, Rect inside, float apart)
        {
            float left = apart;
            for (int i = 1; i < run.Way.Count; i++)
            {
                Vector2 a = on(run.Way[i - 1].X, run.Way[i - 1].Z), b = on(run.Way[i].X, run.Way[i].Z);
                float length = Vector2.Distance(a, b);
                for (; left <= length; left += apart * 2f)
                {
                    Vector2 p = Vector2.Lerp(a, b, left / length);
                    if (inside.Contains(p)) GuiStyles.Fill(new Rect(p.x - 1.5f, p.y - 1.5f, 3f, 3f), Color.white);
                }
                left -= length;
            }
        }

        private static void Spot(Vector2 at, float size, Color color)
        {
            GuiStyles.Fill(new Rect(at.x - size * 0.5f - 2f, at.y - size * 0.5f - 2f, size + 4f, size + 4f), new Color(0.08f, 0.08f, 0.08f));
            GuiStyles.Fill(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), color);
        }

        private void Marker(Vector2 at, float size)
        {
            Matrix4x4 before = GUI.matrix;
            GUIUtility.RotateAroundPivot(truck.transform.eulerAngles.y, at);
            GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), _arrow);
            GUI.matrix = before;
        }

        private void Progress()
        {
            if (run != null && run.ShowsBar) return;
            int route = _on >= 0 ? _on : -1;
            string text = null;
            if (_finished && _chosen >= 0) { text = $"{land.Routes[_chosen].Name} finished"; route = _chosen; }
            else if (route >= 0) text = $"{land.Routes[route].Name}   {_along:0} of {land.Routes[route].Length:0} m";
            if (text == null) return;
            var bar = new Rect(PageWidth * 0.5f - 170f, 676f, 340f, 32f);
            Matrix4x4 page = Pad.Grow(new Vector2(bar.center.x, bar.yMax), 1.35f);
            GuiStyles.Fill(bar, new Color(0.07f, 0.08f, 0.09f, 0.85f));
            GuiStyles.Fill(new Rect(bar.x, bar.y, 8f, bar.height), Colors[route % Colors.Length]);
            GUI.Label(new Rect(bar.x + 18f, bar.y + 4f, bar.width - 20f, 26f), text, GuiStyles.Text);
            GUI.matrix = page;
        }

        private void Full()
        {
            GuiStyles.Fill(new Rect(0f, 0f, PageWidth, 720f), new Color(0.05f, 0.06f, 0.07f, 0.95f));
            float w = land.MaxX - land.MinX, h = land.MaxZ - land.MinZ;
            float list = Pad.OnPhone ? 660f : Mathf.Clamp(PageWidth * 0.42f, 300f, 460f), edge = Pad.Left / Scale;
            float size = Mathf.Min(680f / h, (PageWidth - list - 48f - edge - Pad.Right / Scale) / w);
            var map = new Rect(edge + 16f, 20f, w * size, h * size);
            GUI.DrawTexture(map, _map);
            Vector2 On(float x, float z) => new Vector2(map.x + (x - land.MinX) * size, map.yMax - (z - land.MinZ) * size);
            for (int i = 0; i < land.Routes.Length; i++)
            {
                Route route = land.Routes[i];
                Vector2 start = On(route.X[2], route.Z[2]);
                var spot = new Rect(start.x - 12f, start.y - 12f, 24f, 24f);
                GuiStyles.Fill(spot, i == _chosen ? Color.white : new Color(0.1f, 0.1f, 0.1f));
                GuiStyles.Fill(new Rect(spot.x + 2f, spot.y + 2f, 20f, 20f), Colors[i % Colors.Length]);
                GUI.Label(new Rect(spot.x + 7f, spot.y + 1f, 20f, 22f), (i + 1).ToString(), GuiStyles.Text);
            }
            if (run != null)
            {
                if (run.Way != null) Trail(On, map, 4f);
                foreach (Stop stop in run.jobs.Stops)
                {
                    Vector2 at = On(stop.X, stop.Z);
                    bool goal = stop == run.Delivery.Goal;
                    Spot(at, goal ? 16f : 10f, goal ? new Color(0.95f, 0.55f, 0.15f) : run.Tint(stop));
                    var name = new Rect(at.x + 12f, at.y - 11f, stop.Name.Length * 7.6f + 8f, 21f);
                    if (stop.Route < 0 || name.xMax > map.xMax) name.x = at.x - 12f - name.width;
                    GuiStyles.Fill(name, new Color(0.07f, 0.08f, 0.09f, 0.7f));
                    GUI.Label(new Rect(name.x + 4f, name.y, name.width, name.height), stop.Name, GuiStyles.Line);
                }
            }
            Marker(On(truck.transform.position.x, truck.transform.position.z), 26f);

            float x0 = map.xMax + 16f, y = 20f, wide = PageWidth - x0 - 16f - Pad.Right / Scale;
            if (Pad.OnPhone) { TouchLists(x0, y, wide); return; }
            if (Pad.Button(new Rect(x0, y, 100f, 32f), "Jobs", _jobs ? GuiStyles.Chosen : GuiStyles.Button)) _jobs = true;
            if (Pad.Button(new Rect(x0 + 106f, y, 100f, 32f), "Routes", _jobs ? GuiStyles.Button : GuiStyles.Chosen)) _jobs = false;
            if (run != null) GUI.Label(new Rect(x0 + 222f, y + 4f, wide - 310f, 26f), $"${run.Delivery.Money}", GuiStyles.Title);
            if (Pad.Button(new Rect(x0 + wide - 80f, y, 80f, 32f), "Close", GuiStyles.Button)) Toggle();
            y += 44f;
            if (_jobs && run != null) { JobList(x0, y, wide); return; }
            bool carrying = run != null && run.Delivery.HasCargo;
            for (int i = 0; i < land.Routes.Length; i++)
            {
                Route route = land.Routes[i];
                var card = new Rect(x0, y, wide, 142f);
                GuiStyles.Fill(card, i == _chosen ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), Colors[i % Colors.Length]);
                GUI.Label(new Rect(x0 + 18f, y + 6f, wide - 26f, 26f), $"{i + 1}  {route.Name}", GuiStyles.Title);
                GUI.Label(new Rect(x0 + 18f, y + 34f, wide - 26f, 38f), route.Note, GuiStyles.Small);
                GUI.Label(new Rect(x0 + 18f, y + 70f, wide - 26f, 38f), $"{route.Length:0} m long, {route.Width:0.0} m wide, up to {route.SteepestGrade() * 100f:0} % and {route.HighestPoint():0} m high", GuiStyles.Small);
                if (Pad.Button(new Rect(x0 + 18f, y + 108f, 110f, 28f), carrying ? "Carrying" : "Go to start", GuiStyles.Button) && !carrying) { GoTo(i); Toggle(); return; }
                if (Pad.Button(new Rect(x0 + 136f, y + 108f, 110f, 28f), i == _chosen ? "Chosen" : "Choose", i == _chosen ? GuiStyles.Chosen : GuiStyles.Button)) Choose(i);
                y += 150f;
            }
            GUI.Label(new Rect(x0, y + 4f, wide, 24f), "Lines every 5 m of height. North is up.", GuiStyles.Small);
        }

        /// <summary>The same lists with buttons and text big enough for fingers.</summary>
        private void TouchLists(float x0, float y, float wide)
        {
            if (Pad.Button(new Rect(x0, y, 130f, 62f), "Jobs", _jobs ? GuiStyles.BigChosen : GuiStyles.Big)) _jobs = true;
            if (Pad.Button(new Rect(x0 + 138f, y, 130f, 62f), "Routes", _jobs ? GuiStyles.Big : GuiStyles.BigChosen)) _jobs = false;
            GUI.Label(new Rect(x0 + 290f, y + 16f, wide - 430f, 30f), run != null ? $"${run.Delivery.Money}" : "", GuiStyles.Title);
            if (Pad.Button(new Rect(x0 + wide - 130f, y, 130f, 62f), "Close", GuiStyles.Big)) { Toggle(); return; }
            y += 72f;
            if (_jobs && run != null)
            {
                Delivery now = run.Delivery;
                float half = (wide - 8f) * 0.5f;
                for (int i = 0; i < run.jobs.All.Length; i++)
                {
                    Job job = run.jobs.All[i];
                    bool mine = job == now.Job;
                    var card = new Rect(x0 + i % 2 * (half + 8f), y + i / 2 * 154f, half, 146f);
                    GuiStyles.Fill(card, new Color(1f, 1f, 1f, mine ? 0.16f : 0.07f));
                    GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), run.Tint(job.To.Route < 0 ? job.From : job.To));
                    float x = card.x + 18f, w = half - 24f;
                    GUI.Label(new Rect(x, card.y + 4f, w, 28f), job.Name, GuiStyles.Title);
                    GUI.Label(new Rect(x, card.y + 32f, w, 26f), $"{job.From.Name} to {job.To.Name}, {job.Distance:0} m", GuiStyles.Wide);
                    string fragile = job.Cargo.Fragility > 1.5f ? ", fragile" : job.Cargo.Mass > 4000f ? ", heavy" : "";
                    GUI.Label(new Rect(x, card.y + 55f, w, 26f), $"{job.Cargo.Name}, {job.Cargo.Mass / 1000f:0.0} t{fragile}", GuiStyles.Wide);
                    GUI.Label(new Rect(x, card.y + 84f, w - 140f, 26f), $"${job.Pay}, +${job.Bonus} on time", GuiStyles.Wide);
                    if (run.Best(i) > 0) GUI.Label(new Rect(x, card.y + 110f, w - 140f, 26f), $"Best ${run.Best(i)}", GuiStyles.Wide);
                    var button = new Rect(card.xMax - 138f, card.y + 82f, 130f, 58f);
                    if (mine) { if (Pad.Button(button, "Give up", GuiStyles.Big)) run.GiveUp(); }
                    else if (now.HasCargo || now.Stage == Stage.Loading) GUI.Label(new Rect(button.x + 6f, button.y + 16f, 130f, 26f), "Unload first", GuiStyles.Wide);
                    else if (Pad.Button(button, "Take", GuiStyles.Big)) { run.Take(job); Toggle(); return; }
                }
                return;
            }
            bool carrying = run != null && run.Delivery.HasCargo;
            for (int i = 0; i < land.Routes.Length; i++)
            {
                Route route = land.Routes[i];
                var card = new Rect(x0, y + i * 154f, wide, 146f);
                GuiStyles.Fill(card, new Color(1f, 1f, 1f, i == _chosen ? 0.16f : 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), Colors[i % Colors.Length]);
                float w = wide - 190f;
                GUI.Label(new Rect(x0 + 18f, card.y + 6f, w, 28f), $"{i + 1}  {route.Name}", GuiStyles.Title);
                GUI.Label(new Rect(x0 + 18f, card.y + 36f, w, 50f), route.Note, GuiStyles.WideWrap);
                GUI.Label(new Rect(x0 + 18f, card.y + 88f, w, 50f), $"{route.Length:0} m long, {route.Width:0.0} m wide, up to {route.SteepestGrade() * 100f:0} % and {route.HighestPoint():0} m high", GuiStyles.WideWrap);
                if (Pad.Button(new Rect(card.xMax - 168f, card.y + 8f, 160f, 62f), carrying ? "Carrying" : "Go to start", GuiStyles.Big) && !carrying) { GoTo(i); Toggle(); return; }
                if (Pad.Button(new Rect(card.xMax - 168f, card.y + 76f, 160f, 62f), i == _chosen ? "Chosen" : "Choose", i == _chosen ? GuiStyles.BigChosen : GuiStyles.Big)) Choose(i);
            }
        }

        private void JobList(float x0, float y, float wide)
        {
            Delivery now = run.Delivery;
            for (int i = 0; i < run.jobs.All.Length; i++)
            {
                Job job = run.jobs.All[i];
                bool mine = job == now.Job;
                var card = new Rect(x0, y, wide, 73f);
                GuiStyles.Fill(card, mine ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), run.Tint(job.To.Route < 0 ? job.From : job.To));
                GUI.Label(new Rect(x0 + 18f, y + 4f, wide - 120f, 24f), job.Name, GuiStyles.Text);
                GUI.Label(new Rect(x0 + 18f, y + 26f, wide - 120f, 22f), $"{job.From.Name} to {job.To.Name}, {job.Distance:0} m", GuiStyles.Line);
                string fragile = job.Cargo.Fragility > 1.5f ? ", fragile" : job.Cargo.Mass > 4000f ? ", heavy" : "";
                GUI.Label(new Rect(x0 + 18f, y + 46f, wide - 120f, 22f), $"{job.Cargo.Name}, {job.Cargo.Mass / 1000f:0.0} t{fragile}{(run.Best(i) > 0 ? $"   Best ${run.Best(i)}" : "")}", GuiStyles.Line);
                GUI.Label(new Rect(card.xMax - 94f, y + 6f, 90f, 26f), $"${job.Pay} +{job.Bonus}", GuiStyles.Line);
                var button = new Rect(card.xMax - 94f, y + 34f, 84f, 32f);
                if (mine) { if (Pad.Button(button, "Give up", GuiStyles.Button)) run.GiveUp(); }
                else if (now.HasCargo || now.Stage == Stage.Loading) GUI.Label(new Rect(button.x, button.y + 4f, 90f, 24f), "Unload first", GuiStyles.Line);
                else if (Pad.Button(button, "Take", GuiStyles.Button)) { run.Take(job); Toggle(); return; }
                y += 77f;
            }
            GUI.Label(new Rect(x0, y + 1f, wide, 22f), "The second amount is the bonus for being on time.", GuiStyles.Line);
        }
    }
}
