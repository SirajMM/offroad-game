using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Setting the truck down on tyres that give way, in few tries: in each of them the wheels ask the ground dozens of times. docs/results/2027-01-01-computer-quick-rest.md.</summary>
    public partial class TruckController
    {
        private const float Exactly = 0.5f;  // N, and N m: as much may be left over on a wheel or an axle where the truck stands
        private const float Roughly = 200f;  // the same while the body is still far from its place, at most
        private const float Share = 0.01f;   // of what the body still has left over: so much may come from its wheels
        private const int Patience = 20;     // tries without a better one. Then the ground has an edge just there, and more of them only go round and round

        private const int Most = 150;

        private readonly Closing _closing = new Closing();
        private AxleRest.Answers[] _yields; // how each axle gave way when it was asked last
        private float _near = Exactly;
        private bool _settling;
        private (Vector3 Force, Vector3 At) _cable; // what else holds it while it is let down, N, and where
        private Vector3? _held; // the place it was asked to stand in, while it is set down there: on its own upright it goes up and down, and never aside. Nothing else would bring it back, the treads hold it anywhere
        private IReadOnlyList<float> _stretched; // and how its tyres are stretched meanwhile; null when that is worked out

        private const float SameLoad = 0.02f; // of the whole weight, on one wheel; as in Hold
        private const float Down = 0.1f; // m; judged: several times what these tyres flatten under the truck. Further away it is not the same place

        /// <summary>For tests: looks for its balance by small steps alone and finds every wheel exactly in each, as before 1 January 2027.</summary>
        public bool SettlesAsBefore { get; set; }
        /// <summary>For tests: may end up aside of the place asked for, as before 2 January 2027.</summary>
        public bool SlidesAsBefore { get; set; }
        /// <summary>Why the truck could not stand exactly where it was set down last, and what was left over there. Then it was let go along the ground and may stand some millimetres or centimetres aside. Null when it could, or was not held.</summary>
        public string LetGo { get; private set; }
        /// <summary>For tests: how often the body was tried when the truck was set down last.</summary>
        public int Tries { get; private set; }

        /// <summary>
        /// Down and round until springs and weight are equal, to the same limits as with today's wheels. It learns from its last steps, and while the body is far from its place the wheels are found only roughly. Where the
        /// truck ends up they are found exactly.
        /// </summary>
        /// <param name="rate">All springs together, N/m; <paramref name="pitch"/> and <paramref name="roll"/> round the middle, N m/rad.</param>
        /// <returns>What is left over there, g.</returns>
        private float Settle(Vector3 centre, float rate, float pitch, float roll)
        {
            float g = Physics.gravity.magnitude, weight = _body.mass * g, last = float.MaxValue, jump = 1f, least = float.MaxValue;
            int since = 0, touched = 0;
            Vector3 inertia = _body.inertiaTensor, best = default;
            Quaternion turned = default;
            _closing.Forget();
            if (_yields != null) Array.Clear(_yields, 0, _yields.Length);
            _settling = true;
            try
            {
                for (Tries = 1; Tries <= Most; Tries++)
                {
                    _near = jump < Still ? Exactly : Mathf.Clamp(Share * jump * weight, Exactly, Roughly);
                    (Vector3 push, Vector3 turn) = LeftOver();
                    jump = Jump((push, turn));
                    if (jump < Still)
                    {
                        if (_near <= Exactly) break;
                        if (Tries < Most) continue; // once more in the same place, and exactly
                        _near = Exactly; // that was the last try, and it ends exactly all the same
                        jump = Jump(LeftOver());
                        break;
                    }
                    since++;
                    if (jump < least) (least, since, best, turned) = (jump, 0, transform.position, transform.rotation);
                    if (since >= Patience || Tries == Most)
                    {
                        Stand(best, turned);
                        _near = Exactly;
                        jump = Jump(LeftOver());
                        break;
                    }
                    // With other wheels on the ground than before, or none, the last steps say nothing about the next.
                    int touches = Touching();
                    if (jump > last || touches != touched || touches == 0) _closing.Forget();
                    touched = touches;
                    last = jump;
                    // All three as lengths, a turn by what it moves where the axles are.
                    (float rise, float nod, float lean) = _closing.Next((push.y * weight / rate, turn.x * g * inertia.x / pitch, turn.z * g * inertia.z / roll), 0.6f);
                    (rise, nod, lean) = (Mathf.Clamp(rise, -0.1f, 0.1f), Mathf.Clamp(nod / Arm, -0.05f, 0.05f), Mathf.Clamp(lean / Arm, -0.05f, 0.05f));
                    Move(centre, rise, nod, lean);
                    _closing.Went((rise, nod * Arm, lean * Arm));
                }
            }
            finally
            {
                _settling = false;
                _near = Exactly;
            }
            return jump;
        }

        /// <summary>
        /// Held in the place it was asked for. Where it cannot stand there, such as with a wheel just on an edge, it is let go along the ground and begins again as if nothing had been tried: a little aside is better than refused,
        /// for then a saved game tries metres away.
        /// </summary>
        private string BalanceHeld(Vector3 near, Vector3 place, Quaternion rotation)
        {
            var sunk = new float[_wheels.Length];
            for (int i = 0; i < sunk.Length; i++) sunk[i] = _wheels[i].Sink;
            _held = near;
            string problem;
            float left;
            try { problem = Balance(place, rotation, false, out left); }
            finally { _held = null; }
            if (problem == null) return null;
            LetGo = $"{problem}, {left:0.000} g left over";
            int tried = Tries;
            for (int i = 0; i < sunk.Length; i++) _wheels[i].Sink = sunk[i];
            ForgetStand();
            problem = Balance(place, rotation, true, out _);
            Tries += tried;
            return problem;
        }

        /// <summary>
        /// Whether a truck that <see cref="Hold"/> has just accepted was saved on tyres that carried it differently, and would drop: there is unrest that springs could take, and the wheels do not carry here what they carried in
        /// the file. Both have to be so. The same tyres in the same place carry the same, also where a cable was pulling when it was saved, and such a truck comes back exactly as it was. Only on tyres that give way.
        /// </summary>
        /// <param name="load">Of each wheel in the file, N. Empty when the truck was moving: then nobody can tell, and it is left as it is.</param>
        /// <param name="still">Less unrest than this, g, is none.</param>
        public bool CarriedOtherwise(IReadOnlyList<float> load, Vector3 pull, Vector3 at, float still)
        {
            if (_given == null || load.Count != _wheels.Length || Jump(Unrest(pull, at)) < still) return false;
            float most = 0f;
            for (int i = 0; i < _wheels.Length; i++) most = Mathf.Max(most, Mathf.Abs(_wheels[i].Load - load[i]));
            return most >= SameLoad * _body.mass * Mathx.Gravity;
        }

        /// <summary>
        /// Lets the truck down from where it stands until springs, tyres and weight are equal: for one that was saved on tyres that do not give way, which stands too high by what these flatten. Unlike <see cref="SetDown"/>,
        /// which begins level with the ground and then nods round the middle of the truck, it begins as the truck stood and nods and leans round the ground below its middle: the tyres hold on to the ground, and what gives way is above
        /// them. Only with these tyres.
        /// </summary>
        /// <param name="pull">What else holds it, such as the winch cable, N, and where.</param>
        /// <param name="stretch">How its tyres were stretched, as for <see cref="Hold"/>. Tried as well as what is worked out from the weight, and what leaves less unrest is taken, sliding and turning counted too. Shared out by load, the
        /// tyres hold a truck that only its weight pulls at; where a cable pulls at its nose from the side, only the file knows what keeps it from turning.</param>
        /// <returns>Null, or why it cannot. Then it stands somewhere near, and <see cref="SetDown"/> has to find a place.</returns>
        public string LetDown(Vector3 pull, Vector3 at, IReadOnlyList<float> stretch)
        {
            if (_given == null) return "its tyres do not give way";
            Vector3 centre = _body.centerOfMass, below = Below(centre), place = transform.position;
            Quaternion turn = transform.rotation;
            (float rate, float pitch, float roll) = Rates(centre);
            _cable = (pull, at);
            float jump;
            try
            {
                jump = Settle(below, rate * _wheels.Length, pitch, roll);
                if (stretch.Count == _wheels.Length * 3)
                {
                    float unrest = InAll(Pulled());
                    Vector3 there = transform.position;
                    Quaternion turned = transform.rotation;
                    Stand(place, turn);
                    _stretched = stretch;
                    jump = Settle(below, rate * _wheels.Length, pitch, roll);
                    if (InAll(Pulled()) > unrest)
                    {
                        _stretched = null;
                        Stand(there, turned);
                        jump = Jump(LeftOver());
                    }
                }
            }
            finally
            {
                _cable = default;
                _stretched = null;
            }
            float moved = Mathf.Max(Vector3.Distance(place, transform.position), Quaternion.Angle(turn, transform.rotation) * Mathf.Deg2Rad * Arm);
            return moved > Down ? $"it would stand {moved * 100f:0} cm away" : Stays(jump);
        }

        /// <summary>The point of the ground below this one, in the axes of the truck, by where its wheels touch now.</summary>
        private Vector3 Below(Vector3 centre)
        {
            float low = 0f;
            int touching = 0;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (!_wheels[i].Grounded) continue;
                low += transform.InverseTransformPoint(_contacts[i].Point).y;
                touching++;
            }
            return touching > 0 ? new Vector3(centre.x, low / touching, centre.z) : centre;
        }

        /// <summary>What is left over, sliding and turning included, which <see cref="Jump"/> leaves out, g.</summary>
        private static float InAll((Vector3 Push, Vector3 Turn) unrest) => Mathf.Max(unrest.Push.magnitude, unrest.Turn.magnitude);

        private (Vector3 Push, Vector3 Turn) Pulled() => Unrest(_cable.Force, _cable.At);

        /// <summary>How the tyres are stretched now, as <see cref="Hold"/> takes it.</summary>
        public float[] Stretched()
        {
            var now = new float[_wheels.Length * 3];
            for (int i = 0; i < _wheels.Length; i++) (now[i * 3], now[i * 3 + 1], now[i * 3 + 2]) = _wheels[i].Stretch;
            return now;
        }

        /// <summary>For tests: how much is left over, g, when it stands exactly there and nothing of an earlier stand goes along. It is put there, and not set down.</summary>
        public float LeftAt(Vector3 place, Quaternion turn, System.Collections.Generic.IReadOnlyList<float> sink)
        {
            Restore(place, turn, sink);
            float jump = 0f;
            for (int i = 0; i < 5; i++) jump = Jump(LeftOver()); // the treads carry a part along the springs, and are stretched by what the wheels carry
            return jump;
        }

        private int Touching()
        {
            int touching = 0;
            for (int i = 0; i < _wheels.Length; i++) if (_wheels[i].Grounded) touching |= 1 << i;
            return touching;
        }

        private (Vector3 Push, Vector3 Turn) LeftOver()
        {
            if (_stretched != null)
            {
                for (int i = 0; i < _wheels.Length; i++) _wheels[i].Stretch = (_stretched[i * 3], _stretched[i * 3 + 1], _stretched[i * 3 + 2]);
                Rest();
            }
            else
            {
                Rest();
                StretchTyres(_cable.Force);
            }
            return Pulled();
        }
    }
}
