using System;

namespace Offroad.Core
{
    /// <summary>What a solid axle is made of. docs/plans/solid-axles.md says where the values come from.</summary>
    public static class AxleBeam
    {
        /// <summary>Beam, differential, hubs and wheels, kg: the two wheels of <see cref="TyreGive.WheelMass"/> with their shares of the axle.</summary>
        public const float Mass = 2f * TyreGive.WheelMass;
        /// <summary>Around the length of the truck, kg m². Judgement.</summary>
        public const float Inertia = 550f;
        /// <summary>Middle of the truck to a spring, m. Judgement.</summary>
        public const float HalfSprings = 0.5f;
        /// <summary>As far as an axle leans under the truck before a wheel meets the frame, rad. Judgement: the wheels of today differ by no more.</summary>
        public const float MostLean = 0.26f;

        /// <summary>
        /// Against leaning, besides the two springs, N m/rad. Springs far inside the wheels hold a truck up much worse than wheels that each have their own.
        /// What is missing is given here, so that an axle is as stiff against leaning as the two wheels it replaces.
        /// </summary>
        /// <param name="halfTrack">Middle of the truck to the middle of a wheel, m.</param>
        public static float Bar(SuspensionConfig c, float sprungMass, float halfTrack)
            => 2f * SuspensionModel.SpringRate(c, sprungMass) * (halfTrack * halfTrack * (1f + 2f * c.AntiRoll) - HalfSprings * HalfSprings);

        /// <summary>The same for the dampers, N m s/rad.</summary>
        public static float BarDamper(SuspensionConfig c, float sprungMass, float halfTrack)
        {
            float damper = 0.5f * (c.BumpDamping + c.ReboundDamping) * 2f * MathF.Sqrt(SuspensionModel.SpringRate(c, sprungMass) * sprungMass);
            return 2f * damper * (halfTrack * halfTrack - HalfSprings * HalfSprings);
        }
    }

    /// <summary>
    /// Two wheels on one beam, a mass between springs and tyres. It has two ways to move: along the springs, and leaning. Lean is positive with the right side
    /// further up, against the body; angles count as small. Its order in a step: <see cref="Turn"/>, <see cref="Move"/>, then ask the ground and work out all forces, then <see cref="Drive"/>.
    /// </summary>
    public class SolidAxle
    {
        /// <summary>How far its middle is pushed up from hanging free, m, and how it leans under the body, rad.</summary>
        public float Compression { get; private set; }
        public float Lean { get; private set; }
        /// <summary>Its own speeds, seen from the ground: along the axis of the springs, m/s, and leaning, rad/s.</summary>
        public float Speed { get; private set; }
        public float LeanSpeed { get; private set; }
        /// <summary>The same against the body; positive presses, and lifts the right side.</summary>
        public float Pressing { get; private set; }
        public float Leaning { get; private set; }
        /// <summary>What the ends of the travel did to it in the last step: at the left and right spring, N, up, and to its lean, N m. The body takes the opposite.</summary>
        public float StopLeft { get; private set; }
        public float StopRight { get; private set; }
        public float StopLean { get; private set; }

        /// <summary>How far it is pushed up beside its middle, m, and how fast.</summary>
        public float At(float side) => Compression + side * Lean;
        public float PressingAt(float side) => Pressing + side * Leaning;

        /// <summary>Puts it somewhere, moving with the body.</summary>
        public void Place(float compression, float lean, float bodySpeed, float bodyLeanSpeed)
        {
            (Compression, Lean, Speed, LeanSpeed) = (compression, lean, bodySpeed, bodyLeanSpeed);
            Pressing = Leaning = StopLeft = StopRight = StopLean = 0f;
        }

        /// <summary>
        /// As <see cref="GivingWheel.Turn"/>, for its middle. Its leaning gains nothing: what it leans round turns with the truck, and a turn never changes its own share along the axis it goes round.
        /// </summary>
        public void Turn(float faster) => Speed += faster;

        /// <summary>Goes on by one step, after the body did.</summary>
        /// <param name="bodySpeed">Speed of the body along the axis above the middle, m/s, and how fast its right side goes up, rad/s.</param>
        /// <param name="most">As far as a spring can be pressed, m.</param>
        public void Move(float bodySpeed, float bodyLeanSpeed, float most, float dt)
        {
            Pressing = Speed - bodySpeed;
            Leaning = LeanSpeed - bodyLeanSpeed;
            Compression += Pressing * dt;
            Lean += Leaning * dt;
            StopLeft = StopRight = StopLean = 0f;
            // One stop moves the beam at the others too, so they are asked again.
            for (int n = 0; n < 4 && !LiesOnBoth(most, dt); n++)
            {
                float left = Stop(-AxleBeam.HalfSprings, most, dt), right = Stop(AxleBeam.HalfSprings, most, dt), lean = 0f;
                if (MathF.Abs(Lean) > AxleBeam.MostLean)
                {
                    float outward = MathF.Sign(Lean);
                    Lean = outward * AxleBeam.MostLean;
                    if (Leaning * outward > 0f)
                    {
                        lean = -AxleBeam.Inertia * Leaning / dt;
                        Leaning = 0f;
                    }
                    StopLean += lean;
                }
                StopLeft += left;
                StopRight += right;
                if (left == 0f && right == 0f && lean == 0f) break;
            }
            Speed = bodySpeed + Pressing;
            LeanSpeed = bodyLeanSpeed + Leaning;
        }

        /// <summary>
        /// Over the same end on both sides, as an axle that hangs: both stops at once. One after the other each would lift the other side off again, and the
        /// axle would hang askew by some millimetres.
        /// </summary>
        private bool LiesOnBoth(float most, float dt)
        {
            float left = At(-AxleBeam.HalfSprings), right = At(AxleBeam.HalfSprings), end = left < 0f && right < 0f ? 0f : left > most && right > most ? most : -1f;
            if (end < 0f) return false;
            float push = -0.5f * AxleBeam.Mass * Pressing / dt, turn = -0.5f * AxleBeam.Inertia * Leaning / (AxleBeam.HalfSprings * dt);
            float outward = end == 0f ? 1f : -1f;
            if ((push - turn) * outward < 0f || (push + turn) * outward < 0f) return false; // one side comes off again
            StopLeft += push - turn;
            StopRight += push + turn;
            (Compression, Lean, Pressing, Leaning) = (end, 0f, 0f, 0f);
            return true;
        }

        private float Stop(float side, float most, float dt)
        {
            float at = At(side), over = at - Mathx.Clamp(at, 0f, most);
            if (over == 0f) return 0f;
            // As if a mass of this size were at the spring: a push there moves the beam and turns it.
            float mass = 1f / (1f / AxleBeam.Mass + side * side / AxleBeam.Inertia);
            Compression -= over * mass / AxleBeam.Mass;
            Lean -= over * mass * side / AxleBeam.Inertia;
            float speed = PressingAt(side);
            if (speed * over <= 0f) return 0f;
            float push = -mass * speed;
            Pressing += push / AxleBeam.Mass;
            Leaning += push * side / AxleBeam.Inertia;
            return push / dt;
        }

        /// <summary>
        /// The forces of a step move the axle. All dampers work with the speed after the step: with the one before it, the hardest setup a player can choose
        /// would swing up at 100 steps a second.
        /// </summary>
        /// <param name="ground">What the ground gives along the axis, N, and how it turns the beam, right side up, N m.</param>
        /// <param name="left">What spring and damper take on each side with the speed before the step, N. Comes back as what they took; the body gets that.</param>
        /// <param name="dampLeft"><see cref="SuspensionModel.DamperRate"/> on each side, N s/m.</param>
        /// <param name="bar"><see cref="AxleBeam.Bar"/>, N m/rad, and <paramref name="barDamper"/> its damper, N m s/rad.</param>
        /// <param name="shared">What the bar it shares with another axle takes, N m, <see cref="AxlePair"/>.</param>
        /// <param name="upright">Height of the axis' unit vector: 1 for a level truck.</param>
        /// <returns>What bar and damper took, N m; the body gets it.</returns>
        public float Drive(float ground, float turn, ref float left, ref float right, float dampLeft, float dampRight, float bar, float barDamper, float shared, float upright, float dt)
        {
            const float at = AxleBeam.HalfSprings;
            float body = LeanSpeed - Leaning, twist = bar * Lean + shared, faster = 0f, turning = 0f;
            // A spring does not pull. Where the damper would make it, it takes nothing, and the rest is worked out again.
            bool pullsLeft = left <= 0f, pullsRight = right <= 0f;
            for (int n = 0; n < 3; n++)
            {
                float l = pullsLeft ? 0f : left, r = pullsRight ? 0f : right, dl = pullsLeft ? 0f : dampLeft, dr = pullsRight ? 0f : dampRight;
                // Two equations for how much faster the axle goes and leans after the step.
                float a = AxleBeam.Mass / dt + dl + dr, b = at * (dr - dl), d = AxleBeam.Inertia / dt + barDamper + at * at * (dl + dr);
                float up = ground - l - r - AxleBeam.Mass * Mathx.Gravity * upright, round = turn - at * (r - l) - twist - barDamper * Leaning;
                float whole = a * d - b * b;
                faster = (up * d - round * b) / whole;
                turning = (round * a - up * b) / whole;
                l += dl * (faster - at * turning);
                r += dr * (faster + at * turning);
                if (l >= 0f && r >= 0f)
                {
                    (left, right) = (l, r);
                    break;
                }
                pullsLeft |= l < 0f;
                pullsRight |= r < 0f;
            }
            Speed += faster;
            LeanSpeed += turning;
            return twist + barDamper * (LeanSpeed - body);
        }
    }

    /// <summary>
    /// Finds where an axle stands still. Its energy has one lowest place, so the height is found for a lean, and then the lean, each between two bounds: that
    /// cannot run away, however rough the ground is.
    /// </summary>
    public static class AxleRest
    {
        /// <summary>What the ground does to the axle standing like this: up along the springs, N, and turning its right side up, N m.</summary>
        public delegate (float Up, float Turn) Ground(float compression, float lean);

        /// <param name="most">As far as a spring can be pressed, m.</param>
        /// <param name="weight">Of the axle, along the springs, N.</param>
        /// <param name="other">Where the axle stands that shares its springs, <see cref="AxlePair"/>; null when none does.</param>
        /// <param name="guess">Where it may be, such as where it was before the body moved a little. Only saves time: any guess leads to the same place.</param>
        /// <param name="near">So little may be left over, N and N m.</param>
        public static (float Compression, float Lean) Find(SuspensionConfig c, float sprungMass, float halfTrack, float most, float weight, Ground ground, (float Compression, float Lean)? other = null, (float Compression, float Lean) guess = default, float near = 0.5f)
        {
            float bar = other == null ? AxleBeam.Bar(c, sprungMass, halfTrack) : AxlePair.OwnBar(c, sprungMass, halfTrack), at = guess.Compression;
            float Spring(float side, float compression) => other == null ? SuspensionModel.Force(c, sprungMass, compression, 0f)
                : AxlePair.Spring(c, sprungMass, compression, other.Value.Compression + side * other.Value.Lean, 0f);
            float Turn(float lean)
            {
                float inside = AxleBeam.HalfSprings * MathF.Abs(lean), held = 0f, turn = 0f;
                float Up(float compression)
                {
                    float left = Spring(-AxleBeam.HalfSprings, compression - AxleBeam.HalfSprings * lean), right = Spring(AxleBeam.HalfSprings, compression + AxleBeam.HalfSprings * lean);
                    (float up, float turns) = ground(compression, lean);
                    turn = turns - AxleBeam.HalfSprings * (right - left) - bar * lean - (other == null ? 0f : AxlePair.SharedBar(c, sprungMass, halfTrack, lean, other.Value.Lean));
                    return held = up - left - right - weight;
                }
                at = Falling.Root(Up, inside, most - inside, near, at, 0.002f);
                Up(at);
                // Against a stop, which takes what is left: hanging, the lower side is held up; pushed in, the upper one is held down. Both turn it level.
                if (MathF.Abs(held) > 10f * near) turn -= MathF.Abs(held) * AxleBeam.HalfSprings * MathF.Sign(lean);
                return turn;
            }
            float best = Falling.Root(Turn, -AxleBeam.MostLean, AxleBeam.MostLean, near, guess.Lean, 0.002f);
            Turn(best);
            return (at, best);
        }

        /// <summary>How push and turn answer when the axle goes up and leans, kept from one search to the next: the body moves by millimetres between two, and the ground hardly changes.</summary>
        public struct Answers
        {
            internal bool Known;
            internal float PushUp, PushLean, TurnUp, TurnLean; // for each metre, a lean counted as what it does at the wheel
        }

        private const int Tries = 8;

        /// <summary>
        /// The same place from close by, height and lean at once instead of a whole search for the height at every lean. Only between the stops, where nothing bends suddenly. <see cref="Find"/> cannot run away, this could: it
        /// gives up after a few tries.
        /// </summary>
        /// <param name="near">So little may be left over, N and N m.</param>
        /// <param name="guess">Where to begin. Comes back as the best place it came to.</param>
        /// <returns>Whether it is there; then the ground was asked for this very place last. Otherwise <see cref="Find"/> has to look.</returns>
        public static bool Near(SuspensionConfig c, float sprungMass, float halfTrack, float most, float weight, Ground ground, (float Compression, float Lean)? other, float near, ref (float Compression, float Lean) guess, ref Answers answers)
        {
            float bar = other == null ? AxleBeam.Bar(c, sprungMass, halfTrack) : AxlePair.OwnBar(c, sprungMass, halfTrack);
            float Spring(float side, float compression) => other == null ? SuspensionModel.Force(c, sprungMass, compression, 0f)
                : AxlePair.Spring(c, sprungMass, compression, other.Value.Compression + side * other.Value.Lean, 0f);
            (float, float) Left(float compression, float lean)
            {
                float left = Spring(-AxleBeam.HalfSprings, compression - AxleBeam.HalfSprings * lean), right = Spring(AxleBeam.HalfSprings, compression + AxleBeam.HalfSprings * lean);
                (float up, float turns) = ground(compression, lean);
                return (up - left - right - weight, turns - AxleBeam.HalfSprings * (right - left) - bar * lean - (other == null ? 0f : AxlePair.SharedBar(c, sprungMass, halfTrack, lean, other.Value.Lean)));
            }
            bool Between(float compression, float lean) => MathF.Abs(lean) < AxleBeam.MostLean && compression > AxleBeam.HalfSprings * MathF.Abs(lean) && compression < most - AxleBeam.HalfSprings * MathF.Abs(lean);

            (float at, float leans) = guess;
            if (!Between(at, leans)) return false;
            (float push, float turn) = Left(at, leans);
            float best = MathF.Abs(push) + MathF.Abs(turn);
            for (int n = 1; n < Tries; n++)
            {
                if (MathF.Abs(push) < near && MathF.Abs(turn) < near) { guess = (at, leans); return true; }
                float up, round; // the next step, m and m at the wheel
                if (!answers.Known)
                {
                    const float little = 0.002f;
                    (float a, float b) = Left(at + little, leans);
                    (answers.PushUp, answers.TurnUp) = ((a - push) / little, (b - turn) / little);
                    (a, b) = Left(at, leans + little / halfTrack);
                    (answers.PushLean, answers.TurnLean) = ((a - push) / little, (b - turn) / little);
                    answers.Known = true;
                    n += 2;
                }
                float whole = answers.PushUp * answers.TurnLean - answers.PushLean * answers.TurnUp;
                // Both only fall. Where they seem to rise, what was learned is wrong.
                if (!(answers.PushUp < 0f && answers.TurnLean < 0f && whole > 1e-3f * answers.PushUp * answers.TurnLean)) { answers.Known = false; return false; }
                up = (answers.PushLean * turn - answers.TurnLean * push) / whole;
                round = (answers.TurnUp * push - answers.PushUp * turn) / whole;
                float far = MathF.Max(MathF.Abs(up), MathF.Abs(round));
                if (far > 0.05f) (up, round) = (up * 0.05f / far, round * 0.05f / far);
                (float to, float lean) = (at + up, leans + round / halfTrack);
                if (!Between(to, lean)) return false;
                (float pushes, float turns) = Left(to, lean);
                float length = up * up + round * round;
                if (length > 1e-16f)
                {
                    float push0 = (pushes - push - answers.PushUp * up - answers.PushLean * round) / length, turn0 = (turns - turn - answers.TurnUp * up - answers.TurnLean * round) / length;
                    answers.PushUp += push0 * up;
                    answers.PushLean += push0 * round;
                    answers.TurnUp += turn0 * up;
                    answers.TurnLean += turn0 * round;
                }
                (at, leans, push, turn) = (to, lean, pushes, turns);
                if (MathF.Abs(push) + MathF.Abs(turn) < best) (best, guess) = (MathF.Abs(push) + MathF.Abs(turn), (at, leans));
            }
            if (MathF.Abs(push) < near && MathF.Abs(turn) < near) { guess = (at, leans); return true; }
            answers.Known = false;
            return false;
        }
    }

    /// <summary>Finds where something that only falls gets to nothing.</summary>
    public static class Falling
    {
        /// <param name="near">So close to nothing is good enough.</param>
        /// <param name="guess">Where to begin, and <paramref name="step"/> how far away to look first; then further and further, until the place lies in between.</param>
        /// <returns>The place; the bound itself when it does not lie between the bounds.</returns>
        public static float Root(Func<float, float> falls, float low, float high, float near, float guess, float step)
        {
            float a = Mathx.Clamp(guess, low, high), atA = falls(a);
            if (MathF.Abs(atA) < near) return a;
            bool up = atA > 0f;
            float b = a, atB = atA;
            while (atB > 0f == up)
            {
                (a, atA) = (b, atB);
                if (a == (up ? high : low)) return a;
                b = up ? MathF.Min(high, a + step) : MathF.Max(low, a - step);
                atB = falls(b);
                if (MathF.Abs(atB) < near) return b;
                step *= 4f;
            }
            (float under, float atLow, float over, float atHigh) = up ? (a, atA, b, atB) : (b, atB, a, atA);
            // Regula falsi, with the side that stays halved, so that it does not creep.
            int kept = 0;
            for (int n = 0; n < 40; n++)
            {
                float next = (under * atHigh - over * atLow) / (atHigh - atLow), at = falls(next);
                if (MathF.Abs(at) < near || over - under < 1e-6f) return next;
                if (at > 0f) { (under, atLow) = (next, at); if (kept == 1) atHigh *= 0.5f; kept = 1; }
                else { (over, atHigh) = (next, at); if (kept == -1) atLow *= 0.5f; kept = -1; }
            }
            return 0.5f * (under + over);
        }
    }
}
