using System;

namespace Offroad
{
    /// <summary>How the winch cable is, in one word.</summary>
    public enum CableState { Loose, NoPull, Pulls, Stalled }

    /// <summary>
    /// What a player is told about the winch cable, read from the simulation and never written into it. The motor answers the pull of the step before, so today's pull jumps between nothing and
    /// twice as much from one step to the next (docs/plans/winch-path.md); whoever reads one step reads chance. Here it is evened out. No Unity, so that it is tested without.
    /// </summary>
    public class CableReading
    {
        /// <summary>So much more cable than way, m, hangs and is called loose. A drum that keeps up with the truck leaves less than 2 cm. By judgement.</summary>
        public const float Hangs = 0.1f;
        private const float Some = 500f, None = 300f; // N; between the two the word stays
        private const float Full = 0.97f;             // of the strongest pull
        private const float Settles = 0.1f;           // s

        private float _before;

        /// <summary>Evened out, N.</summary>
        public float Pull { get; private set; }
        public CableState State { get; private set; }

        /// <summary>The cable was hooked, or comes from a saved game with this pull on it.</summary>
        public void Begin(float tension)
        {
            Pull = _before = tension;
            State = tension > Some ? CableState.Pulls : CableState.Loose;
        }

        /// <summary>After each step of the simulation.</summary>
        /// <param name="slack">Cable beyond the way to the hook, m.</param>
        /// <param name="reel">Above 0 while it is pulled in.</param>
        public void Step(float tension, float slack, float reel, float most, float seconds)
        {
            Pull += ((tension + _before) * 0.5f - Pull) * Math.Min(1f, seconds / Settles);
            _before = tension;
            if (reel > 0f && Pull > most * Full) State = CableState.Stalled;
            else if (Pull > Some || Pull > None && State >= CableState.Pulls) State = CableState.Pulls;
            else State = slack > Hangs ? CableState.Loose : CableState.NoPull;
        }
    }
}
