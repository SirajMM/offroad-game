using System;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The map with the jobs to take and the routes to drive beside it. What is chosen in the list is shown on the map, and the other way
    /// round. It hands in the same commands as the lists of the prototype and says why one cannot be given now.
    /// </summary>
    public class MapPage : Page
    {
        private const float Between = 6f; // points from card to card

        private readonly RouteMap _map;
        private readonly DeliveryRun _run;
        private readonly RouteGuide _guide;
        private readonly MapView _view;
        private readonly Image _edge, _arrow, _mark, _rule;
        private readonly Press _back, _jobsTab, _routesTab;
        private readonly TMP_Text _jobsWord, _routesWord, _money, _facts, _more;
        private readonly ScrollList _jobList, _routeList;
        private readonly MapCard[] _jobCards, _routeCards;
        private readonly WordButton _take, _giveUp, _go, _choose;
        private readonly AskPanel _ask;
        private bool _jobs = true, _filled;
        private int _job = -1, _route = -1;
        private Stage _stage;

        /// <summary>The page is to be closed.</summary>
        public event Action Back;
        /// <summary>The truck has something to do now: a job was taken, or it stands at the start of a route.</summary>
        public event Action Drive;
        /// <summary>Something the player should know on the way.</summary>
        public event Action<string> Tell;

        public MapPage(ScreenArea screen, RouteMap map, DeliveryRun run, RouteGuide guide) : base(screen, "Map", 30)
        {
            _map = map;
            _run = run;
            _guide = guide;
            Image ground = Ui.Draw(Whole, Shape.Fill, Look.Ground, "Ground");
            ground.raycastTarget = true;
            _view = new MapView(Inside, map, run);
            _view.PlaceTouched += PlaceTouched;
            _view.RoadTouched += RoadTouched;

            _edge = Ui.Draw(Inside, Shape.Fill, Look.Border, "Edge");
            _back = Press.Make(Inside, "Back", PressLook.Plate);
            _arrow = Ui.Draw(_back.transform, Shape.Back, Look.Text);
            _back.Marks(_arrow);
            _back.Pressed += () => Back?.Invoke();
            _jobsTab = Tab(Texts.Jobs, true, out _jobsWord);
            _routesTab = Tab(Texts.Routes, false, out _routesWord);
            _mark = Ui.Draw(Inside, Shape.Fill, Look.Signal, "Mark");
            _money = Ui.Head(Inside, "", 18f, Look.Text, TextAlignmentOptions.CaplineRight);
            _money.characterSpacing = 2f;

            _jobList = new ScrollList(Inside, "Job list");
            _jobCards = new MapCard[run.jobs.All.Length];
            for (int i = 0; i < _jobCards.Length; i++)
            {
                int job = i;
                _jobCards[i] = new MapCard(_jobList.Inside, run.jobs.All[i].Name, -1);
                _jobCards[i].Press.Pressed += () => ChooseJob(job);
            }
            _routeList = new ScrollList(Inside, "Route list");
            _routeCards = new MapCard[map.land.Routes.Length];
            for (int i = 0; i < _routeCards.Length; i++)
            {
                int route = i;
                _routeCards[i] = new MapCard(_routeList.Inside, map.land.Routes[i].Name, i);
                _routeCards[i].Press.Pressed += () => ChooseRoute(route);
            }

            _rule = Ui.Draw(Inside, Shape.Fill, Look.Border, "Rule");
            _facts = Ui.Write(Inside, "", Look.Body, Look.Text, TextAlignmentOptions.TopLeft);
            _more = Ui.Write(Inside, "", Look.Small, Look.Quiet, TextAlignmentOptions.TopLeft);
            _facts.textWrappingMode = _more.textWrappingMode = TextWrappingModes.Normal;
            _take = new WordButton(Inside, Texts.TakeJob, PressLook.Main);
            _take.Press.Pressed += Take;
            _giveUp = new WordButton(Inside, Texts.GiveUp, PressLook.Plate);
            _giveUp.Press.Pressed += AskToGiveUp;
            _choose = new WordButton(Inside, Texts.Choose, PressLook.Plate);
            _choose.Press.Pressed += Follow;
            _go = new WordButton(Inside, Texts.GoToStart, PressLook.Main);
            _go.Press.Pressed += GoToStart;

            _ask = new AskPanel(Inside, Texts.GiveUpTitle, Texts.KeepJob, Texts.GiveUpNow);
            _ask.Yes += GiveUp;
        }

        private Press Tab(string name, bool jobs, out TMP_Text word)
        {
            Press tab = Press.Make(Inside, name, PressLook.Calm);
            word = Ui.Head(tab.transform, name, Look.Word, Look.Text, TextAlignmentOptions.Capline);
            tab.Marks(word);
            tab.Pressed += () => Turn(jobs);
            return tab;
        }

        // For the tests.
        public MapView View => _view;
        public ScrollList List => _jobs ? _jobList : _routeList;
        public bool Jobs => _jobs;
        /// <summary>The one that is shown: a job or a route, by its number.</summary>
        public int Chosen => _jobs ? _job : _route;
        public string Facts => _facts.text + "\n" + _more.text;

        /// <summary>It waits for an answer before a job is given up.</summary>
        public bool Asks => _ask.Open;
        /// <summary>The answer of the back button: nothing is given up.</summary>
        public void Keep() => _ask.Close();

        /// <summary>The page was opened: it begins with what is under way.</summary>
        public void Begin()
        {
            _filled = false;
            _ask.Close();
            Job now = _run.Delivery.Job;
            if (now != null) _job = Array.IndexOf(_run.jobs.All, now);
            else if (_job < 0) _job = 0;
            if (_guide.Progress.Chosen >= 0) _route = _guide.Progress.Chosen;
            else if (_route < 0) _route = Mathf.Max(0, _guide.Progress.On);
        }

        protected override void Fill()
        {
            _view.Fill();
            _stage = _run.Delivery.Stage;
            Delivery now = _run.Delivery;
            _money.text = Say.Money(now.Money);
            bool closed = Closed;
            for (int i = 0; i < _jobCards.Length; i++)
            {
                Job job = _run.jobs.All[i];
                bool mine = job == now.Job;
                int best = _run.Best(i);
                _jobCards[i].Fill(Say.With(Texts.FromTo, job.From.Name, job.To.Name), Say.Money(job.Pay), mine ? Texts.UnderWay : best > 0 ? Say.With(Texts.Best, Say.Money(best)) : "", mine, closed && !mine);
            }
            RouteProgress way = _guide.Progress;
            for (int i = 0; i < _routeCards.Length; i++)
            {
                Route route = _map.land.Routes[i];
                bool mine = i == way.Chosen;
                _routeCards[i].Fill(Say.With(Texts.RouteShort, Say.Metres(route.Length), Say.Percent(route.SteepestGrade())), "", mine ? way.Finished ? Texts.Finished : Texts.Chosen : "", mine, false);
            }
            _jobs = _map.Jobs;
            _filled = true;
            Turned();
        }

        protected override void Tick()
        {
            // By a key: the letter for jobs turns to them, and the one for loading works here as well.
            if (_jobs != _map.Jobs || _stage != _run.Delivery.Stage) Fill();
        }

        /// <summary>Another job cannot be taken: something is on the bed, or just being put there.</summary>
        private bool Closed => _run.Delivery.HasCargo || _run.Delivery.Stage == Stage.Loading;

        private void Turn(bool jobs)
        {
            _map.Jobs = jobs;
            _jobs = jobs;
            Turned();
        }

        private void ChooseJob(int job)
        {
            _job = job;
            Turned();
        }

        private void ChooseRoute(int route)
        {
            _route = route;
            Turned();
        }

        /// <summary>A job from or to this place; touched again, the next one.</summary>
        private void PlaceTouched(Stop stop)
        {
            if (_jobs) Next(job => job.From == stop || job.To == stop);
            else if (stop.Route >= 0) ChooseRoute(stop.Route);
        }

        private void RoadTouched(int road)
        {
            if (_jobs) Next(job => job.From.Route == road || job.To.Route == road);
            else ChooseRoute(road);
        }

        private void Next(Predicate<Job> fits)
        {
            Job[] all = _run.jobs.All;
            for (int i = 1; i <= all.Length; i++)
            {
                int job = (_job + i) % all.Length;
                if (!fits(all[job])) continue;
                ChooseJob(job);
                return;
            }
        }

        /// <summary>Shows what is chosen: in the list, on the map and in the lines below.</summary>
        private void Turned()
        {
            _jobsTab.Lit = _jobs;
            _routesTab.Lit = !_jobs;
            _jobList.View.gameObject.SetActive(_jobs);
            _routeList.View.gameObject.SetActive(!_jobs);
            for (int i = 0; i < _jobCards.Length; i++) _jobCards[i].Press.Lit = i == _job;
            for (int i = 0; i < _routeCards.Length; i++) _routeCards[i].Press.Lit = i == _route;
            Delivery now = _run.Delivery;
            _take.Shown = _jobs && _run.jobs.All[_job] != now.Job;
            _giveUp.Shown = _jobs && _run.jobs.All[_job] == now.Job;
            _go.Shown = _choose.Shown = !_jobs;
            if (_jobs) ShowJob(_run.jobs.All[_job], now);
            else ShowRoute(_map.land.Routes[_route]);
            Arrange();
        }

        private void ShowJob(Job job, Delivery now)
        {
            _view.Choose(job.From, job.To, -1);
            _facts.text = Say.Load(job.Cargo);
            int best = _run.Best(_job);
            string line = Say.With(Texts.JobLine, Say.Metres(job.Distance), Say.Money(job.Bonus), Say.Time(job.Par));
            bool closed = Closed && job != now.Job;
            _more.text = line + "\n" + (closed ? Say.With(Texts.CarryingJob, now.Job.Cargo.Name) : best > 0 ? Say.With(Texts.BestLine, Say.Money(best)) : Texts.NeverDriven);
            Towing against = _run.Hinders(job); // on trial
            bool up = _run.TrailerForJobs && job.From.Route >= 0 && !_map.land.Routes[job.From.Route].UpWithTrailer;
            if (against != Towing.Can || up) _more.text += "\n" + (against == Towing.TooSteep ? Texts.SteepForTrailer : against == Towing.TooHeavy ? Texts.HeavyForTrailer : Texts.SoftForTrailer);
            _take.Close(closed ? Texts.UnloadFirst : null);
        }

        private void ShowRoute(Route route)
        {
            _view.Choose(null, null, _route);
            RouteProgress way = _guide.Progress;
            bool mine = _route == way.Chosen, carrying = _run.Delivery.HasCargo;
            _facts.text = Say.With(Texts.RouteLine, Say.Metres(route.Length), route.Width, Say.Percent(route.SteepestGrade()), Say.Metres(route.HighestPoint()));
            string progress = !mine ? Texts.RouteNew : way.Finished ? Texts.RouteDone : way.Driven > 0f ? Say.With(Texts.RouteDriven, Say.Metres(way.Driven), Say.Metres(route.Length)) : Texts.RouteChosen;
            _more.text = route.Note + "\n" + (!carrying ? progress : _run.LeftBehind ? Texts.HookFirst : Texts.CarryingRoute);
            _go.Close(carrying ? Texts.UnloadFirst : null);
            _choose.Say(mine ? Texts.IsChosen : Texts.Choose);
        }

        // Commands. Whether they may be given now is decided where they arrive; here only what came of them is looked at.

        private void Take()
        {
            Job job = _run.jobs.All[_job];
            bool logs = _run.bed.setup.Logs > 0;
            _run.Take(job);
            if (_run.Delivery.Job != job) { Fill(); return; }
            Drive?.Invoke();
            if (logs) Tell?.Invoke(Say.With(Texts.LogsLeft, job.From.Name)); // else logs vanish, and at the camp the same ones seem to be loaded again
        }

        private void AskToGiveUp()
        {
            Delivery now = _run.Delivery;
            if (now.Job == null) { Fill(); return; }
            _ask.Ask((now.HasCargo ? Say.With(Texts.GiveUpCargo, Say.Load(now.Job.Cargo)) : Texts.GiveUpEmpty) + " " + Texts.TakeAgain);
            Arrange();
        }

        private void GiveUp()
        {
            _run.GiveUp();
            Fill();
        }

        private void GoToStart()
        {
            if (_guide.GoTo(_route)) Drive?.Invoke();
            else Fill(); // refused: cargo came on board meanwhile
        }

        private void Follow()
        {
            if (_guide.Progress.Chosen != _route) _guide.Progress.Choose(_route); // else what was driven would be forgotten
            Fill();
        }

        public override void Arrange()
        {
            float text = Options.TextScale, width = Area.Size.x, high = Area.Size.y, edge = Area.IsTablet ? 24f : 16f;
            Vector4 beyond = Area.Beyond;
            float panel = Mathf.Clamp(width * (Area.IsTablet ? 0.42f : 0.5f), 330f, 420f * Mathf.Lerp(1f, text, 0.7f)), x = width - panel, inside = panel - edge * 2f, y = edge, words = Mathf.Min(text, 1.15f);
            _view.Arrange(new Rect(0f, 0f, x, high), beyond.x, beyond.y, 0f, beyond.w, text);
            Ui.At(_edge, x, -beyond.y, 1f, high + beyond.y + beyond.w);

            _money.fontSize = 18f * words;
            float left = x + edge, money = _money.GetPreferredValues(_money.text).x + 4f, tab = Mathf.Min(88f * words, (inside - 62f - money - 8f) * 0.5f);
            Ui.At(_back.Rect, left, y, 48f, 48f);
            Ui.At(_arrow, 12f, 12f, 24f, 24f);
            Ui.At(_jobsTab.Rect, left + 58f, y, tab, 48f);
            Ui.At(_routesTab.Rect, left + 58f + tab + 4f, y, tab, 48f);
            foreach (TMP_Text word in new[] { _jobsWord, _routesWord }) { word.fontSize = Look.Word * words; Ui.At(word, 0f, 0f, tab, 48f); }
            Ui.At(_mark, left + 58f + (_jobs ? 0f : tab + 4f), y + 45f, tab, 3f);
            Ui.At(_money, left + inside - money, y, money, 48f);
            y += 48f + 12f;

            // Below: what is chosen, and what to do with it. The list gets the room between.
            float button = WordButton.Wide(text), gap = 8f, room = inside - button - 14f;
            bool beside = _jobs && !Area.IsTablet && room >= 200f * text;
            if (!beside) room = inside;
            _facts.fontSize = Look.Body * text;
            _more.fontSize = Look.Small * text;
            float facts = _filled ? _facts.GetPreferredValues(_facts.text, room, 0f).y : 0f, more = _filled ? _more.GetPreferredValues(_more.text, room, 0f).y : 0f, both = facts + 3f + more;
            float footer = beside ? Mathf.Max(both, 50f) : both + 10f + 50f, bottom = high - (Area.IsTablet ? edge : 12f), top = bottom - footer;
            Ui.At(_rule, left, top - 10f, inside, 1f);
            Ui.At(_facts, left, top + (beside ? (footer - both) * 0.5f : 0f), room, facts);
            Ui.At(_more, left, top + (beside ? (footer - both) * 0.5f : 0f) + facts + 3f, room, more);
            float down = beside ? top + (footer - 50f) * 0.5f : bottom - 50f, at = beside ? left + inside - button : left, wide = beside ? button : inside, half = (inside - gap) * 0.5f;
            _take.Arrange(at, down, wide, 50f, text);
            _giveUp.Arrange(at, down, wide, 50f, text);
            _choose.Arrange(left, down, half, 50f, text);
            _go.Arrange(left + half + gap, down, half, 50f, text);

            Cards(_jobList, _jobCards, left, y, inside, top - 10f - y, text);
            Cards(_routeList, _routeCards, left, y, inside, top - 10f - y, text);
            if (_filled)
            {
                float one = MapCard.High(text) + Between;
                if (_job >= 0) _jobList.Bring(_job * one, one);
                if (_route >= 0) _routeList.Bring(_route * one, one);
            }
            _ask.Arrange(Area.Size, beyond, text);
        }

        private static void Cards(ScrollList list, MapCard[] cards, float x, float y, float width, float height, float text)
        {
            float all = 0f, one = MapCard.High(text) + Between;
            bool bar = cards.Length * one > height;
            foreach (MapCard card in cards) all = card.Arrange(all, bar ? width - ScrollList.Side : width, text) + Between;
            list.Arrange(x, y, width, height, all);
        }
    }
}
