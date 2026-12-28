using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Runs the delivery jobs in the game: what the cargo feels, loading, guidance on screen and the money.</summary>
    public class DeliveryRun : MonoBehaviour
    {
        public TruckController truck;
        public CargoBed bed;
        public RouteMap map;
        public Jobs jobs;

        public readonly Delivery Delivery = new Delivery();
        /// <summary>The way to the goal, from the truck.</summary>
        public List<Jobs.Way> Way { get; private set; }
        public float WayLength { get; private set; }
        /// <summary>A job was taken, went a stage further or ended, or the truck was put back up.</summary>
        public event Action Changed;

        private Rigidbody _body;
        private Vector3 _velocity;
        private float _quiet, _nextLook, _shown;
        private int[] _best;

        private void Start()
        {
            _body = truck.GetComponent<Rigidbody>();
            _best = new int[jobs.All.Length];
        }

        /// <summary>What was earned before.</summary>
        /// <param name="best">The best pay for a job, by its ID.</param>
        public void SetProgress(int money, int done, Func<string, int> best)
        {
            Delivery.Money = money;
            Delivery.Done = done;
            for (int i = 0; i < _best.Length; i++) _best[i] = best(jobs.All[i].Id);
        }

        /// <summary>Goes on with a job from an earlier session, with the cargo back on the bed. Without a job there is none.</summary>
        public void Resume(Job job, bool loaded, float condition, float clock, int tows)
        {
            if (Delivery.HasCargo || Delivery.Stage == Stage.Loading) bed.Clear();
            Way = null;
            if (job == null) { Delivery.GiveUp(); return; }
            Delivery.Resume(job, loaded, condition, clock, tows);
            if (loaded) bed.Show(job.Cargo, 1f);
            Moved(0.5f);
        }

        public int Best(int job) => _best == null ? 0 : _best[job];

        public void Take(Job job)
        {
            if (!Delivery.Take(job)) return;
            bed.Clear();
            _nextLook = 0f;
            Changed?.Invoke();
        }

        public void GiveUp()
        {
            if (Delivery.HasCargo) bed.Clear();
            Delivery.GiveUp();
            Way = null;
            Changed?.Invoke();
        }

        /// <summary>The truck was put back on its wheels.</summary>
        public void Towed()
        {
            Delivery.Towed();
            Moved();
            Changed?.Invoke();
        }

        /// <summary>The truck was moved by hand; the cargo must not feel that.</summary>
        /// <param name="quiet">Seconds; the usual ones are for a truck set down from above.</param>
        public void Moved(float quiet = 2.5f)
        {
            _quiet = quiet;
            Delivery.State?.Settle();
            _nextLook = 0f;
        }

        public bool CanHandle => Delivery.CanHandle(truck.transform.position.x, truck.transform.position.z, truck.Speed);

        public void Handle() => Delivery.Handle(truck.transform.position.x, truck.transform.position.z, truck.Speed);

        private void FixedUpdate()
        {
            Transform t = truck.transform;
            Vector3 velocity = _body.GetPointVelocity(t.TransformPoint(truck.loadPosition));
            _quiet -= Time.fixedDeltaTime;
            if (_quiet <= 0f && Delivery.State != null)
            {
                // What lies on the bed feels gravity less the truck's own acceleration there.
                Vector3 felt = (Physics.gravity - (velocity - _velocity) / Time.fixedDeltaTime) / Mathx.Gravity;
                Delivery.State.Step(Vector3.Dot(felt, t.forward), Vector3.Dot(felt, t.right), -Vector3.Dot(felt, t.up), Time.fixedDeltaTime);
            }
            _velocity = velocity;

            Stage before = Delivery.Stage;
            Job job = Delivery.Job;
            Delivery.Step(t.position.x, t.position.z, truck.Speed, Time.fixedDeltaTime);
            if (Delivery.Stage == Stage.Loading) bed.Show(job.Cargo, Delivery.Progress);
            else if (Delivery.Stage == Stage.Unloading) bed.Show(job.Cargo, 1f - Delivery.Progress);
            if (Delivery.Stage == before) return;

            _nextLook = 0f;
            if (Delivery.Stage == Stage.Carrying) bed.Show(job.Cargo, 1f); // loaded, or drove off while unloading
            if (Delivery.Stage == Stage.ToPickup) bed.Clear();             // drove off while loading
            if (Delivery.Stage == Stage.Free && Delivery.Last != null)
            {
                if (Delivery.Last.Lost) bed.Spill(); else bed.Clear();
                Way = null;
                int index = Array.IndexOf(jobs.All, job);
                _best[index] = Mathf.Max(_best[index], Delivery.Last.Total);
            }
            Changed?.Invoke();
        }

        private void Update()
        {
            if (Delivery.Goal == null || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            Vector3 p = truck.transform.position;
            Place place = map.land.At(p.x, p.z);
            Way = jobs.Path(p.x, p.z, place.Road > 0f ? place.Route : -1, place.Along, Delivery.Goal);
            WayLength = 0f;
            for (int i = 1; i < Way.Count; i++) WayLength += Vector2.Distance(new Vector2(Way[i].X, Way[i].Z), new Vector2(Way[i - 1].X, Way[i - 1].Z));
        }

        // On screen, on a page 720 high.

        private static float Scale => Screen.height / 720f;
        private static float PageWidth => Screen.width / Scale;
        private static float LeftEdge => Mathf.Max(TruckSetup.Covered, Pad.Left) / Scale + 12f;
        private static float Middle => Mathf.Max(PageWidth * 0.5f, TruckSetup.Covered / Scale + 227f);
        private static Rect Bar => new Rect(Middle - 215f, 636f, 430f, 72f);
        private static Rect Action => Pad.OnPhone ? new Rect(Middle - 120f, 526f, 240f, 76f) : new Rect(Middle - 90f, 574f, 180f, 52f);
        private static Rect Slip => new Rect(PageWidth * 0.5f - 190f, 210f, 380f, Pad.OnPhone ? 300f : 270f);

        public bool Owns(Vector2 gui)
        {
            Vector2 p = gui / Scale;
            return (CanHandle && Action.Contains(p)) || (Delivery.Last != null && Slip.Contains(p));
        }

        /// <summary>True while the job bar is where the route's name would be.</summary>
        public bool ShowsBar => Delivery.Stage != Stage.Free;

        private void OnGUI()
        {
            if (map.Open || jobs == null) return;
            Matrix4x4 page = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Scale);
            GuiStyles.Prepare();
            if (Delivery.Goal != null) { GoalMark(); JobBar(); }
            if (Delivery.Last != null) Receipt(Delivery.Last);
            GUI.matrix = page;
        }

        private void JobBar()
        {
            Job job = Delivery.Job;
            Stop goal = Delivery.Goal;
            Matrix4x4 page = Pad.Grow(new Vector2(Bar.center.x, Bar.yMax), 1.35f);
            GuiStyles.Fill(Bar, new Color(0.07f, 0.08f, 0.09f, 0.88f));
            GuiStyles.Fill(new Rect(Bar.x, Bar.y, 8f, Bar.height), Tint(goal));
            Vector3 p = truck.transform.position;
            bool near = goal.Near(p.x, p.z);
            string line;
            if (Delivery.Stage == Stage.Loading) line = $"Loading {job.Cargo.Name.ToLowerInvariant()}...";
            else if (Delivery.Stage == Stage.Unloading) line = "Unloading...";
            else if (near) line = CanHandle ? $"At the {goal.Name}" : $"{goal.Name}: stop here";
            else line = $"{(Delivery.Stage == Stage.ToPickup ? "Pick up at" : "Take to")} the {goal.Name}, {WayLength:0} m";
            GUI.Label(new Rect(Bar.x + 18f, Bar.y + 6f, Bar.width - 24f, 26f), job.Name, GuiStyles.Text);
            GUI.Label(new Rect(Bar.x + 18f, Bar.y + 30f, Bar.width - 24f, 22f), line, GuiStyles.Small);

            if (Delivery.Stage == Stage.Loading || Delivery.Stage == Stage.Unloading)
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, (Bar.width - 36f) * Delivery.Progress, 8f), new Color(0.95f, 0.55f, 0.15f));
            else if (Delivery.State != null)
            {
                float whole = Delivery.State.Condition, left = Delivery.TimeLeft;
                _shown = Mathf.Max(Mathf.Min(1f, Delivery.State.Strain), _shown - Time.unscaledDeltaTime * 0.5f);
                Color color = whole > 0.8f ? new Color(0.45f, 0.8f, 0.4f) : whole > 0.5f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.95f, 0.35f, 0.2f);
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, 150f, 8f), new Color(1f, 1f, 1f, 0.15f));
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, 150f * whole, 8f), color);
                GUI.Label(new Rect(Bar.x + 176f, Bar.y + 48f, 110f, 22f), $"Cargo {Mathf.FloorToInt(whole * 100f + 0.01f)} %{(_shown > 0.95f ? "  !" : "")}", GuiStyles.Small);
                GUI.Label(new Rect(Bar.x + 290f, Bar.y + 48f, 136f, 22f), left > 0f ? $"Bonus {(int)left / 60}:{(int)left % 60:00}" : "Late, no bonus", GuiStyles.Small);
            }
            GUI.matrix = page;
            if (CanHandle && Pad.Button(Action, (Delivery.Stage == Stage.ToPickup ? "Load" : "Unload") + (Pad.OnPhone ? "" : " (L)"), GuiStyles.Big)) Handle();
        }

        public Color Tint(Stop stop) => stop.Route < 0 ? new Color(0.92f, 0.92f, 0.90f) : RouteMap.Colors[stop.Route % RouteMap.Colors.Length];

        /// <summary>A label over the goal, or at the edge of the screen pointing towards it.</summary>
        private void GoalMark()
        {
            Camera view = Camera.main;
            Stop goal = Delivery.Goal;
            Vector3 truckAt = truck.transform.position;
            if (view == null || goal.Near(truckAt.x, truckAt.z)) return;
            var at = new Vector3(goal.X, map.land.Height(goal.X, goal.Z) + 7f, goal.Z);
            Vector3 screen = view.WorldToScreenPoint(at);
            float x = screen.x / Scale, y = 720f - screen.y / Scale;
            bool behind = screen.z < 0f;
            if (behind) x = Vector3.Dot(at - view.transform.position, view.transform.right) > 0f ? PageWidth : 0f;
            string text = $"{goal.Name}  {Vector3.Distance(at, truckAt):0} m";
            const float w = 190f;
            x = Mathf.Clamp(x, LeftEdge + w * 0.5f, PageWidth - Pad.Right / Scale - w * 0.5f - 12f);
            y = behind ? 236f : Mathf.Clamp(y, 236f, 430f);
            GuiStyles.Fill(new Rect(x - w * 0.5f, y - 13f, w, 26f), new Color(0.07f, 0.08f, 0.09f, 0.75f));
            GuiStyles.Fill(new Rect(x - w * 0.5f, y + 13f, w, 3f), Tint(goal));
            GuiStyles.Fill(new Rect(x - 1f, y + 16f, 2f, 10f), Tint(goal));
            GUI.Label(new Rect(x - w * 0.5f + 8f, y - 12f, w - 10f, 24f), text, GuiStyles.Line);
        }

        private void Receipt(Delivery.Receipt slip)
        {
            GUI.Box(Slip, GUIContent.none, GuiStyles.Panel);
            float x = Slip.x + 20f, y = Slip.y + 14f, w = Slip.width - 40f;
            GUI.Label(new Rect(x, y, w, 30f), slip.Lost ? "Cargo lost" : "Delivered", GuiStyles.Title);
            GUI.Label(new Rect(x, y + 30f, w, 24f), slip.Job.Name, GuiStyles.Line);
            y += 64f;
            void Row(string name, string value, GUIStyle style)
            {
                GUI.Label(new Rect(x, y, w - 90f, 26f), name, style);
                GUI.Label(new Rect(x + w - 90f, y, 90f, 26f), value, style);
                y += 27f;
            }
            if (slip.Lost) Row("The load came off, so there is no pay.", "", GuiStyles.Line);
            else
            {
                Row($"Pay, cargo {Mathf.FloorToInt(slip.Condition * 100f + 0.01f)} % whole", $"${slip.Pay}", GuiStyles.Text);
                Row(slip.Bonus > 0 ? "On time" : "Late, no bonus", $"${slip.Bonus}", GuiStyles.Text);
                if (slip.Tow > 0) Row("Put back on the wheels", $"-${slip.Tow}", GuiStyles.Text);
                Row("Total", $"${slip.Total}", GuiStyles.Title);
            }
            if (Pad.Button(new Rect(x, Slip.yMax - (Pad.OnPhone ? 80f : 52f), 165f, Pad.OnPhone ? 66f : 38f), "Next job", GuiStyles.Button)) { Delivery.Dismiss(); map.OpenJobs(); }
            if (Pad.Button(new Rect(x + w - 165f, Slip.yMax - (Pad.OnPhone ? 80f : 52f), 165f, Pad.OnPhone ? 66f : 38f), "Close", GuiStyles.Button)) Delivery.Dismiss();
        }
    }
}
