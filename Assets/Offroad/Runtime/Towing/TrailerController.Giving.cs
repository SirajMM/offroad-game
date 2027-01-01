using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The wheels of the trailer on measured soils and on tyres that give way, by the same laws as those of the truck. Both on trial and switched off; docs/plans/trailer-wheels.md.</summary>
    public partial class TrailerController
    {
        private const int Lines = 5, Points = 9;
        private const float Lying = 0.1f, Leaning = 0.25f; // as for the truck: height of its own up where its tyres no longer carry it, and where they begin to do so less

        private GivingWheel[] _given;
        private GivingWeight _weight;
        private TyreContact _contact;
        private WheelGround _under;
        private float[] _stop, _along; // what the end of the travel did to each wheel, and what the ground gives it along its spring, N
        private bool[] _free;          // the rocker of each side can turn
        private Vector3[] _wall; // what pushes each tyre from the side, N
        private Vector3 _hung; // what the hook does to the trailer, N, in the world
        private float _truckWas = 1f; // TruckHeavier when that counted; the tyres of the truck are changed before those of the trailer
        private float _treadRate, _ratedFor; // N/m³, and the pressure it was worked out for, bar

        private Grounds _soilGrounds;
        private SoilBeds _soils;
        private float _soilsFor; // bar

        /// <summary>The same as <see cref="TruckController.SoilGrounds"/>. Null as in every game today. May be changed while driving.</summary>
        public Grounds SoilGrounds
        {
            get => _soilGrounds;
            set
            {
                if (value != _soilGrounds) _soils = null;
                _soilGrounds = value;
            }
        }

        private SoilBed SoilUnder(in Surface ground)
        {
            if (_soilGrounds == null) return null;
            if (_soils == null || _soilsFor != spec.Tyre.Pressure) (_soils, _soilsFor) = (new SoilBeds(spec.Tyre, _soilGrounds), spec.Tyre.Pressure);
            return _soils.Under(ground);
        }

        /// <summary>The same as <see cref="TruckController.GivingTyres"/>. Changed while the trailer is there, its wheels are found anew in the next step.</summary>
        public bool GivingTyres
        {
            get => _given != null;
            set
            {
                if (value == (_given != null)) return;
                _savedPull = PullNow; // in the pause menu no step follows, but the game may be saved
                if (value) MakeGiving();
                else _given = null;
                _hung = Vector3.zero; // after PullNow, which needs it; what the hook carries on the other tyres shows in the next step
                _fresh = true;
                SetLoad(Load, _loadAt);
            }
        }

        /// <summary>What the player can change under the truck at any time counts for its trailer too: the ruts, the air in the tyres, and the trials with their wheels.</summary>
        public void Match(TruckController truck)
        {
            Ruts = truck.Ruts;
            spec.Tyre.Pressure = truck.tyre.Pressure;
            SoilGrounds = truck.SoilGrounds;
            GivingTyres = truck.GivingTyres;
        }

        private void MakeGiving()
        {
            int count = _wheels.Length;
            _given = new GivingWheel[count];
            _weight = new GivingWeight(_body, count);
            for (int i = 0; i < count; i++) _given[i] = new GivingWheel();
            _contact = new TyreContact(spec.Tyre.Radius, spec.Tyre.Width, Lines, Points);
            _under = new WheelGround();
            _stop = new float[count];
            _along = new float[count];
            _free = new bool[2];
            _wall = new Vector3[count];
            _ratedFor = -1f;
        }

        private float MostUp => (spec.Suspension.Travel + Swing) * 1.3f; // as the rays allow today, from the lowest a wheel reaches

        /// <summary>As under the truck, <see cref="TruckController.Weight"/>.</summary>
        public GivingWeight Weight => _given == null ? null : _weight;
        private float TruckHeavier => _truck != null && _truck.Weight != null ? _truck.Weight.Heavier : 1f;

        private float _pressedLevel; // how far the springs are pressed when it stands level, m

        /// <param name="centre">The middle of everything.</param>
        private void Weigh(Vector3 centre)
        {
            _pressedLevel = (_body.mass / _given.Length - TyreGive.WheelMass) * Mathx.Gravity / SuspensionModel.SpringRate(spec.Suspension, spec.DesignMass / _given.Length);
            for (int i = 0; i < _given.Length; i++) _weight.Wheel(i, Mount(i) + Vector3.down * (spec.Suspension.Travel - _pressedLevel));
            _weight.Set(centre);
        }

        /// <summary>The wheels have moved, or were put somewhere.</summary>
        private void WeightFollows()
        {
            float higher = 0f;
            foreach (GivingWheel g in _given) higher += g.Compression - Swing - _pressedLevel;
            _weight.Follow(higher);
        }

        /// <summary>
        /// The hook pulls at Unity's whole body too, and so along the springs by too little: it would carry half as much again under an empty trailer. This gives what is missing, to the trailer, and to a truck on such
        /// tyres, which has the same gap. What the hook does is known only from the last step; <see cref="GivingHook"/> says why that stays calm.
        /// </summary>
        private void HangGiving()
        {
            float own = _weight.Heavier, other = TruckHeavier;
            if (!Coupled) { _hung = Vector3.zero; return; }
            if (!_fresh)
            {
                Vector3 now = CouplingForce;
                float most = Mathf.Max(own, other);
                _hung = new Vector3(GivingHook.Carries(_hung.x, now.x, most), GivingHook.Carries(_hung.y, now.y, most), GivingHook.Carries(_hung.z, now.z, most));
            }
            _truckWas = other;
            _weight.Add(_hung, Eye);
            if (other != 1f) _truck.Weight.Add(-_hung, _truck.transform.TransformPoint(_hitch));
        }

        /// <summary>What the truck feels of the hook beyond the joint itself, N.</summary>
        private Vector3 AddedToTruck => _given == null || !Coupled ? Vector3.zero : _truck.transform.up * ((1f - _truckWas) * Vector3.Dot(_hung, _truck.transform.up));

        /// <summary>The same the other way round, for a saved trailer: what the joint gave when the truck felt this, N, in the axes of the world.</summary>
        private void HangAsSaved(Vector3 onTruck)
        {
            Vector3 up = _truck.transform.up;
            _truckWas = TruckHeavier;
            _hung = up * (Vector3.Dot(onTruck, up) * (1f - 1f / _truckWas)) - onTruck;
        }

        private Vector3 HubAt(int i, float up) => transform.TransformPoint(Mount(i)) - transform.up * (spec.Suspension.Travel + Swing - up);

        private void Gather(Vector3 hub, float more, float sink)
            => _under.Gather(hub, Mathf.Sqrt(spec.Tyre.Radius * spec.Tyre.Radius + 0.25f * spec.Tyre.Width * spec.Tyre.Width) + more, hub.y + more + sink, groundMask, _body);

        /// <summary>First half of a step: the wheels move on, feel the ground, press their springs and sink.</summary>
        private void FeelGiving(float sprung, float dt)
        {
            if (_ratedFor != spec.Tyre.Pressure) (_treadRate, _ratedFor) = (TyreGive.TreadRate(spec.Tyre, sprung), spec.Tyre.Pressure);
            HangGiving();
            if (_fresh) RestGiving(sprung);
            _fresh = false;
            Vector3 up = transform.up;
            float reach = Swing;
            for (int i = 0; i < _given.Length; i++)
            {
                GivingWheel g = _given[i];
                g.Turn(WheelOnGround.Turned(_body, HubAt(i, g.Compression), up, dt));
                _stop[i] = g.Move(Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(Mount(i))), up), MostUp, dt);
                _compression[i] = g.Compression - reach;
                Vector3 hub = HubAt(i, g.Compression);
                Gather(hub, 0f, _wheels[i].Sink);
                _answer[i] = FeelGround(i, hub, _body.GetPointVelocity(hub) + up * g.Pressing);
            }
            WeightFollows();
            for (int side = 0; side < 2; side++)
            {
                int rear = side + 2;
                if (_given.Length != 4)
                {
                    _pushed[side] = _compression[side];
                    _spring[side] = SuspensionModel.Force(spec.Suspension, sprung, _pushed[side], _given[side].Pressing);
                    continue;
                }
                float speed, behind;
                (_pushed[side], _pushed[rear], speed, behind, _free[side]) = GivingRocker.Pushed(_given[side], _given[rear], reach);
                _spring[side] = SuspensionModel.Force(spec.Suspension, sprung, _pushed[side], speed);
                _spring[rear] = SuspensionModel.Force(spec.Suspension, sprung, _pushed[rear], behind);
            }
            for (int l = 0; l < _given.Length; l += 2)
            {
                float bar = SuspensionModel.AntiRollForce(spec.Suspension, sprung, _pushed[l], _pushed[l + 1]);
                _spring[l] = Mathf.Max(0f, _spring[l] + bar);
                _spring[l + 1] = Mathf.Max(0f, _spring[l + 1] - bar);
            }
            for (int i = 0; i < _given.Length; i++)
            {
                Wheel w = _wheels[i];
                _sank[i] = 0f;
                if (!w.Grounded) { FreeWheels.Lifted(spec.Tyre, w, dt); continue; }
                GivingRocker.Sink(spec.Tyre, w, spec.SinkLoad, dt, _answer[i]);
                WheelOnGround.Feel(_body, _contacts[i], w, up * _given[i].Pressing);
            }
        }

        /// <summary>Load, direction and place of the contact for a wheel whose hub is here. The same as <see cref="TruckController"/> does for a wheel that does not steer.</summary>
        /// <returns>How much less the tyre would carry for each metre the wheel sank, N/m.</returns>
        private float FeelGround(int i, Vector3 hub, Vector3 velocity)
        {
            Wheel w = _wheels[i];
            w.Grounded = false;
            w.Load = 0f;
            _wall[i] = Vector3.zero;
            Vector3 up = transform.up, heading = transform.forward, axle = transform.right, along = new Vector3(heading.x, 0f, heading.z);
            if (up.y < Lying || along.sqrMagnitude < 0.01f) return 0f;
            along.Normalize();
            float carries = Mathf.InverseLerp(Lying, Leaning, up.y), radius = spec.Tyre.Radius;
            Vector3 side = new Vector3(along.z, 0f, -along.x);
            var pose = new WheelPose { X = hub.x, Y = hub.y + w.Sink, Z = hub.z, HeadX = along.x, HeadZ = along.z, Tilt = Mathf.Asin(Mathf.Clamp(axle.y, -1f, 1f)) };
            TyreTouch touch = _contact.Find(new WheelGround.Heights(_under), pose);
            float across = Vector3.Dot(velocity, side);
            _wall[i] = side * carries * (TyreGive.Side(touch.WallLeft, -across) - TyreGive.Side(touch.WallRight, across));
            float closing = touch.SlopeLong * Vector3.Dot(velocity, along) + touch.SlopeLat * across - velocity.y;
            float push = carries * TyreGive.Push(_treadRate, touch.Volume, closing);
            if (push <= 0f) return 0f;

            Vector3 normal = Vector3.up - along * touch.SlopeLong - side * touch.SlopeLat;
            float steep = normal.magnitude;
            normal /= steep;
            w.Grounded = true;
            w.Load = push * steep;
            Vector3 down = -Vector3.ProjectOnPlane(normal, axle).normalized;
            float pressed = touch.Lift / Mathf.Max(0.5f, Mathf.Cos(pose.Tilt) + touch.SlopeLat * Mathf.Sin(pose.Tilt));
            Vector3 point = hub + axle * touch.Across + down * (radius - Mathf.Clamp(pressed, 0f, 0.5f * radius)) + up * w.Sink;
            _under.Height(point.x, point.z, out int thing);
            SurfaceZone zone = thing < 0 ? null : _under.ZoneOf(thing);
            Vector3 forward = Vector3.ProjectOnPlane(heading, normal).normalized;
            WheelContact had = _contacts[i];
            _contacts[i] = new WheelContact
            {
                Mud = zone != null ? zone.mud : null,
                IsGround = zone != null,
                OnLand = zone != null && zone.land != null,
                Rolled = had.Rolled,
                HasRolled = had.HasRolled,
                Whole = had.Whole,
                PressedSink = had.PressedSink,
                Point = point,
                Normal = normal,
                Forward = forward,
                Right = Vector3.Cross(normal, forward),
            };
            w.Surface = zone != null ? zone.At(point) : defaultSurface;
            w.Soil = SoilUnder(w.Surface);
            w.RutAhead = zone != null && zone.mud != null ? zone.mud.DepthAt(point + forward * WheelOnGround.Ahead(w, spec.Tyre)) : 0f;
            WheelOnGround.LookAhead(w, _contacts[i], spec.Tyre, Ruts);
            return carries * steep * GivingRocker.Answer(_treadRate, spec.Tyre, touch.Volume);
        }

        /// <summary>
        /// Second half: what goes along the springs goes to the wheels and comes to the body through springs and rocker, everything else at once, as under the truck.
        /// </summary>
        private void PushGiving(float sprung, float dt)
        {
            Vector3 up = transform.up, centre = _body.worldCenterOfMass;
            float pressing = 0f;
            for (int i = 0; i < _given.Length; i++)
            {
                Wheel w = _wheels[i];
                WheelContact c = _contacts[i];
                Vector3 force = _wall[i];
                if (w.Grounded) force += c.Normal * w.Load + c.Forward * w.ForceLong + c.Right * w.ForceLat;
                _along[i] = Vector3.Dot(force, up);
                force -= up * _along[i];
                Vector3 hub = HubAt(i, _given[i].Compression), at = w.Grounded ? c.Point : hub;
                // What goes along the springs reaches the body through them, in the line of the hub. But the ground pushes where the tyre touches, straight below the hub: with its nose up, behind that line. The rods of the axle hold that against the body.
                _weight.Push(force, Vector3.Cross(at - centre, force) + Vector3.Cross(at - hub, up * _along[i]));
                pressing += _given[i].Pressing;
            }
            for (int side = 0; side < 2; side++)
            {
                GivingWheel a = _given[side];
                if (_given.Length != 4)
                {
                    a.Drive(_along[side], ref _spring[side], SuspensionModel.DamperRate(spec.Suspension, sprung, a.Pressing), up.y, dt);
                    continue;
                }
                int rear = side + 2;
                GivingWheel b = _given[rear];
                float mean = 0.5f * (a.Pressing + b.Pressing);
                GivingRocker.Drive(a, b, _along[side], _along[rear], ref _spring[side], ref _spring[rear],
                    SuspensionModel.DamperRate(spec.Suspension, sprung, _free[side] ? mean : a.Pressing), SuspensionModel.DamperRate(spec.Suspension, sprung, _free[side] ? mean : b.Pressing), _free[side], up.y, dt);
            }
            for (int i = 0; i < _given.Length; i++)
            {
                Vector3 spring = up * (_spring[i] - _stop[i]);
                _weight.Push(spring, Vector3.Cross(transform.TransformPoint(Mount(i)) - centre, spring));
            }
            _weight.Give(pressing);
        }

        /// <summary>Puts every wheel where it stands still between ground and spring, for the place where the body is now.</summary>
        private void RestGiving(float sprung)
        {
            float most = MostUp, reach = Swing;
            var up = new float[_given.Length];
            for (int i = 0; i < up.Length; i++) up[i] = reach + Mathf.Max(0f, _compression[i]);

            int near = -1; // the wheel whose ground is gathered
            float Ground(int i, float to)
            {
                if (near != i) Gather(HubAt(i, 0.5f * most), 0.5f * most, _wheels[i].Sink);
                near = i;
                FeelGround(i, HubAt(i, to), Vector3.zero);
                if (!_wheels[i].Grounded) return 0f;
                WheelContact c = _contacts[i];
                (float along, float side) = TyreModel.Standing(spec.Tyre, _wheels[i]);
                return Vector3.Dot(c.Normal * _wheels[i].Load + c.Forward * along + c.Right * side, transform.up);
            }
            void Find() => GivingRocker.Rest(up, Ground, spec.Suspension, sprung, reach, most, TyreGive.WheelMass * Mathx.Gravity * transform.up.y);

            Find();
            bool deep = false;
            foreach (Wheel w in _wheels)
            {
                float allowed = TyreModel.MostSink(spec.Tyre, w.Surface);
                if (!w.Grounded || w.Sink <= allowed) continue;
                w.Sink = allowed;
                deep = true;
            }
            near = -1;
            if (deep) Find();
            for (int i = 0; i < _given.Length; i++)
                _given[i].Place(up[i], Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(Mount(i))), transform.up));
        }
    }
}
