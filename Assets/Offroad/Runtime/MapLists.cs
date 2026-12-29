using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The lists beside the open map: jobs to take and routes to choose, for a mouse and for fingers.</summary>
    public class MapLists
    {
        private readonly Land _land;
        private readonly RouteGuide _guide;
        private readonly DeliveryRun _run;

        /// <summary>The jobs are shown, not the routes.</summary>
        public bool Jobs { get; set; }

        public MapLists(Land land, RouteGuide guide, DeliveryRun run)
        {
            _land = land;
            _guide = guide;
            _run = run;
        }

        /// <summary>Draws the list and does what is pressed. True when the map should close.</summary>
        public bool Draw(float x0, float y, float wide)
        {
            if (Pad.OnPhone) return TouchLists(x0, y, wide);
            bool close = false;
            if (Pad.Button(new Rect(x0, y, 100f, 32f), "Jobs", Jobs ? GuiStyles.Chosen : GuiStyles.Button)) Jobs = true;
            if (Pad.Button(new Rect(x0 + 106f, y, 100f, 32f), "Routes", Jobs ? GuiStyles.Button : GuiStyles.Chosen)) Jobs = false;
            if (_run != null) GUI.Label(new Rect(x0 + 222f, y + 4f, wide - 310f, 26f), $"${_run.Delivery.Money}", GuiStyles.Title);
            if (Pad.Button(new Rect(x0 + wide - 80f, y, 80f, 32f), "Close", GuiStyles.Button)) close = true;
            y += 44f;
            if (Jobs && _run != null) return JobList(x0, y, wide) || close;
            bool carrying = _run != null && _run.Delivery.HasCargo;
            for (int i = 0; i < _land.Routes.Length; i++)
            {
                Route route = _land.Routes[i];
                var card = new Rect(x0, y, wide, 142f);
                GuiStyles.Fill(card, i == _guide.Progress.Chosen ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), RouteColors.Of(i));
                GUI.Label(new Rect(x0 + 18f, y + 6f, wide - 26f, 26f), $"{i + 1}  {route.Name}", GuiStyles.Title);
                GUI.Label(new Rect(x0 + 18f, y + 34f, wide - 26f, 38f), route.Note, GuiStyles.Small);
                GUI.Label(new Rect(x0 + 18f, y + 70f, wide - 26f, 38f), $"{route.Length:0} m long, {route.Width:0.0} m wide, up to {route.SteepestGrade() * 100f:0} % and {route.HighestPoint():0} m high", GuiStyles.Small);
                if (Pad.Button(new Rect(x0 + 18f, y + 108f, 110f, 28f), carrying ? "Carrying" : "Go to start", GuiStyles.Button) && !carrying) { _guide.GoTo(i); return true; }
                if (Pad.Button(new Rect(x0 + 136f, y + 108f, 110f, 28f), i == _guide.Progress.Chosen ? "Chosen" : "Choose", i == _guide.Progress.Chosen ? GuiStyles.Chosen : GuiStyles.Button)) _guide.Progress.Choose(i);
                y += 150f;
            }
            GUI.Label(new Rect(x0, y + 4f, wide, 24f), "Lines every 5 m of height. North is up.", GuiStyles.Small);
            return close;
        }

        /// <summary>The same lists with buttons and text big enough for fingers.</summary>
        private bool TouchLists(float x0, float y, float wide)
        {
            if (Pad.Button(new Rect(x0, y, 130f, 62f), "Jobs", Jobs ? GuiStyles.BigChosen : GuiStyles.Big)) Jobs = true;
            if (Pad.Button(new Rect(x0 + 138f, y, 130f, 62f), "Routes", Jobs ? GuiStyles.Big : GuiStyles.BigChosen)) Jobs = false;
            GUI.Label(new Rect(x0 + 290f, y + 16f, wide - 430f, 30f), _run != null ? $"${_run.Delivery.Money}" : "", GuiStyles.Title);
            if (Pad.Button(new Rect(x0 + wide - 130f, y, 130f, 62f), "Close", GuiStyles.Big)) return true;
            y += 72f;
            if (Jobs && _run != null)
            {
                Delivery now = _run.Delivery;
                float half = (wide - 8f) * 0.5f;
                for (int i = 0; i < _run.jobs.All.Length; i++)
                {
                    Job job = _run.jobs.All[i];
                    bool mine = job == now.Job;
                    var card = new Rect(x0 + i % 2 * (half + 8f), y + i / 2 * 154f, half, 146f);
                    GuiStyles.Fill(card, new Color(1f, 1f, 1f, mine ? 0.16f : 0.07f));
                    GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), RouteColors.Of(job.To.Route < 0 ? job.From : job.To));
                    float x = card.x + 18f, w = half - 24f;
                    GUI.Label(new Rect(x, card.y + 4f, w, 28f), job.Name, GuiStyles.Title);
                    GUI.Label(new Rect(x, card.y + 32f, w, 26f), $"{job.From.Name} to {job.To.Name}, {job.Distance:0} m", GuiStyles.Wide);
                    string fragile = job.Cargo.Fragility > 1.5f ? ", fragile" : job.Cargo.Mass > 4000f ? ", heavy" : "";
                    GUI.Label(new Rect(x, card.y + 55f, w, 26f), $"{job.Cargo.Name}, {job.Cargo.Mass / 1000f:0.0} t{fragile}", GuiStyles.Wide);
                    GUI.Label(new Rect(x, card.y + 84f, w - 140f, 26f), $"${job.Pay}, +${job.Bonus} on time", GuiStyles.Wide);
                    if (_run.Best(i) > 0) GUI.Label(new Rect(x, card.y + 110f, w - 140f, 26f), $"Best ${_run.Best(i)}", GuiStyles.Wide);
                    var button = new Rect(card.xMax - 138f, card.y + 82f, 130f, 58f);
                    if (mine) { if (Pad.Button(button, "Give up", GuiStyles.Big)) _run.GiveUp(); }
                    else if (now.HasCargo || now.Stage == Stage.Loading) GUI.Label(new Rect(button.x + 6f, button.y + 16f, 130f, 26f), "Unload first", GuiStyles.Wide);
                    else if (Pad.Button(button, "Take", GuiStyles.Big)) { _run.Take(job); return true; }
                }
                return false;
            }
            bool carrying = _run != null && _run.Delivery.HasCargo;
            for (int i = 0; i < _land.Routes.Length; i++)
            {
                Route route = _land.Routes[i];
                var card = new Rect(x0, y + i * 154f, wide, 146f);
                GuiStyles.Fill(card, new Color(1f, 1f, 1f, i == _guide.Progress.Chosen ? 0.16f : 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), RouteColors.Of(i));
                float w = wide - 190f;
                GUI.Label(new Rect(x0 + 18f, card.y + 6f, w, 28f), $"{i + 1}  {route.Name}", GuiStyles.Title);
                GUI.Label(new Rect(x0 + 18f, card.y + 36f, w, 50f), route.Note, GuiStyles.WideWrap);
                GUI.Label(new Rect(x0 + 18f, card.y + 88f, w, 50f), $"{route.Length:0} m long, {route.Width:0.0} m wide, up to {route.SteepestGrade() * 100f:0} % and {route.HighestPoint():0} m high", GuiStyles.WideWrap);
                if (Pad.Button(new Rect(card.xMax - 168f, card.y + 8f, 160f, 62f), carrying ? "Carrying" : "Go to start", GuiStyles.Big) && !carrying) { _guide.GoTo(i); return true; }
                if (Pad.Button(new Rect(card.xMax - 168f, card.y + 76f, 160f, 62f), i == _guide.Progress.Chosen ? "Chosen" : "Choose", i == _guide.Progress.Chosen ? GuiStyles.BigChosen : GuiStyles.Big)) _guide.Progress.Choose(i);
            }
            return false;
        }

        private bool JobList(float x0, float y, float wide)
        {
            Delivery now = _run.Delivery;
            for (int i = 0; i < _run.jobs.All.Length; i++)
            {
                Job job = _run.jobs.All[i];
                bool mine = job == now.Job;
                var card = new Rect(x0, y, wide, 73f);
                GuiStyles.Fill(card, mine ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.07f));
                GuiStyles.Fill(new Rect(card.x, card.y, 8f, card.height), RouteColors.Of(job.To.Route < 0 ? job.From : job.To));
                GUI.Label(new Rect(x0 + 18f, y + 4f, wide - 120f, 24f), job.Name, GuiStyles.Text);
                GUI.Label(new Rect(x0 + 18f, y + 26f, wide - 120f, 22f), $"{job.From.Name} to {job.To.Name}, {job.Distance:0} m", GuiStyles.Line);
                string fragile = job.Cargo.Fragility > 1.5f ? ", fragile" : job.Cargo.Mass > 4000f ? ", heavy" : "";
                GUI.Label(new Rect(x0 + 18f, y + 46f, wide - 120f, 22f), $"{job.Cargo.Name}, {job.Cargo.Mass / 1000f:0.0} t{fragile}{(_run.Best(i) > 0 ? $"   Best ${_run.Best(i)}" : "")}", GuiStyles.Line);
                GUI.Label(new Rect(card.xMax - 94f, y + 6f, 90f, 26f), $"${job.Pay} +{job.Bonus}", GuiStyles.Line);
                var button = new Rect(card.xMax - 94f, y + 34f, 84f, 32f);
                if (mine) { if (Pad.Button(button, "Give up", GuiStyles.Button)) _run.GiveUp(); }
                else if (now.HasCargo || now.Stage == Stage.Loading) GUI.Label(new Rect(button.x, button.y + 4f, 90f, 24f), "Unload first", GuiStyles.Line);
                else if (Pad.Button(button, "Take", GuiStyles.Button)) { _run.Take(job); return true; }
                y += 77f;
            }
            GUI.Label(new Rect(x0, y + 1f, wide, 22f), "The second amount is the bonus for being on time.", GuiStyles.Line);
            return false;
        }
    }
}
