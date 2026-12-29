#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Map, jobs, routes, truck setup and receipt: every button with made-up fingers, and whether what they say is true.</summary>
    internal partial class InterfaceCheck
    {
        private DeliveryRun Work => _screens.run;
        private Job[] All => _screens.run.jobs.All;
        private MapPage Map => _screens.MapPage;

        private IEnumerator NewPages()
        {
            SavedProgress.On = true;
            yield return Load();
            Options.Set(Option.LessMovement, 1); // pages are there or not, never on their way
            yield return Use(_width, _height, _edge);
            yield return Tap(Texts.NewGame);
            yield return JobList();
            yield return MapFingers();
            yield return RouteList();
            yield return GivingUp();
            yield return Slips();
            yield return Workshop();
            yield return AtRest();
            yield return PageShapes();
            yield return SameFile();
        }

        /// <summary>Everything written on a page.</summary>
        private static string Says(Page page) => string.Join(" | ", page.Root.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));

        private static bool Has(string all, params string[] parts) => parts.All(all.Contains);

        /// <summary>A finger along a line, slowly enough that the page sees each place.</summary>
        private IEnumerator Drag(Vector2 from, Vector2 to, int steps = 8)
        {
            var finger = new MadeUpFinger(0).Down(from);
            yield return null;
            for (int i = 1; i <= steps; i++) { finger.Move(Vector2.Lerp(from, to, i / (float)steps)); yield return null; }
            yield return Wait(0.12f); // resting, so that nothing rolls on
            finger.Up();
            yield return null;
        }

        /// <summary>Moves the list with a finger until this piece of it is seen whole.</summary>
        private IEnumerator Reach(ScrollList list, RectTransform piece)
        {
            for (int i = 0; i < 12; i++)
            {
                Canvas.ForceUpdateCanvases();
                Rect all = OnScreen(list.View), one = OnScreen(piece);
                if (one.yMin >= all.yMin - 1f && one.yMax <= all.yMax + 1f) yield break;
                bool below = one.yMin < all.yMin;
                yield return Drag(At(list.View, 0.1f, below ? 0.35f : 0.7f), At(list.View, 0.1f, below ? 0.7f : 0.35f)); // up to see what is below
            }
        }

        private IEnumerator Pick(ScrollList list, string name)
        {
            RectTransform card = Button(name).Rect;
            yield return Reach(list, card);
            yield return Tap(card);
        }

        private IEnumerator Touch(RectTransform piece, float x)
        {
            Canvas.ForceUpdateCanvases();
            var finger = new MadeUpFinger(0).Down(At(piece, x));
            yield return null;
            finger.Up();
            yield return null;
        }

        private static IEnumerator Scroll(ScrollList list, float to)
        {
            list.MoveTo(to);
            yield return null;
        }

        private bool InView(Vector2 metres)
        {
            Vector2 share = Map.View.Share(metres);
            return share.x > 0f && share.x < 1f && share.y > 0f && share.y < 1f;
        }

        /// <summary>A place on the land, m, as one on the screen.</summary>
        private Vector2 OnMap(Vector2 metres)
        {
            Vector2 share = Map.View.Share(metres);
            return At(Map.View.Touch, share.x, share.y);
        }

        private IEnumerator TapMap(Vector2 metres, float tremble = 0f)
        {
            Canvas.ForceUpdateCanvases();
            Vector2 at = OnMap(metres);
            var finger = new MadeUpFinger(0).Down(at);
            yield return null;
            if (tremble > 0f) { finger.Move(at + Vector2.one * tremble); yield return null; }
            finger.Up();
            yield return null;
            yield return null;
        }

        private static Vector2 Of(Stop stop) => new Vector2(stop.X, stop.Z);

        private IEnumerator JobList()
        {
            Work.SetProgress(440, 2, id => id == All[1].Id ? 380 : 0);
            yield return Tap("Map");
            if (!Map.Jobs) yield return Tap(Texts.Jobs);
            Report("the small map opens the map page, time stands still and nothing old is drawn", _screens.Now == Shown.Map && Map.Open && NothingOld && Time.timeScale == 0f, $"{_screens.Now}");
            var wrong = new List<string>();
            for (int i = 0; i < All.Length; i++)
            {
                Job job = All[i];
                yield return Pick(Map.List, job.Name);
                string facts = Map.Facts, card = Shows(Button(job.Name));
                bool says = Has(facts, job.Cargo.Name, Say.Tonnes(job.Cargo.Mass), Say.Metres(job.Distance), Say.Money(job.Bonus), Say.Time(job.Par)) && Has(card, Say.Money(job.Pay), job.From.Name, job.To.Name)
                    && facts.Contains("fragile") == job.Cargo.Fragility > 1.5f && card.Contains("Best $380") == (i == 1) && facts.Contains("$380") == (i == 1);
                bool shown = Map.Chosen == i && Button(job.Name).Lit && Map.View.SignOf(job.From) == Shape.Box && Map.View.SignOf(job.To) == Shape.Flag && InView(Of(job.From)) && InView(Of(job.To));
                if (!says || !shown) wrong.Add($"{job.Id}: {says} {shown} {card} / {facts}");
            }
            Report("each job tells its way, weight, pay, bonus and best, and is shown on the map", wrong.Count == 0, wrong.Count == 0 ? $"{All.Length} jobs, the last: {Map.Facts.Replace('\n', ' ')}" : string.Join("; ", wrong));

            // The other way round: a place on the map chooses a job, and again the next one from or to it.
            wrong.Clear();
            foreach (Stop stop in Work.jobs.Stops)
            {
                var seen = new HashSet<int>();
                int fitting = All.Count(j => j.From == stop || j.To == stop);
                for (int i = 0; i < fitting; i++)
                {
                    yield return TapMap(Of(stop));
                    if (All[Map.Chosen].From == stop || All[Map.Chosen].To == stop) seen.Add(Map.Chosen);
                }
                Rect card = OnScreen(Button(All[Map.Chosen].Name).Rect), list = OnScreen(Map.List.View);
                if (seen.Count != fitting || card.yMin < list.yMin - 1f || card.yMax > list.yMax + 1f) wrong.Add($"{stop.Name}: {seen.Count} of {fitting}, {card} in {list}");
            }
            Report("a place touched on the map chooses its jobs one after the other, and the list shows them", wrong.Count == 0, string.Join("; ", wrong));

            yield return Pick(Map.List, All[0].Name);
            float at = Map.List.At;
            Vector2 from = At(Button(All[2].Name).Rect);
            yield return Drag(from, from + new Vector2(0f, 90f * _screens.Area.Scale));
            Report("a finger that moves the list presses nothing", Map.List.Most > 40f && Map.List.At > at + 30f && Map.Chosen == 0, $"{at:0} to {Map.List.At:0} of {Map.List.Most:0} points, chosen {Map.Chosen}");
            yield return Tap("Back");
            Report("back leads to the truck", _screens.Now == Shown.Driving && !Map.Open && Time.timeScale == 1f && !_screens.map.Open, $"{_screens.Now}");
        }

        /// <summary>One and two fingers on the map.</summary>
        private IEnumerator MapFingers()
        {
            yield return Tap("Map");
            yield return Pick(Map.List, All[0].Name);
            MapView view = Map.View;
            float usual = view.Scale, point = _screens.Area.Scale;
            var place = new Vector2(20f, 60f);

            // Larger first: small, all of it is seen and there is nowhere to go.
            yield return Tap(Texts.Larger);
            yield return Tap(Texts.Larger);
            float larger = view.Scale;
            Vector2 a = OnMap(place), way = new Vector2(-60f, 45f) * point;
            yield return Drag(a, a + way);
            float off = Vector2.Distance(OnMap(place), a + way) / point;
            Report("one finger takes the map along", larger > usual * 2f && off < 2f && view.Scale == larger, $"{larger / usual:0.0} times larger, {off:0.0} points from the finger");

            Vector2 m = OnMap(place), side = new Vector2(70f, 20f) * point;
            MadeUpFinger one = new MadeUpFinger(1).Down(m - side), two = new MadeUpFinger(2).Down(m + side);
            yield return null;
            IEnumerator Spread(int first, int last)
            {
                for (int i = first; i != last; i += last > first ? 1 : -1)
                {
                    one.Move(m - side * (1f + i * 0.05f));
                    two.Move(m + side * (1f + i * 0.05f));
                    yield return null;
                }
            }
            yield return Spread(1, 11);
            float grown = view.Scale / larger, stays = Vector2.Distance(OnMap(place), m) / point;
            Report("two fingers make it larger around the place between them", Mathf.Abs(grown - 1.5f) < 0.05f && stays < 3f, $"{grown:0.00} times for 1.50, the middle moved {stays:0.0} points");
            yield return Spread(10, -9);
            float back = view.Scale / larger;
            one.Up();
            two.Up();
            yield return null;
            Report("and smaller again", Mathf.Abs(back - 0.6f) < 0.04f, $"{back:0.00} times for 0.60");

            for (int i = 0; i < 9; i++) yield return Tap(Texts.Larger);
            float most = view.Scale;
            for (int i = 0; i < 12; i++) yield return Drag(OnMap(view.Middle), OnMap(view.Middle) + new Vector2(150f, 150f) * point, 3);
            Land land = _screens.map.land;
            Vector2 low = new Vector2(land.MinX, land.MinZ), high = new Vector2(land.MaxX, land.MaxZ), corner = view.Share(low);
            bool held = corner.magnitude < 0.002f;
            for (int i = 0; i < 14; i++) yield return Tap(Texts.Smaller);
            Vector2 a0 = view.Share(low), a1 = view.Share(high);
            Report("it stops at the edge of the land, at a sensible size, and when all of it is seen", held && most > usual * 3f && most < usual * 8f && a0.x > -0.001f && a0.y > -0.001f && a1.x < 1.001f && a1.y < 1.001f, $"{most / usual:0.0} times the usual at most, least {view.Scale / usual:0.00}, corner {corner}");

            // On a place of other jobs than the chosen one, where a short touch would choose.
            Stop far = Work.jobs.Stops[2];
            Vector2 there = OnMap(Of(far));
            var over = new MadeUpFinger(1).Down(there);
            yield return null;
            for (int i = 1; i <= 10; i++) { over.Move(there + new Vector2(-8f, 6f) * point * (i < 6 ? i : 10 - i)); yield return null; }
            over.Up();
            yield return null;
            int moved = Map.Chosen;
            one = new MadeUpFinger(1).Down(OnMap(Of(far)));
            two = new MadeUpFinger(2).Down(OnMap(Of(far)) + side);
            yield return null;
            two.Up();
            yield return null;
            one.Up();
            yield return null;
            Report("a finger that went away and came back chooses nothing, nor do two that only rest", All[0].From != far && All[0].To != far && moved == 0 && Map.Chosen == 0, $"{moved}, {Map.Chosen}");
            yield return TapMap(Of(far), 3f * point);
            Report("a finger that trembles still chooses", All[Map.Chosen].From == far || All[Map.Chosen].To == far, All[Map.Chosen].Name);
            Vector3 truck = _screens.truck.transform.position;
            Report("the truck is on the map where it is", (view.Truck - new Vector2(truck.x, truck.z)).magnitude < 0.01f && !view.ShowsWay, $"{view.Truck}");
            yield return Tap("Back");
        }

        private IEnumerator RouteList()
        {
            RouteProgress way = _screens.guide.Progress;
            yield return Tap("Map");
            yield return Tap(Texts.Routes);
            Report("the other list shows the routes", !Map.Jobs && !_screens.map.Jobs, "");
            Route[] routes = _screens.map.land.Routes;
            var wrong = new List<string>();
            for (int i = 0; i < routes.Length; i++)
            {
                Route r = routes[i];
                yield return Pick(Map.List, r.Name);
                bool says = Has(Map.Facts, Say.Metres(r.Length) + " long", Say.With("{0:0.0} m wide", r.Width), Say.Percent(r.SteepestGrade()), Say.Metres(r.HighestPoint()) + " high", r.Note);
                if (!says || Map.Chosen != i || !InView(new Vector2(r.X[r.Count / 2], r.Z[r.Count / 2]))) wrong.Add($"{r.Name}: {says} {Map.Chosen} {Map.Facts}");
            }
            for (int i = 0; i < routes.Length; i++)
            {
                Route r = routes[i];
                yield return TapMap(new Vector2(r.X[r.Count / 3], r.Z[r.Count / 3]));
                if (Map.Chosen != i) wrong.Add($"touched {r.Name}, chosen {Map.Chosen}");
            }
            Report("each route tells its length, width, slope, height and note, chosen in the list or on the map", wrong.Count == 0, wrong.Count == 0 ? Map.Facts.Replace('\n', ' ') : string.Join("; ", wrong));

            yield return Pick(Map.List, routes[1].Name);
            yield return Tap(Texts.Choose);
            bool chosen = way.Chosen == 1 && way.Driven == 0f && Map.Facts.Contains(Texts.RouteChosen);
            way.Resume(1, 120f, false);
            yield return Tap(Texts.Choose);
            bool kept = way.Chosen == 1 && way.Driven == 120f && Map.Facts.Contains("120 m of " + Say.Metres(routes[1].Length));
            way.Resume(1, routes[1].Length, true);
            yield return Tap("Back");
            yield return Tap("Map");
            bool done = Map.Facts.Contains(Texts.RouteDone) && Shows(Button(routes[1].Name)).Contains(Texts.Finished);
            Report("a chosen route shows how far it was driven, and choosing it again forgets nothing", chosen && kept && done, $"{chosen} {kept} {done}: {Map.Facts.Replace('\n', ' ')}");

            yield return Pick(Map.List, routes[2].Name);
            yield return Tap(Texts.GoToStart);
            routes[2].Sample(6f, out float x, out _, out float z, out _, out _);
            Vector3 at = _screens.truck.transform.position;
            Report("go to start puts the truck there and drives on", _screens.Now == Shown.Driving && Time.timeScale == 1f && way.Chosen == 2 && Mathf.Abs(at.x - x) < 2f && Mathf.Abs(at.z - z) < 2f, $"{_screens.Now}, {at.x - x:0.0} and {at.z - z:0.0} m from it");
            yield return Drive(1f);
        }

        private IEnumerator GivingUp()
        {
            yield return Tap("Pause");
            yield return Tap(Texts.MapAndJobs);
            yield return Pick(Map.List, All[2].Name);
            yield return Tap(Texts.TakeJob);
            Report("take job takes it and drives, also when the map was opened from the pause", Work.Delivery.Job == All[2] && Work.Delivery.Stage == Stage.ToPickup && _screens.Now == Shown.Driving && Time.timeScale == 1f && !_screens.map.Open, $"{Work.Delivery.Job?.Id} {_screens.Now}");
            yield return Drive(0.7f);
            yield return Tap("Job");
            bool underWay = Map.Chosen == 2 && Shows(Button(All[2].Name)).Contains(Texts.UnderWay) && Map.View.ShowsWay && Button(Texts.TakeJob) == null;
            yield return Tap(Texts.GiveUp);
            bool nothing = Map.Asks && Says(Map).Contains(Texts.GiveUpEmpty) && Work.Delivery.Job == All[2];
            yield return Tap(Texts.KeepJob);
            Report("the job under way is marked, with the way to it; giving up asks first", underWay && nothing && !Map.Asks && Work.Delivery.Job == All[2], $"{underWay} {nothing}");
            yield return Pick(Map.List, All[4].Name);
            yield return Tap(Texts.TakeJob);
            Report("with an empty bed another job may be taken instead", Work.Delivery.Job == All[4], $"{Work.Delivery.Job?.Id}");

            // With cargo everything else is closed, and says why.
            Job job = All[4];
            Work.Resume(job, true, 0.94f, 61f, 0);
            yield return Drive(1f);
            yield return Tap("Job");
            yield return Pick(Map.List, All[6].Name);
            Press take = Button(Texts.TakeJob);
            string word = Shows(take), why = Map.Facts;
            yield return Tap(take.Rect);
            bool closed = take.Shut && word == Texts.UnloadFirst && why.Contains(Say.With(Texts.CarryingJob, job.Cargo.Name)) && Work.Delivery.Job == job && _screens.Now == Shown.Map;
            Work.Take(All[6]);
            Report("with cargo on the bed other jobs are closed and say why, the button and the command", closed && Work.Delivery.Job == job && Work.Delivery.HasCargo, $"{word}: {why.Replace('\n', ' ')}");
            yield return Tap(Texts.Routes);
            yield return Pick(Map.List, _screens.map.land.Routes[0].Name);
            Press go = Button(Texts.GoToStart);
            word = Shows(go);
            why = Map.Facts;
            Vector3 at = _screens.truck.transform.position;
            yield return Tap(go.Rect);
            bool shut = go.Shut && word == Texts.UnloadFirst && why.Contains(Texts.CarryingRoute) && _screens.Now == Shown.Map;
            bool refused = !_screens.guide.GoTo(0);
            go.Shut = false; // as if the page had missed that cargo came on board
            yield return Tap(go.Rect);
            Report("go to start is refused while carrying: closed on the page, and by the command when the button is open", shut && refused && go.Shut && _screens.truck.transform.position == at && _screens.Now == Shown.Map && Work.Delivery.HasCargo, $"{word}: {shut}, {refused}");

            yield return Tap(Texts.Jobs);
            yield return Pick(Map.List, job.Name);
            yield return Tap(Texts.GiveUp);
            bool warns = Map.Asks && Has(Says(Map), job.Cargo.Name, "lost") && Work.Delivery.HasCargo;
            _screens.map.Toggle(); // what the back button does while the map is open
            yield return null;
            Report("giving up says that the cargo is lost; the back button means no and leaves the map open", warns && !Map.Asks && _screens.Now == Shown.Map && _screens.map.Open && Time.timeScale == 0f && Work.Delivery.Job == job, $"{warns}, {_screens.Now}");
            yield return Tap(Texts.GiveUp);
            yield return Tap(Texts.GiveUpNow);
            Report("yes gives it up: no job, no cargo, no pay, and it can be taken again", Work.Delivery.Job == null && !Work.Delivery.HasCargo && _screens.truck.load == 0f && _screens.setup.Carrying == null && Work.Delivery.Money == 440 && _screens.Now == Shown.Map && Button(Texts.TakeJob) != null && !Button(Texts.TakeJob).Shut, $"{_screens.truck.load:0} kg, ${Work.Delivery.Money}");
            yield return Tap("Back");
        }

        /// <summary>Stands the truck with this cargo where it goes, and unloads it with the button of the driving page.</summary>
        private IEnumerator Unload(Job job, float whole, float clock, int tows)
        {
            // First the truck, which falls a little: the cargo would feel it. It stands along its road, as if it had come on it; across a
            // slope the load would slide off.
            Stop goal = job.To;
            float yaw = 0f;
            if (goal.Route >= 0)
            {
                Work.land.Routes[goal.Route].Sample(goal.Along, out _, out _, out _, out float dx, out float dz);
                yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            }
            _screens.truck.MoveTo(new Vector3(goal.X, Work.land.Height(goal.X, goal.Z), goal.Z), yaw);
            Work.Moved();
            yield return Drive(3f, 4f);
            Work.Resume(job, true, whole, clock, tows);
            yield return Drive(1.5f, 4f);
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            yield return null;
        }

        private IEnumerator Slips()
        {
            const int index = 4;
            Job job = All[index];
            Work.SetProgress(440, 2, id => 0);
            Work.Take(job);
            yield return Unload(job, 0.94f, 61f, 1);
            Delivery.Receipt slip = Work.Delivery.Last;
            string says = Says(_screens.ReceiptPage);
            bool rows = slip != null && slip.Tow > 0 && Has(says, Say.Money(slip.Pay), Say.Whole(slip.Condition), Texts.OnTime, Say.Money(slip.Bonus), Texts.PutBack, Say.Money(-slip.Tow), Say.Money(slip.Total), Say.With(Texts.Purse, Say.Money(440 + slip.Total)));
            Report("the receipt has pay, condition, bonus, tow and total as they were worked out", _screens.Now == Shown.Receipt && NothingOld && Time.timeScale == 0f && rows,
                slip == null ? $"no receipt: {Work.Delivery.Stage} at {_screens.truck.Speed:0.0} m/s" : $"lost {slip.Lost}, the truck leans {Vector3.Angle(_screens.truck.transform.up, Vector3.up):0} degrees | {says}");
            if (slip == null || slip.Lost) yield break;
            Rect truck = Truck(), text = OnScreen(_screens.ReceiptPage.Root.GetComponentsInChildren<TMPro.TMP_Text>().First(t => t.text == Texts.Total).rectTransform);
            Report("the truck is seen beside the receipt", truck.center.x > 0f && truck.xMax < text.xMin + 20f * _screens.Area.Scale, $"truck {truck.xMin:0} to {truck.xMax:0}, text from {text.xMin:0}");
            Report("the first time it speaks of no best", !says.Contains("best"), "");
            int first = slip.Total;
            yield return Tap(Texts.NextJob);
            Report("next job closes it and opens the jobs", Work.Delivery.Last == null && _screens.Now == Shown.Map && Map.Jobs && Time.timeScale == 0f, $"{_screens.Now}");
            yield return Pick(Map.List, job.Name);
            string facts = Map.Facts;
            yield return Tap(Texts.TakeJob);
            Report("from there the job is taken again, and its best is known", facts.Contains(Say.Money(first)) && _screens.Now == Shown.Driving && Work.Delivery.Job == job, facts.Replace('\n', ' '));

            yield return Unload(job, 1f, 61f, 0);
            slip = Work.Delivery.Last;
            says = Says(_screens.ReceiptPage);
            Report("better than before is a new best", slip.Total > first && says.Contains(Say.With(Texts.NewBest, Say.Money(slip.Total - first))) && !says.Contains(Texts.PutBack), says);
            int second = slip.Total;
            yield return Tap(Texts.DriveOn);
            Report("drive on closes it, and the picture is straight again", Work.Delivery.Last == null && _screens.Now == Shown.Driving && Time.timeScale == 1f && Camera.main.projectionMatrix.m02 == 0f, $"{_screens.Now}");
            Work.Take(job);
            yield return Unload(job, 0.5f, job.Par + 5f, 0);
            says = Says(_screens.ReceiptPage);
            Report("worse and late is not, and says so", Has(says, Texts.TooLate, Say.With(Texts.OldBest, Say.Money(second))) && !says.Contains("New best") && Work.Best(index) == second, says);
            _screens.gameObject.SendMessage("Back");
            yield return null;
            Report("the back button drives on as well", Work.Delivery.Last == null && _screens.Now == Shown.Driving, $"{_screens.Now}");

            // Lost on the way.
            int money = Work.Delivery.Money;
            Work.Take(job);
            Work.Resume(job, true, 0.9f, 20f, 0);
            yield return Drive(0.5f);
            Break();
            yield return Drive(1f);
            bool sees = Work.Delivery.Last != null && Work.Delivery.Last.Lost && _screens.Now == Shown.Driving;
            yield return Drive(6f);
            yield return null;
            says = Says(_screens.ReceiptPage);
            Report("lost cargo is seen first and then told, without any pay", sees && _screens.Now == Shown.Receipt && Has(says, Texts.CargoLost, Texts.CargoLostNote) && !says.Contains(Texts.Total) && !says.Contains("best") && Work.Delivery.Money == money, says);
            yield return Tap(Texts.DriveOn);
        }

        /// <summary>The cargo feels what a truck on its side does to it.</summary>
        private void Break()
        {
            for (int i = 0; i < 100; i++) Work.Delivery.State.Step(0f, 1.5f, 0.1f, 0.02f);
        }

        private IEnumerator Workshop()
        {
            TruckSetup setup = _screens.setup;
            TruckController truck = _screens.truck;
            SetupPage page = _screens.SetupPage;
            int closings = 0;
            void Closed() => closings++;
            setup.Closed += Closed;
            yield return Tap("Pause");
            yield return Tap(Texts.SetUpTruck);
            Report("the truck setup opens, and nothing old is drawn", _screens.Now == Shown.Setup && page.Open && NothingOld && Time.timeScale == 0f, $"{_screens.Now}");
            var wrong = new List<string>();
            foreach (SuspensionPreset preset in SuspensionPreset.All)
            {
                yield return Tap(preset.Name);
                SuspensionConfig s = truck.suspension, p = preset.Suspension;
                bool same = s != p && s.Travel == p.Travel && s.Frequency == p.Frequency && s.BumpDamping == p.BumpDamping && s.ReboundDamping == p.ReboundDamping && s.AntiRoll == p.AntiRoll && truck.tyre.Pressure == preset.Pressure;
                if (!same || !Button(preset.Name).Lit || page.State != Say.With(Texts.ReadyMade, preset.Name)) wrong.Add($"{preset.Name}: {same}, {page.State}");
            }
            Report("each ready-made setup gives the truck exactly its values", wrong.Count == 0, string.Join("; ", wrong));

            wrong.Clear();
            yield return Tap(SuspensionPreset.All[0].Name);
            for (int i = 0; i < Texts.SetupNames.Length; i++)
            {
                var value = (SetupValue)i;
                (float least, float most) = TruckSetup.Limits(value);
                RectTransform line = page.SlideOf(value).Rect;
                var got = new List<float>();
                yield return Reach(page.List, line);
                yield return Touch(line, 0.002f);
                got.Add(setup.Get(value));
                yield return Touch(line, 0.998f);
                got.Add(setup.Get(value));
                yield return Drag(At(line, 0.9f), At(line, -0.4f, 0.6f)); // beyond the end
                got.Add(setup.Get(value));
                yield return Drag(At(line, 0.1f), At(line, 1.5f, 0.4f));
                got.Add(setup.Get(value));
                yield return Touch(line, 0.5f);
                got.Add(setup.Get(value));
                bool ok = Near(got[0], least) && Near(got[1], most) && Near(got[2], least) && Near(got[3], most) && Mathf.Abs(got[4] - (least + most) * 0.5f) < (most - least) * 0.06f;
                if (!ok) wrong.Add($"{value}: {string.Join(", ", got)} for {least} to {most}");
            }
            bool own = page.State == Say.With(Texts.YourOwn, SuspensionPreset.All[0].Name) && SuspensionPreset.All.All(p => !Button(p.Name).Lit);
            Report("each setting goes from its least to its most and not beyond, touched or taken along", wrong.Count == 0 && own, wrong.Count == 0 ? page.State : string.Join("; ", wrong));
            setup.Turn(SetupValue.Pressure, float.NaN);
            setup.Turn(SetupValue.Springs, 99f);
            Report("the command itself keeps the limits", !float.IsNaN(truck.tyre.Pressure) && truck.suspension.Frequency == SetupLimits.MostFrequency, $"{truck.tyre.Pressure}, {truck.suspension.Frequency}");

            yield return Tap("Mud");
            float settles = Mathx.Gravity / Mathf.Pow(2f * Mathf.PI * truck.suspension.Frequency, 2f) * truck.GetComponent<Rigidbody>().mass / truck.designMass;
            Report("the notes give the simulation's own values", page.NoteOf(SetupValue.Pressure).Contains("35 %") && page.NoteOf(SetupValue.Springs).Contains(Say.Centimetres(settles)), $"{page.NoteOf(SetupValue.Pressure)}; {page.NoteOf(SetupValue.Springs)}");

            yield return Scroll(page.List, 0f);
            float before = setup.Get(SetupValue.Travel), at = page.List.At;
            Vector2 on = At(page.SlideOf(SetupValue.Travel).Rect, 0.8f);
            yield return Drag(on, on + new Vector2(12f, 100f) * _screens.Area.Scale);
            Report("a finger that goes up over a slider moves the list and not the truck", setup.Get(SetupValue.Travel) == before && page.List.At > at + 20f, $"{at:0} to {page.List.At:0} of {page.List.Most:0} points");

            yield return Reach(page.List, page.LogSlide.Rect);
            yield return Touch(page.LogSlide.Rect, 0.002f);
            bool none = setup.Logs == 0 && truck.load == 0f;
            yield return Touch(page.LogSlide.Rect, 0.998f);
            Report("the logs go on and off", none && setup.Logs == setup.logs.Length && truck.load == setup.logs.Length * setup.logMass, $"{setup.Logs} logs, {truck.load:0} kg");
            yield return Touch(page.LogSlide.Rect, 0.002f);

            bool open = closings == 0;
            yield return Tap("Back");
            Report("back leads to the pause, and asks once for a save", _screens.Now == Shown.Pause && open && closings == 1 && !setup.Open, $"{_screens.Now}, closed {closings}");
            yield return Tap(Texts.DriveOn);
            Work.Resume(All[2], true, 1f, 0f, 0);
            setup.Toggle(); // the key while driving
            yield return null;
            yield return null;
            string says = Says(page);
            Report("with a job's cargo the logs are left alone, and the page says what is on the bed", _screens.Now == Shown.Setup && Time.timeScale == 0f && !page.LogSlide.gameObject.activeInHierarchy && says.Contains(Say.Load(All[2].Cargo)) && !says.Contains(Texts.Logs), $"{_screens.Now}");
            yield return Tap("Back");
            Report("opened while driving it leads back to the truck", _screens.Now == Shown.Driving && Time.timeScale == 1f, $"{_screens.Now}");
            setup.Closed -= Closed;
            Work.GiveUp();
            setup.Use(SuspensionPreset.All[0]);
        }

        private static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.0005f;

        /// <summary>Open pages on which nothing happens ask for no memory. Counted for exactly what they do in a frame, so this holds in the editor too.</summary>
        private IEnumerator AtRest()
        {
            Action Of(string name) => (Action)Delegate.CreateDelegate(typeof(Action), _screens, typeof(Screens).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
            Action update = Of("Update"), late = Of("LateUpdate");
            Recorder counter = Recorder.Get("GC.Alloc");
            int Count(Action what)
            {
                counter.enabled = false;
                counter.FilterToCurrentThread();
                counter.enabled = true;
                for (int i = 0; i < 40; i++) what();
                counter.enabled = false;
                counter.CollectFromAllThreads();
                return counter.sampleBlockCount;
            }
            object kept = null;
            int seen = Count(() => kept = new byte[64]), all = 0;
            var found = new List<string>();
            foreach (string page in new[] { "jobs", "routes", "setup", "receipt" })
            {
                if (page == "jobs") { _screens.map.Jobs = true; _screens.map.Toggle(); }
                else if (page == "routes") yield return Tap(Texts.Routes);
                else yield return Tap("Back");
                if (page == "setup") _screens.setup.Toggle();
                if (page == "receipt") { Work.Take(All[4]); yield return Unload(All[4], 0.9f, 10f, 0); }
                for (int i = 0; i < 4; i++) yield return null;
                int n = Count(update) + Count(late);
                all += n;
                found.Add($"{page} {n} ({_screens.Now})");
            }
            Report("the open pages at rest ask for no memory", seen >= 40 && all == 0 && kept != null && _screens.Now == Shown.Receipt, $"times in 40 frames: {string.Join(", ", found)}; of 40 made on purpose it finds {seen}");
            yield return Tap(Texts.DriveOn);
        }

        /// <summary>The page that is open now, in every shape and with normal and largest text.</summary>
        private IEnumerator EachShape(string what, ScrollList below = null)
        {
            foreach ((int w, int h, int edge) in Sizes)
            {
                yield return Use(w, h, edge);
                for (int text = 0; text < 3; text += 2)
                {
                    Options.Set(Option.TextSize, text);
                    yield return Settled();
                    if (below != null) below.MoveTo(1e6f);
                    Judge($"{what} {w}x{h}, text {text}", false);
                }
            }
            Options.Set(Option.TextSize, 0);
            yield return Use(_width, _height, _edge);
        }

        /// <summary>The new pages in every shape, with the longest texts there are.</summary>
        private IEnumerator PageShapes()
        {
            int before = _wrong.Count;
            _looked = 0;
            const int longest = 6; // of the jobs
            Job job = All[longest];
            ScrollList settings = _screens.SetupPage.List;
            Work.SetProgress(12840, 12, id => 640);
            Work.GiveUp();
            Stand(0f, 30f);
            yield return Drive(0.4f, 4f);
            _screens.map.Jobs = true;
            _screens.map.Toggle();
            foreach (int i in new[] { 0, longest, 7 }) { yield return Pick(Map.List, All[i].Name); yield return EachShape("job " + i); }
            yield return Tap(Texts.Routes);
            for (int i = 0; i < 4; i++) { yield return Pick(Map.List, _screens.map.land.Routes[i].Name); yield return EachShape("route " + i); }
            yield return Tap("Back");

            Work.Take(job);
            Work.Resume(job, true, 0.94f, 61f, 1);
            yield return Drive(0.7f, 4f);
            _screens.map.OpenJobs();
            yield return EachShape("job under way");
            yield return Tap(Texts.GiveUp);
            yield return EachShape("question");
            yield return Tap(Texts.KeepJob);
            yield return Pick(Map.List, All[0].Name);
            yield return EachShape("closed job");
            yield return Tap(Texts.Routes);
            yield return EachShape("closed route");
            yield return Tap("Back");
            _screens.setup.Toggle();
            yield return EachShape("setup with cargo");
            yield return EachShape("setup with cargo, below", settings);
            yield return Tap("Back");

            // Paid with every row there can be, and lost.
            yield return Unload(job, 0.94f, 61f, 1);
            if (_screens.Now != Shown.Receipt) Wrong("no receipt");
            yield return EachShape("receipt");
            yield return Tap(Texts.DriveOn);
            _screens.setup.Toggle();
            yield return EachShape("setup");
            yield return EachShape("setup, below", settings);
            yield return Tap("Back");
            Work.Take(job);
            Work.Resume(job, true, 0.94f, 61f, 1);
            yield return Drive(0.2f, 4f);
            Break();
            yield return Drive(6f, 4f);
            if (_screens.Now != Shown.Receipt) Wrong("no receipt for lost cargo");
            yield return EachShape("cargo lost");
            yield return Tap(Texts.DriveOn);
            Report("on the new pages nothing overlaps, is cut off or lies outside the safe area", _wrong.Count == before && _looked == 17 * Sizes.Length * 2, $"{_looked} pages on {Sizes.Length} screens, {_wrong.Count - before} wrong: {string.Join("; ", _wrong.Skip(before).Take(12))}");
        }
    }
}
#endif
