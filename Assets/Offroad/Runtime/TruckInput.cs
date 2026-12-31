using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Turns what the driver does into commands for the truck: the keyboard here, fingers through <see cref="IDriverControls"/>. Holds
    /// the switches that stay as they are. Needs Active Input Handling set to "Input Manager (Old)" or "Both" in Player Settings.
    /// </summary>
    public class TruckInput : MonoBehaviour
    {
        public TruckController truck;
        public Winch winch;
        public TruckSetup setup;
        public RouteMap map;
        public DeliveryRun run;
        public DeliveryScreen delivery;
        /// <summary>Null in releases, while the trailer is on trial.</summary>
        public TrailerUse trailer;
        public bool showTouchControls;

        private bool _allWheelDrive, _diffLock, _handbrake, _asleep;
        private GearMode _mode = GearMode.Auto;
        private int _held;

        /// <summary>The switches that stay as they are: drive, lock, parking brake and gears.</summary>
        public DriverInput Switches => new DriverInput { AllWheelDrive = _allWheelDrive, DiffLock = _diffLock, Handbrake = _handbrake, Mode = _mode, Hold = Held };

        /// <summary>What the fingers do. Who draws the controls puts itself here.</summary>
        public IDriverControls Controls { get; set; }

        /// <summary>How far the pedals are pressed, by a finger or a key: -1 back to 1 forward.</summary>
        public float Wanted { get; private set; }

        /// <summary>The back button of a phone, or Escape, with no map or setup open that it closes.</summary>
        public event System.Action Back;

        /// <summary>A page is open: nothing drives the truck, and only the back button counts.</summary>
        public bool Asleep
        {
            get => _asleep;
            set
            {
                if (value && !_asleep) LetGo();
                _asleep = value;
            }
        }

        public void Restore(bool allWheelDrive, bool diffLock, bool handbrake, GearMode mode)
        {
            _allWheelDrive = allWheelDrive;
            _diffLock = diffLock;
            _handbrake = handbrake;
            _mode = mode;
        }

        /// <summary>As if hands and feet had left the controls. The switches stay.</summary>
        public void LetGo()
        {
            Wanted = 0f;
            if (truck == null) return;
            truck.SteerInput = 0f;
            truck.Input = Switches;
            if (winch != null) winch.Reel = 0f;
        }

        public void SwitchAllWheel() => _allWheelDrive = !_allWheelDrive;
        public void SwitchLock() => _diffLock = !_diffLock;
        public void SwitchParkBrake() => _handbrake = !_handbrake;
        public void NextMode() => _mode = (GearMode)(((int)_mode + 1) % 4);

        /// <summary>The gears are for the driver to change.</summary>
        public bool ByHand => NewInterface.CanChange && Options.Is(Option.GearsByHand);

        /// <summary>The gear the driver holds. It begins with the one that is in, so that switching over changes nothing. 0: the truck chooses.</summary>
        private int Held => !ByHand ? _held = 0 : _held > 0 || truck == null || truck.State.Gear < 1 ? _held : _held = truck.State.Gear;

        /// <summary>One gear up or down.</summary>
        public void Shift(int step)
        {
            if (Held > 0 && _mode == GearMode.Auto) _held = Mathf.Clamp(_held + step, 1, truck.powertrain.Gears.Length);
        }

        public void Recover()
        {
            if (winch != null) winch.Unhook();
            truck.Recover();
            if (run != null) run.Towed();
        }

        private bool Hooked => winch != null && winch.Hooked;

        /// <summary>True when a screen position is on a control, so the camera ignores it.</summary>
        public bool OwnsScreenPoint(Vector2 screen) => _asleep || (Controls != null && Controls.Owns(screen));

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
                else Back?.Invoke();
            }
            if (_asleep) return;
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
            if (Input.GetKeyDown(KeyCode.F)) SwitchAllWheel();
            if (Input.GetKeyDown(KeyCode.G)) SwitchLock();
            if (Input.GetKeyDown(KeyCode.Q)) NextMode();
            if (Input.GetKeyDown(KeyCode.Alpha1)) Shift(-1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Shift(1);
            if (Input.GetKeyDown(KeyCode.R)) Recover();
            if (Input.GetKeyDown(KeyCode.H) && trailer != null) trailer.Press();
            if (Input.GetKeyDown(KeyCode.E) && winch != null)
            {
                if (winch.Hooked) winch.Unhook();
                else winch.HookBest();
            }

            float steer = Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow);
            float drive = Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow);
            if (Controls != null)
            {
                Controls.Read(out float fingers, out float pedals);
                steer += fingers;
                drive += pedals;
            }

            truck.SteerInput = Mathf.Clamp(steer, -1f, 1f);
            if (Hooked) winch.Reel = Mathf.Clamp(Key(KeyCode.X, KeyCode.X) - Key(KeyCode.Z, KeyCode.Z) + (Controls != null ? Controls.Reel : 0f), -1f, 1f);
            Wanted = Mathf.Clamp(drive, -1f, 1f);

            var driver = new DriverInput
            {
                Drive = Wanted,
                Handbrake = _handbrake || Input.GetKey(KeyCode.Space),
                AllWheelDrive = _allWheelDrive,
                DiffLock = _diffLock,
                Mode = _mode,
                Hold = Held,
            };
            truck.Input = Hooked ? winch.Assist(driver) : driver;
        }

        private static float Key(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f;
#endif
    }
}
