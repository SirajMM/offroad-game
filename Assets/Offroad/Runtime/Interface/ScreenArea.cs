using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The screen the pages are laid out on: how many points it is wide and high inside the safe area, and the canvases on it. One
    /// place works out the scale, so a phone, a narrow phone and a tablet differ only by the size a page is given.
    /// </summary>
    public class ScreenArea
    {
        private const float Phone = 430f, Tablet = 820f; // points from top to bottom
        private readonly Transform _root;
        private readonly List<Canvas> _canvases = new List<Canvas>();
        private readonly List<RectTransform> _insides = new List<RectTransform>();
        private Camera _through;
        private Vector2 _pixels;
        private Rect _safe, _givenSafe;
        private bool _news;

        public ScreenArea(Transform root)
        {
            _root = root;
            Fit();
        }

        /// <summary>Points inside the safe area.</summary>
        public Vector2 Size { get; private set; }
        /// <summary>Pixels for one point.</summary>
        public float Scale { get; private set; }
        /// <summary>What lies outside the safe area, points: left, top, right, bottom. Pictures may go there, words and buttons not.</summary>
        public Vector4 Beyond { get; private set; }
        /// <summary>A tablet is not a larger phone: controls sit lower and further out, and the map is larger.</summary>
        public bool IsTablet => Size.y > 600f;
        /// <summary>What the canvases are drawn through, or null when they lie on the screen itself.</summary>
        public Camera Through => _through;

        /// <summary>A canvas over the whole screen. Its first child covers the safe area only.</summary>
        public Canvas Add(string name, int order, out RectTransform inside)
        {
            var o = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            o.transform.SetParent(_root, false);
            var canvas = o.GetComponent<Canvas>();
            canvas.sortingOrder = order;
            // Letters need more than a place and a colour in each corner.
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            inside = Ui.Child("Inside", o.transform);
            _canvases.Add(canvas);
            _insides.Add(inside);
            Fit(canvas, inside);
            return canvas;
        }

        /// <summary>A place on the screen, pixels from the bottom left, as points from the top left of the safe area.</summary>
        public Vector2 ToPage(Vector2 screen) => new Vector2((screen.x - _safe.xMin) / Scale, (_safe.yMax - screen.y) / Scale);

        /// <summary>Looks whether the screen is another one now: turned round, folded, a window pulled larger. True when it is.</summary>
        public bool Changed()
        {
            Vector2 pixels = _through != null ? new Vector2(_through.pixelWidth, _through.pixelHeight) : new Vector2(Screen.width, Screen.height);
            Rect safe = _through != null ? _givenSafe : Screen.safeArea;
            bool news = _news;
            _news = false;
            if (pixels == _pixels && safe == _safe) return news;
            Fit();
            return true;
        }

        /// <summary>Draws the pages through a camera, for a picture of any size. Null: on the screen again.</summary>
        /// <param name="safe">Pixels from the bottom left.</param>
        public void ShowThrough(Camera camera, Rect safe)
        {
            _through = camera;
            _givenSafe = safe;
            _news = true;
            Fit();
        }

        private void Fit()
        {
            _pixels = _through != null ? new Vector2(_through.pixelWidth, _through.pixelHeight) : new Vector2(Screen.width, Screen.height);
            _safe = _through != null ? _givenSafe : Screen.safeArea;
            Scale = _pixels.y / PointsHigh(_pixels, _through == null && Application.isMobilePlatform ? Screen.dpi : 0f);
            Size = _safe.size / Scale;
            Beyond = new Vector4(_safe.xMin, _pixels.y - _safe.yMax, _pixels.x - _safe.xMax, _safe.yMin) / Scale;
            for (int i = 0; i < _canvases.Count; i++) if (_canvases[i] != null) Fit(_canvases[i], _insides[i]);
        }

        /// <summary>430 on a phone, up to 820 on a tablet. By its real size where the device knows it, else by its shape.</summary>
        public static float PointsHigh(Vector2 pixels, float dotsPerInch)
        {
            if (dotsPerInch > 100f) return Mathf.Clamp(pixels.y / dotsPerInch * 160f, Phone, Tablet);
            return Mathf.Lerp(Tablet, Phone, Mathf.InverseLerp(4f / 3f, 16f / 9f, pixels.x / Mathf.Max(1f, pixels.y)));
        }

        private void Fit(Canvas canvas, RectTransform inside)
        {
            canvas.renderMode = _through != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = _through;
            canvas.planeDistance = 1f;
            canvas.scaleFactor = Scale;
            inside.anchorMin = new Vector2(_safe.xMin / _pixels.x, _safe.yMin / _pixels.y);
            inside.anchorMax = new Vector2(_safe.xMax / _pixels.x, _safe.yMax / _pixels.y);
            inside.offsetMin = inside.offsetMax = Vector2.zero;
        }
    }
}
