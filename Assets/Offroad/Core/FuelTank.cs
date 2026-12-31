using System;

namespace Offroad.Core
{
    /// <summary>
    /// On trial: how much diesel the truck has burned since its tank was full. It counts; whether the truck feels it is up to the truck, which can be given one: then what is burned no longer weighs
    /// on it, and without any left its engine dies. Nobody can fill it up. Where that is done and what it costs is for the owner to decide, docs/plans/engine-stall.md.
    /// </summary>
    public class FuelTank
    {
        /// <summary>The larger of the two tanks of a truck like ours, l: docs/reference-data.md.</summary>
        public const float Usual = 300f;
        /// <summary>Middle of the tank in the axes of the truck, m: where the new model has it, on the right between the first two axles; only there have 300 l room, the old one draws 220. What is left is counted as if it lay there too.</summary>
        public static readonly Point3 Place = new Point3(0.85f, 0.215f, -0.04f);

        public readonly float Capacity;
        // Twice as fine as needed: one step at idle burns 0.000004 l, which a float of 300 l does not notice.
        private double _used;

        /// <summary>Litres gone, 0 for a full one and never more than fit in.</summary>
        public float Used
        {
            get => (float)_used;
            set => _used = value > 0f ? (value < Capacity ? value : Capacity) : 0.0; // also when it is not a number
        }

        public float Left => Capacity - Used;
        public bool Empty => Left <= 0f;

        /// <summary>
        /// What was burned, kg. In steps of 0.1 l, 84 g, as a saved game keeps it: so a truck weighs the same to the bit after a restart, and its balance is worked out anew only every few seconds.
        /// </summary>
        public float Gone => MathF.Round(Used * 10f) / 10f * FuelUse.Density;

        public FuelTank(float capacity = Usual) => Capacity = capacity;

        /// <param name="rate">What the engine burns, litres an hour, <see cref="TruckState.FuelRate"/>.</param>
        public void Step(float rate, float dt)
        {
            if (!(rate > 0f && rate < 10000f) || !(dt > 0f && dt < 1f)) return;
            _used += (double)rate * dt / 3600.0;
            if (_used > Capacity) _used = Capacity;
        }
    }
}
