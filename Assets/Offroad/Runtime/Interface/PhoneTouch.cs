using System;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial and off: the phone lets the hand feel blows, a winch at its limit and wheels that spin on the spot. Reads the copy of the truck's state after each step.
    /// On Android by the short touches the system has for its own buttons, which need no permission and are silent where the player switched them off for the whole phone.
    /// docs/plans/vibration.md.
    /// </summary>
    [DefaultExecutionOrder(900)] // after the truck has written down its step
    public class PhoneTouch : MonoBehaviour
    {
        private TruckController _truck;
        private Winch _winch;
        private TouchEar _ear;
        private Action<Core.Touch> _hand;

        /// <summary>For the tests: what was told, instead of the phone.</summary>
        public Action<Core.Touch> Instead { private get; set; }

        public static void Add(TruckController truck, Winch winch)
        {
            var it = truck.gameObject.AddComponent<PhoneTouch>();
            (it._truck, it._winch) = (truck, winch);
        }

        private void FixedUpdate()
        {
            if (!Options.Is(Option.Vibration)) { _ear = null; return; }
            _ear ??= new TouchEar();
            _ear.Begin(_truck.State, Time.fixedDeltaTime);
            for (int i = 0; i < _truck.WheelCount; i++) _ear.Add(_truck.WheelState(i), _truck.suspension);
            if (_winch != null && _winch.Hooked) _ear.Winch(_winch.Tension / Mathf.Max(1f, _winch.config.MaxPull));
            Core.Touch now = _ear.End();
            if (now == Core.Touch.None) return;
            if (Instead != null) Instead(now);
            else (_hand ??= Hand())(now);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // android.view.HapticFeedbackConstants, all there since Android 6, the oldest the game runs on: CLOCK_TICK, CONTEXT_CLICK, LONG_PRESS.
        private static readonly int[] Feedback = { 0, 4, 6, 0 };

        // Not Handheld.Vibrate: it knows one length only, and Unity asks for the permission to vibrate as soon as it is in the code.
        private static Action<Core.Touch> Hand()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject view = null;
                var all = new AndroidJavaRunnable[Feedback.Length]; // made once, so that a blow makes little garbage
                for (int i = 0; i < all.Length; i++)
                {
                    int kind = Feedback[i];
                    all[i] = () =>
                    {
                        if (view == null)
                        {
                            using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
                            view = window.Call<AndroidJavaObject>("getDecorView");
                        }
                        view.Call<bool>("performHapticFeedback", kind);
                    };
                }
                return touch => activity.Call("runOnUiThread", all[(int)touch]); // a view belongs to that thread
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning("No vibration: " + error.Message);
                return _ => { };
            }
        }
#else
        private static Action<Core.Touch> Hand() => _ => { }; // a computer has nothing to hold; iOS is open
#endif
    }
}
