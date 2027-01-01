using System;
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

        /// <summary>For tests: looks for its balance by small steps alone and finds every wheel exactly in each, as before 1 January 2027.</summary>
        public bool SettlesAsBefore { get; set; }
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
                        continue; // once more in the same place, and exactly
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
            Rest();
            StretchTyres(Vector3.zero);
            return Unrest(Vector3.zero, Vector3.zero);
        }
    }
}
