#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Offroad
{
    /// <summary>
    /// Shows the new interface on a made-up screen of any size and takes real pictures of it, together with the world behind it. The
    /// colour grading does not touch the pages, as on a phone.
    /// </summary>
    internal class MadeUpScreen
    {
        private readonly string _folder;
        private RenderTexture _world, _layer;
        private Camera _pages;

        public MadeUpScreen(string folder) => _folder = folder;

        public Camera Pages => _pages;
        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <param name="edge">Pixels a camera hole and round corners take at the left and right.</param>
        public void Use(ScreenArea area, int width, int height, int edge)
        {
            Leave();
            Width = width;
            Height = height;
            _world = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _layer = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            Camera.main.targetTexture = _world;
            _pages = new GameObject("Pages").AddComponent<Camera>();
            _pages.enabled = false;
            _pages.targetTexture = _layer;
            _pages.cullingMask = 1 << 5;
            _pages.clearFlags = CameraClearFlags.SolidColor;
            _pages.allowHDR = _pages.allowMSAA = false;
            _pages.nearClipPlane = 0.1f;
            _pages.farClipPlane = 10f;
            area.ShowThrough(_pages, new Rect(edge, 0f, width - edge * 2f, height));
        }

        public void Leave()
        {
            if (_pages != null)
            {
                if (Camera.main != null) Camera.main.targetTexture = null;
                Object.Destroy(_pages.gameObject);
            }
            _pages = null;
            if (_world != null) { Object.Destroy(_world); Object.Destroy(_layer); }
        }

        /// <summary>
        /// The world with the pages over it. Unity draws canvases only for the camera they belong to, so they are drawn alone, once on
        /// black and once on white: from the two follows how much of the world each pixel lets through.
        /// </summary>
        public void Snap(string name)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                foreach (Transform part in canvas.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            Camera.main.Render();
            Color[] world = Read(_world, TextureFormat.RGBA32), black = Alone(Color.black), white = Alone(Color.white);
            for (int i = 0; i < world.Length; i++)
            {
                Color w = world[i].linear, b = black[i], c = white[i];
                world[i] = new Color(b.r + w.r * (c.r - b.r), b.g + w.g * (c.g - b.g), b.b + w.b * (c.b - b.b)).gamma;
            }
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.SetPixels(world);
            File.WriteAllBytes(Path.Combine(_folder, $"{name}-{Width}x{Height}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private Color[] Alone(Color ground)
        {
            _pages.backgroundColor = ground;
            _pages.Render();
            return Read(_layer, TextureFormat.RGBAHalf);
        }

        private Color[] Read(RenderTexture from, TextureFormat format)
        {
            RenderTexture.active = from;
            var image = new Texture2D(Width, Height, format, false, format != TextureFormat.RGBA32);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            Color[] pixels = image.GetPixels();
            Object.Destroy(image);
            return pixels;
        }
    }

    /// <summary>A finger on the glass, handed to the pages the way Unity's own input module does it.</summary>
    internal class MadeUpFinger
    {
        private readonly PointerEventData _data;
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        public MadeUpFinger(int number) => _data = new PointerEventData(EventSystem.current) { pointerId = number, button = PointerEventData.InputButton.Left };

        public GameObject On { get; private set; }

        private void Look(Vector2 at)
        {
            _data.delta = at - _data.position;
            _data.position = at;
            Hits.Clear();
            EventSystem.current.RaycastAll(_data, Hits);
            _data.pointerCurrentRaycast = Hits.Count > 0 ? Hits[0] : default;
            On = _data.pointerCurrentRaycast.gameObject;
        }

        public MadeUpFinger Down(Vector2 at)
        {
            Look(at);
            _data.pressPosition = at;
            _data.pointerPressRaycast = _data.pointerCurrentRaycast;
            _data.dragging = false;
            _data.useDragThreshold = true;
            _data.eligibleForClick = true;
            GameObject down = On == null ? null : ExecuteEvents.ExecuteHierarchy(On, _data, ExecuteEvents.pointerDownHandler);
            _data.pointerClick = On == null ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(On);
            _data.pointerPress = down != null ? down : _data.pointerClick;
            _data.pointerDrag = On == null ? null : ExecuteEvents.GetEventHandler<IDragHandler>(On);
            if (_data.pointerDrag != null) ExecuteEvents.Execute(_data.pointerDrag, _data, ExecuteEvents.initializePotentialDrag);
            return this;
        }

        public void Move(Vector2 to)
        {
            Look(to);
            if (_data.pointerDrag == null) return;
            if (!_data.dragging && (!_data.useDragThreshold || (to - _data.pressPosition).magnitude >= EventSystem.current.pixelDragThreshold))
            {
                ExecuteEvents.Execute(_data.pointerDrag, _data, ExecuteEvents.beginDragHandler);
                _data.dragging = true;
            }
            if (!_data.dragging) return;
            if (_data.pointerPress != _data.pointerDrag)
            {
                // The button below a list that moves is let go without being pressed.
                if (_data.pointerPress != null) ExecuteEvents.Execute(_data.pointerPress, _data, ExecuteEvents.pointerUpHandler);
                _data.eligibleForClick = false;
                _data.pointerPress = null;
            }
            ExecuteEvents.Execute(_data.pointerDrag, _data, ExecuteEvents.dragHandler);
        }

        public void Up()
        {
            if (_data.pointerPress != null) ExecuteEvents.Execute(_data.pointerPress, _data, ExecuteEvents.pointerUpHandler);
            GameObject now = On == null ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(On);
            if (_data.pointerClick != null && now == _data.pointerClick && _data.eligibleForClick) ExecuteEvents.Execute(_data.pointerClick, _data, ExecuteEvents.pointerClickHandler);
            if (_data.pointerDrag != null && _data.dragging) ExecuteEvents.Execute(_data.pointerDrag, _data, ExecuteEvents.endDragHandler);
            _data.dragging = false;
            _data.pointerPress = _data.pointerClick = _data.pointerDrag = null;
        }
    }
}
#endif
