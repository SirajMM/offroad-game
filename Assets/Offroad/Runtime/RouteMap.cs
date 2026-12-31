using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Small map in the corner and a full map with the routes and jobs. The game waits while the full map is open.
    /// </summary>
    public class RouteMap : MonoBehaviour
    {
        public TruckController truck;
        public RouteGuide guide;
        public Land land;
        public DeliveryRun run;
        /// <summary>On trial, or null.</summary>
        public StuckTruck stuck;

        private MapPicture _picture;
        private MapLists _lists;

        public bool Open { get; private set; }
        public Texture2D Picture => _picture?.Map;
        /// <summary>The list beside the map: jobs, or else routes.</summary>
        public bool Jobs { get => _lists != null && _lists.Jobs; set => _lists.Jobs = value; }
        /// <summary>The full map was opened or closed, and time stopped or let go.</summary>
        public event System.Action Toggled;

        private void Start()
        {
            _picture = new MapPicture(land);
            _lists = new MapLists(land, guide, run);
        }

        private void OnDestroy()
        {
            if (Open) Time.timeScale = 1f; // it is not here to do so any more
            _picture?.Free();
        }

        public void Toggle()
        {
            Open = !Open;
            Time.timeScale = Open ? 0f : 1f;
            Toggled?.Invoke();
        }

        /// <summary>Opens the map at the list of jobs, or closes it.</summary>
        public void OpenJobs()
        {
            bool change = !Open || Jobs;
            Jobs = true; // before anybody hears of it
            if (change) Toggle();
        }

        // On screen, on a page 720 high.

        private static float Scale => Screen.height / 720f;
        private static float PageWidth => Screen.width / Scale;
        private static Rect Corner => new Rect(Pad.Left / Scale + 16f, 250f, 190f, 190f);

        public bool Owns(Vector2 gui) => Open || Corner.Contains(gui / Scale);

        public bool HideCorner { get; set; }

        private void OnGUI()
        {
            if (_picture == null) return;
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
            GUI.DrawTextureWithTexCoords(Corner, _picture.Map, part);
            if (run != null && run.Way != null)
            {
                Vector2 Near(float x, float z) => new Vector2(Corner.center.x + (x - p.x) * Corner.width / span, Corner.center.y - (z - p.z) * Corner.height / span);
                Trail(Near, Corner, 5f);
                Stop goal = run.Next;
                Vector2 at = Near(goal.X, goal.Z);
                at.x = Mathf.Clamp(at.x, Corner.x + 7f, Corner.xMax - 7f);
                at.y = Mathf.Clamp(at.y, Corner.y + 7f, Corner.yMax - 7f);
                Spot(at, 12f, RouteColors.Of(goal));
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
            GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), _picture.Arrow);
            GUI.matrix = before;
        }

        private void Progress()
        {
            if (run != null && run.Delivery.Stage != Stage.Free) return; // the bar of the job is there
            RouteProgress now = guide.Progress;
            int route = now.On;
            string text = null;
            if (now.Finished && now.Chosen >= 0) { text = $"{land.Routes[now.Chosen].Name} finished"; route = now.Chosen; }
            else if (route >= 0) text = $"{land.Routes[route].Name}   {now.Along:0} of {land.Routes[route].Length:0} m";
            if (text == null) return;
            var bar = new Rect(PageWidth * 0.5f - 170f, 676f, 340f, 32f);
            Matrix4x4 page = Pad.Grow(new Vector2(bar.center.x, bar.yMax), 1.35f);
            GuiStyles.Fill(bar, new Color(0.07f, 0.08f, 0.09f, 0.85f));
            GuiStyles.Fill(new Rect(bar.x, bar.y, 8f, bar.height), RouteColors.Of(route));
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
            GUI.DrawTexture(map, _picture.Map);
            Vector2 On(float x, float z) => new Vector2(map.x + (x - land.MinX) * size, map.yMax - (z - land.MinZ) * size);
            for (int i = 0; i < land.Routes.Length; i++)
            {
                Route route = land.Routes[i];
                Vector2 start = On(route.X[2], route.Z[2]);
                var spot = new Rect(start.x - 12f, start.y - 12f, 24f, 24f);
                GuiStyles.Fill(spot, i == guide.Progress.Chosen ? Color.white : new Color(0.1f, 0.1f, 0.1f));
                GuiStyles.Fill(new Rect(spot.x + 2f, spot.y + 2f, 20f, 20f), RouteColors.Of(i));
                GUI.Label(new Rect(spot.x + 7f, spot.y + 1f, 20f, 22f), (i + 1).ToString(), GuiStyles.Text);
            }
            if (run != null)
            {
                if (run.Way != null) Trail(On, map, 4f);
                foreach (Stop stop in run.jobs.Stops)
                {
                    Vector2 at = On(stop.X, stop.Z);
                    bool goal = stop == run.Delivery.Goal;
                    Spot(at, goal ? 16f : 10f, goal ? new Color(0.95f, 0.55f, 0.15f) : RouteColors.Of(stop));
                    var name = new Rect(at.x + 12f, at.y - 11f, stop.Name.Length * 7.6f + 8f, 21f);
                    if (stop.Route < 0 || name.xMax > map.xMax) name.x = at.x - 12f - name.width;
                    GuiStyles.Fill(name, new Color(0.07f, 0.08f, 0.09f, 0.7f));
                    GUI.Label(new Rect(name.x + 4f, name.y, name.width, name.height), stop.Name, GuiStyles.Line);
                }
            }
            Marker(On(truck.transform.position.x, truck.transform.position.z), 26f);

            float left = map.xMax + 16f;
            if (_lists.Draw(left, 20f, PageWidth - left - 16f - Pad.Right / Scale)) Toggle();
        }
    }
}
