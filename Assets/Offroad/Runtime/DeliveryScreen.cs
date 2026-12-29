using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What the player sees of a job while driving: the mark over the goal, the bar with the cargo, the Load button and the receipt.</summary>
    public class DeliveryScreen : MonoBehaviour
    {
        public TruckController truck;
        public DeliveryRun run;
        public RouteMap map;

        /// <summary>Everything else is drawn by the new interface.</summary>
        public bool OnlyReceipt { get; set; }

        private float _shown;

        private Delivery Now => run.Delivery;

        // On screen, on a page 720 high.

        private static float Scale => Screen.height / 720f;
        private static float PageWidth => Screen.width / Scale;
        private static float LeftEdge => Mathf.Max(Pad.Covered, Pad.Left) / Scale + 12f;
        private static float Middle => Mathf.Max(PageWidth * 0.5f, Pad.Covered / Scale + 227f);
        private static Rect Bar => new Rect(Middle - 215f, 636f, 430f, 72f);
        private static Rect Action => Pad.OnPhone ? new Rect(Middle - 120f, 526f, 240f, 76f) : new Rect(Middle - 90f, 574f, 180f, 52f);
        private static Rect Slip => new Rect(PageWidth * 0.5f - 190f, 210f, 380f, Pad.OnPhone ? 300f : 270f);

        public bool Owns(Vector2 gui)
        {
            Vector2 p = gui / Scale;
            return (run.CanHandle && Action.Contains(p)) || (Now.Last != null && Slip.Contains(p));
        }

        private void OnGUI()
        {
            if (map.Open || run.jobs == null) return;
            Matrix4x4 page = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Scale);
            GuiStyles.Prepare();
            if (Now.Goal != null && !OnlyReceipt) { GoalMark(); JobBar(); }
            if (Now.Last != null) Receipt(Now.Last);
            GUI.matrix = page;
        }

        private void JobBar()
        {
            Job job = Now.Job;
            Stop goal = Now.Goal;
            Matrix4x4 page = Pad.Grow(new Vector2(Bar.center.x, Bar.yMax), 1.35f);
            GuiStyles.Fill(Bar, new Color(0.07f, 0.08f, 0.09f, 0.88f));
            GuiStyles.Fill(new Rect(Bar.x, Bar.y, 8f, Bar.height), RouteColors.Of(goal));
            Vector3 p = truck.transform.position;
            bool near = goal.Near(p.x, p.z);
            string line;
            if (Now.Stage == Stage.Loading) line = $"Loading {job.Cargo.Name.ToLowerInvariant()}...";
            else if (Now.Stage == Stage.Unloading) line = "Unloading...";
            else if (near) line = run.CanHandle ? $"At the {goal.Name}" : $"{goal.Name}: stop here";
            else line = $"{(Now.Stage == Stage.ToPickup ? "Pick up at" : "Take to")} the {goal.Name}, {run.WayLength:0} m";
            GUI.Label(new Rect(Bar.x + 18f, Bar.y + 6f, Bar.width - 24f, 26f), job.Name, GuiStyles.Text);
            GUI.Label(new Rect(Bar.x + 18f, Bar.y + 30f, Bar.width - 24f, 22f), line, GuiStyles.Small);

            if (Now.Stage == Stage.Loading || Now.Stage == Stage.Unloading)
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, (Bar.width - 36f) * Now.Progress, 8f), new Color(0.95f, 0.55f, 0.15f));
            else if (Now.State != null)
            {
                float whole = Now.State.Condition, left = Now.TimeLeft;
                _shown = Mathf.Max(Mathf.Min(1f, Now.State.Strain), _shown - Time.unscaledDeltaTime * 0.5f);
                Color color = whole > 0.8f ? new Color(0.45f, 0.8f, 0.4f) : whole > 0.5f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.95f, 0.35f, 0.2f);
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, 150f, 8f), new Color(1f, 1f, 1f, 0.15f));
                GuiStyles.Fill(new Rect(Bar.x + 18f, Bar.y + 56f, 150f * whole, 8f), color);
                GUI.Label(new Rect(Bar.x + 176f, Bar.y + 48f, 110f, 22f), $"Cargo {Mathf.FloorToInt(whole * 100f + 0.01f)} %{(_shown > 0.95f ? "  !" : "")}", GuiStyles.Small);
                GUI.Label(new Rect(Bar.x + 290f, Bar.y + 48f, 136f, 22f), left > 0f ? $"Bonus {(int)left / 60}:{(int)left % 60:00}" : "Late, no bonus", GuiStyles.Small);
            }
            GUI.matrix = page;
            if (run.CanHandle && Pad.Button(Action, (Now.Stage == Stage.ToPickup ? "Load" : "Unload") + (Pad.OnPhone ? "" : " (L)"), GuiStyles.Big)) run.Handle();
        }

        /// <summary>A label over the goal, or at the edge of the screen pointing towards it.</summary>
        private void GoalMark()
        {
            Camera view = Camera.main;
            Stop goal = Now.Goal;
            Vector3 truckAt = truck.transform.position;
            if (view == null || goal.Near(truckAt.x, truckAt.z)) return;
            var at = new Vector3(goal.X, run.land.Height(goal.X, goal.Z) + 7f, goal.Z);
            Vector3 screen = view.WorldToScreenPoint(at);
            float x = screen.x / Scale, y = 720f - screen.y / Scale;
            bool behind = screen.z < 0f;
            if (behind) x = Vector3.Dot(at - view.transform.position, view.transform.right) > 0f ? PageWidth : 0f;
            string text = $"{goal.Name}  {Vector3.Distance(at, truckAt):0} m";
            const float w = 190f;
            x = Mathf.Clamp(x, LeftEdge + w * 0.5f, PageWidth - Pad.Right / Scale - w * 0.5f - 12f);
            y = behind ? 236f : Mathf.Clamp(y, 236f, 430f);
            GuiStyles.Fill(new Rect(x - w * 0.5f, y - 13f, w, 26f), new Color(0.07f, 0.08f, 0.09f, 0.75f));
            GuiStyles.Fill(new Rect(x - w * 0.5f, y + 13f, w, 3f), RouteColors.Of(goal));
            GuiStyles.Fill(new Rect(x - 1f, y + 16f, 2f, 10f), RouteColors.Of(goal));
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
            if (Pad.Button(new Rect(x, Slip.yMax - (Pad.OnPhone ? 80f : 52f), 165f, Pad.OnPhone ? 66f : 38f), "Next job", GuiStyles.Button)) { Now.Dismiss(); map.OpenJobs(); }
            if (Pad.Button(new Rect(x + w - 165f, Slip.yMax - (Pad.OnPhone ? 80f : 52f), 165f, Pad.OnPhone ? 66f : 38f), "Close", GuiStyles.Button)) Now.Dismiss();
        }
    }
}
