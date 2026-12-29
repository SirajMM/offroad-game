using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// Stands before the player while the game is built, one step in each picture, and says which one it is at. No percentage: how long
    /// a step takes is not known before. It lies in the scene, so the page for a failed start switches it off like everything else.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class LoadingPage : MonoBehaviour
    {
        private static int _tip = -1;

        private ScreenArea _screen;
        private Wordmark _name;
        private TMP_Text _step, _tipText;
        private Image _tipIcon;
        private Image[] _parts;
        private IEnumerator<string> _work;
        private Action<Exception> _failed;
        private Camera _view;
        private int _seen, _done;

        /// <summary>Everything is built and starts with the next picture.</summary>
        public bool Built { get; private set; }

        /// <param name="steps">Gives the name of each step before it does it.</param>
        /// <param name="count">How many there are.</param>
        /// <param name="failed">Gets what went wrong; no further step is done.</param>
        public static LoadingPage Show(IEnumerator<string> steps, int count, Action<Exception> failed)
        {
            var page = new GameObject("Loading page").AddComponent<LoadingPage>();
            page._work = steps;
            page._failed = failed;
            page.Make(count);
            return page;
        }

        private void Make(int count)
        {
            _screen = new ScreenArea(transform);
            Canvas canvas = _screen.Add("Loading", 90, out RectTransform inside);
            Image ground = Ui.Draw(canvas.transform, Shape.Fill, Look.Ground, "Ground");
            ground.raycastTarget = true;
            ground.transform.SetAsFirstSibling();
            _name = new Wordmark(inside);
            _step = Ui.Write(inside, "", 15f, Look.Text);
            _parts = new Image[count];
            for (int i = 0; i < count; i++) _parts[i] = Ui.Draw(inside, Shape.Fill, Look.Track, "Step");
            // Another tip than the last time; the first one is left to chance.
            _tip = (_tip < 0 ? Environment.TickCount & 0xff : _tip + 1) % Texts.Tips.Length;
            _tipIcon = Ui.Draw(inside, Shape.Wrench, Look.Signal);
            _tipText = Ui.Write(inside, Texts.Tips[_tip], 15f, Look.Quiet, TextAlignmentOptions.TopLeft);
            _tipText.textWrappingMode = TextWrappingModes.Normal;
            Arrange();
            _view = Camera.main;
            if (_view != null) { _seen = _view.cullingMask; _view.cullingMask = 0; } // half a world behind a closed page costs time
        }

        /// <summary>For pictures.</summary>
        public ScreenArea Area => _screen;
        public void LayOut() => Arrange();
        public string Step => _step.text;

        private void Arrange()
        {
            float text = Options.TextScale, x = _screen.IsTablet ? 72f : 48f, wide = _screen.Size.x - x * 2f, high = _screen.Size.y;
            _name.Arrange(x, high * 0.2f, wide);
            float y = high * 0.2f + 78f + 40f, gap = 5f, one = (wide - gap * (_parts.Length - 1)) / _parts.Length;
            _step.fontSize = 15f * text;
            Ui.At(_step, x, y, wide, 22f * text);
            y += 22f * text + 10f;
            for (int i = 0; i < _parts.Length; i++) Ui.At(_parts[i], x + i * (one + gap), y, one, 3f);
            _tipText.fontSize = 15f * text;
            float column = Mathf.Min(wide - 34f, 560f * text), tip = _tipText.GetPreferredValues(_tipText.text, column, 0f).y;
            Ui.At(_tipIcon, x, high - 36f - tip, 20f, 20f);
            Ui.At(_tipText, x + 32f, high - 36f - tip, column, tip);
        }

        /// <summary>The step that is under way.</summary>
        public void Say(string step)
        {
            if (_step.text == step) return;
            _step.text = step;
            for (int i = 0; i < _parts.Length; i++) _parts[i].color = i < _done ? Look.Signal : Look.Track;
            _done++;
        }

        // After everybody else in the frame: what a step puts into the scene starts together, in its order, at the beginning of the next one.
        private void LateUpdate()
        {
            if (_screen.Changed()) Arrange();
            if (_work == null) return;
            try
            {
                if (_work.MoveNext()) { Say(_work.Current); return; }
            }
            catch (Exception error)
            {
                _work = null;
                _failed(error);
                return;
            }
            _work = null;
            Built = true;
            Uncover();
        }

        private void Uncover()
        {
            if (_view != null) _view.cullingMask = _seen;
            _view = null;
        }

        /// <summary>The game is ready.</summary>
        public void Close() => Destroy(gameObject);
    }
}
