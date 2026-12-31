using System;

namespace Offroad.Core
{
    /// <summary>
    /// A load that is held on the bed by friction and lashings, and slides when both together are not enough. It moves as one piece along
    /// and across the bed until it meets a side. What it feels comes in as pushes in g, as in <see cref="CargoState"/>, and lashed it holds
    /// exactly as much as that one allows. Sliding wears the lashings loose; then friction alone holds it. docs/plans/loose-cargo.md.
    /// </summary>
    public class LooseLoad
    {
        /// <summary>Friction of timber on a dry painted steel or wooden bed, lying still and sliding.</summary>
        public const float Grip = 0.45f, Slide = 0.32f;
        private const float LooseAfter = 0.30f; // m of sliding until the lashings hold nothing. Judged.
        private const float MostStep = 0.1f;    // s

        /// <summary>How far it can go to the front, to the rear and to each side, m.</summary>
        public readonly float Front, Rear, Side;

        /// <summary>How far it has gone from where it was loaded, m: to the right and to the front, and how fast.</summary>
        public float X { get; private set; }
        public float Z { get; private set; }
        public float SpeedX { get; private set; }
        public float SpeedZ { get; private set; }
        /// <summary>1 tight, 0 loose.</summary>
        public float Lashing { get; private set; }
        /// <summary>How much of what holds it is used, 1 when it begins to slide.</summary>
        public float Strain { get; private set; }
        public bool Sliding => SpeedX != 0f || SpeedZ != 0f;
        /// <summary>How hard it met a side of the bed in the last step, m/s.</summary>
        public float Knock { get; private set; }

        public LooseLoad(float front, float rear, float side, float lashing = 1f)
        {
            Front = Room(front);
            Rear = Room(rear);
            Side = Room(side);
            Lashing = Part(lashing);
        }

        /// <summary>For a saved one: where it lay.</summary>
        public void Restore(float x, float z, float lashing)
        {
            X = float.IsNaN(x) ? 0f : Math.Clamp(x, -Side, Side);
            Z = float.IsNaN(z) ? 0f : Math.Clamp(z, -Rear, Front);
            Lashing = Part(lashing);
            Stop();
        }

        /// <summary>The truck was set down somewhere else: it lies still where it is.</summary>
        public void Stop() => SpeedX = SpeedZ = Knock = 0f;

        /// <param name="forward">What the load feels, in g: pushed to the front, to the right and onto the bed.</param>
        /// <returns>How it speeds up against the truck, m/s², to the right and to the front. Its weight times this pushes the truck the other way.</returns>
        public (float X, float Z) Step(float forward, float side, float down, float dt)
        {
            Knock = 0f;
            if (!(dt > 0f && dt <= MostStep) || !Real(forward) || !Real(side) || !Real(down)) return (0f, 0f);
            float pressed = MathF.Max(0f, down), wasX = SpeedX, wasZ = SpeedZ;

            // Against a side of the bed it cannot be pushed further.
            if (!Sliding)
            {
                float f = Blocked(Z, forward, -Rear, Front) ? 0f : forward, s = Blocked(X, side, -Side, Side) ? 0f : side;
                float along = f / Holds(Grip * pressed, f, true), across = s / Holds(Grip * pressed, s, false);
                Strain = MathF.Sqrt(along * along + across * across);
                if (Strain <= 1f) return (0f, 0f);
                (forward, side) = (f, s);
            }
            else Strain = 1f;

            // Friction and what is left of the lashings push against the way it goes, or would go.
            (float dx, float dz) = Sliding ? Direction(SpeedX, SpeedZ) : Direction(side, forward);
            float back = MathF.Abs(dz) * (Holds(Slide * pressed, dz, true) - Tiny) + MathF.Abs(dx) * (Holds(Slide * pressed, dx, false) - Tiny);
            float slowing = back * Mathx.Gravity * dt, vx = SpeedX + side * Mathx.Gravity * dt, vz = SpeedZ + forward * Mathx.Gravity * dt, v = MathF.Sqrt(vx * vx + vz * vz);
            float left = v > slowing ? (v - slowing) / v : 0f; // it can stop it, never turn it round
            SpeedX = vx * left;
            SpeedZ = vz * left;

            float x = X + SpeedX * dt, z = Z + SpeedZ * dt;
            Lashing = MathF.Max(0f, Lashing - MathF.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z)) / LooseAfter);
            (X, SpeedX) = Meet(x, SpeedX, -Side, Side);
            (Z, SpeedZ) = Meet(z, SpeedZ, -Rear, Front);
            return ((SpeedX - wasX) / dt, (SpeedZ - wasZ) / dt);
        }

        private const float Tiny = 1e-4f; // never divide by nothing, when it is thrown up from the bed and nothing lashes it

        /// <summary>What it takes to move it that way, g: the friction, and lashings that make it up to what <see cref="CargoState"/> allows.</summary>
        private float Holds(float friction, float way, bool lengthwise)
        {
            float allowed = lengthwise && way > 0f ? CargoState.Front : CargoState.SideRear;
            return friction + Lashing * (allowed - Grip) + Tiny;
        }

        private (float, float) Meet(float at, float speed, float least, float most)
        {
            float stays = Math.Clamp(at, least, most);
            if (stays == at) return (at, speed);
            Knock = MathF.Max(Knock, MathF.Abs(speed));
            return (stays, 0f);
        }

        private static (float, float) Direction(float x, float z)
        {
            float length = MathF.Sqrt(x * x + z * z);
            return length > 0f ? (x / length, z / length) : (0f, 0f);
        }

        private static bool Blocked(float at, float push, float least, float most) => push > 0f ? at >= most : at <= least;
        private static float Room(float v) => v > 0f && v < 20f ? v : 0f; // also when it is not a number
        private static float Part(float v) => v >= 0f ? MathF.Min(v, 1f) : 0f;
        private static bool Real(float v) => MathF.Abs(v) < 1000f;
    }
}
