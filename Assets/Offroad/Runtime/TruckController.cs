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
        public float trackWidth = 2.1f;
        [Tooltip("1 steers fully, 0 not at all, negative steers against the front.")]
        [Range(-1f, 1f)] public float steer;
        public AxleDrive drive = new AxleDrive();
        public Transform leftVisual;
        public Transform rightVisual;
    }

    /// <summary>
    /// Ray-cast truck. This class reads the ground and applies forces; the physics itself is in
    /// Offroad.Core, which has no Unity code and is tested on its own.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TruckController : MonoBehaviour
    {
        private const int RaysPerWheel = 5;
        private const float RayArc = 55f; // degrees either side of straight down

        public AxleSetup[] axles = Array.Empty<AxleSetup>();
        public TyreConfig tyre = new TyreConfig();
        public SuspensionConfig suspension = new SuspensionConfig();
        public PowertrainConfig powertrain = new PowertrainConfig();

        [Header("Body")]
        public Vector3 centreOfMass = new Vector3(0f, 0.35f, 0.2f);
        [Tooltip("Weight the springs are made for, kg. A lighter truck rides higher.")]
        public float designMass = 12400f;
        [Tooltip("Load on the bed, kg, and its middle, local metres.")]
        public float load;
        public Vector3 loadPosition = new Vector3(0f, 1.25f, -1.95f);
        [Tooltip("Drag coefficient times frontal area, m².")]
        public float dragArea = 6f;
        [Tooltip("Raises the sideways tyre force, metres. More is harder to roll over.")]
        public float rollAssist = 0.1f;

        [Header("Steering")]
        public float lowSpeedAngle = 30f;
        public float highSpeedAngle = 10f;
        public float highSpeed = 22f;
        [Tooltip("Degrees per second.")]
        public float steerRate = 55f;

        [Header("Ground")]
        public LayerMask groundMask = ~(1 << 2); // everything except Ignore Raycast
        public Surface defaultSurface = Surface.Gravel;

        /// <summary>Set by the input script every frame.</summary>
        [NonSerialized] public DriverInput Input;
        /// <summary>-1 left .. 1 right.</summary>
        [NonSerialized] public float SteerInput;

        private struct Contact
        {
            public Vector3 Point, Normal, Forward, Right;
            public MudField Mud;
            public float PressedSink;
        }

        private readonly Dictionary<Collider, SurfaceZone> _zones = new Dictionary<Collider, SurfaceZone>();
        private Rigidbody _body;
        private Powertrain _powertrain;
        private Wheel[] _wheels;
        private Contact[] _contacts;
        private float[] _compression, _springForce, _steerAngle, _spin;
        private float _steer, _steerPivot, _kerbMass;

        public Powertrain Powertrain => _powertrain;
        public IReadOnlyList<Wheel> Wheels => _wheels;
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
            Contact c = _contacts[wheel];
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
            _contacts = new Contact[count];
            _compression = new float[count];
            _springForce = new float[count];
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
        }

        /// <summary>Weight and balance with this much on the bed.</summary>
        public void SetLoad(float kilograms)
        {
            load = kilograms;
            _body.mass = _kerbMass + load;
            _body.centerOfMass = (centreOfMass * _kerbMass + loadPosition * load) / _body.mass;
            _body.ResetInertiaTensor();
        }

        /// <summary>How far a wheel is pushed up, 0 hanging to 1 at the stop.</summary>
        public float Compression(int wheel) => _compression[wheel] / suspension.Travel;

        /// <summary>Puts the truck somewhere else, standing still.</summary>
        public void MoveTo(Vector3 ground, float yaw)
        {
            _body.position = transform.position = ground;
            _body.rotation = transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
            Recover();
        }

        /// <summary>Puts the truck back on its wheels where it stands.</summary>
        public void Recover()
        {
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position += Vector3.up * 1.5f;
            _body.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            foreach (Wheel wheel in _wheels) wheel.Reset();
            Array.Clear(_compression, 0, _compression.Length);
            _powertrain.Reset();
        }

        private void FixedUpdate()
        {
            if (_wheels == null) return;
            float dt = Time.fixedDeltaTime;
            Speed = Vector3.Dot(_body.linearVelocity, transform.forward);
            float sprungMass = designMass / _wheels.Length;

            UpdateSteering(dt);
            for (int i = 0; i < _wheels.Length; i++) ProbeGround(i, sprungMass, dt);
            ApplyAntiRoll(sprungMass);

            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                w.Load = w.Grounded ? _springForce[i] : 0f;
                TyreModel.StepSink(tyre, w, _kerbMass / _wheels.Length * Mathx.Gravity, dt);
                if (!w.Grounded) continue;
                Vector3 velocity = _body.GetPointVelocity(_contacts[i].Point);
                w.VelLong = Vector3.Dot(velocity, _contacts[i].Forward);
                w.VelLat = Vector3.Dot(velocity, _contacts[i].Right);
            }

            _powertrain.Step(_wheels, Input, Speed, dt);

            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                if (!w.Grounded) continue;
                Contact c = _contacts[i];
                _body.AddForceAtPosition(c.Normal * w.Load + c.Forward * w.ForceLong, c.Point);
                _body.AddForceAtPosition(c.Right * w.ForceLat, c.Point + transform.up * rollAssist);
            }

            for (int i = 0; i < _wheels.Length; i++) LeaveRut(i);

            Vector3 v = _body.linearVelocity;
            _body.AddForce(-0.5f * 1.2f * dragArea * v.magnitude * v);
        }

        private void UpdateSteering(float dt)
        {
            float max = Steering.MaxAngle(lowSpeedAngle, highSpeedAngle, Speed, highSpeed);
            _steer = Mathf.MoveTowards(_steer, Mathf.Clamp(SteerInput, -1f, 1f) * max, steerRate * dt);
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

        /// <summary>
        /// Casts a fan of rays under the wheel and finds how far it can drop before its round edge
        /// touches, so it climbs over rocks and logs instead of snapping onto them.
        /// </summary>
        private void ProbeGround(int i, float sprungMass, float dt)
        {
            Vector3 up = transform.up;
            Vector3 mount = transform.TransformPoint(MountPosition(i));
            Vector3 heading = Quaternion.AngleAxis(_steerAngle[i], up) * transform.forward;
            float lift = tyre.Radius;
            float length = lift + suspension.Travel + tyre.Radius;

            float drop = float.MaxValue;
            RaycastHit best = default;
            for (int r = 0; r < RaysPerWheel; r++)
            {
                float angle = Mathf.Lerp(-RayArc, RayArc, r / (RaysPerWheel - 1f)) * Mathf.Deg2Rad;
                Vector3 origin = mount + heading * (Mathf.Sin(angle) * tyre.Radius) + up * lift;
                if (!Physics.Raycast(origin, -up, out RaycastHit hit, length, groundMask, QueryTriggerInteraction.Ignore))
                    continue;
                float d = hit.distance - lift - Mathf.Cos(angle) * tyre.Radius;
                if (d >= drop) continue;
                drop = d;
                best = hit;
            }

            Wheel w = _wheels[i];
            float previous = _compression[i];
            float allowed = drop == float.MaxValue ? suspension.Travel : drop + w.Sink;
            w.Grounded = allowed < suspension.Travel;
            // A little over full travel is allowed so the bump stop can push back.
            _compression[i] = Mathf.Clamp(suspension.Travel - allowed, 0f, suspension.Travel * 1.3f);
            _springForce[i] = w.Grounded
                ? SuspensionModel.Force(suspension, sprungMass, _compression[i], (_compression[i] - previous) / dt)
                : 0f;
            if (!w.Grounded) return;

            Vector3 forward = Vector3.ProjectOnPlane(heading, best.normal).normalized;
            SurfaceZone zone = ZoneOf(best.collider);
            MudField mud = zone != null ? zone.mud : null;
            // Under the hub, not at the ray that touched, so the rut sits where the wheel is.
            Vector3 point = mud != null ? mount - up * (allowed + tyre.Radius) : best.point;
            _contacts[i] = new Contact
            {
                Mud = mud,
                PressedSink = _contacts[i].PressedSink,
                Point = point + (mud != null ? up * w.Sink : Vector3.zero),
                Normal = best.normal,
                Forward = forward,
                Right = Vector3.Cross(best.normal, forward),
            };
            w.Surface = zone != null ? zone.At(best.point) : defaultSurface;
            w.RutAhead = 0f;
            if (mud == null) return;
            // Which way the wheel is going: by travel, or by spin when it is stuck.
            float travel = Mathf.Abs(w.VelLong) > 0.05f ? w.VelLong : w.AngularSpeed;
            float reach = tyre.Radius + 0.15f; // just past the wheel's own hollow
            w.RutAhead = mud.DepthAt(point + forward * (travel < 0f ? -reach : reach));
        }

        private void LeaveRut(int i)
        {
            Wheel w = _wheels[i];
            Contact c = _contacts[i];
            if (!w.Grounded || c.Mud == null) return;
            // A parked wheel has already made its mark.
            bool moving = Mathf.Abs(w.VelLong) > 0.02f || Mathf.Abs(w.VelLat) > 0.02f || w.SlipSpeed > 0.05f;
            if (!moving && Mathf.Abs(w.Sink - c.PressedSink) < 0.002f) return;
            c.Mud.Press(c.Point, c.Forward, w.Sink, tyre.Radius, tyre.Width);
            _contacts[i].PressedSink = w.Sink;
        }

        private SurfaceZone ZoneOf(Collider ground)
        {
            if (!_zones.TryGetValue(ground, out SurfaceZone zone))
            {
                zone = ground.GetComponentInParent<SurfaceZone>();
                _zones[ground] = zone;
            }
            return zone;
        }

        private void ApplyAntiRoll(float sprungMass)
        {
            for (int l = 0; l < _wheels.Length; l += 2)
            {
                int r = l + 1;
                float force = SuspensionModel.AntiRollForce(suspension, sprungMass, _compression[l], _compression[r]);
                if (_wheels[l].Grounded) _springForce[l] = Mathf.Max(0f, _springForce[l] + force);
                if (_wheels[r].Grounded) _springForce[r] = Mathf.Max(0f, _springForce[r] - force);
            }
        }

        private void Update()
        {
            if (_wheels == null) return;
            for (int i = 0; i < _wheels.Length; i++)
            {
                AxleSetup axle = axles[i / 2];
                Transform visual = i % 2 == 0 ? axle.leftVisual : axle.rightVisual;
                if (visual == null) continue;
                _spin[i] = Mathf.Repeat(_spin[i] + _wheels[i].AngularSpeed * Mathf.Rad2Deg * Time.deltaTime, 360f);
                Vector3 target = MountPosition(i) + Vector3.down * (suspension.Travel - _compression[i]);
                visual.localPosition = Vector3.Lerp(visual.localPosition, target, 1f - Mathf.Exp(-30f * Time.deltaTime));
                visual.localRotation = Quaternion.Euler(0f, _steerAngle[i], 0f) * Quaternion.Euler(_spin[i], 0f, 0f);
            }
        }
    }
}
