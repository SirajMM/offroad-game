using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The settings, in three groups. Only what the game really does; each answers at once.</summary>
    public class SettingsPage : Page
    {
        private class Row
        {
            public int Group;
            public Option Option;
            public Func<int> Now; // for a line that is no setting of its own: what is chosen, and what a choice does
            public Action<int> Do;
            public TMP_Text Name, Note;
            public Press[] Choices;
            public TMP_Text[] Words;
            public Image Line;
            public string Usual;
        }

        private static readonly string[] Groups = NewInterface.CanChange ? new[] { Texts.Controls, Texts.Picture, Texts.Reading, Texts.TrialTruck, Texts.TrialPlace, Texts.TrialLoad, Texts.TrialSound } : new[] { Texts.Controls, Texts.Picture, Texts.Reading };
        private static readonly Shape[] Signs = { Shape.Wheel, Shape.Screen, Shape.Person, Shape.Wrench, Shape.Road, Shape.Box, Shape.Loud };

        private readonly Image _side;
        private readonly Press _back;
        private readonly Image _arrow, _mark;
        private readonly TMP_Text _title;
        private readonly Entry[] _tabs = new Entry[Groups.Length];
        private readonly List<Row> _rows = new List<Row>();
        private readonly ScrollList _list, _names;
        private int _group;

        public event Action Back;
        /// <summary>Why a choice cannot be made now, or null. It is said in the place of the note.</summary>
        public Func<Option, int, string> Refuse;
        /// <summary>A note that has a figure of now in it, or null for the usual one.</summary>
        public Func<Option, string> Figure;
        /// <summary>In the editor and development builds only.</summary>
        public event Action OldInterface;
        /// <summary>The line for the places of the buttons: 0 the usual ones, 1 to move them.</summary>
        public event Action<int> Places;
        /// <summary>Whether they are moved.</summary>
        public Func<bool> AreMoved;
        /// <summary>For the tests.</summary>
        public ScrollList List => _list;
        public ScrollList Names => _names;

        public SettingsPage(ScreenArea screen) : base(screen, "Settings", 40)
        {
            Image dim = Ui.Draw(Whole, Shape.Fill, Look.Shut, "Dim");
            dim.raycastTarget = true;
            _side = Ui.Draw(Inside, Shape.Fill, Look.Border, "Side");
            _back = Press.Make(Inside, "Back", PressLook.Plate);
            _arrow = Ui.Draw(_back.transform, Shape.Back, Look.Text);
            _back.Marks(_arrow);
            _back.Pressed += () => Back?.Invoke();
            _title = Ui.Head(Inside, Texts.Settings, Look.Title, Look.Text);
            _names = new ScrollList(Inside, "Groups");
            for (int i = 0; i < Groups.Length; i++)
            {
                int group = i;
                _tabs[i] = new Entry(_names.Inside, Signs[i], Groups[i], false);
                _tabs[i].Press.Pressed += () => Turn(group);
            }
            _mark = Ui.Draw(_names.Inside, Shape.Fill, Look.Signal, "Mark");
            _list = new ScrollList(Inside, "Rows");
            Add(0, Option.SteerBySlider, Texts.Steering, Texts.SteeringNote, Texts.SteeringChoices);
            Add(0, Option.LeftHanded, Texts.Hand, Texts.HandNote, Texts.HandChoices);
            Add(0, Option.ControlSize, Texts.Size, Texts.SizeNote, Texts.SizeChoices);
            if (NewInterface.CanChange) Add(0, Option.SteadySinking, Texts.SteadySinking, Texts.SteadySinkingNote, Texts.OffOn); // with the differentials, because both are about how the wheels meet the ground
            if (NewInterface.CanChange) Add(0, Option.Differentials, Texts.Differentials, Texts.DifferentialsNote, Texts.DifferentialChoices);
            if (NewInterface.CanChange) Add(0, Option.ControlSize, Texts.Places, Texts.PlacesNote, Texts.PlacesChoices, () => AreMoved != null && AreMoved() ? 1 : 0, choice => Places?.Invoke(choice));
            if (NewInterface.CanChange) Add(0, Option.Vibration, Texts.Vibration, Texts.VibrationNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(3, Option.View, Texts.View, Texts.ViewNote, Texts.ViewChoices);
            if (NewInterface.CanChange) Add(3, Option.GearsByHand, Texts.Gears, Texts.GearsNote, Texts.GearChoices);
            if (NewInterface.CanChange) Add(5, Option.Trailer, Texts.Trailer, Texts.TrailerNote, Texts.TrailerChoices);
            if (NewInterface.CanChange) Add(5, Option.LooseCargo, Texts.LooseCargo, Texts.LooseCargoNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(5, Option.BentCable, Texts.BentCable, Texts.BentCableNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(5, Option.LoadGrip, Texts.LoadGrip, Texts.LoadGripNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(5, Option.FuelTank, Texts.Tank, Texts.TankNote, Texts.TankChoices);
            if (NewInterface.CanChange) Add(5, Option.Rescue, Texts.Stuck, Texts.StuckNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(1, Option.NewForest, Texts.NewLooks, Texts.NewLooksNote, Texts.OffOn, () => NewLooks.On ? 1 : 0, choice => NewLooks.Set(choice == 1)); // refused where the forest is
            if (Application.isMobilePlatform) Add(1, Option.AutoResolution, Texts.Resolution, Texts.ResolutionNote, Texts.OffOn); // it does nothing on a computer
            if (Application.isMobilePlatform && NewInterface.CanChange) Add(1, Option.PictureLevel, Texts.Level, Texts.LevelNote, Texts.LevelChoices); // in releases once it was measured on phones
            if (Application.isMobilePlatform && NewInterface.CanChange) Add(1, Option.EaseOff, Texts.EaseOff, Texts.EaseOffNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(1, Option.FrameRate, Texts.FrameRate, Texts.FrameRateNote, Texts.OffOn);
            if (NewInterface.CanChange) // the page of a sound that releases do not have yet
            {
                Add(6, Option.SoundWhole, Texts.SoundWhole, Texts.SoundWholeNote, Texts.SoundChoices);
                Add(6, Option.SoundTruck, Texts.SoundTruck, Texts.SoundTruckNote, Texts.SoundChoices);
                Add(6, Option.SoundAround, Texts.SoundAround, Texts.SoundAroundNote, Texts.SoundChoices);
                Add(6, Option.SoundButtons, Texts.SoundButtons, Texts.SoundButtonsNote, Texts.SoundChoices);
                Add(6, Option.PlaceSound, Texts.PlaceSound, Texts.PlaceSoundNote, Texts.OffOn);
                Add(6, Option.SoundHaul, Texts.SoundHaul, Texts.SoundHaulNote, Texts.OffOn);
            }
            if (NewInterface.CanChange) Add(3, Option.NewTyres, Texts.Tyres, Texts.TyresNote, Texts.TyreChoices);
            if (NewInterface.CanChange) Add(3, Option.RearPair, Texts.RearPair, Texts.RearPairNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(3, Option.BendingTyres, Texts.Bending, Texts.BendingNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(3, Option.NewTruck, Texts.TruckLook, Texts.TruckNote, Texts.InterfaceChoices);
            if (NewInterface.CanChange) Add(3, Option.FitParts, Texts.FitParts, Texts.FitPartsNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(4, Option.NewForest, Texts.ForestLook, Texts.ForestNote, Texts.InterfaceChoices);
            if (NewInterface.CanChange) Add(4, Option.DayTime, Texts.DayTime, Texts.DayTimeNote, Texts.TimeChoices);
            if (NewInterface.CanChange) Add(4, Option.Rain, Texts.Rain, Texts.RainNote, Texts.OffOn);
            if (NewInterface.CanChange) Add(4, Option.Ruts, Texts.Ruts, Texts.RutsNote, Texts.RutChoices);
            if (NewInterface.CanChange) Add(4, Option.KeepMud, Texts.KeepMud, Texts.KeepMudNote, Texts.KeepChoices);
            if (NewInterface.CanChange) Add(4, Option.LargeMap, Texts.LargeMap, Texts.LargeMapNote, Texts.MapChoices);
            Add(2, Option.TextSize, Texts.Letters, Texts.LettersNote, Texts.LetterChoices);
            Add(2, Option.LessMovement, Texts.Movement, Texts.MovementNote, Texts.MovementChoices);
            Add(2, Option.Miles, Texts.Units, Texts.UnitsNote, Texts.UnitChoices);
            if (NewInterface.CanChange) Add(2, Option.CalmDisplay, Texts.Calm, Texts.CalmNote, Texts.CalmChoices);
            if (NewInterface.CanChange) Add(2, Option.ClearView, Texts.Clear, Texts.ClearNote, Texts.ClearChoices);
            if (NewInterface.CanChange) Add(2, Option.Damage, Texts.Damage, Texts.DamageNote, Texts.OffOn); // no reading, but there is room
            if (NewInterface.CanChange) Add(1, 0, Texts.Interface, Texts.InterfaceNote, Texts.InterfaceChoices, () => 1, choice => { if (choice == 0) OldInterface?.Invoke(); });
        }

        private void Add(int group, Option option, string name, string note, string[] choices, Func<int> now = null, Action<int> act = null)
        {
            var row = new Row { Group = group, Option = option, Now = now, Do = act, Usual = note, Choices = new Press[choices.Length], Words = new TMP_Text[choices.Length] };
            row.Name = Ui.Write(_list.Inside, name, 16f, Look.Text);
            row.Note = Ui.Write(_list.Inside, note, Look.Small, Look.Quiet, TextAlignmentOptions.TopLeft);
            row.Note.textWrappingMode = TextWrappingModes.Normal;
            row.Line = Ui.Draw(_list.Inside, Shape.Fill, Look.Border, "Line");
            for (int i = 0; i < choices.Length; i++)
            {
                int choice = i;
                Press press = Press.Make(_list.Inside, name + " " + choices[i], PressLook.Plate);
                row.Choices[i] = press;
                row.Words[i] = Ui.Head(press.transform, choices[i], 13f, Look.Text, TextAlignmentOptions.Capline);
                press.Marks(row.Words[i]);
                press.Pressed += () => Choose(row, choice);
            }
            _rows.Add(row);
        }

        private void Turn(int group)
        {
            _group = group;
            foreach (Row row in _rows) row.Note.text = Figure?.Invoke(row.Option) ?? row.Usual;
            Arrange();
            _list.MoveTo(0f);
        }

        private void Choose(Row row, int choice)
        {
            string why = Refuse?.Invoke(row.Option, choice);
            row.Note.text = why ?? row.Usual;
            if (why != null) return;
            if (row.Do != null) row.Do(choice);
            else Options.Set(row.Option, choice); // tells everybody, this page too
        }

        public override void Arrange()
        {
            float text = Options.TextScale, edge = Area.IsTablet ? 40f : 24f, side = 176f * Mathf.Lerp(1f, text, 0.8f), y = edge * 0.75f, width = Area.Size.x, high = Area.Size.y;
            Ui.At(_back.Rect, edge, y, 48f, 48f);
            Ui.At(_arrow, 12f, 12f, 24f, 24f);
            _title.fontSize = Look.Title;
            Ui.At(_title, edge + 62f, y, 300f, 48f);
            y += 68f;
            float top = y, room = high - top - 8f;
            y = 0f;
            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].Press.Lit = i == _group;
                float next = _tabs[i].Arrange(0f, y, side, text * 0.92f);
                if (i == _group) Ui.At(_mark, 0f, y, 3f, next - y);
                y = next + 4f;
            }
            _names.Arrange(edge, top, side + ScrollList.Side, room, y - 4f);
            float x = edge + side + 24f, right = width - edge, one = Mathf.Min(96f * Mathf.Lerp(1f, text, 0.7f), (right - x) * 0.6f / 3f);
            Ui.At(_side, x - 12f, top, 1f, high - top - edge);
            int rows = 0;
            foreach (Row row in _rows) if (row.Group == _group) rows++;
            // Up to five lines share the height of the page. More of them have to be moved, and the last one in sight is cut, which says so.
            float each = Mathf.Min(88f, room / (rows <= 5 ? rows : Mathf.Min(rows, Mathf.Max(4.6f, room / 88f))));
            float wide = right - x;
            _list.Arrange(x, top, wide + ScrollList.Side, room, rows * each);
            (x, right, y) = (0f, wide, 0f);
            foreach (Row row in _rows)
            {
                bool on = row.Group == _group;
                row.Name.gameObject.SetActive(on);
                row.Note.gameObject.SetActive(on);
                row.Line.gameObject.SetActive(on);
                foreach (Press press in row.Choices) press.gameObject.SetActive(on);
                if (!on) continue;
                int chosen = row.Now != null ? row.Now() : Options.Get(row.Option), n = row.Choices.Length;
                float from = right - n * one - (n - 1) * 6f, words = from - x - 16f, name = 22f * text;
                for (int i = 0; i < n; i++)
                {
                    row.Choices[i].Lit = i == chosen;
                    Ui.At(row.Choices[i].Rect, from + i * (one + 6f), y + 4f, one, 48f);
                    row.Words[i].fontSize = 13f * Mathf.Min(text, 1.15f);
                }
                row.Name.fontSize = 16f * text;
                row.Note.fontSize = Look.Small * text;
                Ui.At(row.Name, x + 8f, y, words, name);
                Ui.At(row.Note, x + 8f, y + name + 1f, words, each - name - 8f);
                Ui.At(row.Line, x + 8f, y + each - 6f, right - x - 8f, 1f);
                y += each;
            }
        }
    }
}
