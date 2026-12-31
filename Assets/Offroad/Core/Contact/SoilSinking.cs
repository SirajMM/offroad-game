using System;

namespace Offroad.Core
{
    /// <summary>
    /// On trial, for measured soils only: how far a wheel sinks in one step, worked out together with the spring above that lets go while it does. Taken one after the other the damper answers a step late,
    /// and the wheel presses hard and lightly in turn with every step. In clay a third more load is twice the depth, so those blows and not the tyre said how deep it went: docs/plans/soil-pressure.md.
    /// </summary>
    public static class SoilSinking
    {
        private const float Near = 1e-6f; // m; the spring makes a few newtons of it
        private const int Most = 40;

        /// <summary>The same rule as <see cref="TyreModel.StepSink(TyreConfig, Wheel, float, float)"/>, which it equals when the spring does not answer.</summary>
        /// <param name="still">What would press on the wheel if it sank no further in this step, N.</param>
        /// <param name="answer">What the spring takes off that for each metre it does sink within this step, N/m, <see cref="SuspensionModel.Answer"/>.</param>
        public static void Step(TyreConfig c, Wheel w, float dt, float still, float answer)
        {
            float most = TyreModel.MostSink(c, w.Surface), was = w.Sink;
            float rolls = MathF.Abs(w.VelLong) / c.Radius, digs = c.DigRate * Mathx.Clamp01(w.SlipSpeed / 4f) * dt;

            float Goes(float to)
            {
                float target = MathF.Min(w.Soil.Sink(still - answer * (to - was), w.RutAhead), most);
                float share = Mathx.Clamp01((rolls + (was < target ? 1.5f : 0f)) * dt);
                return Mathx.Clamp(was + (target - was) * share + digs, 0f, most);
            }

            if (!(answer > 0f)) { w.Sink = Goes(was); return; }
            // The deeper it is said to end, the less presses it there: one place fits. It lies between the ends, and closer in with every try.
            float low = 0f, high = most, over = Goes(low) - low, under = Goes(high) - high, at = MathF.Min(was, most);
            for (int i = 0; i < Most && over > 0f && under < 0f; i++)
            {
                float off = Goes(at) - at;
                if (MathF.Abs(off) < Near) break;
                if (off > 0f) { low = at; over = off; under *= 0.5f; }
                else { high = at; under = off; over *= 0.5f; }
                if (high - low < Near) break;
                at = low + (high - low) * over / (over - under);
            }
            w.Sink = over > 0f ? under < 0f ? at : high : low;
        }
    }
}
