using System;

namespace Offroad.Core
{
    /// <summary>
    /// Two axles behind each other on one pack of leaf springs on each side, which sits on a pivot in its middle and presses an axle with each end. It rocks until
    /// both ends press alike. Rods hold the axles lengthwise, level and side by side, so that driving and braking move no load from one to the other. Works on
    /// <see cref="SolidAxle"/>; docs/plans/rear-axles.md has the sources.
    /// </summary>
    public static class AxlePair
    {
        /// <summary>The first of the two: the last axles of three or more, when neither steers. Below zero for a truck without such a pair.</summary>
        public static int First(AxleSpec[] axles)
        {
            int first = axles.Length - 2;
            return axles.Length >= 3 && axles[first].Steer == 0f && axles[first + 1].Steer == 0f ? first : -1;
        }

        /// <summary>
        /// What one end of the pack, the damper and the buffer above this axle press it down with, N. The pack is as stiff as the two springs it replaces. Damper and
        /// buffer belong to each axle alone. With both axles pushed up alike it is <see cref="SuspensionModel.Force(SuspensionConfig, float, float, float)"/>, to the bit.
        /// </summary>
        /// <param name="own">How far this axle is pushed up at the pack, m, and <paramref name="other"/> the other one.</param>
        public static float Spring(SuspensionConfig c, float sprungMass, float own, float other, float speed)
        {
            float pressed = 0.5f * (own + other);
            return pressed <= 0f ? 0f : SuspensionModel.Force(c, sprungMass, own, speed, pressed);
        }

        /// <summary>The bar a player sets, N m/rad: every axle has its own.</summary>
        public static float OwnBar(SuspensionConfig c, float sprungMass, float halfTrack) => 4f * SuspensionModel.SpringRate(c, sprungMass) * halfTrack * halfTrack * c.AntiRoll;

        /// <summary>
        /// The rest of <see cref="AxleBeam.Bar"/>, N m on each of the two axles. It stands in for springs further out, so it sits on the pivot as they do: it holds
        /// the truck against leaning and lets the axles twist against each other.
        /// </summary>
        public static float SharedBar(SuspensionConfig c, float sprungMass, float halfTrack, float lean, float other)
            => (AxleBeam.Bar(c, sprungMass, halfTrack) - OwnBar(c, sprungMass, halfTrack)) * 0.5f * (lean + other);
    }
}
