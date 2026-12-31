using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>What lies over places of the world: the goal of the job, and what the winch can be hooked to.</summary>
    public class WorldMarks
    {
        private const float Hook = 52f;
        private const float Aside = 12f; // so far beyond the edge a sign stays that is there already, points

        private readonly ScreenArea _screen;
        private readonly DeliveryRun _run;
        private readonly Winch _winch;
        private readonly RectTransform _goal, _inside;
        private readonly TMP_Text _name, _far;
        private readonly Image _pin, _tie, _tieSign;
        private readonly Press[] _hooks = new Press[4];
        private readonly Vector2[] _places = new Vector2[4];
        private Rect _free, _room;
        private bool _tight;
        private Stop _shownGoal;
        private int _shownFar = -1;
        private float _goalWide;
        private Camera _view;
        private bool _choosing;

        /// <param name="inside">On a canvas of its own: these move in every frame.</param>
        public WorldMarks(ScreenArea screen, DeliveryRun run, Winch winch, RectTransform inside)
        {
            _screen = screen;
            _run = run;
            _winch = winch;
            _inside = inside;
            _goal = Ui.Plate(inside, Look.Panel, "Goal").rectTransform;
            _pin = Ui.Draw(_goal, Shape.Pin, Look.Signal);
            _name = Ui.Write(_goal, "", Look.Small, Look.Text);
            _far = Ui.Write(_goal, "", Look.Small, Look.Signal, TextAlignmentOptions.Right);
            Ui.Reserve(_far, "00000 m");
            _goal.gameObject.SetActive(false);
            _tie = Ui.Plate(inside, Look.Panel, "Hooked here");
            _tieSign = Ui.Draw(_tie.transform, Shape.Hook, Look.Text);
            Ui.At(_tieSign, 6f, 6f, 20f, 20f);
            _tie.gameObject.SetActive(false);
            for (int i = 0; i < _hooks.Length; i++)
            {
                int number = i;
                _hooks[i] = Press.Make(inside, "Hook here", PressLook.Lamp(Look.Signal), true);
                Image icon = Ui.Draw(_hooks[i].transform, Shape.Hook, Look.Text);
                Ui.At(icon, 13f, 13f, 26f, 26f);
                _hooks[i].Marks(icon);
                _hooks[i].Lit = true;
                _hooks[i].Pressed += () => Take(number);
                _hooks[i].gameObject.SetActive(false);
            }
        }

        public RectTransform Goal => _goal;
        /// <summary>The sign where the cable is hooked, in the calm display.</summary>
        public RectTransform Tie => _tie.rectTransform;
        public Press HookButton(int number) => _hooks[number];
        public int HookButtons => _hooks.Length;

        /// <summary>The player is asked what to hook to.</summary>
        public bool Choosing
        {
            get => _choosing;
            set => _choosing = value && !_winch.Hooked && _winch.InReach.Count > 0;
        }

        /// <param name="free">Where nothing else is, points from the top left.</param>
        public void Arrange(Rect free, float text)
        {
            _room = _free = free;
            Ui.Size(_name, Look.Small * text);
            Ui.Size(_far, Look.Small * text);
            foreach (Press hook in _hooks) { Ui.At(hook.Rect, 0f, 0f, Hook, Hook); Ui.Round(hook.Face, Hook * 0.5f); Ui.Round(hook.Edge, Hook * 0.5f); }
            _shownGoal = null;
        }

        /// <param name="below">Points from the top that something else needs now.</param>
        public void Show(bool open, float below)
        {
            _free = _room;
            float top = Mathf.Max(_room.yMin, below + 8f);
            _tight = top > _room.yMax - Hook; // then the goal waits until it has been read; the hooks do not
            _free.yMin = Mathf.Min(top, _room.yMax - Hook);
            if (_view == null) _view = Camera.main;
            if (_view == null) return;
            ShowGoal(open);
            ShowHooks(open);
            ShowTie(open);
        }

        private void ShowGoal(bool open)
        {
            Stop goal = _run.Next;
            Vector3 truck = _run.truck.transform.position;
            bool on = open && !_tight && goal != null && !_choosing && !goal.Near(truck.x, truck.z) && (!WhatMatters.On || InPicture(Over(goal), _goal.gameObject.activeSelf ? Aside : 0f));
            if (_goal.gameObject.activeSelf != on) _goal.gameObject.SetActive(on);
            if (!on) return;
            if (goal != _shownGoal)
            {
                _shownGoal = goal;
                _shownFar = -1;
                _name.text = goal.Name;
                float size = _name.fontSize, wide = _name.GetPreferredValues(goal.Name).x, far = size * 3.6f, high = size + 13f;
                // Where there is no room for the name, how far it is; the job card has the name too.
                bool bare = WhatMatters.On, named = !bare && 28f + wide + 8f + far + 10f <= _room.width;
                _name.enabled = named;
                _far.enabled = !bare; // the job card has it, and here it would lie before the road
                if (!named) wide = -4f;
                _goalWide = bare ? high : 28f + wide + 8f + far + 10f;
                _goal.sizeDelta = new Vector2(_goalWide, high);
                Ui.At(_pin, bare ? (high - 16f) * 0.5f : 7f, (high - 16f) * 0.5f, 16f, 16f);
                Ui.At(_name, 28f, 0f, wide, high);
                Ui.At(_far, 28f + wide + 8f, 0f, far, high);
            }
            Vector3 at = Over(goal);
            int metres = Mathf.RoundToInt(_run.WayLength); // along the way, as on the job card; through the air it would be another number
            if (metres != _shownFar)
            {
                _shownFar = metres;
                if (metres > 0) _far.SetText(Texts.Metres, metres);
                else _far.text = "";
            }
            Vector2 p = OnPage(at);
            float half = _goalWide * 0.5f;
            p.x = Mathf.Clamp(p.x, _free.xMin + half, Mathf.Max(_free.xMin + half, _free.xMax - half));
            p.y = Mathf.Clamp(p.y, _free.yMin, _free.yMin + _free.height * 0.6f);
            Ui.At(_goal, p.x - half, p.y, _goalWide, _goal.sizeDelta.y);
        }

        private Vector3 Over(Stop goal) => new Vector3(goal.X, _run.land.Height(goal.X, goal.Z) + 7f, goal.Z);

        /// <summary>
        /// Between the buttons left and right, in front of the camera. In the calm display a sign that lies over a place is only shown where that place is; held at the edge it stood beside the
        /// switches and pointed at nothing. Where to turn says the map, which keeps its pin at its edge.
        /// </summary>
        private bool InPicture(Vector3 world, float more)
        {
            Vector3 screen = _view.WorldToScreenPoint(world);
            if (screen.z <= 0f) return false;
            float x = _screen.ToPage(screen).x;
            return x > _free.xMin - more && x < _free.xMax + more;
        }

        /// <summary>From behind, the truck hides most of its own cable: where it is hooked, in the colour of what it does.</summary>
        private void ShowTie(bool open)
        {
            bool on = open && !_tight && WhatMatters.On && _winch.Hooked && InPicture(_winch.HookPoint, _tie.gameObject.activeSelf ? Aside : 0f);
            if (_tie.gameObject.activeSelf != on) _tie.gameObject.SetActive(on);
            if (!on) return;
            Color now = _winch.Cable == CableState.Stalled ? Look.Danger : _winch.Cable == CableState.Pulls ? Look.Signal : Look.Text;
            if (_tieSign.color != now) _tieSign.color = now;
            Vector2 p = OnPage(_winch.HookPoint);
            Ui.At(_tie, Mathf.Clamp(p.x, _free.xMin + 16f, _free.xMax - 16f) - 16f, Mathf.Clamp(p.y - 40f, _free.yMin, _free.yMax - 32f), 32f, 32f);
        }

        private void ShowHooks(bool open)
        {
            _choosing &= !_winch.Hooked && _winch.InReach.Count > 0;
            for (int i = 0; i < _hooks.Length; i++)
            {
                bool on = open && _choosing && i < _winch.InReach.Count && _winch.InReach[i] != null;
                if (_hooks[i].gameObject.activeSelf != on) _hooks[i].gameObject.SetActive(on);
                if (!on) { _places[i] = new Vector2(-1e4f, 0f); continue; }
                Vector2 p = OnPage(_winch.InReach[i].Centre);
                p.x = Mathf.Clamp(p.x, _free.xMin + Hook * 0.5f, _free.xMax - Hook * 0.5f);
                p.y = Mathf.Clamp(p.y, _free.yMin + Hook * 0.5f, _free.yMax - Hook * 0.5f);
                // One on top of another cannot be pressed: the later one steps aside, to the side where there is room.
                for (int tries = 0; tries < 8; tries++)
                {
                    int other = Hit(p, i);
                    if (other < 0) break;
                    float step = Hook + 6f, right = _places[other].x + step, left = _places[other].x - step;
                    bool goRight = p.x >= _places[other].x ? right <= _free.xMax - Hook * 0.5f : left < _free.xMin + Hook * 0.5f;
                    p.x = goRight ? right : left;
                }
                _places[i] = p;
                Ui.At(_hooks[i].Rect, p.x - Hook * 0.5f, p.y - Hook * 0.5f, Hook, Hook);
            }
        }

        private int Hit(Vector2 p, int before)
        {
            for (int k = 0; k < before; k++) if (Mathf.Abs(_places[k].x - p.x) < Hook + 5f && Mathf.Abs(_places[k].y - p.y) < Hook + 5f) return k;
            return -1;
        }

        private void Take(int number)
        {
            if (number < _winch.InReach.Count) _winch.Hook(_winch.InReach[number]);
            _choosing = false;
        }

        /// <summary>Points from the top left of the page. What is behind the camera lands at the side to turn to.</summary>
        private Vector2 OnPage(Vector3 world)
        {
            Vector3 screen = _view.WorldToScreenPoint(world);
            Vector2 page = _screen.ToPage(screen);
            if (screen.z > 0f) return page;
            bool right = Vector3.Dot(world - _view.transform.position, _view.transform.right) > 0f;
            return new Vector2(right ? _inside.rect.width : 0f, _free.yMin + 20f);
        }
    }
}
