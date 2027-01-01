using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The job at the top left: what it is, what comes next and how far it is, the cargo and the time for the bonus. Without a job, the route. In the calm display its name is left to the pages for map and pause.
    /// </summary>
    public class JobCard
    {
        private readonly DeliveryRun _run;
        private readonly RouteGuide _guide;
        private readonly TMP_Text _title, _step, _far, _whole, _time;
        private readonly Image _track, _fill, _box, _clock;
        private readonly RectTransform _row;
        private Job _job;
        private int _shownStep = -1, _shownFar = -1, _shownWhole = -1, _shownTime = -1;
        private float _shownFill = -1f, _strain, _bar;
        private bool _calm;

        public readonly Press Press;
        /// <summary>All that takes the finger.</summary>
        public RectTransform Reach { get; }

        public JobCard(DeliveryRun run, RouteGuide guide, Transform still, Transform moving)
        {
            _run = run;
            _guide = guide;
            PressLook look = PressLook.Plate;
            Press = Press.Make(still, "Job", look);
            Reach = Ui.Child("Reach", Press.transform);
            _title = Ui.Fitting(Ui.Head(Press.transform, "", Look.Body, Look.Text));
            _title.fontStyle = FontStyles.UpperCase;
            _row = Ui.Child("Job values", moving);
            _step = Ui.Fitting(Ui.Write(_row, "", Look.Small, Look.Quiet));
            _far = Ui.Write(_row, "", Look.Small, Look.Text, TextAlignmentOptions.Right);
            _box = Ui.Draw(_row, Shape.Box, Look.Quiet);
            _track = Ui.Draw(_row, Shape.Fill, Look.Track, "Cargo track");
            _fill = Ui.Draw(_row, Shape.Fill, Look.Good, "Cargo");
            _whole = Ui.Write(_row, "", Look.Small, Look.Text);
            _clock = Ui.Draw(_row, Shape.Clock, Look.Quiet);
            _time = Ui.Write(_row, "", Look.Small, Look.Text);
            Ui.Reserve(_far, "00000 m");
            Ui.Reserve(_whole, Texts.FreeNote);
            Ui.Reserve(_time, "000:00");
        }

        /// <summary>What it takes for a finger. The calm card is not as high, but answers all the same as far down as ever.</summary>
        public static float High(float text) => 24f + 51f * text;

        /// <returns>Its lower edge.</returns>
        public float Arrange(float x, float y, float width, float text)
        {
            _calm = WhatMatters.On;
            float top = y, line = 17f * text, all = High(text), high = _calm ? Mathf.Max(Look.Touch, 14f + 34f * text) : all;
            Ui.At(Press.Rect, x, y, width, high);
            Ui.At(Reach, 0f, 0f, width, all);
            Press.Face.raycastPadding = new Vector4(0f, high - all, 0f, 0f);
            Ui.At(_row, x, y, width, high);
            foreach (TMP_Text t in new[] { _step, _far, _whole, _time }) Ui.Size(t, Look.Small * text);
            Ui.Size(_title, Look.Body * text);
            float inside = width - 24f, far = 52f * text;
            Ui.At(_title, 12f, 9f, inside, line);
            _title.enabled = !_calm;
            y = _calm ? (high - line * 2f - 4f) * 0.5f : 9f + line + 4f;
            Ui.At(_step, 12f, y, inside - far - 4f, line);
            Ui.At(_far, 12f + inside - far, y, far, line);
            y += line + 4f;
            float percent = 40f * text, time = 38f * text, icon = 15f;
            Ui.At(_time, 12f + inside - time, y, time, line);
            Ui.At(_clock, 12f + inside - time - icon - 4f, y + (line - icon) * 0.5f, icon, icon);
            Ui.At(_box, 12f, y + (line - icon) * 0.5f, icon, icon);
            _bar = inside - time - percent - icon * 2f - 22f;
            Ui.At(_track, 12f + icon + 6f, y + line * 0.5f - 2f, _bar, 4f);
            Ui.At(_fill, 12f + icon + 6f, y + line * 0.5f - 2f, _bar, 4f);
            Ui.At(_whole, 12f + icon + 6f + _bar + 8f, y, percent, line);
            _shownStep = _shownFar = _shownWhole = _shownTime = -1;
            _shownFill = -1f;
            return top + all;
        }

        public void Show()
        {
            Delivery now = _run.Delivery;
            if (now.Job != _job) { _job = now.Job; _shownStep = -1; }
            if (_job == null) { Free(); return; }

            Stop goal = now.Goal;
            Vector3 at = _run.truck.transform.position;
            bool handling = now.Stage == Stage.Loading || now.Stage == Stage.Unloading, there = _run.CarrierThere, near = _run.LeftBehind ? _run.Next.Near(at.x, at.z) : there || goal.Near(at.x, at.z);
            // 0 on the way, 1 there but driving, 2 can be loaded or unloaded, 3 the same with the trailer; 4 only the truck is there, 5 the trailer was left behind,
            // 6 and 7 as 2, but the way up is too steep or the cargo too heavy for the trailer.
            Towing against = _run.Against;
            int what = _run.LeftBehind ? 5 : !near ? 0 : !there ? 4 : !_run.CanHandle ? 1 : _run.ByTrailer && now.Stage == Stage.ToPickup ? 3 : now.Stage != Stage.ToPickup ? 2 : against == Towing.TooHeavy ? 7 : against == Towing.TooSteep ? 6 : 2, step = (int)now.Stage * 8 + what;
            if (step != _shownStep)
            {
                _shownStep = step;
                _title.text = _job.Name;
                _step.text = now.Stage == Stage.Loading ? Texts.LoadingCargo : now.Stage == Stage.Unloading ? Texts.UnloadingCargo
                    : string.Format(what == 7 ? Texts.AtTruck : what == 6 ? Texts.TooSteepUp : what == 5 ? Texts.HookFirst : what == 4 ? Texts.TrailerHere : what == 3 ? Texts.AtTrailer : what == 2 ? Texts.At : what == 1 ? Texts.StopHere : now.Stage == Stage.ToPickup ? Texts.PickUp : Texts.TakeTo, goal.Name);
                _shownFar = _shownWhole = _shownTime = -1;
                Third(true, now.State != null || handling);
                if (now.State == null && !handling) _whole.text = "";
            }
            Far(near || handling ? 0 : Mathf.RoundToInt(_run.WayLength));
            if (handling) Bar(now.Progress, Look.Signal, Mathf.RoundToInt(now.Progress * 100f));
            else if (now.State != null)
            {
                float whole = now.State.Condition;
                // Flashes while a knock comes close to what the cargo stands.
                _strain = Mathf.Max(Mathf.Min(1f, now.State.Strain), _strain - Time.unscaledDeltaTime * 0.5f);
                Bar(whole, _strain > 0.95f || whole <= 0.5f ? Look.Danger : whole > 0.8f ? Look.Good : Look.Signal, Mathf.FloorToInt(whole * 100f + 0.01f));
            }
            int left = now.HasCargo ? Mathf.Max(0, (int)now.TimeLeft) : Mathf.RoundToInt(_job.Par);
            if (left == _shownTime) return;
            _shownTime = left;
            if (left > 0) _time.SetText(Texts.Time, left / 60, left % 60);
            else _time.text = Texts.Late;
            _time.color = left > 0 ? Look.Text : Look.Danger;
        }

        private void Free()
        {
            RouteProgress way = _guide.Progress;
            bool done = way.Finished && way.Chosen >= 0;
            int route = done ? way.Chosen : way.On, step = 1000 + route * 2 + (done ? 1 : 0);
            if (step != _shownStep)
            {
                _shownStep = step;
                _title.text = route >= 0 ? _guide.land.Routes[route].Name : Texts.Free;
                _step.text = _calm && !done ? _title.text : done ? Texts.RouteDone : Texts.NoJob;
                _shownFar = -1;
                Third(false, route >= 0);
                _whole.text = route >= 0 ? "" : Texts.FreeNote;
            }
            if (route < 0) { Far(0); return; }
            Far(done ? 0 : Mathf.RoundToInt(way.Along));
            Bar(done ? 1f : Mathf.Clamp01(way.Along / _guide.land.Routes[route].Length), Look.Signal, -1);
        }

        private void Third(bool job, bool bar)
        {
            _box.gameObject.SetActive(job && bar);
            _track.gameObject.SetActive(bar);
            _fill.gameObject.SetActive(bar);
            _clock.gameObject.SetActive(job);
            _time.gameObject.SetActive(job);
            // Without a bar its place is free for words.
            RectTransform words = _whole.rectTransform;
            float left = bar ? _track.rectTransform.anchoredPosition.x + _bar + 8f : 12f;
            words.anchoredPosition = new Vector2(left, words.anchoredPosition.y);
        }

        private void Far(int metres)
        {
            if (metres == _shownFar) return;
            _shownFar = metres;
            if (metres > 0) _far.SetText(Texts.Metres, metres);
            else _far.text = "";
        }

        private void Bar(float share, Color color, int percent)
        {
            if (Mathf.Abs(share - _shownFill) > 0.004f)
            {
                _shownFill = share;
                _fill.rectTransform.localScale = new Vector3(share, 1f, 1f);
            }
            if (_fill.color != color) _fill.color = color;
            if (percent == _shownWhole || percent < 0) return;
            _shownWhole = percent;
            _whole.SetText(Texts.Percent, percent);
        }
    }
}
