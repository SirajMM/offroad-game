using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>On trial: over the driving display of a game that stands still, a finger drags each group of buttons to where the thumb reaches it.</summary>
    public class PlacesPage : Page
    {
        /// <summary>A group that is held and dragged.</summary>
        private class Handle : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
        {
            public Action Down, Up;
            public Action<Vector2> Moved; // pixels since it was taken
            private Vector2 _from;
            private int _finger = int.MinValue;

            public void OnPointerDown(PointerEventData e)
            {
                if (_finger != int.MinValue) return;
                (_finger, _from) = (e.pointerId, e.position);
                Down();
            }

            public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
            public void OnDrag(PointerEventData e) { if (e.pointerId == _finger) Moved(e.position - _from); }
            public void OnPointerUp(PointerEventData e) { if (e.pointerId == _finger) Leave(); }
            private void OnDisable() { if (_finger != int.MinValue) Leave(); }

            private void Leave()
            {
                _finger = int.MinValue;
                Up();
            }
        }

        private readonly DrivingDisplay _drive;
        private readonly Image[] _faces = new Image[MovedButtons.Groups], _edges = new Image[MovedButtons.Groups], _plates = new Image[MovedButtons.Groups];
        private readonly TMP_Text[] _names = new TMP_Text[MovedButtons.Groups];
        private readonly TMP_Text _say;
        private readonly Press _usual, _done;
        private readonly TMP_Text _usualWord, _doneWord;
        private Vector2 _before;
        private int _held = -1;

        /// <summary>True: keep it.</summary>
        public event Action<bool> Closed;

        public PlacesPage(ScreenArea screen, DrivingDisplay drive) : base(screen, "Places", 42)
        {
            _drive = drive;
            Ui.Draw(Whole, Shape.Fill, new Color(0f, 0f, 0f, 0.35f), "Dim").raycastTarget = true; // nothing below it is pressed
            for (int i = 0; i < _faces.Length; i++)
            {
                int group = i;
                _faces[i] = Ui.Draw(Inside, Shape.Panel, Look.Held, "Move " + (ButtonGroup)i);
                _faces[i].raycastTarget = true;
                _edges[i] = Ui.Draw(_faces[i].transform, Shape.Edge, Look.Text);
                _plates[i] = Ui.Draw(_faces[i].transform, Shape.Panel, Look.Ground, "Name plate"); // else it cannot be read over the signs of the buttons
                _names[i] = Ui.Head(_plates[i].transform, Texts.GroupNames[i], Look.Small, Look.Text, TextAlignmentOptions.Capline);
                var handle = _faces[i].gameObject.AddComponent<Handle>();
                handle.Down = () => Take(group);
                handle.Moved = by => Move(group, by / Area.Scale);
                handle.Up = () => Leave(group);
            }
            _say = Ui.Head(Inside, Texts.MoveHow, Look.Small, Look.Text, TextAlignmentOptions.Capline);
            _usual = Press.Make(Inside, Texts.UsualPlaces, PressLook.Plate);
            _usual.Marks(_usualWord = Ui.Head(_usual.transform, Texts.UsualPlaces, 13f, Look.Text, TextAlignmentOptions.Capline));
            _done = Press.Make(Inside, Texts.Done, PressLook.Main);
            _done.Marks(_doneWord = Ui.Head(_done.transform, Texts.Done, 13f, Look.OnSignal, TextAlignmentOptions.Capline));
            _usual.Pressed += () => { for (int i = 0; i < MovedButtons.Groups; i++) _drive.Moves[i] = Vector2.zero; _drive.Place(); Arrange(); };
            _done.Pressed += () => Closed?.Invoke(true);
        }

        private void Take(int group)
        {
            if (_held >= 0) return;
            (_held, _before) = (group, _drive.Moves[group]);
            Paint();
        }

        private void Move(int group, Vector2 by)
        {
            if (_held != group) return;
            // Steps, so that two groups can be put into one line.
            Vector2 to = _before + new Vector2(by.x, -by.y);
            _drive.Moves[group] = new Vector2(Mathf.Round(to.x / MovedButtons.Step), Mathf.Round(to.y / MovedButtons.Step)) * MovedButtons.Step;
            _drive.Place();
            Arrange();
        }

        private void Leave(int group)
        {
            if (_held != group) return;
            if (!_drive.Free) _drive.Moves[group] = _before; // back to where it was taken from
            _held = -1;
            _drive.Place();
            Arrange();
        }

        public override void Arrange()
        {
            float middle = Area.Size.x * 0.5f, high = Area.Size.y, text = Mathf.Min(Options.TextScale, 1.15f);
            for (int i = 0; i < _faces.Length; i++)
            {
                Rect at = _drive.Bounds(i);
                Ui.At(_faces[i], at.x - 3f, at.y - 3f, at.width + 6f, at.height + 6f);
                _names[i].fontSize = Look.Small * text;
                Ui.At(_plates[i], (at.width + 6f - 96f * text) * 0.5f, (at.height + 6f - 26f * text) * 0.5f, 96f * text, 26f * text);
            }
            _say.fontSize = Look.Small * text;
            Ui.At(_say, middle - 170f, high * 0.36f - 34f, 340f, 24f);
            Ui.At(_usual.Rect, middle - 126f, high * 0.36f, 120f, 48f);
            Ui.At(_done.Rect, middle + 6f, high * 0.36f, 120f, 48f);
            Paint();
        }

        private void Paint()
        {
            bool free = _drive.Free;
            string say = free ? Texts.MoveHow : Texts.NoRoom;
            if (_say.text != say) _say.text = say;
            _say.color = free ? Look.Text : Look.Danger;
            for (int i = 0; i < _faces.Length; i++)
            {
                Color edge = i != _held ? Look.Text : free ? Look.Signal : Look.Danger;
                _edges[i].color = edge;
                _names[i].color = edge;
            }
        }
    }
}
