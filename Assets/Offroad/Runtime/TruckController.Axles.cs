using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Two wheels on one beam, instead of wheels that each move alone. Switched off; docs/plans/solid-axles.md.</summary>
    public partial class TruckController
    {
        private bool _solid;
        private SolidAxle[] _beams;
        private WheelGround[] _underAxle; // left and right, so that both can be asked in turn
        private Vector3[] _first, _second;

        /// <summary>
        /// Milestone A7, for tests and trials only, until the owner agrees to it. Does something only together with <see cref="GivingTyres"/>: a beam needs
        /// something soft below it. Changed while the truck is there, it sets the wheels down anew.
        /// </summary>
        public bool SolidAxles
        {
            get => _solid;
            set
            {
                if (_solid == value) return;
                _solid = value;
                if (_given == null) return;
                MakeGiving();
                SetLoad(load);
                Rest();
                Record();
            }
        }

        private void MakeBeams()
        {
            _beams = null;
            if (!_solid) return;
            _beams = new SolidAxle[axles.Length];
            for (int a = 0; a < _beams.Length; a++) _beams[a] = new SolidAxle();
            _underAxle = new[] { _under, new WheelGround() };
            _first = new Vector3[_wheels.Length];
            _second = new Vector3[_wheels.Length];
        }

        private float HalfTrack(int axle) => 0.5f * axles[axle].trackWidth;

        /// <summary>The axis on which a wheel stands: the body's, or that of the beam.</summary>
        private Vector3 WheelUp(int wheel) => _beams == null ? transform.up : Quaternion.AngleAxis(_beams[wheel / 2].Lean * Mathf.Rad2Deg, transform.forward) * transform.up;

        /// <summary>How the contact moves against the body, because its axle does.</summary>
        private Vector3 AgainstBody(int i)
        {
            if (_beams == null) return transform.up * _given[i].Pressing;
            SolidAxle beam = _beams[i / 2];
            return transform.up * beam.Pressing + Vector3.Cross(transform.forward * beam.Leaning, _contacts[i].Point - MiddleOf(i / 2));
        }

        private Vector3 MiddleOf(int axle)
            => transform.TransformPoint(new Vector3(0f, axles[axle].mountHeight, axles[axle].z)) - transform.up * (suspension.Travel - _beams[axle].Compression);

        /// <summary>Speed of the body along the springs above the axle, m/s, and how fast its right side goes up there, rad/s.</summary>
        private (float Along, float Lean) BodyOver(int axle)
        {
            Vector3 up = transform.up;
            float left = Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(MountPosition(axle * 2))), up), right = Vector3.Dot(_body.GetPointVelocity(transform.TransformPoint(MountPosition(axle * 2 + 1))), up);
            return (0.5f * (left + right), (right - left) / axles[axle].trackWidth);
        }

        private void SetCompression(int axle, float compression, float lean)
        {
            float side = HalfTrack(axle) * lean;
            _compression[axle * 2] = compression - side;
            _compression[axle * 2 + 1] = compression + side;
        }

        /// <summary>First half of a step: the axle moves on, both wheels feel the ground, and it presses its springs.</summary>
        private void ProbeBeam(int axle, float sprungMass, float dt)
        {
            SolidAxle beam = _beams[axle];
            (float along, float lean) = BodyOver(axle);
            beam.Move(along, lean, MostCompression, dt);
            SetCompression(axle, beam.Compression, beam.Lean);
            for (int side = 0; side < 2; side++)
            {
                int i = axle * 2 + side;
                Vector3 hub = HubAt(i, _compression[i]);
                GatherUnder(hub, 0f, _wheels[i].Sink);
                FeelGround(i, hub, _body.GetPointVelocity(hub) + transform.up * beam.PressingAt(side == 0 ? -HalfTrack(axle) : HalfTrack(axle)));
                float spring = side == 0 ? -AxleBeam.HalfSprings : AxleBeam.HalfSprings;
                _springForce[i] = SuspensionModel.Force(suspension, sprungMass, beam.At(spring), beam.PressingAt(spring));
            }
        }

        /// <summary>
        /// What the ground does to an axle: up along the springs, N, and turning its right side up, N m. A push to the side turns it too, because it acts below the
        /// middle of the axle, where the springs hold it sideways.
        /// </summary>
        private (float Up, float Turn) OnBeam(int axle, Vector3 middle)
        {
            Vector3 up = transform.up, right = transform.right;
            float along = 0f, turn = 0f;
            for (int i = axle * 2; i < axle * 2 + 2; i++)
            {
                Vector3 from = middle - (_wheels[i].Grounded ? _contacts[i].Point : HubAt(i, _compression[i]));
                float push = Vector3.Dot(_first[i] + _second[i], up), below = Vector3.Dot(from, up);
                along += push;
                turn += -Vector3.Dot(from, right) * push + Vector3.Dot(_first[i], right) * below + Vector3.Dot(_second[i], right) * (below - rollAssist);
            }
            return (along, turn);
        }

        /// <summary>Second half: what the ground does along the springs, and what turns the axle, moves it, and comes to the body through springs and bar.</summary>
        private void PushBeam(int axle, float sprungMass, float dt)
        {
            int l = axle * 2, r = l + 1;
            SolidAxle beam = _beams[axle];
            for (int i = l; i <= r; i++) OnWheel(i, _wheels[i].ForceLong, _wheels[i].ForceLat);
            (float push, float turn) = OnBeam(axle, MiddleOf(axle));
            float bar = beam.Drive(push, turn, _springForce[l], _springForce[r], AxleBeam.Bar(suspension, sprungMass, HalfTrack(axle)), AxleBeam.BarDamper(suspension, sprungMass, HalfTrack(axle)), transform.up.y, dt);
            float left = _springForce[l] - beam.StopLeft, right = _springForce[r] - beam.StopRight;
            _body.AddForce(OnBody(axle, left + right, AxleBeam.HalfSprings * (right - left) + bar - beam.StopLean, out Vector3 torque));
            _body.AddTorque(torque);
        }

        /// <summary>The same for an axle that stands still: its weight stays on the ground or hangs on the body, and nothing else is left over.</summary>
        private Vector3 OnBodyAtRest(int axle, out Vector3 torque)
        {
            for (int i = axle * 2; i < axle * 2 + 2; i++) StandOnWheel(i);
            (float push, float turn) = OnBeam(axle, MiddleOf(axle));
            return OnBody(axle, push - AxleBeam.Mass * Mathx.Gravity * transform.up.y, turn, out torque);
        }

        private void OnWheel(int i, float along, float side)
        {
            WheelContact c = _contacts[i];
            _first[i] = _wall[i] + (_wheels[i].Grounded ? c.Normal * _wheels[i].Load + c.Forward * along : Vector3.zero);
            _second[i] = _wheels[i].Grounded ? c.Right * side : Vector3.zero;
        }

        // Across a rock the grip carries a part too, as far as the tread is stretched already.
        private void StandOnWheel(int i)
        {
            (float along, float side) = _wheels[i].Grounded ? TyreModel.Standing(tyre, _wheels[i]) : (0f, 0f);
            OnWheel(i, along, side);
        }

        /// <summary>
        /// What comes to the body: through springs and bar what they take, pushes to the side at the height of the axle, and those along the truck at once, as
        /// without a beam. Why it is made larger: <see cref="Shared"/>.
        /// </summary>
        /// <param name="push">What the springs give the body, N, and <paramref name="turn"/> how springs and bar turn it, N m.</param>
        /// <param name="torque">Round the centre of mass, N m.</param>
        private Vector3 OnBody(int axle, float push, float turn, out Vector3 torque)
        {
            Vector3 up = transform.up, ahead = transform.forward, right = transform.right, middle = MiddleOf(axle), centre = transform.TransformPoint(_body.centerOfMass);
            float heavier = TyreGive.WithoutWheels(_body.mass, _wheels.Length);
            Vector3 force = up * (push * heavier);
            torque = (Vector3.Cross(middle - centre, up * push) + ahead * turn) * heavier;
            for (int i = axle * 2; i < axle * 2 + 2; i++)
            {
                Vector3 hub = HubAt(i, _compression[i]), at = _wheels[i].Grounded ? _contacts[i].Point : hub, all = _first[i] + _second[i];
                Vector3 along = ahead * Vector3.Dot(all, ahead), side = right * Vector3.Dot(all, right);
                force += along + side;
                torque += Vector3.Cross(at - centre, along * heavier) + Vector3.Cross(hub - centre, along * (1f - heavier)) + Vector3.Cross(at + up * Vector3.Dot(middle - at, up) - centre, side);
                // Against a stone the ground pushes ahead of the hub. The axle cannot turn round its own length; its rods hold it on the frame.
                torque += Vector3.Cross(ahead * Vector3.Dot(at - middle, ahead), up * (Vector3.Dot(all, up) * heavier));
            }
            return force;
        }

        /// <summary>Where every axle stands still between ground and springs, for the place where the body is now.</summary>
        private void RestBeams(float sprungMass)
        {
            for (int a = 0; a < _beams.Length; a++)
            {
                BalanceBeam(a, sprungMass);
                bool deep = false;
                for (int i = a * 2; i < a * 2 + 2; i++)
                {
                    Wheel w = _wheels[i];
                    if (!w.Grounded || w.Sink <= TyreModel.MostSink(tyre, w.Surface)) continue;
                    w.Sink = TyreModel.MostSink(tyre, w.Surface);
                    deep = true;
                }
                if (deep) BalanceBeam(a, sprungMass);
            }
        }

        private void BalanceBeam(int axle, float sprungMass)
        {
            float most = MostCompression, weight = AxleBeam.Mass * Mathx.Gravity * transform.up.y, half = HalfTrack(axle);
            int l = axle * 2;
            SolidAxle beam = _beams[axle];
            for (int side = 0; side < 2; side++)
            {
                _under = _underAxle[side];
                GatherUnder(HubAt(l + side, 0.5f * most), 0.5f * most + half * AxleBeam.MostLean, _wheels[l + side].Sink);
            }
            (float, float) Feel(float compression, float lean)
            {
                beam.Place(compression, lean, 0f, 0f);
                SetCompression(axle, compression, lean);
                for (int side = 0; side < 2; side++)
                {
                    int i = l + side;
                    _under = _underAxle[side];
                    FeelGround(i, HubAt(i, _compression[i]), Vector3.zero);
                    StandOnWheel(i);
                }
                return OnBeam(axle, MiddleOf(axle));
            }
            (float at, float leans) = AxleRest.Find(suspension, sprungMass, half, most, weight, Feel);
            (float along, float turns) = BodyOver(axle);
            beam.Place(at, leans, along, turns);
            _springForce[l] = SuspensionModel.Force(suspension, sprungMass, beam.At(-AxleBeam.HalfSprings), 0f);
            _springForce[l + 1] = SuspensionModel.Force(suspension, sprungMass, beam.At(AxleBeam.HalfSprings), 0f);
        }
    }
}
