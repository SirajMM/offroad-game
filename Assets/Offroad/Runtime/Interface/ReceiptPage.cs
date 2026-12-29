using System;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>How a job ended: what was paid and why, or that the cargo is lost. The truck stays in sight beside it.</summary>
    public class ReceiptPage : Page
    {
        private class Row { public TMP_Text Name, Value; public Image Line; public bool On; }

        private readonly DeliveryRun _run;
        private readonly Image _line;
        private readonly Shade _shade;
        private readonly TMP_Text _title, _job, _note, _best, _purse, _total, _totalWord;
        private readonly Image _flag;
        private readonly Row _pay, _bonus, _tow;
        private readonly WordButton _drive, _next;
        private int _bestBefore = -1; // of the job under way or just ended; -1 while it is not known

        public event Action DriveOn, NextJob;

        /// <summary>How much of the screen's width is left free beside the text.</summary>
        public float Free { get; private set; }

        public ReceiptPage(ScreenArea screen, DeliveryRun run) : base(screen, "Receipt", 25)
        {
            _run = run;
            Image dim = Ui.Draw(Whole, Shape.Fill, new Color(Look.Dim.r, Look.Dim.g, Look.Dim.b, 0.35f), "Dim");
            dim.raycastTarget = true;
            _shade = Shade.Make(Whole, new Color(Look.Ground.r, Look.Ground.g, Look.Ground.b, 0.97f), new Vector2(0.62f, 0f), new Vector2(0.30f, 0f));
            _line = Ui.Draw(Inside, Shape.Fill, Look.Signal, "Line");
            _title = Ui.Head(Inside, "", Look.Title, Look.Text);
            _job = Ui.Fitting(Ui.Write(Inside, "", Look.Body, Look.Quiet));
            _pay = Add();
            _bonus = Add();
            _tow = Add();
            _note = Ui.Write(Inside, Texts.CargoLostNote, Look.Body, Look.Text, TextAlignmentOptions.TopLeft);
            _note.textWrappingMode = TextWrappingModes.Normal;
            _totalWord = Ui.Head(Inside, Texts.Total, Look.Word, Look.Text);
            _total = Ui.Head(Inside, "", 34f, Look.Signal, TextAlignmentOptions.CaplineRight);
            _total.characterSpacing = 2f;
            _flag = Ui.Draw(Inside, Shape.Flag, Look.Signal, "New best");
            _best = Ui.Fitting(Ui.Write(Inside, "", Look.Small, Look.Quiet));
            _purse = Ui.Fitting(Ui.Write(Inside, "", Look.Small, Look.Quiet));
            _drive = new WordButton(Inside, Texts.DriveOn, PressLook.Plate);
            _drive.Press.Pressed += () => DriveOn?.Invoke();
            _next = new WordButton(Inside, Texts.NextJob, PressLook.Main);
            _next.Press.Pressed += () => NextJob?.Invoke();
        }

        private Row Add() => new Row
        {
            Name = Ui.Fitting(Ui.Write(Inside, "", Look.Body, Look.Text)),
            Value = Ui.Head(Inside, "", 18f, Look.Text, TextAlignmentOptions.CaplineRight),
            Line = Ui.Draw(Inside, Shape.Fill, Look.Border, "Rule"),
        };

        /// <summary>The best pay so far is written over when a job ends, so it is noted while the job runs.</summary>
        public void Remember()
        {
            Job job = _run.Delivery.Job;
            if (job != null) _bestBefore = _run.Best(Array.IndexOf(_run.jobs.All, job));
        }

        protected override void Fill()
        {
            Delivery.Receipt slip = _run.Delivery.Last;
            if (slip == null) return;
            bool lost = slip.Lost;
            _title.text = lost ? Texts.CargoLost : Texts.Delivered;
            _line.color = lost ? Look.Danger : Look.Signal;
            _job.text = slip.Job.Name + ", " + Say.With(Texts.FromTo, slip.Job.From.Name, slip.Job.To.Name);
            Set(_pay, !lost, Say.With(Texts.PayRow, Say.Whole(slip.Condition)), Say.Money(slip.Pay));
            Set(_bonus, !lost, slip.Bonus > 0 ? Texts.OnTime : Texts.TooLate, Say.Money(slip.Bonus));
            Set(_tow, !lost && slip.Tow > 0, Texts.PutBack, Say.Money(-slip.Tow));
            _note.gameObject.SetActive(lost);
            _total.text = Say.Money(slip.Total);
            _total.gameObject.SetActive(!lost);
            _totalWord.gameObject.SetActive(!lost);
            // The first time there is nothing to compare with, and what is not known is not claimed.
            bool compare = !lost && _bestBefore > 0, better = compare && slip.Total > _bestBefore;
            _flag.gameObject.SetActive(better);
            _best.gameObject.SetActive(compare);
            _best.text = better ? Say.With(Texts.NewBest, Say.Money(slip.Total - _bestBefore)) : compare ? Say.With(Texts.OldBest, Say.Money(_bestBefore)) : "";
            _best.color = better ? Look.Signal : Look.Quiet;
            _purse.text = Say.With(Texts.Purse, Say.Money(_run.Delivery.Money));
            Arrange();
        }

        private static void Set(Row row, bool on, string name, string value)
        {
            row.On = on;
            row.Name.text = name;
            row.Value.text = value;
            row.Name.gameObject.SetActive(on);
            row.Value.gameObject.SetActive(on);
            row.Line.gameObject.SetActive(on);
        }

        public override void Arrange()
        {
            float text = Options.TextScale, words = Mathf.Min(text, 1.15f), edge = Area.IsTablet ? 56f : 28f, width = Area.Size.x, high = Area.Size.y;
            float wide = Mathf.Min(380f * Mathf.Lerp(1f, text, 0.5f), width * 0.54f), x = width - edge - wide, row = (Area.IsTablet ? 44f : 36f) * Mathf.Lerp(1f, text, 0.7f), small = 18f * text;
            Vector4 beyond = Area.Beyond;
            float whole = width + beyond.x + beyond.z;
            Free = (beyond.x + x - 14f) / whole;
            _shade.Between(new Vector2(Free, 0f), new Vector2(Mathf.Max(0f, Free - 0.24f), 0f));
            float note = 0f;
            _note.fontSize = Look.Body * text;
            if (_note.gameObject.activeSelf) note = _note.GetPreferredValues(_note.text, wide, 0f).y;
            float all = 12f + 38f + 21f * text + 10f + 14f + 50f + small;
            foreach (Row r in new[] { _pay, _bonus, _tow }) if (r.On) all += row;
            if (_total.gameObject.activeSelf) all += 52f * words;
            if (_best.gameObject.activeSelf) all += small;
            if (note > 0f) all += note + 14f;
            float y = Mathf.Max(8f, (high - all) * (Area.IsTablet ? 0.6f : 0.5f));

            Ui.At(_line, x, y, 36f, 3f);
            _title.fontSize = Look.Title;
            Ui.At(_title, x, y + 12f, wide, 36f);
            y += 50f;
            Ui.Size(_job, Look.Body * text);
            Ui.At(_job, x, y, wide, 21f * text);
            y += 21f * text + 10f;
            foreach (Row r in new[] { _pay, _bonus, _tow })
            {
                if (!r.On) continue;
                float value = 92f * words;
                Ui.Size(r.Name, Look.Body * text);
                r.Value.fontSize = 18f * words;
                Ui.At(r.Name, x, y, wide - value - 8f, row);
                Ui.At(r.Value, x + wide - value, y, value, row);
                Ui.At(r.Line, x, y + row - 1f, wide, 1f);
                y += row;
            }
            if (note > 0f)
            {
                Ui.At(_note, x, y, wide, note);
                y += note + 14f;
            }
            if (_total.gameObject.activeSelf)
            {
                float line = 52f * words;
                _totalWord.fontSize = Look.Word * words;
                _total.fontSize = 34f * words;
                Ui.At(_totalWord, x, y, wide * 0.4f, line);
                Ui.At(_total, x + wide * 0.4f, y, wide * 0.6f, line);
                y += line;
            }
            Ui.Size(_best, Look.Small * text);
            Ui.Size(_purse, Look.Small * text);
            if (_best.gameObject.activeSelf)
            {
                float sign = _flag.gameObject.activeSelf ? 22f : 0f;
                Ui.At(_flag, x, y + (small - 16f) * 0.5f, 16f, 16f);
                Ui.At(_best, x + sign, y, wide - sign, small);
                y += small;
            }
            Ui.At(_purse, x, y, wide, small);
            y += small + 14f;
            float half = (wide - 10f) * 0.5f;
            _drive.Arrange(x, y, half, 50f, text);
            _next.Arrange(x + half + 10f, y, half, 50f, text);
        }
    }
}
