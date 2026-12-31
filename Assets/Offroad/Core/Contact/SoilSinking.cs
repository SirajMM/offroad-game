using System;

namespace Offroad.Core
{
    /// <summary>
    /// On trial, for measured soils only: how far a wheel sinks in one step, worked out together with the spring above that lets go while it does. Taken one after the other the damper answers a step late,
    /// and the wheel presses hard and lightly in turn with every step. In clay a third more load is twice the depth, so those blows and not the tyre said how deep it went: docs/plans/soil-pressure.md.
    /// </summary>
    public static class SoilSinking
    {
        private const float Near = 1e-5f; // m: a hundredth of a millimetre, for which the stiffest spring and damper give 30 N on a wheel that carries 20,000
        private const int Most = 20;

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

            // The deeper it is said to end, the less presses it there. So where it ends if the load of the old depth stayed is too far, and the old depth not far enough: the place that fits lies between
            // them. Rolling on level ground they are one and the same, and nothing is left to look for.
            float at = MathF.Min(was, most), off = Goes(at) - at, other = at + off;
            if (!(answer > 0f) || MathF.Abs(off) < Near) { w.Sink = other; return; }
            float across = Goes(other) - other;
            for (int i = 0; i < Most && MathF.Abs(across) >= Near; i++)
            {
                float next = at + (other - at) * off / (off - across), left = Goes(next) - next;
                if (left > 0f == across > 0f) off *= 0.5f; // the far end stayed: it counts for less, or it would creep
                else (at, off) = (other, across);
                (other, across) = (next, left);
            }
            w.Sink = other;
        }
    }
}
