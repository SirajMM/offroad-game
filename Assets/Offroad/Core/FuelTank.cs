namespace Offroad.Core
{
    /// <summary>
    /// On trial: how much diesel the truck has burned since its tank was full. Only counted and shown: an empty one stops nothing, the truck gets no lighter,
    /// and nobody can fill it up. What that should be like and cost is for the owner to decide, docs/plans/engine-stall.md.
    /// </summary>
    public class FuelTank
    {
        /// <summary>The larger of the two tanks of a truck like ours, l: docs/reference-data.md.</summary>
        public const float Usual = 300f;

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
