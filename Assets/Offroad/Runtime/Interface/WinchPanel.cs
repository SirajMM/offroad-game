using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The winch by the steering thumb: a round button while it is stowed, and cable, pull and the two directions while it is hooked.</summary>
    public class WinchPanel
    {
        private const float Tonne = 9810f; // N

        private readonly Winch _winch;
        private readonly Image _plate, _track, _pull;
        private readonly TMP_Text _cable, _state, _pullWord, _outWord;
        private readonly Image _pullPlate, _outPlate, _pullIcon, _outIcon;
        private readonly HoldArea _in, _out;
        private int _shownLength = -1, _shownPull = -1, _shownState = -1;
        private bool _shownIn, _shownOut;
        private float _shownBar = -1f;

        public readonly RoundButton Stowed;
        public readonly Press Unhook;
        public HoldArea PullIn => _in;
        public HoldArea LetOut => _out;
        public RectTransform Rect => _plate.rectTransform;

        /// <param name="stowed">What the button for the stowed winch lies on.</param>
        public WinchPanel(Winch winch, Transform still, Transform stowed)
        {
            _winch = winch;
            Stowed = new RoundButton(stowed, Shape.Hook, Texts.UseWinch, Look.Signal);
            _plate = Ui.Plate(still, Look.Panel, "Winch");
            _track = Ui.Draw(_plate.transform, Shape.Fill, Look.Track, "Pull track");
            Hold("Pull in", Texts.PullIn, Shape.PullIn, out _in, out _pullPlate, out _pullIcon, out _pullWord);
            Hold("Let out", Texts.LetOut, Shape.LetOut, out _out, out _outPlate, out _outIcon, out _outWord);
            Unhook = Press.Make(_plate.transform, "Unhook", PressLook.Plate);
            Unhook.Marks(Ui.Draw(Unhook.transform, Shape.Close, Look.Text));
            // Its own canvas, below the plate: these change while it pulls.
            RectTransform values = Ui.Apart("Values", _plate.transform);
            _cable = Ui.Head(values, "", Look.Body, Look.Text);
            _state = Ui.Write(values, "", Look.Small, Look.Quiet);
            _pull = Ui.Draw(values, Shape.Fill, Look.Signal, "Pull");
            Ui.Reserve(_cable, "CABLE 000 m");
            Ui.Reserve(_state, Texts.Stalled);
        }

        private void Hold(string name, string word, Shape shape, out HoldArea area, out Image plate, out Image icon, out TMP_Text text)
        {
            plate = Ui.Plate(_plate.transform, Look.Glass, name);
            plate.raycastTarget = true;
            area = plate.gameObject.AddComponent<HoldArea>();
            icon = Ui.Draw(plate.transform, shape, Look.Text);
            text = Ui.Head(plate.transform, word, 12f, Look.Text, TextAlignmentOptions.Capline);
        }

        public static float High(float text) => 10f + 20f * text + 17f * text + 14f + 58f + 10f;

        /// <param name="bottom">Its lower edge, from the top of the page.</param>
        public void Arrange(float x, float bottom, float width, float text)
        {
            float high = High(text), line = 20f * text, y = 10f;
            Ui.At(_plate, x, bottom - high, width, high);
            _cable.fontSize = Look.Body * text;
            _state.fontSize = Look.Small * text;
            Ui.At(_cable, 12f, y, width - 24f - 48f, line);
            Ui.At(_state, 12f, y + line, width - 24f - 48f, 17f * text);
            Ui.At(Unhook.Rect, width - 48f - 6f, 6f, 48f, Mathf.Max(48f, y + line + 17f * text - 10f));
            RectTransform cross = (RectTransform)Unhook.transform.Find(Shape.Close.ToString());
            Ui.Middle(cross, 24f, Unhook.Rect.sizeDelta.y * 0.5f, 20f, 20f);
            y += line + 17f * text + 5f;
            Ui.At(_track, 12f, y, width - 24f - 52f, 4f); // ends before the button
            Ui.At(_pull, 12f, y, width - 24f - 52f, 4f);
            y += 9f;
            float half = (width - 24f - 8f) * 0.5f;
            Button(_pullPlate, _pullIcon, _pullWord, 12f, y, half, text);
            Button(_outPlate, _outIcon, _outWord, 12f + half + 8f, y, half, text);
            _shownLength = _shownPull = _shownState = -1;
            _shownBar = -1f;
        }

        private static void Button(Image plate, Image icon, TMP_Text word, float x, float y, float width, float text)
        {
            Ui.At(plate, x, y, width, 58f);
            Ui.At(icon, (width - 26f) * 0.5f, 6f, 26f, 26f);
            word.fontSize = 12f * Mathf.Min(text, 1.2f);
            Ui.At(word, 0f, 34f, width, 18f);
        }

        /// <param name="open">False hides both, for as long as something else needs the place.</param>
        public void Show(bool open)
        {
            bool hooked = _winch.Hooked;
            if (_plate.gameObject.activeSelf != (open && hooked)) _plate.gameObject.SetActive(open && hooked);
            if (Stowed.Press.gameObject.activeSelf != (open && !hooked)) Stowed.Shown = open && !hooked;
            if (!open || !hooked) return;
            int metres = Mathf.RoundToInt(_winch.Length);
            if (metres != _shownLength)
            {
                _shownLength = metres;
                _cable.SetText(Texts.Cable, metres);
            }
            CableState state = _winch.Cable;
            bool pulls = state == CableState.Pulls, stalled = state == CableState.Stalled;
            int pull = pulls ? Mathf.RoundToInt(_winch.ShownPull / Tonne * 10f) : -1;
            if ((int)state != _shownState)
            {
                _shownState = (int)state;
                _shownPull = -2;
                if (!pulls) _state.text = stalled ? Texts.Stalled : state == CableState.Loose ? Texts.Loose : Texts.NoPull;
                _state.color = stalled ? Look.Danger : pulls ? Look.Text : Look.Quiet;
                _pull.color = stalled ? Look.Danger : Look.Signal;
            }
            if (pulls && pull != _shownPull)
            {
                _shownPull = pull;
                _state.SetText(Texts.Pull, pull * 0.1f);
            }
            float bar = Mathf.Clamp01(_winch.ShownPull / _winch.config.MaxPull);
            if (Mathf.Abs(bar - _shownBar) > 0.005f)
            {
                _shownBar = bar;
                _pull.rectTransform.localScale = new Vector3(bar, 1f, 1f);
            }
            Lit(_winch.Reel > 0.05f, ref _shownIn, _pullIcon, _pullWord);
            Lit(_winch.Reel < -0.05f, ref _shownOut, _outIcon, _outWord);
        }

        private static void Lit(bool on, ref bool shown, Image icon, TMP_Text word)
        {
            if (on == shown) return;
            shown = on;
            icon.color = word.color = on ? Look.Signal : Look.Text;
        }
    }
}
