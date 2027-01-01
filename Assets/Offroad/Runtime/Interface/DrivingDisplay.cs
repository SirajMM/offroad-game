using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// Everything on the screen while driving, and where it goes. The middle belongs to the truck. Buttons keep their size on every
    /// screen; when it is narrow, the strip at the bottom gives way.
    /// </summary>
    public class DrivingDisplay
    {
        private readonly ScreenArea _screen;
        private readonly TruckInput _input;
        private readonly TruckController _truck;
        private readonly DeliveryRun _run;
        private readonly Winch _winch;
        private readonly Canvas _canvas, _marksCanvas;
        private readonly RectTransform _inside;
        private readonly DrivingControls _controls;
        private readonly Dash _dash;
        private readonly JobCard _job;
        private readonly SmallMap _map;
        private readonly WinchPanel _cable;
        private readonly WorldMarks _marks;
        private readonly RoundButton _allWheel, _lock, _mode, _park, _recover, _trailer, _up, _down;
        private readonly HoldPress _putBack;
        private readonly Image _held;
        private readonly Press _pause, _load;
        private readonly TMP_Text _loadWord;
        private readonly RectTransform[] _groups = new RectTransform[MovedButtons.Groups];
        private readonly System.Collections.Generic.List<Taken> _taken = new System.Collections.Generic.List<Taken>();
        private float _text = 1f;
        private bool _open;
        private readonly WhatMatters _calm;
        private readonly Fader _waysOut;
        private bool _wasCalm;
        private int _shownLoad = -1, _shownOffer = -1;

        public event System.Action Pause, Map, Jobs;
        /// <summary>Something the player should know.</summary>
        public event System.Action<string> Tell;

        public DrivingDisplay(ScreenArea screen, TruckInput input, RouteMap map, RouteGuide guide)
        {
            _screen = screen;
            _input = input;
            _truck = input.truck;
            _run = input.run;
            _winch = input.winch;
            _marksCanvas = screen.Add("Marks", 5, out RectTransform marks);
            _marks = new WorldMarks(screen, _run, _winch, marks);
            _canvas = screen.Add("Driving", 10, out _inside);
            RectTransform still = Ui.Child("Still", _inside), moving = Ui.Apart("Moving", _inside);

            for (int i = 0; i < _groups.Length; i++) _groups[i] = Ui.Child(((ButtonGroup)i).ToString(), still); // what is moved is moved as a whole
            Transform switches = _groups[(int)ButtonGroup.Switches], cable = _groups[(int)ButtonGroup.Winch];
            _controls = new DrivingControls(screen, _groups[(int)ButtonGroup.Steering], _groups[(int)ButtonGroup.Pedals]);
            _dash = new Dash(_truck, still, moving);
            _job = new JobCard(_run, guide, still, moving);
            _map = new SmallMap(_truck, map, _run, still, moving);
            _calm = new WhatMatters(_truck);
            RectTransform ways = Ui.Child("Ways out", cable); // what one uses standing
            _cable = new WinchPanel(_winch, cable, ways);
            _controls.AddCable(_cable.PullIn, _cable.LetOut);

            _allWheel = new RoundButton(switches, Shape.Axles, Texts.AllWheel, Look.Good);
            _lock = new RoundButton(switches, Shape.Lock, Texts.DiffLock, Look.Signal);
            _mode = new RoundButton(switches, Shape.Gear, Texts.Auto, Look.Signal);
            _park = new RoundButton(switches, Shape.Park, Texts.ParkBrake, Look.Signal);
            _up = new RoundButton(switches, Shape.Right, Texts.GearUp, Look.Signal, 90f);
            _down = new RoundButton(switches, Shape.Right, Texts.GearDown, Look.Signal, -90f);
            _recover = new RoundButton(ways, Shape.Upright, Texts.Recover, Look.Signal);
            _trailer = new RoundButton(ways, Shape.HookUp, Texts.HookUp, Look.Good) { Shown = false };
            _held = Ui.Draw(_recover.Press.transform, Shape.Ring, Look.Signal, "Held");
            _held.fillMethod = Image.FillMethod.Radial360;
            _held.fillOrigin = (int)Image.Origin360.Top;
            _waysOut = new Fader(ways);
            _putBack = HoldPress.Make(_recover.Press.Face, _held, 0.6f);

            _pause = Press.Make(still, "Pause", PressLook.Plate);
            Image sign = Ui.Draw(_pause.transform, Shape.Pause, Look.Text);
            Ui.At(sign, 14f, 14f, 20f, 20f);
            _pause.Marks(sign);
            _load = Press.Make(still, "Load", PressLook.Main);
            _loadWord = Ui.Head(_load.transform, Texts.Load, Look.Word, Look.OnSignal, TextAlignmentOptions.Capline);
            _load.Marks(_loadWord);
            _load.gameObject.SetActive(false);

            _pause.Pressed += () => Pause?.Invoke();
            _job.Press.Pressed += () => Jobs?.Invoke();
            _map.Press.Pressed += () => Map?.Invoke();
            _load.Pressed += _run.Handle;
            _allWheel.Press.Pressed += _input.SwitchAllWheel;
            _lock.Press.Pressed += _input.SwitchLock;
            _mode.Press.Pressed += _input.NextMode;
            _up.Press.Pressed += () => _input.Shift(1);
            _down.Press.Pressed += () => _input.Shift(-1);
            _park.Press.Pressed += _input.SwitchParkBrake;
            _cable.Stowed.Press.Pressed += Choose;
            _cable.Unhook.Pressed += _winch.Unhook;
            _putBack.Pressed += _input.Recover;
            _trailer.Press.Pressed += () => _input.trailer?.Press();
            _putBack.TooShort += () => Tell?.Invoke(Texts.HoldToRecover);

            foreach (RectTransform other in new[] { _pause.Rect, _job.Reach, _map.Press.Rect, _load.Rect, _allWheel.Press.Rect, _lock.Press.Rect, _mode.Press.Rect, _park.Press.Rect, _up.Press.Rect, _down.Press.Rect,
                _recover.Press.Rect, _trailer.Press.Rect, _cable.Stowed.Press.Rect, _cable.Rect, _dash.Plate, _dash.WheelPlate }) _controls.Keep(other);
            for (int i = 0; i < _marks.HookButtons; i++) _controls.Keep(_marks.HookButton(i).Rect);
        }

        public DrivingControls Controls => _controls;
        /// <summary>Where a notice may stand, and the right end of the line for the frame rate, points.</summary>
        public Rect NoticeRoom { get; private set; }
        public Vector2 RateAt { get; private set; }

        // For the tests.
        public Dash Dash => _dash;
        public WorldMarks Marks => _marks;
        public WinchPanel Cable => _cable;
        public SmallMap SmallMap => _map;
        public JobCard Job => _job;
        /// <summary>LOAD or UNLOAD is there.</summary>
        public bool Loads { get; private set; }
        public WhatMatters Calm => _calm;

        /// <summary>Everything is there, whatever matters now: its places are being chosen.</summary>
        public bool Whole;
        /// <summary>The camera while it sits in the cab, else null.</summary>
        public Transform InCab;

        /// <summary>Shown or not. Hidden costs nothing.</summary>
        public bool Open
        {
            get => _open;
            set
            {
                if (!value) LetGo();
                _open = value;
                _canvas.gameObject.SetActive(value);
                _marksCanvas.gameObject.SetActive(value);
            }
        }


        /// <summary>How far each group is moved from its usual place, points right and down.</summary>
        public readonly Vector2[] Moves = new Vector2[MovedButtons.Groups];
        /// <summary>Nothing is hidden where the groups are now.</summary>
        public bool Free => MovedButtons.Free(_taken, _screen.Size, Moves);

        /// <summary>The usual place of LOAD, above the strip: no group can be put there, with either display.</summary>
        public Rect AlwaysFree { get; private set; }

        /// <summary>Puts the groups where <see cref="Moves"/> says.</summary>
        public void Place()
        {
            for (int i = 0; i < _groups.Length; i++) _groups[i].anchoredPosition = new Vector2(Moves[i].x, -Moves[i].y);
        }

        /// <summary>All of a group where it is now, points from the top left.</summary>
        public Rect Bounds(int group)
        {
            Rect all = Usual(group);
            all.position += Moves[group];
            return all;
        }

        private Rect Usual(int group)
        {
            Rect all = default;
            bool first = true;
            foreach (Taken one in _taken)
            {
                if (one.Group != group) continue;
                all = first ? one.Place : Rect.MinMaxRect(Mathf.Min(all.xMin, one.Place.xMin), Mathf.Min(all.yMin, one.Place.yMin), Mathf.Max(all.xMax, one.Place.xMax), Mathf.Max(all.yMax, one.Place.yMax));
                first = false;
            }
            return all;
        }

        private bool AtRight(int group) => Usual(group).center.x > _screen.Size.x * 0.5f;

        /// <summary>Keeps the places as they are now.</summary>
        public void Keep()
        {
            var shifts = new Vector2[MovedButtons.Groups];
            for (int i = 0; i < shifts.Length; i++) shifts[i] = MovedButtons.Turn(Moves[i], AtRight(i));
            MovedButtons.Store(_screen.IsTablet, shifts);
        }

        private void Take(ButtonGroup group, float x, float y, float wide, float high) => _taken.Add(new Taken { Group = (int)group, Place = new Rect(x, y, wide, high) });
        private void Stays(RectTransform t) => _taken.Add(new Taken { Group = Taken.Fixed, Place = Lies(t) });
        private static Rect Lies(RectTransform t) => new Rect(t.anchoredPosition.x, -t.anchoredPosition.y, t.sizeDelta.x, t.sizeDelta.y);

        public void LetGo()
        {
            _controls.LetGo();
            _marks.Choosing = false;
        }

        /// <summary>The calm display: only what matters now. Switched off, all is there again at once.</summary>
        private void Soften(bool calm)
        {
            float seconds = calm ? Time.unscaledDeltaTime : 1f;
            _wasCalm = calm;
            _calm.See(Time.deltaTime, InCab);
            if (calm && _calm.Broken > 0f != _dash.Harmed)
            {
                _dash.Harmed = !_dash.Harmed;
                Arrange();
            }
            bool all = !calm || Whole, usual = Options.Get(Option.TextSize) == 0; // who needs larger letters needs the words, and cannot read the dials
            _waysOut.Show(all || !_calm.Rolling || _putBack.Area.Held || _marks.Choosing, seconds);
            _dash.Soft(Whole || !Loads && (all || !_calm.Dials || !usual || Options.Is(Option.Miles) || _calm.Broken > 0f), all || _calm.Trouble, _calm.Broken, seconds);
            bool words = all || !usual || !_calm.Rolling;
            _allWheel.Worded(words || _allWheel.Press.Lit, seconds);
            _lock.Worded(words || _lock.Press.Lit, seconds);
            _park.Worded(words || _park.Press.Lit, seconds);
            _mode.Worded(words || _mode.Press.Lit, seconds);
            _controls.Drive.Worded(words, seconds);
            _controls.Brake.Worded(words, seconds);
            if (!_input.ByHand) return;
            _up.Worded(words, seconds);
            _down.Worded(words, seconds);
        }

        private void Choose()
        {
            if (_marks.Choosing) { _marks.Choosing = false; return; }
            _winch.Search();
            _marks.Choosing = true;
            if (!_marks.Choosing) Tell?.Invoke(Texts.NothingToHook);
        }

        public void Arrange()
        {
            Vector2 page = _screen.Size;
            float text = _text = Options.TextScale, size = Options.ControlScale, width = page.x, high = page.y;
            float edge = _screen.IsTablet ? 30f : 20f, bottom = high - edge * 0.7f;
            bool mirrored = Options.Is(Option.LeftHanded);
            float X(float x, float wide) => mirrored ? width - x - wide : x; // steering side first

            // Never so large that the strip has no room between them.
            float need = _dash.Least(text) + 24f;
            const float wheel = 200f, brake = 100f, drive = 96f, gap = 12f, level = 7f;
            size = Mathf.Clamp(size, 0.92f, Mathf.Max(0.92f, (width - edge * 2f - level * 1.5f - gap - need) / (wheel + brake + drive)));

            // Pedals and switches share one side, below the map or, for the left hand, below the pause button. Neither may push the other out.
            float topEdge = edge * 0.7f, under = topEdge + (_screen.IsTablet ? 180f : mirrored ? 56f : 66f), word = RoundButton.High(0f, text);
            float driveWide = drive * size, driveHigh = Mathf.Min(152f * size, bottom - under - 20f - (48f + word) * 2f), brakeWide = brake * size, brakeHigh = Mathf.Min(112f, driveHigh * 0.74f / size) * size;
            float round = Mathf.Clamp((bottom - driveHigh - 20f - under) * 0.5f - word, 48f, Look.Round * size), roundHigh = round + word;
            float driveX = width - edge - driveWide - level, brakeX = driveX - gap - brakeWide - level * 0.5f, steer = 104f * size;
            var by = (SteerBy)Options.Get(Option.SteerBySlider);
            _controls.Drive.Arrange(X(driveX, driveWide), bottom - driveHigh, driveWide, driveHigh, text);
            _controls.Brake.Arrange(X(brakeX, brakeWide), bottom - brakeHigh, brakeWide, brakeHigh, text);

            // Switches above the pedals, two by two; the gears beside them, when they are changed by hand.
            bool gears = _input.ByHand;
            float space = 18f, x = width - edge - round * 2f - space, twoWide = round * (gears ? 3f : 2f) + space * (gears ? 2f : 1f);
            float rowTwo = bottom - driveHigh - 12f - roundHigh, rowOne = rowTwo - 8f - roundHigh;
            _allWheel.Arrange(X(x, round), rowOne, round, text);
            _lock.Arrange(X(x + round + space, round), rowOne, round, text);
            _mode.Arrange(X(x, round), rowTwo, round, text);
            _park.Arrange(X(x + round + space, round), rowTwo, round, text);

            _up.Shown = _down.Shown = gears;
            float lower = driveHigh - brakeHigh; // they stand above the brake, which is not as high as the drive pedal
            _up.Arrange(X(x - round - space, round), rowOne + lower, round, text);
            _down.Arrange(X(x - round - space, round), rowTwo + lower, round, text);

            // The strip between steering and pedals, and what it has no room for.
            float left = edge + wheel * size + 12f, right = brakeX - 12f, room = right - left, middle = (left + right) * 0.5f;
            if (Mathf.Abs(width * 0.5f - middle) < (room - (WhatMatters.On ? _dash.Calm(text) : _dash.Usual(text))) * 0.5f) middle = width * 0.5f; // in the middle of the screen where there is room
            Vector2 second = _dash.Second(room, text);
            // The calm strip is short: on a wide screen the wheels stand right beside it, towards the pedals.
            bool next = WhatMatters.On && _dash.Calm(text) * 0.5f + 6f + second.x <= right - middle;
            float wheelsAt = mirrored ? width - middle - _dash.Calm(text) * 0.5f - 6f - second.x : middle + _dash.Calm(text) * 0.5f + 6f;
            if (next) second.x = 0f;
            float cardHigh = JobCard.High(text), mapWide = _screen.IsTablet ? 250f : 138f;
            // The job stands at the top for either hand. Only it steps aside where the switches come up to it.
            float beneath = topEdge + cardHigh + 8f, stepped = beneath <= rowOne ? 58f : gears && beneath <= rowOne + lower ? round * 2f + space + 14f : twoWide + 14f;
            float cardX = edge + (mirrored ? Mathf.Max(58f, stepped) : 58f);
            float Card(float beyond) => Mathf.Min(230f * Mathf.Lerp(1f, text, 0.7f), width - edge - beyond - 12f - cardX);

            bool byJob = false; // the second plate stands beside the job
            if (by == SteerBy.Wheel)
            {
                // Round, and as high as the drive pedal on the other side, in the middle of the room the buttons take. Below the job there has to be room for the winch, and for
                // the second plate too, unless that fits beside the job; the wheel gives way for it, but is never smaller than the field of the buttons is high.
                const float least = 104f;
                float most = bottom - topEdge - cardHigh - WinchPanel.High(text) - 18f, both = most - second.y - 8f;
                steer = Mathf.Min(156f * size, most);
                if (second.x > 0f && steer > both)
                {
                    float until = width - edge - mapWide - 8f;
                    if (TopLine.RateOn) until -= 12f + TopLine.RateWide * text;
                    byJob = cardX + Card(mapWide + 60f * text) + 8f + second.x <= until;
                    if (!byJob && both >= least) steer = both;
                }
                _controls.Steering.Arrange(X(edge, wheel * size) + (wheel * size - steer) * 0.5f, bottom - steer, steer, steer, by);
            }
            else _controls.Steering.Arrange(X(edge, wheel * size), bottom - steer, wheel * size, steer, by);

            // Winch and the way back onto the wheels above the steering.
            bool towing = _input.trailer != null && Options.Is(Option.Trailer); // a third button in this row
            float top = bottom - steer - 10f, cable = Mathf.Max(wheel * size, 190f * text, towing ? round * 3f + 42f : 0f), cableTop = top - WinchPanel.High(text);
            _cable.Stowed.Arrange(X(edge + 2f, round), top - roundHigh, round, text);
            _recover.Arrange(X(edge + 2f + round + 20f, round), top - roundHigh, round, text);
            Ui.At(_held, 0f, 0f, round, round);

            // What the strip has no room for: at the side above the winch if that is free, else right above the strip.
            float sideTop = cableTop - (byJob ? 0f : 8f + second.y);
            float mapHigh = _screen.IsTablet ? 170f : mirrored ? Mathf.Clamp(sideTop - 8f - topEdge, 56f, 96f) : Mathf.Clamp(rowOne - 10f - topEdge, 56f, 96f);
            bool aside = !byJob && second.x > 0f && sideTop >= topEdge + (mirrored ? mapHigh : cardHigh) + 7.5f;
            float card = Card(mirrored && aside && sideTop < topEdge + cardHigh + 4f ? Mathf.Max(second.x, mapWide) : mapWide + 60f * text);
            _dash.Arrange(mirrored ? width - middle : middle, room, bottom, text, next ? new Vector2(wheelsAt, bottom - second.y) : aside ? new Vector2(X(edge, second.x), sideTop) : byJob ? new Vector2(cardX + card + 8f, topEdge) : (Vector2?)null);
            // Where the second plate stands above the strip, the winch goes up as far as it has to.
            RectTransform plate = _dash.WheelPlate;
            bool beside = aside || byJob || second.x <= 0f || (mirrored ? plate.anchoredPosition.x + second.x < width - edge - cable - 6f : plate.anchoredPosition.x > edge + cable + 6f);
            _cable.Arrange(X(edge, cable), beside ? top : Mathf.Min(top, _dash.Top - 8f), cable, text);
            // The same for the third button there, and it leaves the place for loading free.
            float third = edge + 2f + (round + 20f) * 2f, end = third + round + 14f * text, ends = mirrored ? width - middle : middle, thirdTop = top - roundHigh;
            if (!aside && !byJob && second.x > 0f && (mirrored ? plate.anchoredPosition.x + second.x > width - end : plate.anchoredPosition.x < end))
                thirdTop = Mathf.Min(thirdTop, _dash.Top - 8f - roundHigh - (Mathf.Abs(ends - X(third, round) - round * 0.5f) < 90f + round * 0.5f + 14f * text ? 64f : 0f));
            _trailer.Arrange(X(third, round), thirdTop, round, text);
            AlwaysFree = new Rect((mirrored ? width - middle : middle) - 90f, _dash.Top - 10f - 54f, 180f, 54f);
            Ui.At(_load.Rect, AlwaysFree.x, AlwaysFree.y, AlwaysFree.width, AlwaysFree.height);
            // There it covers the rear of the truck, just when one looks how it stands. The truck stands still then, so the calm display gives it the place of the strip.
            Rect strip = Lies(_dash.Plate);
            if (WhatMatters.On) Ui.At(_load.Rect, strip.center.x - 90f, strip.center.y - 27f, 180f, 54f);
            _loadWord.fontSize = Look.Word * Mathf.Min(text, 1.15f);
            Ui.At(_loadWord, 0f, 0f, 180f, 54f);

            Ui.At(_pause.Rect, edge, topEdge, 48f, 48f);
            _map.Arrange(width - edge - mapWide, topEdge, mapWide, mapHigh);
            float cardEnd = _job.Arrange(cardX, topEdge, card, text);

            // What the player is told: beside the job if it can be read there, else below it.
            float thumb = aside ? second.x : 0f; // what the second plate takes at the side of the steering
            float from = cardX + card + (byJob ? second.x + 20f : 12f), to = width - edge - Mathf.Max(mapWide, mirrored ? thumb : twoWide) - 12f;
            RateAt = new Vector2(width - edge - mapWide - 12f, topEdge);
            if (TopLine.RateOn) to = Mathf.Min(to, RateAt.x - TopLine.RateWide * text - 10f);
            float lines = Mathf.Min(to - from, 420f), free = topEdge;
            if (lines < 220f)
            {
                thumb = Mathf.Max(thumb, cable);
                from = Mathf.Max(cardX, edge + (mirrored ? twoWide : thumb) + 14f);
                to = width - edge - Mathf.Max(mapWide, mirrored ? thumb : twoWide) - 14f;
                lines = Mathf.Min(to - from, 420f);
                free = cardEnd + 8f;
            }
            NoticeRoom = new Rect((from + to - lines) * 0.5f, free, lines, 60f);

            float sideLeft = mirrored ? twoWide : Mathf.Max(cable, twoWide), sideRight = mirrored ? Mathf.Max(cable, twoWide) : twoWide;
            if (aside && mirrored) sideRight = Mathf.Max(sideRight, second.x);
            else if (aside) sideLeft = Mathf.Max(sideLeft, second.x);
            _marks.Arrange(Rect.MinMaxRect(edge + sideLeft + 14f, Mathf.Max(cardEnd, topEdge + mapHigh) + 10f, width - edge - sideRight - 14f, _dash.Top - 74f), text);
            _shownLoad = -1;

            _taken.Clear();
            Take(ButtonGroup.Steering, X(edge, wheel * size), bottom - steer, wheel * size, steer);
            Take(ButtonGroup.Pedals, X(driveX, driveWide), bottom - driveHigh, driveWide, driveHigh);
            Take(ButtonGroup.Pedals, X(brakeX, brakeWide), bottom - brakeHigh, brakeWide, brakeHigh);
            Take(ButtonGroup.Switches, X(x, round * 2f + space), rowOne, round * 2f + space, rowTwo + roundHigh - rowOne);
            if (gears) Take(ButtonGroup.Switches, X(x - round - space, round), rowOne + lower, round, rowTwo + roundHigh - rowOne);
            Take(ButtonGroup.Winch, X(edge + 2f, round * 2f + 20f), top - roundHigh, round * 2f + 20f, roundHigh);
            if (towing) Take(ButtonGroup.Winch, X(third, round), thirdTop, round, roundHigh);
            _taken.Add(new Taken { Group = (int)ButtonGroup.Winch, Place = Lies(_cable.Rect) });
            foreach (RectTransform one in new[] { _pause.Rect, _map.Press.Rect, _dash.Plate }) Stays(one);
            _taken.Add(new Taken { Group = Taken.Fixed, Place = AlwaysFree });
            _taken.Add(new Taken { Group = Taken.Fixed, Place = new Rect(cardX, topEdge, card, cardHigh) }); // all that takes the finger
            if (second.x > 0f || next) Stays(_dash.WheelPlate);
            Vector2[] kept = MovedButtons.Stored(_screen.IsTablet);
            for (int i = 0; i < kept.Length; i++) kept[i] = MovedButtons.Turn(kept[i], AtRight(i));
            MovedButtons.Fit(_taken, page, kept).CopyTo(Moves, 0);
            Place();
        }

        /// <summary>Once in each frame while driving.</summary>
        /// <param name="notice">Lower edge of what is written at the top, points; the marks stay below it.</param>
        public void Show(float notice)
        {
            if (!_open) return;
            bool calm = WhatMatters.On;
            if (calm || _wasCalm) Soften(calm);
            DriverInput switches = _input.Switches;
            _controls.Steering.Show(_truck.SteerInput);
            float drive = _input.Wanted;
            _controls.Drive.Show(Mathf.Max(0f, drive));
            _controls.Brake.Show(Mathf.Max(0f, -drive));
            // The calm display has no lamps, so its buttons say what they said: what the truck has on, also when nobody touched the switch. The winch holds the brake by itself.
            ref readonly TruckState on = ref _truck.State;
            _allWheel.Press.Lit = switches.AllWheelDrive || calm && on.AllWheelDrive;
            _lock.Press.Lit = switches.DiffLock || calm && on.DiffLock;
            _park.Press.Lit = switches.Handbrake || calm && on.Handbrake;
            _mode.Press.Lit = switches.Mode != GearMode.Auto;
            _mode.Say(Dash.ModeName(switches.Mode), _text);
            _dash.Show();
            _job.Show();
            _map.Show();
            _cable.Show(true);
            bool stowed = !_winch.Hooked;
            if (_recover.Press.gameObject.activeSelf != stowed) _recover.Shown = stowed;
            _cable.Stowed.Press.Lit = _marks.Choosing;
            TrailerUse.Offer offer = _input.trailer == null || !stowed ? TrailerUse.Offer.None : _input.trailer.Now; // the cable needs the place
            if ((int)offer != _shownOffer)
            {
                _shownOffer = (int)offer;
                _trailer.Shown = offer != TrailerUse.Offer.None;
                _trailer.Draw(offer == TrailerUse.Offer.LetGo ? Shape.LetGo : offer == TrailerUse.Offer.StandUp ? Shape.Upright : Shape.HookUp);
                _trailer.Say(offer == TrailerUse.Offer.LetGo ? Texts.LetGo : offer == TrailerUse.Offer.StandUp ? Texts.StandUp : Texts.HookUp, _text);
                _trailer.Press.Lit = offer == TrailerUse.Offer.HookUp || offer == TrailerUse.Offer.LetGo;
            }
            bool receipt = _run.Delivery.Last != null;
            _marks.Show(!receipt, notice);
            int load = !_run.CanHandle || receipt || calm && Whole ? 0 : _run.Delivery.Stage == Stage.ToPickup ? 1 : 2;
            Loads = load > 0;
            if (load == _shownLoad) return;
            _shownLoad = load;
            _load.gameObject.SetActive(load > 0);
            if (load > 0) _loadWord.text = load == 1 ? Texts.Load : Texts.Unload;
        }
    }
}
