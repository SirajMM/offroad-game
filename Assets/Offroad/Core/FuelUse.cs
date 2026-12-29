namespace Offroad.Core
{
    /// <summary>
    /// How much diesel the engine burns, read from how fast it turns and how hard it is asked to pull. A reading only: there is no tank, nothing gets lighter and nothing stops. That comes with A10.
    /// The gas in the cylinders has to turn the clutch and also overcome the engine's own drag, so fuel burns at idle too, although nothing comes out of the engine then.
    /// </summary>
    public static class FuelUse
    {
        /// <summary>Energy in diesel, J/kg, and its weight, kg/l.</summary>
        public const float Energy = 42.7e6f, Density = 0.835f;
        /// <summary>Share of that energy which arrives as work on the pistons. Judgement: chosen so that the whole engine comes out where published truck diesels are, see docs/reference-data.md.</summary>
        public const float Share = 0.45f;

        /// <summary>Litres an hour.</summary>
        /// <param name="torque">What the engine could give at this speed, N m.</param>
        /// <param name="load">How much of it is asked for, 0 to 1, as in <see cref="TruckState.EngineLoad"/>.</param>
        public static float Rate(PowertrainConfig engine, float torque, float rpm, float load)
        {
            if (!(rpm > 0f) || !(load > 0f)) return 0f; // rolling with the pedal up: a diesel is given nothing then
            float drag = Mathx.Lerp(engine.DragAtZero, engine.DragAtMax, rpm / engine.MaxRpm);
            float power = (torque + drag) * Mathx.Clamp01(load) * rpm * Mathx.RpmToRadPerSec; // W on the pistons
            return power / (Share * Energy * Density) * 3600f;
        }
    }
}
