using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The controls and the small status display of the prototype. A release uses them until the new interface is accepted.</summary>
    public class OldTouchControls : MonoBehaviour, IDriverControls
    {
        public TruckInput input;

        private GUIStyle _label, _button;
        private readonly List<Rect> _used = new List<Rect>();
        private float _touchSteer;

        private TruckController truck => input.truck;
        private Winch winch => input.winch;
        private TruckSetup setup => input.setup;
        private RouteMap map => input.map;
        private DeliveryRun run => input.run;
        private DeliveryScreen delivery => input.delivery;
        private bool showTouchControls => input.showTouchControls;
        private bool Hooked => winch != null && winch.Hooked;

        /// <summary>True when a screen position is on a control, so the camera ignores it.</summary>
        public bool Owns(Vector2 screen)
        {
            Vector2 p = ToGui(screen);
            if ((setup != null && setup.Owns(p)) || (map != null && map.Owns(p)) || (delivery != null && delivery.Owns(p))) return true;
            if (!showTouchControls) return false;
            return LeftRect.Contains(p) || RightRect.Contains(p) || GasRect.Contains(p) || BrakeRect.Contains(p)
                || (Hooked && (ReelRect.Contains(p) || LetOutRect.Contains(p) || UnhookRect.Contains(p)))
                || new Rect(0f, 0f, Screen.width, ExtraRect(0).yMax).Contains(p);
        }

        private static float Unit => Screen.height / 12f;
        private static Rect LeftRect => new Rect(Pad.Left + Unit * 0.5f, Screen.height - Unit * 3f, Unit * 2.5f, Unit * 2.5f);
        private static Rect RightRect => new Rect(Pad.Left + Unit * 3.3f, Screen.height - Unit * 3f, Unit * 2.5f, Unit * 2.5f);
        private static Rect GasRect => new Rect(Screen.width - Pad.Right - Unit * 3f, Screen.height - Unit * 4f, Unit * 2.5f, Unit * 3.5f);
        private static Rect BrakeRect => new Rect(Screen.width - Pad.Right - Unit * 5.8f, Screen.height - Unit * 3f, Unit * 2.5f, Unit * 2.5f);
        private static Rect ToggleRect(int i) => new Rect(Screen.width - Pad.Right - Unit * (2.3f * (5 - i)), Unit * 0.3f, Unit * 2.1f, Unit * 1.1f);
        private static Rect ExtraRect(int i) => new Rect(Screen.width - Pad.Right - Unit * (2.3f * (3 - i)), Unit * 1.6f, Unit * 2.1f, Unit * 1.1f);
        private static Rect ReelRect => new Rect(Screen.width - Pad.Right - Unit * 3f, Screen.height - Unit * 5.9f, Unit * 2.5f, Unit * 1.6f);
        private static Rect LetOutRect => new Rect(Screen.width - Pad.Right - Unit * 5.8f, Screen.height - Unit * 5.9f, Unit * 2.5f, Unit * 1.6f);
        private static Rect UnhookRect => new Rect(Screen.width - Pad.Right - Unit * 3f, Screen.height - Unit * 7.3f, Unit * 2.5f, Unit * 1.1f);
        private static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y);

#if ENABLE_LEGACY_INPUT_MANAGER
        public void Read(out float steer, out float drive)
        {
            steer = drive = 0f;
            if (!showTouchControls) return;
            float touchSteer = 0f;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Vector2 p = ToGui(Input.GetTouch(i).position);
                if (setup != null && setup.Owns(p)) continue;
                if (LeftRect.Contains(p)) touchSteer -= 1f;
                if (RightRect.Contains(p)) touchSteer += 1f;
                if (GasRect.Contains(p)) drive += 1f;
                if (BrakeRect.Contains(p)) drive -= 1f;
            }
            _touchSteer = Mathf.MoveTowards(_touchSteer, touchSteer, 3f * Time.deltaTime);
            steer = _touchSteer;
        }

        public float Reel => (Held(ReelRect) ? 1f : 0f) - (Held(LetOutRect) ? 1f : 0f);

        /// <summary>A finger or the left mouse button is on a control.</summary>
        private static bool Held(Rect control)
        {
            if (Input.touchCount == 0) return Input.GetMouseButton(0) && control.Contains(ToGui(Input.mousePosition));
            for (int i = 0; i < Input.touchCount; i++) if (control.Contains(ToGui(Input.GetTouch(i).position))) return true;
            return false;
        }
#else
        public void Read(out float steer, out float drive) => steer = drive = 0f;
        public float Reel => 0f;
#endif

        private void OnGUI()
        {
            if (truck == null || truck.WheelCount == 0 || (map != null && map.Open)) return;
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label);
                _button = new GUIStyle(GUI.skin.button);
            }
            _label.fontSize = _button.fontSize = Mathf.RoundToInt(Unit * 0.38f);

            ref readonly TruckState now = ref truck.State;
            float sink = 0f;
            for (int i = 0; i < truck.WheelCount; i++) sink = Mathf.Max(sink, truck.WheelState(i).Sink);
            bool covered = Pad.OnPhone && setup != null && setup.Open;
            if (!covered) GUI.Label(new Rect(Pad.Left + Unit * 0.4f, ToggleRect(0).yMax + Unit * 0.1f, Screen.width - Unit * 7.7f, Unit * 3f),
                $"{Mathf.Abs(now.Speed) * 3.6f:0} km/h   Gear {now.GearLabel}   {now.EngineRpm:0} rpm\n" +
                $"Deepest wheel {sink * 100f:0} cm\n" +
                (showTouchControls ? "" : "WASD drive  Space handbrake  F AWD  G lock  Q gear mode  R recover\nE winch hook  X reel in  Z let out  J jobs  L load  M map  T setup"), _label);
            if (run != null && Pad.Button(ExtraRect(0), "Jobs", _button)) map.OpenJobs();
            if (map != null && Pad.Button(ExtraRect(1), "Map", _button)) map.Toggle();
            if (setup != null && Pad.Button(ExtraRect(2), "Setup", _button)) setup.Toggle();

            DriverInput switches = input.Switches;
            if (Pad.Button(ToggleRect(0), switches.AllWheelDrive ? "AWD on" : "AWD off", _button)) input.SwitchAllWheel();
            if (Pad.Button(ToggleRect(1), switches.DiffLock ? "Lock on" : "Lock off", _button)) input.SwitchLock();
            if (Pad.Button(ToggleRect(2), switches.Mode.ToString(), _button)) input.NextMode();
            if (Pad.Button(ToggleRect(3), switches.Handbrake ? "Park on" : "Park off", _button)) input.SwitchParkBrake();
            if (Pad.Button(ToggleRect(4), "Recover", _button)) input.Recover();
            if (winch != null) WinchControls();

            if (!showTouchControls) return;
            // Drawn as boxes: Update reads the touches, so several can be held at once.
            if (!covered)
            {
                GUI.Box(LeftRect, "Left", _button);
                GUI.Box(RightRect, "Right", _button);
            }
            GUI.Box(GasRect, "Drive", _button);
            GUI.Box(BrakeRect, "Brake\nReverse", _button);
        }

        private void WinchControls()
        {
            if (winch.Hooked)
            {
                string state = winch.Cable == CableState.Stalled ? "stalled" : winch.Cable == CableState.Loose ? "cable loose" : winch.Cable == CableState.NoPull ? "tight, no pull" : $"pulling {winch.ShownPull / 9810f:0.0} t";
                GUI.Label(new Rect(Screen.width - Unit * 8.8f, UnhookRect.y, Unit * 5.6f, Unit * 1.1f), $"Winch {winch.Length:0} m\n{state}", _label);
                GUI.Box(ReelRect, "Reel in", _button);
                GUI.Box(LetOutRect, "Let out", _button);
                if (Pad.Button(UnhookRect, "Unhook", _button)) winch.Unhook();
                return;
            }
            // A button on each thing the cable can reach; the first is what E takes.
            Camera view = Camera.main;
            _used.Clear();
            _used.Add(new Rect(0f, 0f, Screen.width - Unit * 7.4f, ToggleRect(0).yMax + Unit * (showTouchControls ? 1.1f : 2.1f)));
            _used.Add(new Rect(0f, 0f, Screen.width, ExtraRect(0).yMax));
            for (int i = 0; view != null && i < winch.InReach.Count; i++)
            {
                WinchAnchor anchor = winch.InReach[i];
                if (anchor == null) continue;
                Vector3 at = view.WorldToScreenPoint(anchor.Centre);
                if (at.z < 0f) continue;
                float wide = Unit * (showTouchControls ? 2.1f : 1.8f), high = Unit * (showTouchControls ? 1.1f : 0.8f);
                var spot = new Rect(at.x - wide * 0.5f, Screen.height - at.y - high * 0.5f, wide, high);
                if ((setup != null && setup.Owns(spot.center)) || (map != null && map.Owns(spot.center)) || (delivery != null && delivery.Owns(spot.center))) continue;
                if (_used.Exists(other => other.Overlaps(spot))) continue; // one on top of another cannot be pressed
                _used.Add(spot);
                if (Pad.Button(spot, i == 0 && !showTouchControls ? "Hook (E)" : "Hook", _button))
                {
                    winch.Hook(anchor);
                    return;
                }
            }
        }
    }
}
