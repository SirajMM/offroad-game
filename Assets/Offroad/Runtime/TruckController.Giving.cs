using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The wheels as tyres that give way, with a weight of their own. Switched off; docs/plans/tyre-contact.md.</summary>
    public partial class TruckController
    {
        private const int Lines = 5, Points = 9;
        // Height of the truck's own up. The tyres carry a leaning truck until it has fallen: from the second, 76 degrees, less and less, and from the first,
        // 84 degrees, where the body lies on the ground, nothing. Not at once: a truck that rocks over such an edge would be pushed anew every time.
        private const float Lying = 0.1f, Leaning = 0.25f;

        private bool _giving;
        private GivingWheel[] _given;
        private TyreContact _contact;
        private WheelGround _under;
        private float[] _stop;
        private Vector3[] _wall;
        private float[] _pressedIn; // each tyre, towards its hub, m
        private float _treadRate, _ratedFor; // N/m³, and the pressure it was worked out for, bar
        private GivingWeight _weight;
        private (float, float) _balanced; // travel and spring rate that the middle of the body was worked out for

        /// <summary>
        /// Milestone A6, for tests and trials only, until the owner agrees to it. A property and no field, so that Unity cannot store it: every truck starts
        /// without it. Changed while the truck is there, it sets the wheels down anew.
        /// </summary>
        public bool GivingTyres
        {
            get => _giving;
            set
            {
                if (_giving == value) return;
                _giving = value;
                if (_wheels == null) return;
                if (Damage != null) Damage.SpringsBreak = !_giving;
                foreach (Wheel w in _wheels) w.Own = null; // found anew in the next step
                MakeGiving();
                SetLoad(load);
                Rest();
                Record();
            }
        }

        private void MakeGiving()
        {
            _given = null;
            _beams = null;
            _powertrain.TyresBend = _giving && _bending;
            if (!_giving) return;
            _given = new GivingWheel[_wheels.Length];
            _weight = new GivingWeight(_body, _wheels.Length);
            for (int i = 0; i < _given.Length; i++) _given[i] = new GivingWheel();
            _contact = new TyreContact(tyre.Radius, tyre.Width, Lines, Points);
            _under = new WheelGround();
            _stop = new float[_given.Length];
            _wall = new Vector3[_given.Length];
            _pressedIn = new float[_given.Length];
            _answers = new Answer[_given.Length];
            _felt = new (float, float)[_given.Length];
            _ratedFor = -1f;
            MakeBeams();
        }

        /// <summary>How Unity's body has to be given what acts on it; null on today's wheels. Whoever pulls at the truck from outside has to <see cref="GivingWeight.Add"/> what is missing.</summary>
        public GivingWeight Weight => _given == null ? null : _weight;

        private float MostCompression => suspension.Travel * 1.3f; // as today: a little over, so the bump stop can push back

        private Vector3 HubAt(int i, float compression) => transform.TransformPoint(MountPosition(i)) - transform.up * (suspension.Travel - compression);

        private void GatherUnder(Vector3 hub, float more, float sink)
            => _under.Gather(hub, Mathf.Sqrt(tyre.Radius * tyre.Radius + 0.25f * tyre.Width * tyre.Width) + more, hub.y + more + sink, groundMask, _body);

        /// <summary>For tests: how much of the tyre each wheel had pressed in when it last felt the ground, m³, and how fast that closed, m/s. Only with these tyres.</summary>
        public (float Volume, float Closing) Felt(int i) => _given == null ? default : _felt[i];
        public Vector3 Hub(int i) => HubAt(i, _compression[i]);
        private (float Volume, float Closing)[] _felt;

        /// <summary>First half of a step: the wheel moves on, feels the ground and presses its spring.</summary>
        private void ProbeGiving(int i, float sprungMass, float dt)
        {
            Vector3 up = transform.up;
            GivingWheel g = _given[i];
            g.Turn(WheelOnGround.Turned(_body, HubAt(i, g.Compression), up, dt));
            _stop[i] = g.Move(Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(MountPosition(i))), up), MostCompression, dt);
            _compression[i] = g.Compression;
            Vector3 hub = HubAt(i, g.Compression);
            GatherUnder(hub, 0f, _wheels[i].Sink);
            FeelGround(i, hub, _body.GetPointVelocity(hub) + up * g.Pressing);
            _springForce[i] = SuspensionModel.Force(suspension, sprungMass, g.Compression, g.Pressing);
        }

        /// <summary>Load, direction and place of the contact for a wheel whose hub is here.</summary>
        private void FeelGround(int i, Vector3 hub, Vector3 velocity)
        {
            if (_ratedFor != tyre.Pressure) (_treadRate, _ratedFor) = (TyreGive.TreadRate(tyre, designMass / _given.Length), tyre.Pressure);
            Wheel w = _wheels[i];
            w.Grounded = false;
            w.Load = 0f;
            _wall[i] = Vector3.zero;
            _pressedIn[i] = 0f;
            Vector3 up = transform.up, upright = WheelUp(i), heading = Quaternion.AngleAxis(_steerAngle[i], upright) * transform.forward, along = new Vector3(heading.x, 0f, heading.z);
            if (up.y < Lying || along.sqrMagnitude < 0.01f) return;
            along.Normalize();
            float carries = Mathf.InverseLerp(Lying, Leaning, up.y);
            Vector3 axle = Vector3.Cross(upright, heading), side = new Vector3(along.z, 0f, -along.x);
            // Sunk in, the ground carries it as much deeper.
            var pose = new WheelPose { X = hub.x, Y = hub.y + w.Sink, Z = hub.z, HeadX = along.x, HeadZ = along.z, Tilt = Mathf.Asin(Mathf.Clamp(axle.y, -1f, 1f)) };
            TyreTouch touch = _contact.Find(new WheelGround.Heights(_under), pose);
            float across = Vector3.Dot(velocity, side);
            _wall[i] = side * carries * (TyreGive.Side(touch.WallLeft, -across) - TyreGive.Side(touch.WallRight, across));
            float closing = touch.SlopeLong * Vector3.Dot(velocity, along) + touch.SlopeLat * across - velocity.y;
            _felt[i] = (touch.Volume, closing);
            // One that has lost air has a tread of its own, softer: less air lets it in further, so it is lower and its rim nearer to the ground.
            float push = carries * TyreGive.Push(w.Own == null ? _treadRate : TyreGive.TreadRate(w.Own, designMass / _given.Length), touch.Volume, closing);
            if (push <= 0f) return;
            _pressedIn[i] = touch.Pressed;

            Vector3 normal = Vector3.up - along * touch.SlopeLong - side * touch.SlopeLat;
            float steep = normal.magnitude;
            normal /= steep;
            w.Grounded = true;
            w.Load = push * steep;
            // On the tread, which leans with the wheel: straight below the hub would hold up a truck that has long lost its balance.
            Vector3 down = -Vector3.ProjectOnPlane(normal, axle).normalized;
            // How far it is pressed in is measured straight up. Along a wheel that leans with a slope that is less, and the ground is further from the hub.
            float pressed = touch.Lift / Mathf.Max(0.5f, Mathf.Cos(pose.Tilt) + touch.SlopeLat * Mathf.Sin(pose.Tilt));
            Vector3 point = hub + axle * touch.Across + down * (tyre.Radius - Mathf.Clamp(pressed, 0f, 0.5f * tyre.Radius)) + up * w.Sink;
            _under.Height(point.x, point.z, out int thing);
            SurfaceZone zone = thing < 0 ? null : _under.ZoneOf(thing);
            Vector3 forward = Vector3.ProjectOnPlane(heading, normal).normalized;
            _contacts[i] = new WheelContact
            {
                Mud = zone != null ? zone.mud : null,
                IsGround = zone != null,
                OnLand = zone != null && zone.land != null,
                Rolled = _contacts[i].Rolled,
                HasRolled = _contacts[i].HasRolled,
                Whole = _contacts[i].Whole,
                PressedSink = _contacts[i].PressedSink,
                Point = point,
                Normal = normal,
                Forward = forward,
                Right = Vector3.Cross(normal, forward),
            };
            w.Surface = zone != null ? zone.At(point) : defaultSurface;
            w.Soil = SoilUnder(w.Surface);
            w.RutAhead = zone != null && zone.mud != null ? zone.mud.DepthAt(point + forward * WheelOnGround.Ahead(w, tyre)) : 0f;
            WheelOnGround.LookAhead(w, _contacts[i], tyre, Ruts);
        }

        /// <summary>
        /// The wheel sinks together with what its tyre lets go while it does, alone or on an axle, as under the trailer: <see cref="GivingRocker.Sink"/>. One step late, in deep mud the wheels press hard and lightly in turn from 15 to 20 km/h on.
        /// </summary>
        private void SinkGiving(int i, float dt)
        {
            Wheel w = _wheels[i];
            TyreConfig own = TyreOf(i);
            float usual = _kerbMass / _wheels.Length * Mathx.Gravity;
            float answer = 0f;
            if (w.Grounded)
            {
                float rate = w.Own == null ? _treadRate : TyreGive.TreadRate(own, designMass / _given.Length), carries = Mathf.InverseLerp(Lying, Leaning, transform.up.y);
                answer = carries / _contacts[i].Normal.y * GivingRocker.Answer(rate, own, _felt[i].Volume);
            }
            GivingRocker.Sink(own, w, usual, dt, answer);
        }

        private void BarOfGiving(float sprungMass)
        {
            for (int l = 0; l < _given.Length; l += 2)
            {
                float force = SuspensionModel.AntiRollForce(suspension, sprungMass, _compression[l], _compression[l + 1]);
                _springForce[l] = Mathf.Max(0f, _springForce[l] + force);
                _springForce[l + 1] = Mathf.Max(0f, _springForce[l + 1] - force);
            }
        }

        /// <summary>Second half: what goes along the axis of the spring goes to the wheel and comes to the body through the spring, everything else at once.</summary>
        private void PushGiving(int i, float sprungMass, float dt)
        {
            Wheel w = _wheels[i];
            WheelContact c = _contacts[i];
            GivingWheel g = _given[i];
            Vector3 up = transform.up, hub = HubAt(i, g.Compression), at = w.Grounded ? Carried(i, w.ForceLat) : hub;
            Vector3 first = _wall[i], second = Vector3.zero;
            if (w.Grounded)
            {
                first += c.Normal * w.Load + c.Forward * w.ForceLong;
                second = c.Right * w.ForceLat;
            }
            float along = Vector3.Dot(first + second, up);
            g.Drive(along, ref _springForce[i], SuspensionModel.DamperRate(suspension, sprungMass, g.Pressing), up.y, dt);
            PushBody(first, second, at, _springForce[i] - _stop[i]);
        }

        /// <summary>
        /// What of the ground's push comes to the body. Along the springs the wheels move by themselves, so the body gets only what spring and stops give it; across them the ground pushes both.
        /// </summary>
        /// <param name="first">What acts at the contact, N, and <paramref name="second"/> what acts a little higher, <see cref="rollAssist"/>.</param>
        /// <param name="spring">What spring and stops give the body along the axis, N.</param>
        private void PushBody(Vector3 first, Vector3 second, Vector3 at, float spring)
        {
            Vector3 up = transform.up, arm = at - _weight.Centre;
            first += up * (spring - Vector3.Dot(first, up));
            second -= Vector3.Project(second, up);
            _weight.Push(first + second, Vector3.Cross(arm, first) + Vector3.Cross(arm + up * rollAssist, second));
        }

        /// <summary>The same for a wheel that stands still: its own weight stays on the ground, or hangs on the body.</summary>
        private void PushBodyAtRest(int i)
        {
            Vector3 first = _wall[i], second = Vector3.zero, at = HubAt(i, _compression[i]); // a stone beside the tyre pushes also when nothing moves
            if (_wheels[i].Grounded)
            {
                (float along, float side) = Standing(i);
                first += _contacts[i].Normal * _wheels[i].Load + _contacts[i].Forward * along;
                second = _contacts[i].Right * side;
                at = Carried(i, Vector3.Dot(second, _contacts[i].Right));
            }
            PushBody(first, second, at, Vector3.Dot(first + second, transform.up) - TyreGive.WheelMass * Mathx.Gravity * transform.up.y);
        }

        /// <summary>Everything that acts on the truck while nothing moves, its weight too, as Unity's body feels it.</summary>
        private (Vector3 Force, Vector3 Turn) GivingAtRest(Vector3 pull, Vector3 at)
        {
            _weight.Standing = true;
            if (_beams != null) for (int a = 0; a < _beams.Length; a++) PushAtRest(a);
            else for (int i = 0; i < _wheels.Length; i++) PushBodyAtRest(i);
            (Vector3 force, Vector3 turn) = _weight.Felt();
            (Vector3 cable, Vector3 cableTurns) = _weight.Pulls(pull, at);
            // A trailer is saved with what Unity's body of the truck was given along its springs.
            Vector3 up = transform.up, tow = Towed.Force + up * (Vector3.Dot(Towed.Force, up) * (1f / _weight.Heavier - 1f));
            (Vector3 hook, Vector3 hookTurns) = _weight.Pulls(tow, Towed.At);
            _weight.Standing = false;
            return (Physics.gravity * _body.mass + force + cable + hook, turn + cableTurns + hookTurns);
        }

        /// <summary>Last in a step: all wheels have moved and pushed.</summary>
        private void GiveWeight()
        {
            float pressing = 0f;
            for (int i = 0; i < _given.Length; i++) pressing += _beams == null ? _given[i].Pressing : _beams[i / 2].Pressing;
            _weight.Give(pressing);
        }

        /// <summary>The wheels have moved, or were put somewhere.</summary>
        private void WeightFollows()
        {
            float higher = 0f;
            for (int i = 0; i < _given.Length; i++) higher += _compression[i] - _pressed;
            _weight.Follow(higher);
        }

        private (float, float) Sprung() => (suspension.Travel, SuspensionModel.SpringRate(suspension, designMass / _wheels.Length));

        /// <summary>Other springs hold the wheels at another height, and so the body has another middle.</summary>
        private void FollowSprings()
        {
            if (_balanced != Sprung()) SetLoad(load);
        }

        private float _pressed; // how far the springs are pressed when the truck stands level, m

        /// <param name="centre">The middle of everything.</param>
        private void Weigh(Vector3 centre)
        {
            _balanced = Sprung();
            _pressed = (_body.mass / _given.Length - TyreGive.WheelMass) * Mathx.Gravity / SuspensionModel.SpringRate(suspension, designMass / _given.Length);
            for (int i = 0; i < _given.Length; i++) _weight.Wheel(i, MountPosition(i) + Vector3.down * (suspension.Travel - _pressed));
            _weight.Set(centre);
        }

        // What the ground answered last, for each wheel or axle. Setting down asks for the same place again and again: when only the neighbour has moved, and when the place is found.
        private struct Answer
        {
            public bool Known;
            public float Compression, Lean, SinkLeft, SinkRight, Up, Turn;
        }

        private Answer[] _answers;

        /// <summary>For tests: asks the ground anew each time, as before 1 January 2027. The truck must then stand in the same place to the bit.</summary>
        public bool AsksAnew { get; set; }
        /// <summary>For tests: how often one wheel felt the ground while the truck was set down, and how often what it had felt last was still true.</summary>
        public (int Felt, int Kept) Asked { get; set; }

        /// <summary>Before it is set down somewhere: nothing of how it stood until now goes along, or the same place would end a little different each time. How deep the wheels were is for the caller to say.</summary>
        private void ForgetStand()
        {
            if (_given == null) return;
            _weight.Forget();
            System.Array.Clear(_compression, 0, _compression.Length);
            foreach (GivingWheel wheel in _given) wheel.Place(0f, 0f);
            if (_beams != null) foreach (SolidAxle beam in _beams) beam.Place(0f, 0f, 0f, 0f);
            foreach (Wheel w in _wheels) w.Stretch = default;
        }

        /// <summary>Where every wheel stands still between ground and spring, for the place where the body is now.</summary>
        private void RestGiving(float sprungMass)
        {
            System.Array.Clear(_answers, 0, _answers.Length); // the body has moved
            if (_beams != null)
            {
                RestBeams(sprungMass);
                WeightFollows();
                return;
            }
            for (int i = 0; i < _given.Length; i++)
            {
                Wheel w = _wheels[i];
                _compression[i] = Balance(i, sprungMass, _compression[i ^ 1]);
                if (!w.Grounded || w.Sink <= TyreModel.MostSink(TyreOf(i), w.Surface)) continue;
                w.Sink = TyreModel.MostSink(TyreOf(i), w.Surface);
                _compression[i] = Balance(i, sprungMass, _compression[i ^ 1]);
            }
            // The bar joins left and right: again, until neither moves the other.
            for (int n = 0; n < 20; n++)
            {
                float moved = 0f;
                for (int i = 0; i < _given.Length; i++)
                {
                    float before = _compression[i];
                    _compression[i] = Balance(i, sprungMass, _compression[i ^ 1]);
                    moved = Mathf.Max(moved, Mathf.Abs(_compression[i] - before));
                }
                if (moved < 2e-5f * _near) break;
            }
            for (int i = 0; i < _given.Length; i++)
            {
                _given[i].Place(_compression[i], Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(MountPosition(i))), transform.up));
                _springForce[i] = SuspensionModel.Force(suspension, sprungMass, _compression[i], 0f);
                _stop[i] = 0f;
            }
            BarOfGiving(sprungMass);
            WeightFollows();
        }

        /// <summary>Finds how far the wheel is pushed up when nothing moves, and leaves the contact as it is there.</summary>
        private float Balance(int i, float sprungMass, float other)
        {
            float most = MostCompression, weight = TyreGive.WheelMass * Mathx.Gravity * transform.up.y;
            bool gathered = false;
            float Left(float compression)
            {
                float bar = SuspensionModel.AntiRollForce(suspension, sprungMass, compression, other);
                return Ground(compression) - Mathf.Max(0f, SuspensionModel.Force(suspension, sprungMass, compression, 0f) + bar) - weight;
            }
            float Ground(float compression)
            {
                ref Answer last = ref _answers[i];
                if (!AsksAnew && last.Known && last.Compression == compression && last.SinkLeft == _wheels[i].Sink)
                {
                    Asked = (Asked.Felt, Asked.Kept + 1);
                    return last.Up;
                }
                if (!gathered) GatherUnder(HubAt(i, 0.5f * most), 0.5f * most, _wheels[i].Sink);
                gathered = true;
                Asked = (Asked.Felt + 1, Asked.Kept);
                FeelGround(i, HubAt(i, compression), Vector3.zero);
                float ground = 0f;
                if (_wheels[i].Grounded)
                {
                    // Across a rock the grip carries a part too, as far as the tread is stretched already.
                    WheelContact c = _contacts[i];
                    (float along, float side) = Standing(i);
                    ground = Vector3.Dot(c.Normal * _wheels[i].Load + c.Forward * along + c.Right * side, transform.up);
                }
                last = new Answer { Known = true, Compression = compression, SinkLeft = _wheels[i].Sink, Up = ground };
                return ground;
            }
            return Falling.Root(Left, 0f, most, _near, _compression[i], 0.002f); // from where it was: setting down asks again after every little move
        }
    }
}
