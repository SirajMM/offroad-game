using System;

namespace Offroad.Core
{
    /// <summary>
    /// Two wheels of a trailer with a weight of their own, <see cref="GivingWheel"/>, behind each other on springs that share their load through a rocker, <see cref="FreeWheels.Swing"/>. As long as the rocker can turn, both springs
    /// are pushed in by the mean of both wheels: one may go up while the other goes down, and no spring or damper feels it. At its stop each wheel has its own spring. Their heights are counted from the lowest a wheel reaches,
    /// which is the swing of the rocker below the end of its spring.
    /// </summary>
    public static class GivingRocker
    {
        private const float Near = 0.5f, Still = 2e-6f; // N, and m that no wheel moves any more
        private const int Rounds = 60;

        /// <summary>
        /// Sinks the wheel in one step, under truck and trailer, with <see cref="TyreModel.StepSinkClimbing"/>'s way out of deep ground. But together with what the tyre lets go while it does: one step late, in clay a
        /// trailer wheel would press hard and lightly in turn from about 4 m/s, and one of the empty truck in deep mud from about 6.
        /// </summary>
        /// <param name="usual">The load that <see cref="Surface.SinkDepth"/> counts for, N.</param>
        /// <param name="answer"><see cref="Answer"/>.</param>
        public static void Sink(TyreConfig c, Wheel w, float usual, float dt, float answer)
        {
            float was = w.Sink;
            if (w.Soil != null) SoilSinking.Step(c, w, dt, w.Load, answer);
            else TyreModel.StepSink(c, w, usual, dt, w.Load, answer);
            if (!w.Grounded || w.Surface.SinkDepth <= 0f) return;
            float most = TyreModel.MostSink(c, w.Surface);
            if (was > most) w.Sink = MathF.Max(w.Sink, was + (most - was) * Mathx.Clamp01(MathF.Abs(w.VelLong) / c.Radius * dt));
        }

        /// <summary>Finds where each wheel stands when nothing moves: what the ground gives is what the spring takes and the wheel weighs. Makes garbage; only for setting down.</summary>
        /// <param name="up">How far each is pushed up from the lowest it reaches, m: front left and right, rear left and right, or one axle only. Where to begin, and the result.</param>
        /// <param name="ground">What the ground gives wheel number so much along the axis when it is pushed up so far, N. Asked last for the places that were found.</param>
        /// <param name="weight">Of a wheel along the axis, N.</param>
        /// <returns>False when they still moved.</returns>
        public static bool Rest(float[] up, Func<int, float, float> ground, SuspensionConfig s, float sprung, float swing, float most, float weight)
        {
            (float, float) Springs(int side)
            {
                if (up.Length < 4) return (MathF.Max(0f, up[side] - swing), 0f);
                float a = up[side] - swing, b = up[side + 2] - swing, turns = FreeWheels.Swing(a, b, swing);
                return (MathF.Max(0f, a + turns), MathF.Max(0f, b - turns));
            }
            float Takes(int i)
            {
                (float front, float rear) = Springs(i % 2);
                (float otherFront, float otherRear) = Springs(1 - i % 2);
                (float own, float other) = i < 2 ? (front, otherFront) : (rear, otherRear);
                float bar = i % 2 == 0 ? SuspensionModel.AntiRollForce(s, sprung, own, other) : -SuspensionModel.AntiRollForce(s, sprung, other, own);
                return MathF.Max(0f, SuspensionModel.Force(s, sprung, own, 0f) + bar);
            }

            bool found = false;
            for (int n = 0; n < Rounds && !found; n++)
            {
                found = true;
                for (int i = 0; i < up.Length; i++)
                {
                    int wheel = i;
                    float was = up[i];
                    float Left(float to)
                    {
                        up[wheel] = to;
                        return ground(wheel, to) - Takes(wheel) - weight;
                    }
                    up[i] = Falling.Root(Left, 0f, most, Near, was, 0.002f);
                    found &= MathF.Abs(up[i] - was) < Still;
                }
            }
            for (int i = 0; i < up.Length; i++) ground(i, up[i]);
            return found;
        }

        /// <summary>
        /// How much less a tyre that gives way carries for each metre its wheel sinks deeper within a step, N/m: as if it were pressed in as far on level ground. For <see cref="SoilSinking"/>, so that sinking and load agree within the step.
        /// </summary>
        /// <param name="volume">How much of the tyre is pressed in, m³, <see cref="TyreTouch.Volume"/>.</param>
        public static float Answer(float treadRate, TyreConfig tyre, float volume)
        {
            if (!(volume > 0f)) return 0f;
            float into = MathF.Cbrt(volume * volume / (tyre.Width * tyre.Width * (32f / 9f) * tyre.Radius)); // volume = width x 4/3 x into x root of (2 x radius x into), as in TyreGive.TreadRate
            return treadRate * 1.5f * volume / into;
        }

        /// <param name="swing">How far the rocker turns from level, m.</param>
        /// <returns>How far each spring is pushed in, m, how fast, m/s, and whether the rocker can turn.</returns>
        public static (float Front, float Rear, float FrontSpeed, float RearSpeed, bool Free) Pushed(GivingWheel front, GivingWheel rear, float swing)
        {
            float a = front.Compression - swing, b = rear.Compression - swing, turns = FreeWheels.Swing(a, b, swing);
            bool free = MathF.Abs(a - b) < 2f * swing;
            float mean = 0.5f * (front.Pressing + rear.Pressing);
            return (MathF.Max(0f, a + turns), MathF.Max(0f, b - turns), free ? mean : front.Pressing, free ? mean : rear.Pressing, free);
        }

        /// <summary>
        /// The forces of a step move both wheels; <see cref="GivingWheel.Drive"/> for two whose springs hear of each other. The damper works with the speed after the step, which is the mean of both while the rocker can turn. To each wheel
        /// its own speed would brake them against each other too, and a real rocker does not.
        /// </summary>
        /// <param name="ground">What the ground gives along the axis, N.</param>
        /// <param name="spring">What spring, damper and bar take with the speed before the step, N. Comes back as what they took.</param>
        /// <param name="damper"><see cref="SuspensionModel.DamperRate"/>, N s/m, of each.</param>
        public static void Drive(GivingWheel front, GivingWheel rear, float groundFront, float groundRear, ref float springFront, ref float springRear, float damperFront, float damperRear, bool free, float upright, float dt)
        {
            if (free && springFront > 0f && springRear > 0f)
            {
                float weight = TyreGive.WheelMass * Mathx.Gravity * upright, damper = 0.5f * (damperFront + damperRear);
                float faster = 0.5f * (groundFront + groundRear - 2f * weight - springFront - springRear) / (TyreGive.WheelMass / dt + damper); // the mean of both
                springFront += damper * faster;
                springRear += damper * faster;
                damperFront = damperRear = 0f; // it is in there
            }
            else if (free)
            {
                damperFront *= 0.5f; // the other wheel moves the other half of it
                damperRear *= 0.5f;
            }
            front.Drive(groundFront, ref springFront, damperFront, upright, dt);
            rear.Drive(groundRear, ref springRear, damperRear, upright, dt);
        }
    }

    /// <summary>
    /// What a hook carries under a body that Unity moves as heavier than it is along its springs, <see cref="TyreGive.WithoutWheels"/>. The hook is a joint of Unity's: it gives whatever keeps both ends together, and how much that was
    /// is known one step late. If the trailer were given the missing part of what it read last, the joint would give as much less in the next step, then more again, in turn.
    /// </summary>
    public static class GivingHook
    {
        /// <param name="last">What came out a step ago, N; nothing when it was just hooked up.</param>
        /// <param name="joint">What the joint gave in the last step, N, while (<paramref name="heavier"/> - 1) times <paramref name="last"/> was added.</param>
        /// <returns>What the joint gives once it has settled. Between two heavy ends that do not give way it is there after one step, and it never swings round it.</returns>
        public static float Carries(float last, float joint, float heavier) => last + (joint - last) / heavier;

        /// <summary>What has to be added along the springs so that a pull from outside counts in full there, N. For a pull that is known in the step itself, such as that of a winch cable: nothing has to be guessed then.</summary>
        /// <param name="along">The part of the pull along the springs, N.</param>
        public static float Missing(float along, float heavier) => (heavier - 1f) * along;

        /// <summary>How easily the end of a cable gives way with <see cref="Missing"/> added, 1/kg: more easily the steeper the cable pulls. <see cref="CableBetween.Step"/> has to know it.</summary>
        /// <param name="gives">Of Unity's body alone, 1/kg.</param>
        /// <param name="part">How much of the cable's direction lies along the springs, -1 to 1.</param>
        /// <param name="lifted">Speed along the cable for each N s along the springs at the same point, 1/kg.</param>
        public static float Gives(float gives, float part, float lifted, float heavier) => gives + Missing(part, heavier) * lifted;
    }
}
