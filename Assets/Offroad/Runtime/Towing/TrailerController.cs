using System;
using System.Collections.Generic;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial: a trailer with wheels, springs and weight of its own behind the truck. Truck and trailer push each other only at
    /// the coupling, so nothing in the truck knows about it. <see cref="TrailerUse"/> brings it into the game.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class TrailerController : MonoBehaviour
    {
        private const float ClosingSpeed = 0.2f, Torn = 0.3f; // m/s; m
        private const float LeastReach = 0.001f; // m that a spring at its end keeps to follow the ground

        /// <summary>How far ring and hook may be apart to be brought together by hand, and how far the trailer may stand askew, m and degrees.</summary>
        public const float Reach = 1f, Askew = 70f;

        public TrailerSpec spec;
        public Surface defaultSurface;
        public LayerMask groundMask = ~(1 << 2);
        public Transform[] visuals;

        private readonly WheelOnGround _ground = new WheelOnGround();
        private Rigidbody _body;
        private Wheel[] _wheels;
        private WheelContact[] _contacts;
        private float[] _compression, _spring, _spin;
        private float[] _pushed; // how far each spring is pushed in, with what the rocker does to it, m
        private float[] _still, _answer, _sank; // what would press on a wheel that sank no further, how much less for each metre it does, and how far it did last, m
        private JockeyWheel _jockey;
        private ConfigurableJoint _joint;
        private TruckController _truck;
        private Vector3 _hitch; // in the truck's axes
        private float _gap, _brake;
        private Vector3 _centre;   // of everything, in its own axes
        private Vector3? _loadAt;
        private bool _fresh; // just set down: no damper feels where the wheels were before
        private Vector3 _savedPull; // on the hook, in the axes of the truck; counts until the first step, which is when the joint knows

        /// <summary>The ring came out of the hook by itself, because one of the two was set down somewhere else.</summary>
        public event Action CameOff;
        /// <summary>It was put somewhere by hand. What lies on it must not feel that.</summary>
        public event Action PlacedByHand;

        public IReadOnlyList<Wheel> Wheels => _wheels;
        public int WheelCount => _wheels.Length;
        public Rigidbody Body => _body;
        public float Load { get; private set; }
        public bool Coupled => _joint != null;
        /// <summary>The ring lies in the hook and cannot come out.</summary>
        public bool Locked => Coupled && _gap <= 0f;
        /// <summary>It stands on the small wheel under its drawbar. Else the hook carries that.</summary>
        public bool OnJockey => _jockey.Down;
        /// <summary>The share of what presses on that wheel that it takes to roll it, on the ground it is on.</summary>
        public float JockeyResistance => _jockey.Resistance;
        /// <summary>How far the ring is from the hook, m.</summary>
        public float Gap => _truck == null ? float.MaxValue : Vector3.Distance(Eye, _truck.transform.TransformPoint(_hitch));
        public Vector3 Eye => transform.TransformPoint(Vector(spec.Eye));
        /// <summary>What the coupling does to the trailer in the last step, N, in the axes of the world. The truck gets the opposite.</summary>
        public Vector3 CouplingForce => _joint != null ? _joint.currentForce : Vector3.zero;

        public static Vector3 Vector(Point3 p) => new Vector3(p.X, p.Y, p.Z);

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.linearDamping = 0f;
            _body.angularDamping = 0.05f;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            foreach (BoxSpec part in spec.Boxes) Box(part);
            _jockey = new JockeyWheel(gameObject, spec.Leg);
            int count = spec.Axles.Length * 2;
            _wheels = new Wheel[count];
            for (int i = 0; i < count; i++) _wheels[i] = new Wheel();
            _contacts = new WheelContact[count];
            _compression = new float[count];
            _spring = new float[count];
            _pushed = new float[count];
            _still = new float[count];
            _answer = new float[count];
            _sank = new float[count];
            _spin = new float[count];
            _brake = 1f;
            SetLoad(0f);
        }

        private void Box(BoxSpec part)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector(part.Centre);
            box.size = Vector(part.Size);
        }

        /// <param name="at">Its middle; where the description says when it is not given.</param>
        public void SetLoad(float kilograms, Vector3? at = null)
        {
            _loadAt = at;
            Load = kilograms > 0f ? Mathf.Min(kilograms, spec.MostLoad) : 0f; // also when it is not a number
            _body.mass = spec.KerbMass + Load;
            _body.centerOfMass = (Vector(spec.CentreOfMass) * spec.KerbMass + (at ?? Vector(spec.Load)) * Load) / _body.mass;
            _centre = _body.centerOfMass;
            if (_given != null) Weigh(_centre);
            else _body.ResetInertiaTensor();
            _jockey.Heavier = _given != null ? _weight.Heavier : 1f;
        }

        /// <summary>Stands it straight behind the truck, with this much room between ring and hook.</summary>
        public void StandBehind(TruckController truck, Vector3 hitch, float room)
        {
            Transform t = truck.transform;
            Stand(t.TransformPoint(hitch) - t.forward * room - t.rotation * Vector(spec.Eye), t.rotation);
        }

        /// <summary>Sets it down somewhere, uncoupled and at rest.</summary>
        public void Stand(Vector3 place, Quaternion turn)
        {
            Uncouple();
            foreach (WinchAnchor hook in _hooks) hook.LetGo();
            _body.rotation = transform.rotation = turn;
            _body.position = transform.position = place;
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            foreach (Wheel w in _wheels) w.Reset();
            if (_given != null)
            {
                // As the truck: nothing of how it stood until now goes along.
                _weight.Forget();
                System.Array.Clear(_compression, 0, _compression.Length);
            }
            _fresh = true;
            _savedPull = Vector3.zero;
            Physics.SyncTransforms();
            PlacedByHand?.Invoke();
        }

        /// <summary>Sets it down on its wheels at a place on the ground, looking that way.</summary>
        public void PutDown(Vector3 near, float yaw)
        {
            var heading = Quaternion.Euler(0f, yaw, 0f);
            var ground = new Vector3[_wheels.Length];
            Vector3 middle = Vector3.zero, along = Vector3.zero, across = Vector3.zero, mounts = Vector3.zero;
            for (int i = 0; i < ground.Length; i++)
            {
                Vector3 mount = Mount(i), p = near + heading * new Vector3(mount.x, 0f, mount.z);
                ground[i] = new Vector3(p.x, near.y, p.z);
                float highest = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, near.y + 20f, p.z), Vector3.down, 60f, groundMask, QueryTriggerInteraction.Ignore))
                    if (hit.point.y > highest && hit.rigidbody == null) ground[i].y = highest = hit.point.y;
                middle += ground[i] / ground.Length;
                mounts += mount / ground.Length;
            }
            for (int i = 0; i < ground.Length; i++)
            {
                along += (ground[i] - middle) * (Mount(i).z - mounts.z);
                across += (ground[i] - middle) * (Mount(i).x - mounts.x);
            }
            Vector3 up = Vector3.Cross(along, across).normalized;
            float over = 0f;
            foreach (Vector3 p in ground) over = Mathf.Max(over, Vector3.Dot(p - middle, up));
            var turn = Quaternion.LookRotation(along, up);
            Stand(middle - turn * mounts + up * (spec.Suspension.Travel + spec.Tyre.Radius + over), turn);
        }

        /// <summary>
        /// m from the hook to the ring once it stands upright, up to which it is also brought to the hook. Judgement: after a fall on the steepest climb it lay up to 1.8 m away, and how far it slides
        /// hangs on small things.
        /// </summary>
        public const float Brings = 2.5f;
        private const float Room = 0.1f; // m that it leaves between hook and ring; the rest is closed slowly

        /// <summary>
        /// Sets it upright where it lies and hooks it up. With the truck straight in front and near, it is moved by what is missing, along its own heading, so that its ring lies just behind the hook.
        /// </summary>
        /// <returns>False when it is not on the hook: too far, askew or something in the way. Then it stands where it lay.</returns>
        public bool StandUp(TruckController truck, Vector3 hitch)
        {
            Vector3 lay = transform.position;
            if (transform.up.y > 0.7f) // on its tail: where its wheels are, or it would come down the slope a little each time
            {
                lay = Vector3.zero;
                for (int i = 0; i < _wheels.Length; i++) lay += Under(i) / _wheels.Length;
            }
            float yaw = transform.eulerAngles.y;
            PutDown(lay, yaw);
            Vector3 hook = truck.transform.TransformPoint(hitch), ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, to = lay;
            if (Vector3.Distance(Eye, hook) <= Brings && Vector3.Angle(transform.forward, truck.transform.forward) <= Askew)
            {
                for (int i = 0; i < 2; i++) PutDown(to += ahead * (Vector3.Dot(hook - Eye, ahead) - Room), yaw); // twice: the ground there may lean another way
                if (!Blocked(null) && !Meets(truck) && Couple(truck, hitch)) return true;
                PutDown(lay, yaw);
            }
            return !Meets(truck) && Couple(truck, hitch);
        }

        /// <summary>One of its boxes is inside one of the truck's. Hooked up like that, the physics would throw them apart.</summary>
        private bool Meets(TruckController truck)
        {
            Transform t = truck.transform;
            BoxCollider[] others = truck.GetComponents<BoxCollider>();
            foreach (BoxCollider part in GetComponents<BoxCollider>())
                foreach (BoxCollider other in others)
                    if (Physics.ComputePenetration(part, transform.position, transform.rotation, other, t.position, t.rotation, out _, out float deep) && deep > 0.02f) return true;
            return false;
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
            if (Vector3.Angle(transform.forward, truck.transform.forward) > Askew) return false;
            if ((tow.linearVelocity - _body.linearVelocity).magnitude > 0.3f) return false;
            Hang(truck, tow, hitch);
            _gap = Gap;
            _joint.linearLimit = new SoftJointLimit { limit = _gap };
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Limited;
            return true;
        }

        private void Hang(TruckController truck, Rigidbody tow, Vector3 hitch)
        {
            foreach (WinchAnchor hook in _hooks) hook.enabled = false; // the truck cannot winch what it tows
            _truck = truck;
            _hitch = hitch;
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
        }

        /// <summary>Sets it down on its small wheel. Without air from the truck its brakes stay on.</summary>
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
            _hung = Vector3.zero; // else one hooked up again before the next step would begin with the old pull
            _jockey.Down = true;
            foreach (WinchAnchor hook in _hooks) hook.enabled = true;
        }

        private WinchAnchor[] _hooks = Array.Empty<WinchAnchor>();

        /// <summary>From now on a winch can hook to its ring, and to the end of its frame. On trial, docs/plans/winch-moving.md.</summary>
        public void LetWinch()
        {
            if (_hooks.Length > 0) return;
            BoxSpec frame = spec.Boxes[0];
            _hooks = new[]
            {
                WinchAnchor.On(_body, Vector(spec.Eye), Vector3.forward),
                WinchAnchor.On(_body, Vector(frame.Centre) + Vector3.back * (0.5f * frame.Size.Z + 0.03f), Vector3.back),
            };
            foreach (WinchAnchor hook in _hooks) hook.enabled = !Coupled;
        }

        /// <summary>A winch holds it on a tight cable now.</summary>
        public bool OnCable
        {
            get
            {
                foreach (WinchAnchor hook in _hooks) if (hook.Pulled) return true;
                return false;
            }
        }

        private void Close(float dt)
        {
            if (_gap <= 0f) { if (Gap > Torn) { Uncouple(); CameOff?.Invoke(); } return; } // the truck was set down somewhere else
            _gap = Mathf.Max(0f, _gap - Mathf.Min(ClosingSpeed, 0.02f + _gap * 2f) * dt); // slower at the end
            if (_gap > 0f) { _joint.linearLimit = new SoftJointLimit { limit = _gap }; return; }
            Lock();
        }

        private void Lock()
        {
            _gap = 0f;
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Locked;
            _jockey.Down = false; // only now the hook carries the drawbar
        }

        /// <summary>Where the wheels leave ruts on the land, the same as for the truck, or null.</summary>
        public RutStore Ruts { get; set; }

        /// <summary>How far a wheel is up from where its spring hangs free, m. Negative when the rocker lets it further down.</summary>
        public float Compression(int wheel) => _compression[wheel];

        /// <summary>How far its spring is pushed in, with what the rocker does to it, m.</summary>
        public float Pushed(int wheel) => _pushed[wheel];

        /// <summary>A copy of what a wheel does, for whoever shows it or makes its sound; with how far its spring is pushed in as a share.</summary>
        public WheelState WheelState(int wheel) => Core.WheelState.Of(_wheels[wheel], spec.Tyre, _pushed[wheel] / spec.Suspension.Travel, 0f, false);

        /// <summary>Straight below a hub, on the tread, in the world.</summary>
        public Vector3 Under(int wheel) => transform.TransformPoint(Mount(wheel)) - transform.up * (spec.Suspension.Travel - _compression[wheel] + spec.Tyre.Radius);

        /// <summary>How far its nose points up, degrees.</summary>
        public float NoseUp => Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>
        /// With its nose up further than this it falls onto its tail when nothing holds the ring: its weight is behind the middle of its
        /// axles then, which carry the same through the rocker. Degrees.
        /// </summary>
        public float TipsAt
        {
            get
            {
                float ground = 0f;
                for (int i = 0; i < _wheels.Length; i++) ground += transform.InverseTransformPoint(Under(i)).y / _wheels.Length;
                Vector3 weight = _centre;
                return Mathf.Atan2(weight.z, weight.y - ground) * Mathf.Rad2Deg;
            }
        }

        /// <summary>
        /// It fell back onto its tail: nothing holds its ring, and its small wheel hangs more than 0.4 m above the ground, or its nose is up further than it could stand. With the
        /// end of its rocker it lies back less far than that much, and still nobody could reach its ring.
        /// </summary>
        public bool OnItsTail => !Coupled && (NoseUp > TipsAt || !Physics.Raycast(transform.TransformPoint(_jockey.Foot + Vector3.up * 0.3f), Vector3.down, 0.7f, groundMask, QueryTriggerInteraction.Ignore));

        /// <summary>What it does to the truck at the hook in the last step, N, in the axes of the world.</summary>
        public Vector3 PullOnTruck => -CouplingForce;

        /// <summary>The same with all that the truck feels of it, in the axes of the truck. Until the first step after it was put somewhere, or its tyres were changed, what was known before.</summary>
        private Vector3 PullNow => _fresh ? _savedPull : !Coupled ? Vector3.zero : Quaternion.Inverse(_truck.GetComponent<Rigidbody>().rotation) * (PullOnTruck + AddedToTruck);

        /// <summary>Everything needed to have it there again. Half coupled counts as uncoupled.</summary>
        public TrailerSave Collect(TruckController truck)
        {
            Vector3 place = _body.position;
            Quaternion turn = _body.rotation;
            var s = new TrailerSave { Placed = true, Coupled = Locked, Load = Load, Sink = new float[_wheels.Length] };
            for (int i = 0; i < _wheels.Length; i++) s.Sink[i] = _wheels[i].Sink;
            if (_body.linearVelocity.sqrMagnitude < 0.05f * 0.05f && _body.angularVelocity.sqrMagnitude < 0.05f * 0.05f)
            {
                s.Stretch = new float[_wheels.Length * 3];
                for (int i = 0; i < _wheels.Length; i++) (s.Stretch[i * 3], s.Stretch[i * 3 + 1], s.Stretch[i * 3 + 2]) = _wheels[i].Stretch;
            }
            if (s.Coupled)
            {
                var tow = truck.GetComponent<Rigidbody>();
                Quaternion back = Quaternion.Inverse(tow.rotation);
                place = back * (place - tow.position);
                turn = back * turn;
                Vector3 pull = PullNow;
                (s.PullX, s.PullY, s.PullZ) = (pull.x, pull.y, pull.z);
            }
            (s.X, s.Y, s.Z, s.TurnX, s.TurnY, s.TurnZ, s.TurnW) = (place.x, place.y, place.z, turn.x, turn.y, turn.z, turn.w);
            return s;
        }

        /// <summary>
        /// Has it stand as it did, on the hook of the truck or alone. The truck has to stand where it belongs already. If the truck rolls, a trailer on its hook rolls along: one that
        /// is locked to it has no other motion, and at rest it would stop the truck with a blow.
        /// </summary>
        /// <returns>False when something is in its way; then it is still there, uncoupled.</returns>
        public bool Restore(TrailerSave s, TruckController truck, Vector3 hitch)
        {
            var place = new Vector3(s.X, s.Y, s.Z);
            Quaternion turn = new Quaternion(s.TurnX, s.TurnY, s.TurnZ, s.TurnW).normalized;
            Transform t = truck.transform;
            var tow = truck.GetComponent<Rigidbody>();
            bool rolls = s.Coupled && (tow.linearVelocity.sqrMagnitude > 1e-4f || tow.angularVelocity.sqrMagnitude > 1e-4f);
            // A rolling truck is drawn a little behind where it is.
            (Vector3 at, Quaternion heading) = rolls ? (tow.position, tow.rotation) : (t.position, t.rotation);
            if (s.Coupled) (place, turn) = (at + heading * place, heading * turn);
            SetLoad(s.Load);
            Stand(place, turn);
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (s.Sink.Length == _wheels.Length) _wheels[i].Sink = s.Sink[i];
                if (s.Stretch.Length == _wheels.Length * 3 && !rolls) _wheels[i].Stretch = (s.Stretch[i * 3], s.Stretch[i * 3 + 1], s.Stretch[i * 3 + 2]);
            }
            if (Blocked(rolls ? tow : null)) return false;
            if (!s.Coupled) return true;
            Hang(truck, tow, hitch);
            if ((rolls ? Vector3.Distance(Eye, at + heading * hitch) : Gap) > Torn) { Uncouple(); return false; }
            Lock();
            _savedPull = new Vector3(s.PullX, s.PullY, s.PullZ);
            if (_given != null) HangAsSaved(heading * _savedPull);
            if (rolls) RollWith(tow);
            return true;
        }

        /// <summary>The same motion as the truck, as if both were one body, its wheels turning and its brakes as the pedal of the truck has them.</summary>
        private void RollWith(Rigidbody tow)
        {
            _body.linearVelocity = tow.linearVelocity + Vector3.Cross(tow.angularVelocity, _body.worldCenterOfMass - tow.worldCenterOfMass);
            _body.angularVelocity = tow.angularVelocity;
            for (int i = 0; i < _wheels.Length; i++) _wheels[i].AngularSpeed = Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(Mount(i))), transform.forward) / spec.Tyre.Radius;
            _brake = _truck.State.Handbrake ? 1f : _truck.State.Brake;
        }

        /// <param name="tow">What it hung on before does not count, or null.</param>
        private bool Blocked(Rigidbody tow)
        {
            foreach (BoxCollider part in GetComponents<BoxCollider>()) // not the small wheel: it stands on the ground
            {
                foreach (Collider other in Physics.OverlapBox(transform.TransformPoint(part.center), part.size * 0.5f, transform.rotation, groundMask, QueryTriggerInteraction.Ignore))
                    if (other.attachedRigidbody != _body && (tow == null || other.attachedRigidbody != tow) && Physics.ComputePenetration(part, transform.position, transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.1f)
                        return true;
            }
            return false;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime, sprung = spec.DesignMass / _wheels.Length;
            if (Coupled) Close(dt);
            _jockey.Roll(transform, _ground, groundMask, defaultSurface, spec.Tyre.Radius);
            if (_given != null) FeelGiving(sprung, dt);
            else
            {
                for (int i = 0; i < _wheels.Length; i++) Probe(i);
                for (int side = 0; side < 2; side++) Push(side, sprung, dt);
                _fresh = false;
                WheelOnGround.AntiRoll(spec.Suspension, sprung, _wheels, _pushed, _spring);
                WheelOnGround.AntiRoll(spec.Suspension, sprung, _wheels, _pushed, _still);
            }
            for (int i = 0; i < _wheels.Length && _given == null; i++)
            {
                Wheel w = _wheels[i];
                w.Load = w.Grounded ? _spring[i] : 0f;
                float sink = w.Sink;
                if (w.Grounded && w.Soil != null) SoilSinking.Step(spec.Tyre, w, dt, _still[i], _answer[i]);
                else if (w.Grounded) TyreModel.StepSink(spec.Tyre, w, spec.SinkLoad, dt, _still[i], _answer[i]);
                else FreeWheels.Lifted(spec.Tyre, w, dt);
                // A rut can lead it further down than it reaches. It would lose the ground then.
                if (w.Sink > sink) w.Sink = Mathf.Max(sink, Mathf.Min(w.Sink, sink + _compression[i] + Swing - LeastReach));
                _sank[i] = w.Sink - sink;
                if (w.Grounded) WheelOnGround.Feel(_body, _contacts[i], w);
            }

            // The brakes hang on the pedal and the hand brake of the truck, and are on when nothing is connected.
            // On the cable of a winch somebody lets them go, but only as long as it is tight: on a slope it would roll off into a loose one, and tear at both.
            // While the ring is drawn into the hook they are let go: dragged there on locked wheels, the tyres would push on the hitch for good.
            float asked = !Coupled ? OnCable ? 0f : 1f : !Locked ? 0f : _truck.State.Handbrake ? 1f : _truck.State.Brake;
            _brake = Mathf.MoveTowards(_brake, asked, dt / Mathf.Max(spec.BrakeDelay, dt));
            FreeWheels.Step(spec.Tyre, _wheels, _brake * spec.BrakeTorque, dt, _truck != null ? _truck.powertrain.Substeps : 4);

            if (_given != null) PushGiving(sprung, dt);
            for (int i = 0; i < _wheels.Length; i++)
            {
                Wheel w = _wheels[i];
                if (!w.Grounded) continue;
                WheelContact c = _contacts[i];
                if (_given == null) _body.AddForceAtPosition(c.Normal * w.Load + c.Forward * w.ForceLong + c.Right * w.ForceLat, c.Point);
                if (Ruts != null) WheelOnGround.PressLand(w, ref _contacts[i], Under(i), spec.Tyre, Ruts);
                WheelOnGround.LeaveRut(w, ref _contacts[i], spec.Tyre);
            }
        }

        private Vector3 Mount(int wheel) => new Vector3(spec.TrackWidth * (wheel % 2 == 0 ? -0.5f : 0.5f), spec.MountHeight, spec.Axles[wheel / 2]);

        /// <summary>How far the rockers let a wheel hang below the end of its spring, m.</summary>
        private float Swing => _wheels.Length == 4 ? spec.RockerSwing : 0f;

        private void Probe(int i)
        {
            float reach = Swing;
            _compression[i] = _ground.Find(transform.TransformPoint(Mount(i)), transform.up, transform.forward, spec.Tyre, spec.Suspension.Travel + reach, groundMask, defaultSurface, _wheels[i], ref _contacts[i]) - reach;
            if (!_wheels[i].Grounded) return;
            _wheels[i].Soil = SoilUnder(_wheels[i].Surface);
            WheelOnGround.LookAhead(_wheels[i], _contacts[i], spec.Tyre, Ruts);
        }

        /// <summary>What the springs of one side give, with the rocker between them.</summary>
        private void Push(int side, float sprung, float dt)
        {
            int rear = _wheels.Length == 4 ? side + 2 : side;
            float most = Swing;
            float swings = FreeWheels.Swing(_compression[side], _compression[rear], most);
            // Where the springs would be if no wheel had sunk in the last step.
            float alone = FreeWheels.Swing(_compression[side] + _sank[side], _compression[rear] + _sank[rear], most);
            Push(side, swings, alone, sprung, dt);
            if (rear != side) Push(rear, -swings, -alone, sprung, dt);
        }

        private void Push(int i, float swings, float alone, float sprung, float dt)
        {
            float previous = _pushed[i], speed, own;
            _pushed[i] = Mathf.Max(0f, _compression[i] + swings);
            (speed, own) = _fresh ? (0f, 0f) : ((_pushed[i] - previous) / dt, (Mathf.Max(0f, _compression[i] + _sank[i] + alone) - previous) / dt);
            _spring[i] = _wheels[i].Grounded ? SuspensionModel.Force(spec.Suspension, sprung, _pushed[i], speed) : 0f;
            _still[i] = _wheels[i].Grounded ? SuspensionModel.Force(spec.Suspension, sprung, _pushed[i], own) : 0f;
            _answer[i] = SuspensionModel.Answer(spec.Suspension, sprung, _pushed[i], own, dt);
        }

        private void OnDestroy() => _jockey?.Destroy();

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
