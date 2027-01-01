using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    [Serializable]
    public class AxleSetup
    {
        [Tooltip("Position along the truck, metres. Forward is positive.")]
        public float z;
        [Tooltip("Height of the wheel centre at full compression, local metres.")]
        public float mountHeight;
        [Tooltip("Distance between the wheel centres, metres.")]
        public float trackWidth;
        [Tooltip("1 steers fully, 0 not at all, negative steers against the front.")]
        [Range(-1f, 1f)] public float steer;
        public AxleDrive drive = new AxleDrive();
        public Transform leftVisual;
        public Transform rightVisual;
    }

    /// <summary>
    /// Ray-cast truck. Its values come from <see cref="VehicleBuilder"/>. This class reads the ground and applies forces; the physics itself is in
    /// Offroad.Core, which has no Unity code and is tested on its own.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class TruckController : MonoBehaviour
    {
        private const float MostLoad = 100000f; // kg; only keeps nonsense out, a bed carries far less

        [Tooltip("What kind of truck this is, the Id of its description. Saved games name it.")]
        public string type;
        public AxleSetup[] axles = Array.Empty<AxleSetup>();
        public TyreConfig tyre;
        public SuspensionConfig suspension = SuspensionPreset.All[0].Suspension.Copy();
        public PowertrainConfig powertrain;

        [Header("Body")]
        public Vector3 centreOfMass;
        [Tooltip("Weight the springs are made for, kg. A lighter truck rides higher.")]
        public float designMass;
        [Tooltip("Load on the bed, kg, and its middle, local metres.")]
        public float load;
        public Vector3 loadPosition;
        [Tooltip("Drag coefficient times frontal area, m².")]
        public float dragArea;
        [Tooltip("Raises the sideways tyre force, metres. More is harder to roll over.")]
        public float rollAssist;

        [Header("Steering")]
        public float lowSpeedAngle;
        public float highSpeedAngle;
        public float highSpeed;
        [Tooltip("Degrees per second.")]
        public float steerRate;

        [Header("Ground")]
        public LayerMask groundMask = ~(1 << 2); // everything except Ignore Raycast
        public Surface defaultSurface;

        /// <summary>What the driver wants, set every frame. Anything may be handed in: what cannot be is made harmless here.</summary>
        public DriverInput Input { get => _input; set => _input = value.Checked(); }
        /// <summary>-1 left .. 1 right.</summary>
        public float SteerInput { get => _steerInput; set => _steerInput = Driverless ? 0f : Mathx.Command(value); }

        /// <summary>Where the wheels leave ruts on the land, or null: then only the patches of mud keep them. Set by <see cref="RouteRuts"/>.</summary>
        public RutStore Ruts { get => _ruts; set { _ruts = value; value?.Ready(); } } // the room for them is made here, while the game loads or a setting is changed, and not under way
        private RutStore _ruts;

        private readonly WheelOnGround _ground = new WheelOnGround();
        private Rigidbody _body;
        private Powertrain _powertrain;
        private Wheel[] _wheels;
        private bool _wheelsShown; // since the truck was last set down
        private WheelContact[] _contacts;
        private float[] _compression, _springForce, _steerAngle, _spin;
        private float _steer, _steerPivot, _kerbMass, _steerInput;
        private DriverInput _input;
        private SoilBeds _soils;
        private float _soilsFor; // bar

        /// <summary>First step of milestone A14, for tests and trials only, until the owner agrees to it: with a list of grounds here, wheels sink into measured soils by what they press on them. Null as in every game today.</summary>
        public Grounds SoilGrounds
        {
            get => _soilGrounds;
            set
            {
                if (value != _soilGrounds) _soils = null;
                _soilGrounds = value;
                Solves();
            }
        }
        private Grounds _soilGrounds;

        private SoilBed SoilUnder(in Surface ground)
        {
            if (SoilGrounds == null) return null;
            if (_soils == null || _soilsFor != tyre.Pressure) (_soils, _soilsFor) = (new SoilBeds(tyre, SoilGrounds), tyre.Pressure);
            return _soils.Under(ground);
        }

        private TruckState _state;
        private WheelState[] _wheelStates;

        /// <summary>The truck as the last physics step left it: for everybody who shows, plays or counts something.</summary>
        public ref readonly TruckState State => ref _state;
        /// <summary>0 until the truck is built. Index is axle * 2 + side, 0 left, 1 right.</summary>
        public int WheelCount => _wheelStates?.Length ?? 0;
        public ref readonly WheelState WheelState(int wheel) => ref _wheelStates[wheel];

        /// <summary>The moving parts themselves, for saving and for tests. Everybody else reads <see cref="State"/>.</summary>
        public Powertrain Powertrain => _powertrain;
        /// <inheritdoc cref="Powertrain"/>
        public IReadOnlyList<Wheel> Wheels => _wheels;
        /// <summary>How the load slides on the bed. Null while it is one with the truck, as it is without the trial of loose cargo.</summary>
        public LooseLoad Loose { get; private set; }
        private Vector3 _loadVelocity;
        private bool _loadKnown; // its speed one step ago; not after the truck was set down
        /// <summary>The engine has stopped and gives nothing. The driver can still brake and steer. False without the trial of water.</summary>
        public bool EngineDead { get; set; }

        /// <summary>On trial, <see cref="Core.Powertrain.CanStall"/>: a gear the driver holds can drag the engine down until it stops.</summary>
        public bool CanStall
        {
            get => _powertrain.CanStall;
            set => _powertrain.CanStall = value;
        }

        /// <summary>On trial, docs/plans/differentials.md: other differentials from now on. Null, as in every game today: the ones the truck always had.</summary>
        public DrivelineSpec Differentials
        {
            get => _powertrain.Driveline?.Spec;
            set => _powertrain.Use(value);
        }

        /// <summary>What is left of a command without an engine: the brake.</summary>
        private DriverInput Rolling(DriverInput input)
        {
            if (Mathf.Abs(Speed) < 0.3f || input.Drive * Speed >= 0f) input.Drive = 0f;
            input.FreeRoll = input.Drive == 0f; // it would hold the truck with its brakes otherwise
            return input;
        }

        /// <summary>Forward speed, m/s.</summary>
        public float Speed { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (axles.Length > 0) Initialise();
        }

        /// <summary>Where a wheel touches the ground. False while it is in the air.</summary>
        public bool TryGetContact(int wheel, out Vector3 point, out Vector3 forward, out bool mud)
        {
            WheelContact c = _contacts[wheel];
            point = c.Point;
            forward = c.Forward;
            mud = c.Mud != null;
            return _wheels[wheel].Grounded;
        }

        /// <summary>Call this after changing axles or configuration from code.</summary>
        public void Initialise()
        {
            if (_body == null) _body = GetComponent<Rigidbody>();
            if (_kerbMass <= 0f) _kerbMass = _body.mass;
            SetLoad(load);
            _body.linearDamping = 0f;
            _body.angularDamping = 0.05f;
            _body.interpolation = RigidbodyInterpolation.Interpolate;

            int count = axles.Length * 2;
            _wheels = new Wheel[count];
            for (int i = 0; i < count; i++) _wheels[i] = new Wheel();
            _contacts = new WheelContact[count];
            _compression = new float[count];
            _springForce = new float[count];
            MakeSinking(count);
            _steerAngle = new float[count];
            _spin = new float[count];

            var drives = new AxleDrive[axles.Length];
            float pivot = 0f;
            int fixedAxles = 0;
            for (int a = 0; a < axles.Length; a++)
            {
                drives[a] = axles[a].drive;
                if (Mathf.Abs(axles[a].steer) > 0.01f) continue;
                pivot += axles[a].z;
                fixedAxles++;
            }
            _steerPivot = fixedAxles > 0 ? pivot / fixedAxles : 0f;
            _powertrain = new Powertrain(powertrain, tyre, drives);
            _wheelStates = new WheelState[count];
            MakeGiving();
            if (_given != null) SetLoad(load);
            Record();
        }

        /// <summary>Copies what others may know. Last in every step, and after the truck was put somewhere.</summary>
        private void Record()
        {
            _state = new TruckState
            {
                Speed = Speed,
                EngineRpm = _powertrain.Rpm,
                EngineMaxRpm = powertrain.MaxRpm,
                EngineLoad = _powertrain.EngineLoad,
                Stalled = _powertrain.Stalled,
                Starting = _powertrain.Starting,
                FuelRate = FuelUse.Rate(powertrain, _powertrain.EngineTorque(_powertrain.Rpm), _powertrain.Rpm, _powertrain.EngineLoad),
                Throttle = _powertrain.Throttle,
                Brake = _powertrain.Brake,
                ClutchSlip = _powertrain.ClutchSlip,
                ClutchTorque = _powertrain.ClutchLoad,
                Mode = _powertrain.Mode,
                Gear = _powertrain.Gear + 1,
                Reversing = _powertrain.Reversing,
                Shifting = _powertrain.Shifting,
                AllWheelDrive = _input.AllWheelDrive,
                DiffLock = _input.DiffLock,
                Handbrake = _input.Handbrake,
                Load = load,
            };
            for (int i = 0; i < _wheels.Length; i++)
                _wheelStates[i] = Core.WheelState.Of(_wheels[i], tyre, Compression(i), _steerAngle[i], _contacts[i].Mud != null);
            if (Driverless) SwitchOff();
        }

        /// <summary>Weight and balance with this much on the bed.</summary>
        public void SetLoad(float kilograms)
        {
            load = kilograms > 0f ? Mathf.Min(kilograms, MostLoad) : 0f; // also when it is not a number
            _body.mass = _kerbMass - _fuelGone + load;
            Balance();
        }

        /// <summary>The middle of truck and load, with the load where it lies now and without the fuel that is gone.</summary>
        private void Balance()
        {
            Vector3 at = loadPosition;
            if (Loose != null) at += new Vector3(Loose.X, 0f, Loose.Z);
            _body.centerOfMass = (centreOfMass * _kerbMass - TankPlace * _fuelGone + at * load) / _body.mass;
            if (_given != null) Weigh(_body.centerOfMass);
            else _body.ResetInertiaTensor();
        }

        /// <summary>From now on the load slides like this one, or with null not at all.</summary>
        public void LetSlide(LooseLoad loose)
        {
            Loose = loose;
            _loadKnown = false;
            Balance();
        }

        private void RestLoad()
        {
            Loose?.Stop();
            _loadKnown = false;
        }

        /// <summary>What lies on the bed feels gravity less the truck's own acceleration there. As it speeds up against the truck, it pushes it back.</summary>
        private void StepLoose(float dt)
        {
            Vector3 at = transform.TransformPoint(loadPosition + new Vector3(Loose.X, 0f, Loose.Z)), velocity = _body.GetPointVelocity(at), felt = Physics.gravity - (velocity - _loadVelocity) / dt;
            bool known = _loadKnown;
            _loadVelocity = velocity;
            _loadKnown = true;
            if (!known || load <= 0f) return;
            felt = transform.InverseTransformDirection(felt) / Mathx.Gravity;
            float x = Loose.X, z = Loose.Z;
            (float right, float ahead) = Loose.Step(felt.z, felt.x, -felt.y, dt);
            _body.AddForceAtPosition(transform.TransformDirection(new Vector3(-right, 0f, -ahead)) * load, at);
            if (Loose.X != x || Loose.Z != z) Balance();
        }

        /// <summary>How far a wheel is pushed up, 0 hanging to 1 at the stop.</summary>
        public float Compression(int wheel) => _compression[wheel] / suspension.Travel;

        /// <summary>The middle of a wheel in the physics, in the world.</summary>
        public Vector3 WheelMiddle(int wheel) => HubAt(wheel, _compression[wheel]);

        /// <summary>Puts the truck somewhere else, standing still.</summary>
        public void MoveTo(Vector3 ground, float yaw)
        {
            _body.position = transform.position = ground;
            _body.rotation = transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
            Recover();
        }

        /// <summary>
        /// Puts the truck back where it stood in an earlier session, standing still. Set its springs, tyres and load first. How far
        /// the springs are pushed in follows from place and ground. Then ask <see cref="Hold"/> whether it can stay like that.
        /// </summary>
        /// <param name="sink">How deep each wheel was, m. Taken over as far as the ground there allows it now.</param>
        public void Restore(Vector3 position, Quaternion rotation, IReadOnlyList<float> sink)
        {
            ForgetStand();
            Stand(position, rotation);
            _powertrain.Reset();
            _steer = 0f;
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].Reset();
                _wheels[i].Sink = sink.Count == _wheels.Length ? Mathf.Max(0f, sink[i]) : 0f;
                _contacts[i] = default; // so that the wheels leave their hollows in ground that is new
            }
            Rest();
            Record();
        }

        /// <summary>
        /// Lets the tyres hold the truck from the first moment, as they do when it has stood there for a while; otherwise it slides
        /// a hand's breadth down a slope until they grip. And checks that weight, springs, tyres and cable hold each other: if not,
        /// truck or ground have changed since, and it would jump.
        /// </summary>
        /// <param name="pull">What else holds it, such as the winch cable, N, and where.</param>
        /// <param name="stretch">How the tyres were stretched, three values for each wheel. Worked out from the weight when it does not fit.</param>
        /// <param name="load">The load on each wheel then, N, and the mass. Used when something else carries part of the truck.</param>
        /// <param name="most">How hard it may start to move, g.</param>
        /// <returns>Null, or why it cannot stand like this. Then <see cref="SetDown"/> has to find out how it can.</returns>
        public string Hold(Vector3 pull, Vector3 at, IReadOnlyList<float> stretch, IReadOnlyList<float> load, float mass, float most)
        {
            // On its side or roof it stays there. A restart must not be a free recovery.
            if (transform.up.y < 0.5f) return Blocked();
            if (stretch.Count == _wheels.Length * 3)
            {
                for (int i = 0; i < _wheels.Length; i++) _wheels[i].Stretch = (stretch[i * 3], stretch[i * 3 + 1], stretch[i * 3 + 2]);
                if (_given != null) Rest(); // the stretched tread carries along the springs too
                (Vector3 push, Vector3 turn) = Unrest(pull, at);
                if (Mathf.Max(push.magnitude, turn.magnitude) < most) return Blocked();
                // Hung up on a rock: what the rock carries is not known, but nothing has changed if every wheel carries what it did.
                bool same = load.Count == _wheels.Length && Mathf.Abs(mass - _body.mass) < 1f && Touches();
                for (int i = 0; same && i < _wheels.Length; i++) same = Mathf.Abs(_wheels[i].Load - load[i]) < 0.02f * mass * Mathx.Gravity;
                if (same) return Blocked();
            }
            StretchTyres(pull);
            float jump = Jump(Unrest(pull, at));
            return jump < most ? Blocked() : $"it would start with {jump:0.00} g";
        }

        /// <summary>
        /// Stands the truck near a place on the ground as it is now, in balance, so that it neither drops nor jumps. The wheels
        /// keep their depth as far as the ground allows it.
        /// </summary>
        /// <returns>Null, or why it cannot stand there. It is then still there.</returns>
        public string SetDown(Vector3 near, Quaternion rotation)
        {
            LetGo = null;
            Vector3 ahead = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            Quaternion heading = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead) : Quaternion.identity;
            string problem = OnGround(near, heading, out Vector3 place, out rotation);
            // On a slope the truck leans out over its wheels; they go that much further up, so that it stays where it was.
            if (problem == null) problem = OnGround(near - Vector3.ProjectOnPlane(place - near, rotation * Vector3.up), heading, out place, out rotation);
            if (problem != null) return problem;
            ForgetStand();
            return _given != null && !SlidesAsBefore ? BalanceHeld(near, place, rotation) : Balance(place, rotation, true, out _);
        }

        /// <summary>From here down and round, a little at a time, until springs and weight are equal.</summary>
        /// <param name="thoroughly">By small steps too when the quick search finds nothing.</param>
        /// <param name="jump">What is left over there, g.</param>
        private string Balance(Vector3 place, Quaternion rotation, bool thoroughly, out float jump)
        {
            Stand(place, rotation);
            Vector3 centre = _body.centerOfMass;
            int count = _wheels.Length;
            (float rate, float pitch, float roll) = Rates(centre);
            float ease = 0.6f, last = float.MaxValue;
            jump = 0f;
            if (_given != null && !SettlesAsBefore)
            {
                jump = Settle(centre, rate * count, pitch, roll);
                if (jump <= Bearable || !thoroughly) return Stays(jump);
                // Only the small steps may say that there is no balance to be found.
                Stand(place, rotation);
            }
            int before = _given != null && !SettlesAsBefore ? Tries : 0;
            for (int n = 0; n < 150; n++)
            {
                Tries = before + n + 1;
                Rest();
                StretchTyres(Vector3.zero);
                (Vector3 push, Vector3 turn) = Unrest(Vector3.zero, Vector3.zero);
                jump = Jump((push, turn));
                if (jump < Still) break;
                if (jump > last) ease = Mathf.Max(0.05f, ease * 0.7f);
                last = jump;
                float g = Physics.gravity.magnitude;
                float rise = Mathf.Clamp(push.y * g * _body.mass / (rate * count) * ease, -0.1f, 0.1f);
                float nod = Mathf.Clamp(turn.x * g / Arm * _body.inertiaTensor.x / pitch * ease, -0.05f, 0.05f), lean = Mathf.Clamp(turn.z * g / Arm * _body.inertiaTensor.z / roll * ease, -0.05f, 0.05f);
                Move(centre, rise, nod, lean);
            }
            return Stays(jump);
        }

        /// <summary>One spring, N/m, and all of them against nodding and leaning round this point, N m/rad.</summary>
        private (float Rate, float Pitch, float Roll) Rates(Vector3 centre)
        {
            float rate = SuspensionModel.SpringRate(suspension, designMass / _wheels.Length), pitch = 0f, roll = 0f;
            for (int i = 0; i < _wheels.Length; i++)
            {
                Vector3 arm = MountPosition(i) - centre;
                pitch += rate * arm.z * arm.z;
                roll += rate * arm.x * arm.x;
            }
            return (rate, pitch, roll);
        }

        /// <returns>Null, or why it cannot stay where it was set down.</returns>
        private string Stays(float jump)
        {
            if (jump > Bearable) return "it finds no balance";
            if (Vector3.Angle(transform.up, Vector3.up) > 45f) return "it is too steep";
            for (int i = 0; i < _wheels.Length; i++) if (_wheels[i].Grounded && !_contacts[i].IsGround) return $"wheel {i} would stand on something";
            return Blocked();
        }

        /// <summary>A little up, m, and round, rad, about its middle; along the ground it stays where it is held.</summary>
        private void Move(Vector3 centre, float rise, float nod, float lean)
        {
            Vector3 stays = transform.TransformPoint(centre) + transform.up * rise;
            Quaternion next = transform.rotation * Quaternion.Euler(nod * Mathf.Rad2Deg, 0f, lean * Mathf.Rad2Deg);
            Vector3 to = stays - next * centre;
            if (_held is Vector3 held) to = held + next * Vector3.up * Vector3.Dot(to - held, next * Vector3.up);
            Stand(to, next);
        }

        /// <summary>Along the ground under all wheels, and so high that the first one just touches.</summary>
        private string OnGround(Vector3 near, Quaternion heading, out Vector3 place, out Quaternion rotation)
        {
            int count = _wheels.Length;
            var ground = new Vector3[count];
            Vector3 middle = Vector3.zero, mounts = Vector3.zero;
            place = near;
            rotation = heading;
            for (int i = 0; i < count; i++)
            {
                Vector3 mount = MountPosition(i), p = near + heading * new Vector3(mount.x, 0f, mount.z);
                p.y = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, near.y + 60f, p.z), Vector3.down, 140f, groundMask, QueryTriggerInteraction.Ignore))
                    if (hit.point.y > p.y && _ground.ZoneOf(hit.collider) != null) p.y = hit.point.y; // trees and buildings have no zone
                if (p.y == float.MinValue) return "there is no ground";
                ground[i] = p;
                middle += p / count;
                mounts += mount / count;
            }
            Vector3 forward = Vector3.zero, right = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                forward += (ground[i] - middle) * (MountPosition(i).z - mounts.z);
                right += (ground[i] - middle) * (MountPosition(i).x - mounts.x);
            }
            Vector3 up = Vector3.Cross(forward, right).normalized;
            rotation = Quaternion.LookRotation(forward, up);
            float highest = 0f;
            foreach (Vector3 p in ground) highest = Mathf.Max(highest, Vector3.Dot(p - middle, up));
            place = middle - rotation * mounts + up * (suspension.Travel + tyre.Radius + highest);
            return null;
        }

        /// <summary>What a trailer does to it at the hook, N, in the axes of the world, and where. Only for setting it down with <see cref="Hold"/>; while driving the coupling itself pushes.</summary>
        public (Vector3 Force, Vector3 At) Towed { get; set; }

        private const float Bearable = 0.05f; // g; with more left over it may not stay there
        private const float Still = 0.003f; // g; less than this is as good as nothing
        private const float Arm = 2.5f; // m; turning is judged by what it does this far from the middle, about where the axles are

        /// <summary>What springs and ground cannot hold, g. Along the ground and round its own axis the truck may slide, that is not a jump.</summary>
        private static float Jump((Vector3 Push, Vector3 Turn) unrest) => Mathf.Max(Mathf.Abs(unrest.Push.y), Mathf.Abs(unrest.Turn.x), Mathf.Abs(unrest.Turn.z));

        /// <summary>How hard the truck would start to move and to turn if it were let go now, g, in its own axes.</summary>
        private (Vector3 Push, Vector3 Turn) Unrest(Vector3 pull, Vector3 at)
        {
            Vector3 centre = transform.TransformPoint(_body.centerOfMass);
            Vector3 force = Physics.gravity * _body.mass + pull + Towed.Force, torque = Vector3.Cross(at - centre, pull) + Vector3.Cross(Towed.At - centre, Towed.Force);
            if (_given != null) (force, torque) = GivingAtRest(pull, at);
            else for (int i = 0; i < _wheels.Length; i++)
            {
                if (!_wheels[i].Grounded) continue;
                WheelContact c = _contacts[i];
                (float along, float side) = Standing(i);
                Vector3 first = c.Normal * _wheels[i].Load + c.Forward * along, second = c.Right * side;
                force += first + second;
                torque += Vector3.Cross(c.Point - centre, first) + Vector3.Cross(c.Point + transform.up * rollAssist - centre, second);
            }
            Vector3 turn = transform.InverseTransformDirection(torque), inertia = _body.inertiaTensor;
            float g = Physics.gravity.magnitude;
            return (transform.InverseTransformDirection(force) / (_body.mass * g), new Vector3(turn.x / inertia.x, turn.y / inertia.y, turn.z / inertia.z) * (Arm / g));
        }

        /// <summary>Shares out what the ground has to give besides the springs, by the load on each wheel.</summary>
        private void StretchTyres(Vector3 pull)
        {
            Vector3 rest = -(Physics.gravity * _body.mass + pull + Towed.Force);
            float total = 0f;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_given != null) rest -= _wall[i];
                if (!_wheels[i].Grounded) continue;
                rest -= _contacts[i].Normal * _wheels[i].Load; // at rest the same as the spring, but for the weight of a wheel that has one
                total += Carries(i);
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].Stretch = default;
                if (!_wheels[i].Grounded || total <= 0f) continue;
                Vector3 share = rest * (Carries(i) / total);
                if (Bends) BendingTyre.Hold(TyreOf(i), _wheels[i], Vector3.Dot(share, _contacts[i].Forward), Vector3.Dot(share, _contacts[i].Right));
                else TyreModel.Hold(TyreOf(i), _wheels[i], Vector3.Dot(share, _contacts[i].Forward), Vector3.Dot(share, _contacts[i].Right));
            }
        }

        // On a beam the springs say little about the wheels: one that hangs in the air has a pressed spring too.
        private float Carries(int i) => _beams != null ? _wheels[i].Load : _springForce[i];

        /// <summary>Whether the body itself, not a wheel, rests on something.</summary>
        private bool Touches()
        {
            foreach (BoxCollider part in GetComponents<BoxCollider>())
                foreach (Collider other in Physics.OverlapBox(transform.TransformPoint(part.center), part.size * 0.5f + Vector3.one * 0.03f, transform.rotation, groundMask, QueryTriggerInteraction.Ignore))
                    if (other.attachedRigidbody != _body) return true;
            return false;
        }

        private string Blocked()
        {
            foreach (BoxCollider part in GetComponents<BoxCollider>())
                foreach (Collider other in Physics.OverlapBox(transform.TransformPoint(part.center), part.size * 0.5f, transform.rotation, groundMask, QueryTriggerInteraction.Ignore))
                    if (other.attachedRigidbody != _body && Physics.ComputePenetration(part, transform.position, transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.15f)
                        return $"it would be {depth:0.0} m inside {other.name}";
            return null;
        }

        private void Stand(Vector3 position, Quaternion rotation)
        {
            _body.position = transform.position = position;
            _body.rotation = transform.rotation = rotation;
            if (_given != null) _body.position = position; // turning it moves it by the last bit, by how much hangs on how it was turned before
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _wheelsShown = false;
            Damage?.SetDown();
            RestLoad();
            ForgetSinking();
            Physics.SyncTransforms();
        }

        /// <summary>Where the wheels touch and what the springs carry when nothing moves. The next physics step goes on from there.</summary>
        private void Rest()
        {
            float sprungMass = designMass / _wheels.Length;
            if (_given != null)
            {
                RestGiving(sprungMass);
                return;
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                const float still = 1e9f; // so much time that no damper works
                ProbeGround(i, sprungMass, still);
                Wheel w = _wheels[i];
                if (!w.Grounded || w.Sink <= TyreModel.MostSink(TyreOf(i), w.Surface)) continue;
                w.Sink = TyreModel.MostSink(TyreOf(i), w.Surface);
                ProbeGround(i, sprungMass, still);
            }
            WheelOnGround.AntiRoll(suspension, sprungMass, _wheels, _compression, _springForce);
            foreach (Wheel w in _wheels) w.Load = 0f;
            for (int i = 0; i < _wheels.Length; i++) if (_wheels[i].Grounded) _wheels[i].Load = _springForce[i];
        }

        /// <summary>Puts the truck back on its wheels where it stands.</summary>
        public void Recover()
        {
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position += Vector3.up * 1.5f;
            _body.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            // The wheels are looked for from the transform. Without this it follows only with the next picture, and a step before that finds them deep in the ground.
            transform.SetPositionAndRotation(_body.position, _body.rotation);
            foreach (Wheel wheel in _wheels) wheel.Reset();
            Damage?.SetDown();
            Array.Clear(_compression, 0, _compression.Length);
            ForgetSinking();
            if (_given != null) foreach (GivingWheel wheel in _given) wheel.Place(0f, 0f);
            if (_beams != null) foreach (SolidAxle beam in _beams) beam.Place(0f, 0f, 0f, 0f);
            _powertrain.Reset();
            RestLoad();
            Record();
        }

        private void FixedUpdate()
        {
            if (_wheels == null) return;
            float dt = Time.fixedDeltaTime;
            Speed = Vector3.Dot(_body.linearVelocity, transform.forward);
            float sprungMass = designMass / _wheels.Length;

            UpdateSteering(dt);
            if (Damage != null) FeelDamage();
            if (_fuel != null) FeelFuel();
            if (_given == null)
            {
                if (_solves) BeforeSinking();
                for (int i = 0; i < _wheels.Length; i++) ProbeGround(i, sprungMass, dt);
                WheelOnGround.AntiRoll(suspension, sprungMass, _wheels, _compression, _springForce);
                if (_solves) AskSprings(sprungMass, dt);
            }
            else if (_beams == null)
            {
                FollowSprings();
                for (int i = 0; i < _wheels.Length; i++) ProbeGiving(i, sprungMass, dt);
                WeightFollows();
                BarOfGiving(sprungMass);
            }
            else
            {
                FollowSprings();
                for (int a = 0; a < _beams.Length; a++) ProbeBeam(a, dt);
                WeightFollows();
                PressSprings(sprungMass);
            }

            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                if (_given == null) w.Load = w.Grounded ? _springForce[i] : 0f;
                if (_solves && _given == null) SinkSteadily(i, dt);
                else if (_given != null) SinkGiving(i, dt);
                else TyreModel.StepSink(TyreOf(i), w, _kerbMass / _wheels.Length * Mathx.Gravity, dt);
                if (!w.Grounded) continue;
                WheelOnGround.Feel(_body, _contacts[i], w, _given != null ? AgainstBody(i) : Vector3.zero);
            }

            if (Driverless) RollAlone(dt);
            else _powertrain.Step(_wheels, EngineDead || EngineBroken ? Rolling(Input) : Input, Speed, dt);
            Damage?.Step(_wheels, _powertrain.Rpm, _powertrain.ClutchSlip, _powertrain.ClutchLoad, dt, _given != null ? _pressedIn : null);

            if (_beams != null) for (int a = 0; a < _beams.Length; a++) PushBeam(a, sprungMass, dt);
            else for (int i = 0; i < _wheels.Length; i++)
            {
                if (_given != null)
                {
                    PushGiving(i, sprungMass, dt);
                    continue;
                }
                Wheel w = _wheels[i];
                if (!w.Grounded) continue;
                WheelContact c = _contacts[i];
                _body.AddForceAtPosition(c.Normal * w.Load + c.Forward * w.ForceLong, c.Point);
                _body.AddForceAtPosition(c.Right * w.ForceLat, c.Point + transform.up * rollAssist);
            }

            if (_given != null) GiveWeight();
            for (int i = 0; i < _wheels.Length; i++) LeaveRut(i);

            Vector3 v = _body.linearVelocity;
            _body.AddForce(-0.5f * 1.2f * dragArea * v.magnitude * v);
            if (Loose != null) StepLoose(dt);
            Record();
        }

        private void UpdateSteering(float dt)
        {
            float max = Steering.MaxAngle(lowSpeedAngle, highSpeedAngle, Speed, highSpeed);
            _steer = Mathf.MoveTowards(_steer, _steerInput * max, steerRate * dt);
            for (int a = 0; a < axles.Length; a++)
            {
                float centre = _steer * axles[a].steer;
                float wheelbase = axles[a].z - _steerPivot;
                float half = axles[a].trackWidth * 0.5f;
                _steerAngle[a * 2] = Steering.WheelAngle(centre, wheelbase, -half);
                _steerAngle[a * 2 + 1] = Steering.WheelAngle(centre, wheelbase, half);
            }
        }

        private Vector3 MountPosition(int wheel)
        {
            AxleSetup axle = axles[wheel / 2];
            float x = axle.trackWidth * (wheel % 2 == 0 ? -0.5f : 0.5f);
            return new Vector3(x, axle.mountHeight, axle.z);
        }

        private void ProbeGround(int i, float sprungMass, float dt)
        {
            Vector3 up = transform.up;
            float previous = _compression[i];
            _compression[i] = _ground.Find(transform.TransformPoint(MountPosition(i)), up, Quaternion.AngleAxis(_steerAngle[i], up) * transform.forward, Damage?.Low(i) ?? tyre, suspension.Travel, groundMask, defaultSurface, _wheels[i], ref _contacts[i]);
            _springForce[i] = _wheels[i].Grounded
                ? SuspensionModel.Force(Damage == null ? suspension : Damage.Suspension(i, suspension), sprungMass, _compression[i], (_compression[i] - previous) / dt)
                : 0f;
            if (!_wheels[i].Grounded) return;
            _wheels[i].Soil = SoilUnder(_wheels[i].Surface);
            WheelOnGround.LookAhead(_wheels[i], _contacts[i], tyre, Ruts);
        }

        private void LeaveRut(int i)
        {
            if (Ruts != null) WheelOnGround.PressLand(_wheels[i], ref _contacts[i], HubAt(i, _compression[i]) - transform.up * tyre.Radius, tyre, Ruts);
            WheelOnGround.LeaveRut(_wheels[i], ref _contacts[i], tyre);
        }

        private void Update()
        {
            if (_wheels == null) return;
            // They glide with the time of the game. Set down behind a menu, where time stands still, they have to be there at once.
            float follow = _wheelsShown ? 1f - Mathf.Exp(-30f * Time.deltaTime) : 1f;
            _wheelsShown = true;
            for (int i = 0; i < _wheels.Length; i++)
            {
                AxleSetup axle = axles[i / 2];
                Transform visual = i % 2 == 0 ? axle.leftVisual : axle.rightVisual;
                if (visual == null) continue;
                _spin[i] = Mathf.Repeat(_spin[i] + _wheels[i].AngularSpeed * Mathf.Rad2Deg * Time.deltaTime, 360f);
                Vector3 target = MountPosition(i) + Vector3.down * (suspension.Travel - _compression[i]);
                visual.localPosition = Vector3.Lerp(visual.localPosition, target, follow);
                visual.localRotation = Quaternion.Euler(0f, 0f, _beams != null ? _beams[i / 2].Lean * Mathf.Rad2Deg : 0f) * Quaternion.Euler(0f, _steerAngle[i], 0f) * Quaternion.Euler(_spin[i], 0f, 0f);
            }
        }
    }
}
