using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial: a trailer with wheels, springs and weight of its own behind the truck. Truck and trailer push each other only through
    /// the coupling, so nothing in the truck knows about it. Not in the game: only the test "trailer" builds one.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TrailerController : MonoBehaviour
    {
        private const int RaysPerWheel = 5;
        private const float RayArc = 55f, Reach = 0.5f, ClosingSpeed = 0.2f, Torn = 0.3f; // degrees; m; m/s; m

        public TrailerSpec spec;
        public Surface defaultSurface;
        public LayerMask groundMask = ~(1 << 2);
        public Transform[] visuals;

        private struct Contact
        {
            public Vector3 Point, Normal, Forward, Right;
            public MudField Mud;
            public float PressedSink;
        }

        private readonly Dictionary<Collider, SurfaceZone> _zones = new Dictionary<Collider, SurfaceZone>();
        private Rigidbody _body;
        private Wheel[] _wheels;
        private Contact[] _contacts;
        private float[] _compression, _spring, _spin;
        private BoxCollider _leg;
        private ConfigurableJoint _joint;
        private TruckController _truck;
        private Vector3 _hitch; // in the truck's axes
        private float _gap, _brake;

        public IReadOnlyList<Wheel> Wheels => _wheels;
        public Rigidbody Body => _body;
        public float Load { get; private set; }
        public bool Coupled => _joint != null;
        /// <summary>The ring lies in the hook and cannot come out.</summary>
        public bool Locked => Coupled && _gap <= 0f;
        /// <summary>How far the ring is from the hook, m.</summary>
        public float Gap => _truck == null ? float.MaxValue : Vector3.Distance(Eye, _truck.transform.TransformPoint(_hitch));
        public Vector3 Eye => transform.TransformPoint(Vector(spec.Eye));
        /// <summary>What goes through the coupling in the last step, N, in the axes of the world.</summary>
        public Vector3 CouplingForce => _joint != null ? _joint.currentForce : Vector3.zero;

        public static Vector3 Vector(Point3 p) => new Vector3(p.X, p.Y, p.Z);

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.linearDamping = 0f;
            _body.angularDamping = 0.05f;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            foreach (BoxSpec part in spec.Boxes) Box(part);
            _leg = Box(spec.Leg);
            int count = spec.Axles.Length * 2;
            _wheels = new Wheel[count];
            for (int i = 0; i < count; i++) _wheels[i] = new Wheel();
            _contacts = new Contact[count];
            _compression = new float[count];
            _spring = new float[count];
            _spin = new float[count];
            _brake = 1f;
            SetLoad(0f);
        }

        private BoxCollider Box(BoxSpec part)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector(part.Centre);
            box.size = Vector(part.Size);
            return box;
        }

        public void SetLoad(float kilograms)
        {
            Load = kilograms > 0f ? Mathf.Min(kilograms, spec.MostLoad) : 0f; // also when it is not a number
            _body.mass = spec.KerbMass + Load;
            _body.centerOfMass = (Vector(spec.CentreOfMass) * spec.KerbMass + Vector(spec.Load) * Load) / _body.mass;
            _body.ResetInertiaTensor();
        }

        /// <summary>Stands it straight behind the truck, with this much room between ring and hook.</summary>
        public void StandBehind(TruckController truck, Vector3 hitch, float room)
        {
            Uncouple();
            Transform t = truck.transform;
            Vector3 eye = t.TransformPoint(hitch) - t.forward * room;
            _body.rotation = transform.rotation = t.rotation;
            _body.position = transform.position = eye - t.rotation * Vector(spec.Eye);
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            foreach (Wheel w in _wheels) w.Reset();
            Array.Clear(_compression, 0, _compression.Length);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Hooks it to the truck if ring and hook are close and both stand still. The last bit is closed slowly, as the driver does it
        /// with the jack and by pulling the drawbar round, so that nothing jumps.
        /// </summary>
        public bool Couple(TruckController truck, Vector3 hitch)
        {
            if (Coupled || truck == null) return false;
            var tow = truck.GetComponent<Rigidbody>();
            if (Vector3.Distance(Eye, truck.transform.TransformPoint(hitch)) > Reach) return false;
            if ((tow.linearVelocity - _body.linearVelocity).magnitude > 0.3f) return false;
            _truck = truck;
            _hitch = hitch;
            _gap = Gap;
            _joint = gameObject.AddComponent<ConfigurableJoint>();
            _joint.autoConfigureConnectedAnchor = false;
            _joint.connectedBody = tow;
            _joint.axis = Vector3.forward; // round the drawbar
            _joint.secondaryAxis = Vector3.up;
            _joint.anchor = Vector(spec.Eye);
            _joint.connectedAnchor = hitch;
            _joint.enableCollision = true; // truck and trailer hit each other when it folds
            _joint.angularXMotion = _joint.angularZMotion = ConfigurableJointMotion.Limited;
            _joint.angularYMotion = ConfigurableJointMotion.Free;
            _joint.lowAngularXLimit = new SoftJointLimit { limit = -spec.MostRoll };
            _joint.highAngularXLimit = new SoftJointLimit { limit = spec.MostRoll };
            _joint.angularZLimit = new SoftJointLimit { limit = spec.MostPitch };
            _joint.linearLimit = new SoftJointLimit { limit = _gap };
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Limited;
            return true;
        }

        /// <summary>Sets it down on its leg. Without air from the truck its brakes stay on.</summary>
        public void Uncouple()
        {
            if (_joint != null)
            {
                // It is gone only at the end of the frame, and until then it must not pull: the truck may already stand somewhere else.
                _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Free;
                _joint.angularXMotion = _joint.angularZMotion = ConfigurableJointMotion.Free;
                Destroy(_joint);
            }
            _joint = null;
            _truck = null;
            _leg.enabled = true;
        }

        private void Close(float dt)
        {
            if (_gap <= 0f) { if (Gap > Torn) Uncouple(); return; } // the truck was set down somewhere else
            _gap = Mathf.Max(0f, _gap - Mathf.Min(ClosingSpeed, 0.02f + _gap * 2f) * dt); // slower at the end
            if (_gap > 0f) { _joint.linearLimit = new SoftJointLimit { limit = _gap }; return; }
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Locked;
            _leg.enabled = false; // only now the hook carries the drawbar
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime, sprung = spec.DesignMass / _wheels.Length;
            if (Coupled) Close(dt);
            for (int i = 0; i < _wheels.Length; i++) Probe(i, sprung, dt);
            if (_wheels.Length == 4)
                for (int side = 0; side < 2; side++)
                    FreeWheels.Share(_wheels[side].Grounded, _wheels[side + 2].Grounded, ref _spring[side], ref _spring[side + 2]);
            for (int l = 0; l < _wheels.Length; l += 2)
            {
                float roll = SuspensionModel.AntiRollForce(spec.Suspension, sprung, _compression[l], _compression[l + 1]);
                if (_wheels[l].Grounded) _spring[l] = Mathf.Max(0f, _spring[l] + roll);
                if (_wheels[l + 1].Grounded) _spring[l + 1] = Mathf.Max(0f, _spring[l + 1] - roll);
            }
            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                w.Load = w.Grounded ? _spring[i] : 0f;
                TyreModel.StepSink(spec.Tyre, w, spec.SinkLoad, dt);
                if (!w.Grounded) continue;
                Vector3 velocity = _body.GetPointVelocity(_contacts[i].Point);
                w.VelLong = Vector3.Dot(velocity, _contacts[i].Forward);
                w.VelLat = Vector3.Dot(velocity, _contacts[i].Right);
            }

            // The brakes hang on the pedal and the hand brake of the truck, and are on when nothing is connected.
            // While the ring is drawn into the hook they are let go: dragged there on locked wheels, the tyres would push on the hitch for good.
            float asked = !Coupled ? 1f : !Locked ? 0f : _truck.State.Handbrake ? 1f : _truck.State.Brake;
            _brake = Mathf.MoveTowards(_brake, asked, dt / Mathf.Max(spec.BrakeDelay, dt));
            FreeWheels.Step(spec.Tyre, _wheels, _brake * spec.BrakeTorque, dt, _truck != null ? _truck.powertrain.Substeps : 4);

            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                if (!w.Grounded) continue;
                Contact c = _contacts[i];
                _body.AddForceAtPosition(c.Normal * w.Load + c.Forward * w.ForceLong + c.Right * w.ForceLat, c.Point);
                if (c.Mud == null) continue;
                bool moving = Mathf.Abs(w.VelLong) > 0.02f || Mathf.Abs(w.VelLat) > 0.02f || w.SlipSpeed > 0.05f;
                if (!moving && Mathf.Abs(w.Sink - c.PressedSink) < 0.002f) continue;
                c.Mud.Press(c.Point, c.Forward, w.Sink, spec.Tyre.Radius, spec.Tyre.Width);
                _contacts[i].PressedSink = w.Sink;
            }
        }

        private Vector3 Mount(int wheel) => new Vector3(spec.TrackWidth * (wheel % 2 == 0 ? -0.5f : 0.5f), spec.MountHeight, spec.Axles[wheel / 2]);

        /// <summary>How far a wheel can drop until its round edge touches: the same as under the truck, see <see cref="TruckController"/>.</summary>
        private void Probe(int i, float sprung, float dt)
        {
            Vector3 up = transform.up, mount = transform.TransformPoint(Mount(i)), heading = transform.forward;
            float radius = spec.Tyre.Radius, travel = spec.Suspension.Travel, drop = float.MaxValue;
            RaycastHit best = default;
            for (int r = 0; r < RaysPerWheel; r++)
            {
                float angle = Mathf.Lerp(-RayArc, RayArc, r / (RaysPerWheel - 1f)) * Mathf.Deg2Rad;
                Vector3 origin = mount + heading * (Mathf.Sin(angle) * radius) + up * radius;
                if (!Physics.Raycast(origin, -up, out RaycastHit hit, travel + radius * 2f, groundMask, QueryTriggerInteraction.Ignore)) continue;
                float d = hit.distance - radius - Mathf.Cos(angle) * radius;
                if (d >= drop) continue;
                drop = d;
                best = hit;
            }
            Wheel w = _wheels[i];
            float previous = _compression[i], allowed = drop == float.MaxValue ? travel : drop + w.Sink;
            w.Grounded = allowed < travel;
            _compression[i] = Mathf.Clamp(travel - allowed, 0f, travel * 1.3f);
            _spring[i] = w.Grounded ? SuspensionModel.Force(spec.Suspension, sprung, _compression[i], (_compression[i] - previous) / dt) : 0f;
            if (!w.Grounded) return;

            if (!_zones.TryGetValue(best.collider, out SurfaceZone zone)) _zones[best.collider] = zone = best.collider.GetComponentInParent<SurfaceZone>();
            MudField mud = zone != null ? zone.mud : null;
            Vector3 forward = Vector3.ProjectOnPlane(heading, best.normal).normalized;
            Vector3 point = mud != null ? mount - up * (allowed + radius) : best.point;
            _contacts[i] = new Contact
            {
                Mud = mud, PressedSink = _contacts[i].PressedSink,
                Point = point + (mud != null ? up * w.Sink : Vector3.zero),
                Normal = best.normal, Forward = forward, Right = Vector3.Cross(best.normal, forward),
            };
            w.Surface = zone != null ? zone.At(best.point) : defaultSurface;
            float ahead = radius + 0.15f;
            w.RutAhead = mud == null ? 0f : mud.DepthAt(point + forward * (w.VelLong < 0f ? -ahead : ahead));
        }

        private void Update()
        {
            if (visuals == null) return;
            for (int i = 0; i < visuals.Length; i++)
            {
                _spin[i] = Mathf.Repeat(_spin[i] + _wheels[i].AngularSpeed * Mathf.Rad2Deg * Time.deltaTime, 360f);
                visuals[i].localPosition = Mount(i) + Vector3.down * (spec.Suspension.Travel - _compression[i]);
                visuals[i].localRotation = Quaternion.Euler(_spin[i], 0f, 0f);
            }
        }
    }
}
