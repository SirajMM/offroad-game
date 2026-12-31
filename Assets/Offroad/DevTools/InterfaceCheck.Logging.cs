#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-logging": what stood in the way of one delivery of logs, each by itself: the practice logs that vanished without a word, LOAD over the rear of the truck, a pin that pointed at nothing, the way
    /// back through the deep mud, and a winch cable that was called loose while it pulled. With the display of today beside it, so that every measure is seen to find something.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator Logging()
        {
            yield return Again(Texts.NewGame);
            Job job = Work.jobs.All.First(j => j.Id == "logs-depot");
            string left = Say.With(Texts.LogsLeft, job.From.Name);

            int logs = Work.bed.setup.Logs;
            yield return TakeByHand(job);
            Report("logging: whoever takes a job is told where the practice logs went", logs > 0 && Work.bed.setup.Logs == 0 && Reads(left), $"{logs} logs before");
            Work.GiveUp();
            yield return Drive(6f, 4f); // until it has gone
            yield return TakeByHand(job);
            Report("logging: with an empty bed there is nothing to tell", !Reads(left) && Work.Delivery.Job == job, "");

            yield return LoadInSight(job);
            yield return PinInPlace(job);
            yield return WayOn(job);
            yield return CableInWords();
            Options.Set(Option.CalmDisplay, 0);
        }

        private IEnumerator TakeByHand(Job job)
        {
            yield return Tap("Job");
            yield return Pick(Map.List, job.Name);
            yield return Tap(Texts.TakeJob);
            yield return Drive(0.5f);
        }

        /// <summary>On the road, looking along it or back.</summary>
        private void StandOn(Route road, float along, bool back)
        {
            road.Sample(along, out float x, out _, out float z, out float dx, out float dz);
            _screens.truck.MoveTo(new Vector3(x, Work.land.Height(x, z), z), Mathf.Atan2(back ? -dx : dx, back ? -dz : dz) * Mathf.Rad2Deg);
            Work.Moved();
        }

        /// <summary>Where it is on the made-up screen; z is below 0 behind the camera.</summary>
        private Vector3 InShot(Vector3 world)
        {
            Vector3 at = Camera.main.WorldToViewportPoint(world);
            return new Vector3(at.x * _screen.Width, at.y * _screen.Height, at.z);
        }

        /// <summary>How much of the bed of the truck this lies over, 0 to 1, as the camera sees it.</summary>
        private float OverBed(Rect piece)
        {
            BoxCollider bed = _screens.truck.GetComponents<BoxCollider>().OrderBy(b => b.center.z).First();
            var low = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 high = -low;
            for (int i = 0; i < 8; i++)
            {
                Vector2 p = InShot(bed.transform.TransformPoint(bed.center + Vector3.Scale(bed.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))));
                (low, high) = (Vector2.Min(low, p), Vector2.Max(high, p));
            }
            float wide = Mathf.Min(high.x, piece.xMax) - Mathf.Max(low.x, piece.xMin), tall = Mathf.Min(high.y, piece.yMax) - Mathf.Max(low.y, piece.yMin);
            return wide <= 0f || tall <= 0f ? 0f : wide * tall / ((high.x - low.x) * (high.y - low.y));
        }

        private IEnumerator LoadInSight(Job job)
        {
            StandOn(Work.land.Routes[job.From.Route], job.From.Along, false);
            yield return Drive(4f);
            var over = new float[2];
            bool strip = true;
            for (int calm = 0; calm < 2; calm++)
            {
                Options.Set(Option.CalmDisplay, calm);
                yield return Drive(1f);
                Press load = Button("Load");
                over[calm] = load == null ? -1f : OverBed(OnScreen(load.Rect));
                if (calm == 1) strip = Strip;
                yield return Shot("logging-load-" + (calm == 0 ? "today" : "calm"));
            }
            Report("logging: in the calm display LOAD leaves the bed of the truck free, in the place of the strip", over[0] > 0f && over[1] == 0f && !strip, $"covers {over[0] * 100f:0} % today, {over[1] * 100f:0} % calm, strip {strip}");
            yield return OpenPlaces();
            Report("logging: where the places of the buttons are chosen the strip is there, and not LOAD", Strip && !Display.Loads, "");
            _screens.gameObject.SendMessage("Back");
            yield return null;
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            yield return Drive(0.5f);
            yield return Tap("Load");
            yield return Drive(1f);
            bool back = Strip;
            yield return Drive(5f);
            Report("logging: LOAD loads there too, and the strip comes back", back && Work.Delivery.Stage == Stage.Carrying, $"{Work.Delivery.Stage}");
        }

        /// <summary>The truck looks round in a circle on the field: the sign over the goal is there when the goal is, and nowhere else.</summary>
        private IEnumerator PinInPlace(Job job)
        {
            var there = new int[2];
            string wrong = "";
            int held = 0;
            for (int i = 0; i < 12; i++)
            {
                _screens.truck.MoveTo(new Vector3(0f, Work.land.Height(0f, 150f), 150f), i * 30f);
                Work.Moved();
                yield return Drive(1.5f, 2f); // the camera has to come round
                for (int calm = 0; calm < 2; calm++)
                {
                    Options.Set(Option.CalmDisplay, calm);
                    yield return Drive(0.3f);
                    RectTransform pin = Display.Marks.Goal;
                    Vector3 at = InShot(new Vector3(job.To.X, Work.land.Height(job.To.X, job.To.Z) + 7f, job.To.Z));
                    bool shown = pin.gameObject.activeInHierarchy;
                    if (shown) there[calm]++;
                    float off = shown ? Mathf.Abs(OnScreen(pin).center.x - at.x) / _screens.Area.Scale : 0f;
                    bool points = at.z > 0f && off < 30f; // half its width, and the edge it stays beyond
                    if (calm == 0 && shown && !points) held++;
                    if (calm == 1 && shown && !points) wrong += $" {i * 30}: {off:0} points beside it";
                }
            }
            Report("logging: the calm display shows the pin only over the goal", wrong == "" && there[1] > 0 && there[1] < 12 && held > 0, $"seen in {there[1]} of 12 directions; today in {there[0]}, {held} of them where the goal is not{wrong}");
        }

        /// <summary>Behind the deep mud the way shown leads on for whoever looks on, and back for whoever looks back.</summary>
        private IEnumerator WayOn(Job job)
        {
            Route road = Work.land.Routes[job.From.Route];
            MudHole deep = road.Mud.First(m => m.Deep);
            road.Sample(deep.At, out float x, out _, out float z, out _, out _);
            bool Through() => Work.Way.Exists(w => w.Route == job.From.Route && new Vector2(w.X - x, w.Z - z).magnitude < 2f);
            var length = new float[2];
            var mud = new bool[2];
            for (int back = 0; back < 2; back++)
            {
                StandOn(road, deep.At + deep.Length * 0.5f + 5f, back == 1);
                yield return Drive(4f);
                (length[back], mud[back]) = (Work.WayLength, Through());
                yield return Shot("logging-way-" + (back == 0 ? "on" : "back"));
            }
            Report("logging: out of the deep mud the way shown leads on, not back through it", Work.Delivery.HasCargo && !mud[0] && mud[1], $"{length[0]:0} m on, {length[1]:0} m back through the mud");
        }

        /// <summary>Winch and pedal together in the mud of the field: what the panel says in every picture, against the cable of the simulation.</summary>
        private IEnumerator CableInWords()
        {
            Stand(0f, 57f);
            yield return Drive(3f, 3f);
            Winch winch = _screens.input.winch;
            // Straight at what it is hooked to: there the truck hides its cable, and the sign is for that. To the side one sees the cable itself.
            winch.Search();
            Vector3 to = winch.InReach[0].transform.position - _screens.truck.transform.position;
            _screens.truck.MoveTo(new Vector3(0f, Work.land.Height(0f, 57f), 57f), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Work.Moved();
            yield return Drive(3f, 3f);
            winch.HookBest();
            var line = GameObject.Find("Winch cable").GetComponent<LineRenderer>();
            for (int calm = 0; calm < 2; calm++)
            {
                Options.Set(Option.CalmDisplay, calm);
                yield return Drive(0.5f);
                float lines = line.endWidth / (2f * Mathf.Tan(Camera.main.fieldOfView * 0.5f * Mathf.Deg2Rad) * Vector3.Distance(Camera.main.transform.position, winch.HookPoint)) * 1080f;
                bool sign = Display.Marks.Tie.gameObject.activeInHierarchy;
                Report($"logging: {(calm == 0 ? "today's display draws the cable as thick as it is" : "the calm one shows where the cable is hooked, and its end can be seen")}", winch.Hooked && (calm == 0 ? line.endWidth == 0.028f && !sign : lines > 1.9f && sign), $"{line.endWidth * 1000f:0} mm, {lines:0.0} of 1080 lines, sign {sign}");
            }
            bool loose = Reads(Texts.Loose);

            var pull = new MadeUpFinger(3).Down(At(Display.Cable.PullIn.Rect));
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.6f));
            yield return Drive(1f);
            int pictures = 0, flips = 0, chance = 0, pulls = 0, none = 0, wrong = 0;
            float slack = 0f;
            bool was = winch.Tension > 500f;
            CableState said = winch.Cable;
            for (float until = Time.time + 8f; Time.time < until && winch.Hooked && winch.Length > winch.config.MinLength + 1f; pictures++)
            {
                yield return null;
                slack = Mathf.Max(slack, winch.Length - Vector3.Distance(winch.PullPoint, winch.HookPoint));
                if (winch.Tension > 500f != was) chance++;
                was = winch.Tension > 500f;
                if (winch.Cable != said) flips++;
                said = winch.Cable;
                if (said == CableState.Pulls) pulls++;
                if (said == CableState.NoPull) none++;
                if (Reads(Texts.Loose)) wrong++;
                if (pictures == 60) yield return Shot("logging-cable");
            }
            pull.Up();
            gas.Up();
            Report("logging: while the truck helps with its own wheels the cable is never called loose", loose && wrong == 0 && slack < CableReading.Hangs && pictures > 60,
                $"loose before {loose}; {pictures} pictures, {pulls} pull, {none} tight without a pull, slack at most {slack * 100f:0.0} cm; the word changed {flips} times, by single steps it would have {chance} times");
            if (winch.Hooked) yield return Tap("Unhook");
            yield return Drive(0.5f);
            Report("logging: unhooked, the sign is gone", !winch.Hooked && !Display.Marks.Tie.gameObject.activeInHierarchy, "");
        }
    }
}
#endif
