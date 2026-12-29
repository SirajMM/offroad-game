using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Keyboard and on-screen touch controls, with a small status display. Needs Active Input Handling set
    /// to "Input Manager (Old)" or "Both" in Player Settings.
    /// </summary>
    public class TruckInput : MonoBehaviour
    {
        public TruckController truck;
        public Winch winch;
        public TruckSetup setup;
        public RouteMap map;
        public DeliveryRun run;
        public DeliveryScreen delivery;
        public bool showTouchControls;

        private bool _allWheelDrive, _diffLock, _handbrake;
        private GearMode _mode = GearMode.Auto;
        private float _touchSteer;

        /// <summary>The switches that stay as they are: drive, lock, parking brake and gears.</summary>
        public DriverInput Switches => new DriverInput { AllWheelDrive = _allWheelDrive, DiffLock = _diffLock, Handbrake = _handbrake, Mode = _mode };

        public void Restore(bool allWheelDrive, bool diffLock, bool handbrake, GearMode mode)
        {
            _allWheelDrive = allWheelDrive;
            _diffLock = diffLock;
            _handbrake = handbrake;
            _mode = mode;
        }

        private bool Hooked => winch != null && winch.Hooked;
        private GUIStyle _label, _button;
        private readonly System.Collections.Generic.List<Rect> _used = new System.Collections.Generic.List<Rect>();

        /// <summary>True when a screen position is on a control, so the camera ignores it.</summary>
        public bool OwnsScreenPoint(Vector2 screen)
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

        private void Awake()
        {
            showTouchControls |= Application.isMobilePlatform;
#if !ENABLE_LEGACY_INPUT_MANAGER
            Debug.LogError("Set Player Settings > Active Input Handling to 'Input Manager (Old)' or 'Both'.");
#endif
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void Update()
        {
            if (truck == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) // the back button on a phone
            {
                if (map != null && map.Open) map.Toggle();
                else if (setup != null && setup.Open) setup.Toggle();
            }
            if (Input.GetKeyDown(KeyCode.M) && map != null) map.Toggle();
            if (Input.GetKeyDown(KeyCode.T) && setup != null) setup.Toggle();
            if (Input.GetKeyDown(KeyCode.J) && map != null) map.OpenJobs();
            if (Input.GetKeyDown(KeyCode.L) && run != null) run.Handle();
            if (map != null) map.HideCorner = setup != null && setup.Open;
            if (map != null && map.Open)
            {
                if (setup != null && setup.Open) setup.Toggle();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F)) _allWheelDrive = !_allWheelDrive;
            if (Input.GetKeyDown(KeyCode.G)) _diffLock = !_diffLock;
            if (Input.GetKeyDown(KeyCode.Q)) NextMode();
            if (Input.GetKeyDown(KeyCode.R)) Recover();
            if (Input.GetKeyDown(KeyCode.E) && winch != null)
            {
                if (winch.Hooked) winch.Unhook();
                else winch.HookBest();
            }

            float steer = Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow);
            float drive = Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow);

            if (showTouchControls)
            {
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
                steer += _touchSteer;
            }

            truck.SteerInput = Mathf.Clamp(steer, -1f, 1f);
            float reel = Key(KeyCode.X, KeyCode.X) - Key(KeyCode.Z, KeyCode.Z);
            if (Hooked)
            {
                if (Held(ReelRect)) reel += 1f;
                if (Held(LetOutRect)) reel -= 1f;
                winch.Reel = Mathf.Clamp(reel, -1f, 1f);
            }

            var driver = new DriverInput
            {
                Drive = Mathf.Clamp(drive, -1f, 1f),
                Handbrake = _handbrake || Input.GetKey(KeyCode.Space),
                AllWheelDrive = _allWheelDrive,
                DiffLock = _diffLock,
                Mode = _mode,
            };
            truck.Input = Hooked ? winch.Assist(driver) : driver;
        }

        /// <summary>A finger or the left mouse button is on a control.</summary>
        private static bool Held(Rect control)
        {
            if (Input.touchCount == 0) return Input.GetMouseButton(0) && control.Contains(ToGui(Input.mousePosition));
            for (int i = 0; i < Input.touchCount; i++) if (control.Contains(ToGui(Input.GetTouch(i).position))) return true;
            return false;
        }

        private static float Key(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f;
#endif

        private void Recover()
        {
            if (winch != null) winch.Unhook();
            truck.Recover();
            if (run != null) run.Towed();
        }

        private void NextMode() => _mode = (GearMode)(((int)_mode + 1) % 4);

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

            if (Pad.Button(ToggleRect(0), _allWheelDrive ? "AWD on" : "AWD off", _button)) _allWheelDrive = !_allWheelDrive;
            if (Pad.Button(ToggleRect(1), _diffLock ? "Lock on" : "Lock off", _button)) _diffLock = !_diffLock;
            if (Pad.Button(ToggleRect(2), _mode.ToString(), _button)) NextMode();
            if (Pad.Button(ToggleRect(3), _handbrake ? "Park on" : "Park off", _button)) _handbrake = !_handbrake;
            if (Pad.Button(ToggleRect(4), "Recover", _button)) Recover();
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
                string state = winch.Stalled ? "stalled" : winch.Tension < 500f ? "cable loose" : $"pulling {winch.Tension / 9810f:0.0} t";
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
