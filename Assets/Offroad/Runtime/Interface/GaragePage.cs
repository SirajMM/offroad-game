using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The garage, on trial: the places on the truck at the left, the parts for the chosen one and what they change at the right, and between them
    /// the player's own truck, which a finger turns. Every number is one the simulation drives with. There are no prices: nobody has decided them.
    /// </summary>
    public class GaragePage : Page
    {
        private const float HalfTurn = 180f; // degrees, for a finger that goes across half the screen
        private static readonly PartSlot[] Places = (PartSlot[])Enum.GetValues(typeof(PartSlot));
        private static PartSlot _place = PartSlot.Tyres; // still the same one after the truck was built again

        private class Choice { public PartSlot Slot; public TruckPart Part; public MapCard Card; }
        private class Row { public TMP_Text Name, Now, Then; public Image Line; }

        private readonly Garage _garage;
        private readonly Press _back;
        private readonly Image _arrow;
        private readonly TMP_Text _title, _hint, _now, _then, _note;
        private readonly Shade _left, _right;
        private readonly MapCard[] _places;
        private readonly List<Choice> _choices = new List<Choice>();
        private readonly Row[] _rows;
        private readonly ScrollList _list;
        private readonly WordButton _fit;
        private string _why;

        public event Action Back, Fit;
        /// <summary>By a finger, degrees.</summary>
        public event Action<float> Turned;
        /// <summary>The truck with what is chosen on it. Not yet fitted.</summary>
        public Workshop Wish { get; private set; }
        /// <summary>Where the truck may stand: the middle and the width of the free room, of the whole screen.</summary>
        public float Middle { get; private set; } = 0.5f;
        public float Share { get; private set; } = 0.4f;

        public GaragePage(ScreenArea screen, Garage garage) : base(screen, "Garage", 30)
        {
            _garage = garage;
            Wish = garage.Try();
            Color dark = Look.Ground;
            dark.a = 0.95f;
            _left = Shade.Make(Whole, dark, new Vector2(0.2f, 0f), new Vector2(0.3f, 0f));
            _right = Shade.Make(Whole, dark, new Vector2(0.7f, 0f), new Vector2(0.6f, 0f));
            Image touch = Ui.Draw(Whole, Shape.Fill, Look.Nothing, "Turn");
            touch.raycastTarget = true;
            touch.gameObject.AddComponent<MapTouch>().Moved += (from, to, _) => Turned?.Invoke((to.x - from.x) / (Area.Scale * Area.Size.x * 0.5f) * HalfTurn);

            _back = Press.Make(Inside, "Back", PressLook.Plate);
            _arrow = Ui.Draw(_back.transform, Shape.Back, Look.Text);
            _back.Marks(_arrow);
            _back.Pressed += () => Back?.Invoke();
            _title = Ui.Head(Inside, Texts.GarageTitle, Look.Title, Look.Text);
            _hint = Ui.Fitting(Ui.Write(Inside, Texts.TurnTruck, Look.Small, Look.Text, TextAlignmentOptions.Center));

            _places = new MapCard[Places.Length];
            for (int i = 0; i < Places.Length; i++)
            {
                PartSlot slot = Places[i];
                _places[i] = new MapCard(Inside, Texts.GaragePlaces[(int)slot], -1);
                _places[i].Press.Pressed += () => Turn(slot);
            }

            _list = new ScrollList(Inside, "Parts");
            foreach (PartSlot slot in Places)
            {
                Add(slot, null);
                foreach (TruckPart part in garage.Parts.All.Where(p => p.Slot == slot)) Add(slot, part);
            }
            _now = Ui.Head(_list.Inside, Texts.GarageNow, 11f, Look.Quiet, TextAlignmentOptions.CaplineRight);
            _then = Ui.Head(_list.Inside, Texts.GarageThen, 11f, Look.Quiet, TextAlignmentOptions.CaplineRight);
            _rows = new Row[Places.Max(s => TruckFigures.Of(s).Length)];
            for (int i = 0; i < _rows.Length; i++)
                _rows[i] = new Row
                {
                    Name = Ui.Fitting(Ui.Write(_list.Inside, "", Look.Body, Look.Text)),
                    Now = Ui.Fitting(Ui.Write(_list.Inside, "", Look.Body, Look.Text, TextAlignmentOptions.Right)),
                    Then = Ui.Fitting(Ui.Write(_list.Inside, "", Look.Body, Look.Signal, TextAlignmentOptions.Right)),
                    Line = Ui.Draw(_list.Inside, Shape.Fill, Look.Border, "Line"),
                };
            _note = Ui.Write(_list.Inside, "", Look.Small, Look.Quiet, TextAlignmentOptions.TopLeft);
            _note.textWrappingMode = TextWrappingModes.Normal;
            _fit = new WordButton(Inside, Texts.FitThem, PressLook.Main);
            _fit.Press.Pressed += () => Fit?.Invoke();
        }

        // For the tests.
        public ScrollList List => _list;
        public string Note => _note.text;
        public Press FitButton => _fit.Press;

        /// <summary>Why it could not be done, in the place of the note.</summary>
        public void Say(string why)
        {
            _why = why;
            Write();
        }

        private void Add(PartSlot slot, TruckPart part)
        {
            var choice = new Choice { Slot = slot, Part = part, Card = new MapCard(_list.Inside, part == null ? Texts.FactoryParts[(int)slot] : part.Name, -1) };
            choice.Card.Press.Pressed += () => Take(choice);
            _choices.Add(choice);
        }

        private void Turn(PartSlot slot)
        {
            _place = slot;
            _why = null;
            Write();
            _list.MoveTo(0f);
        }

        /// <summary>On the wish only. What cannot be fitted changes nothing and says why.</summary>
        private void Take(Choice choice)
        {
            Workshop with = Wish.Copy();
            string no = choice.Part == null ? with.TakeOff(choice.Slot) : with.Fit(choice.Part.Id);
            if (no == null) Wish = with;
            _why = no == null ? null : Offroad.Say.With(Texts.GarageNo, no);
            Write();
        }

        protected override void Fill()
        {
            Wish = _garage.Try();
            _why = null;
            Write();
        }

        private int Changes => Places.Count(s => Wish.In(s) != _garage.In(s));

        private string NameOf(PartSlot slot, string id) => id == null ? Texts.FactoryParts[(int)slot] : _garage.Parts.Find(id).Name;

        private void Write()
        {
            for (int i = 0; i < Places.Length; i++)
            {
                bool other = Wish.In(Places[i]) != _garage.In(Places[i]);
                _places[i].Fill(NameOf(Places[i], Wish.In(Places[i])), "", "", false, false);
                _places[i].Bright = other;
                _places[i].Press.Lit = Places[i] == _place;
            }
            foreach (Choice c in _choices)
            {
                bool here = c.Slot == _place, wanted = Wish.In(c.Slot) == c.Part?.Id, fitted = _garage.In(c.Slot) == c.Part?.Id;
                c.Card.Press.gameObject.SetActive(here);
                if (!here) continue;
                c.Card.Fill(c.Part == null ? Texts.FactoryPart : c.Part.Judged ? Texts.TrialPart : Texts.SourcedPart, "", fitted ? Texts.OnTruck : wanted ? Texts.ToFit : "", wanted && !fitted, false);
                c.Card.Press.Lit = wanted;
            }

            TruckFigure[] figures = TruckFigures.Of(_place);
            VehicleSpec with = Wish.Build();
            bool changes = Changes > 0;
            _then.gameObject.SetActive(changes);
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                bool on = i < figures.Length;
                foreach (Graphic g in new Graphic[] { row.Name, row.Now, row.Then, row.Line }) g.gameObject.SetActive(on);
                if (!on) continue;
                float now = TruckFigures.Get(_garage.Truck, figures[i]), then = TruckFigures.Get(with, figures[i]);
                row.Name.text = Texts.FigureNames[(int)figures[i]];
                row.Now.text = Offroad.Say.Figure(figures[i], now);
                row.Then.text = changes ? Offroad.Say.Figure(figures[i], then) : "";
                row.Then.color = now != then ? Look.Signal : Look.Quiet;
            }

            string blocked = _garage.Blocked();
            string about = Texts.PlaceNotes[(int)_place];
            TruckPart part = Wish.In(_place) == null ? null : _garage.Parts.Find(Wish.In(_place));
            if (part != null) about += " " + (part.Judged ? Offroad.Say.With(Texts.JudgedNote, string.Join(", ", Judged(part))) : Texts.SourcedNote);
            _note.text = _why ?? blocked ?? about;
            _note.color = _why != null || blocked != null ? Look.Signal : Look.Quiet;
            _fit.Say(Changes > 1 ? Offroad.Say.With(Texts.FitCount, Changes) : Texts.FitThem);
            _fit.Close(changes && blocked == null ? null : changes ? Texts.FitThem : Texts.FittedAll);
            Arrange(); // notes may need another line now
        }

        /// <summary>What of a part has no source, by the names of the values below it.</summary>
        private static IEnumerable<string> Judged(TruckPart part)
        {
            foreach (PartChange c in part.Changes)
                if (string.IsNullOrEmpty(c.Source) && TruckFigures.Shows(c.Value) is TruckFigure figure) yield return Texts.FigureNames[(int)figure].ToLowerInvariant();
            if (part.Weight != 0f && string.IsNullOrEmpty(part.WeightSource)) yield return Texts.PartWeight;
        }

        public override void Arrange()
        {
            float text = Options.TextScale, grown = Mathf.Lerp(1f, text, 0.6f), edge = Area.IsTablet ? 40f : 24f, side = (Area.IsTablet ? 220f : 172f) * grown, parts = (Area.IsTablet ? 310f : 262f) * grown;
            float y = edge * 0.75f, width = Area.Size.x, high = Area.Size.y, top = y + 62f, bottom = high - (Area.IsTablet ? edge : 14f), right = width - edge - parts;
            Vector4 beyond = Area.Beyond;
            float whole = width + beyond.x + beyond.z;
            float from = (beyond.x + edge + side + 8f) / whole, to = (beyond.x + right - 8f) / whole;
            _left.Between(new Vector2(from, 0f), new Vector2(from + 0.06f, 0f));
            _right.Between(new Vector2(to, 0f), new Vector2(to - 0.06f, 0f));
            Middle = (from + to) * 0.5f;
            Share = Mathf.Clamp(to - from, 0.25f, 0.6f);

            Ui.At(_back.Rect, edge, y, 48f, 48f);
            Ui.At(_arrow, 12f, 12f, 24f, 24f);
            _title.fontSize = Look.Title;
            Ui.At(_title, edge + 62f, y, side - 62f, 48f);
            Ui.Size(_hint, Look.Small * Mathf.Min(text, 1.15f));
            Ui.At(_hint, edge + side + 12f, bottom - 24f, right - edge - side - 24f, 24f);
            y = top;
            float gap = Area.IsTablet ? 8f : 6f;
            foreach (MapCard place in _places) y = place.Arrange(y, side, text, edge) + gap;

            Ui.At(_fit.Press.Rect, right, bottom - 48f, parts, 48f);
            _fit.Arrange(right, bottom - 48f, parts, 48f, text);
            float room = parts - ScrollList.Side - 4f, line = 23f * text, value = 78f * grown;
            y = 0f;
            foreach (Choice c in _choices) if (c.Slot == _place) y = c.Card.Arrange(y, room, text) + 5f;
            y += 2f;
            Ui.Size(_now, 11f * text);
            Ui.Size(_then, 11f * text);
            Ui.At(_now, room - value * 2f - 6f, y, value, 15f * text);
            Ui.At(_then, room - value, y, value, 15f * text);
            y += 16f * text;
            int rows = TruckFigures.Of(_place).Length;
            for (int i = 0; i < rows; i++, y += line)
            {
                Row row = _rows[i];
                Ui.Size(row.Name, Look.Body * text);
                Ui.Size(row.Now, Look.Body * text);
                Ui.Size(row.Then, Look.Body * text);
                Ui.At(row.Name, 2f, y, room - value * 2f - 12f, line - 1f);
                Ui.At(row.Now, room - value * 2f - 6f, y, value, line - 1f);
                Ui.At(row.Then, room - value, y, value, line - 1f);
                Ui.At(row.Line, 0f, y + line - 1f, room, 1f);
            }
            y += 6f;
            _note.fontSize = Look.Small * text;
            float note = _note.GetPreferredValues(_note.text, room - 4f, 0f).y;
            Ui.At(_note, 2f, y, room - 4f, note);
            float list = Area.IsTablet ? edge * 0.75f + 62f : edge * 0.75f;
            _list.Arrange(right, list, parts, bottom - 58f - list, y + note + 4f);
        }
    }
}
