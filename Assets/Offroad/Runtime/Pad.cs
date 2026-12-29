using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Buttons for any finger. Unity's own GUI.Button follows only the first finger on the screen, so it cannot be
    /// pressed while another finger holds the drive button. With a mouse these are ordinary buttons.
    /// </summary>
    public static class Pad
    {
        private static readonly Dictionary<int, Vector2> Starts = new Dictionary<int, Vector2>();
        private static readonly List<int> Used = new List<int>();
        private static int _frame = -1;

        public static bool OnPhone => Application.isMobilePlatform;

        /// <summary>Pixels to keep free at the sides for the camera hole and rounded corners.</summary>
        public static float Left => OnPhone ? Screen.safeArea.xMin : 0f;
        public static float Right => OnPhone ? Screen.width - Screen.safeArea.xMax : 0f;

        /// <summary>Pixels at the left that an open panel hides on a phone. The panel sets it.</summary>
        public static float Covered { get; set; }

        /// <summary>Draws what follows larger on a phone, growing up and out from a point; returns the page to go back to.</summary>
        public static Matrix4x4 Grow(Vector2 from, float by)
        {
            Matrix4x4 page = GUI.matrix;
            if (OnPhone && Covered <= 0f) GUI.matrix = page * Matrix4x4.TRS(from * (1f - by), Quaternion.identity, new Vector3(by, by, 1f));
            return page;
        }

        public static bool Button(Rect at, string text, GUIStyle style)
        {
            if (!OnPhone) return GUI.Button(at, text, style);
            if (Event.current.type != EventType.Repaint) return false;
            bool held = false, pressed = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            Track();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (Used.Contains(touch.fingerId) || !Starts.TryGetValue(touch.fingerId, out Vector2 start)) continue;
                if (!at.Contains(Local(start)) || !at.Contains(Local(touch.position))) continue;
                held = true;
                if (touch.phase != TouchPhase.Ended) continue;
                pressed = true;
                Used.Add(touch.fingerId); // what this opens must not take the same tap
            }
#endif
            style.Draw(at, new GUIContent(text), held, held, false, false);
            return pressed;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private static void Track()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            Used.Clear();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began) Starts[touch.fingerId] = touch.position;
            }
        }
#endif

        private static Vector2 Local(Vector2 screen) => GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
    }
}
