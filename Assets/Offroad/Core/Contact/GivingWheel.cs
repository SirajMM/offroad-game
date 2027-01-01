using System;

namespace Offroad.Core
{
    /// <summary>What a tyre and a wheel of their own weight need. docs/plans/tyre-contact.md says where the values come from.</summary>
    public class TyreGive
    {
        /// <summary>How far the usual load presses the tyre in on level ground at road pressure, m: that load on 600 kN/m, continued from a source.</summary>
        public const float AtLoad = 0.034f;
        // Stiffness up and down is close to a straight line over the pressure: 706, 1139 and 1506 kN/m at 4.3, 8.5 and 12.8 bar for a 315/80 R22.5,
        // docs/plans/tyres.md. What is left at 0 bar is the body of the tyre. Only the shares are used; ours is another tyre.
        private const float Body = 314f, EachBar = 94f; // kN/m
        /// <summary>The load that presses it in by <see cref="AtLoad"/>, N.</summary>
        public const float UsualLoad = 600000f * AtLoad;
        // Of the straight line that a round wheel pressed in as far cuts out of the ground, how much touches; and of width times length, how much is rubber on the ground. From four printed footprints.
        private const float LengthShare = 0.66f, Filled = 0.886f;
        // The area goes with the load to the power of this, and with how far less air lets the tyre in to the power of that. Fitted to 172 printed footprints of five truck tyres, 2.2 to 10 bar:
        // docs/plans/bending-tyres.md. Below that it is carried on, not measured.
        private const float WithLoad = 0.75f, WithAir = 2f / 3f;
        /// <summary>N s/m, up and down. Judgement.</summary>
        public const float Damping = 3000f;
        /// <summary>Side of the tyre against a wall, N/m and N s/m. Judgement.</summary>
        public const float SideStiffness = 300000f, SideDamping = 5000f;
        /// <summary>Wheel with its share of the axle, kg. Judgement.</summary>
        public const float WheelMass = 400f;

        /// <summary>The same with the pressure the tyre has: with less air it goes in further, m.</summary>
        public static float Flattening(float pressure) => AtLoad * (Body + EachBar * TyreConfig.RoadPressure) / (Body + EachBar * pressure);

        /// <summary>Stiffness of a bit of tread, N/m³, so that the usual load, kg, presses the tyre in by <see cref="Flattening"/> on level ground.</summary>
        public static float TreadRate(TyreConfig c, float usualLoad)
        {
            float into = Flattening(c.Pressure);
            return usualLoad * Mathx.Gravity / (c.Width * 4f / 3f * into * MathF.Sqrt(2f * c.Radius * into));
        }

        /// <summary>What touches hard ground under this load, N, in m². Less air gives more, but far less so than load over pressure would say.</summary>
        public static float Footprint(TyreConfig c, float load) => UsualArea(c) * MathF.Pow(load / UsualLoad, WithLoad);

        /// <summary>
        /// How much of the tyre lies flat on ground that gives back this much and no more, kPa, in m²: as much as it takes until the tyre pushes no harder than the ground. A tyre that pushes harder than
        /// that under its usual load stays nearly round in soft ground, whatever its pressure.
        /// </summary>
        public static float FlatOn(TyreConfig c, float ground)
        {
            // Footprint(load) = load / ground, solved for the load.
            float share = ground * 1000f * UsualArea(c) / UsualLoad;
            return share > 0f ? UsualArea(c) * MathF.Pow(share, WithLoad / (1f - WithLoad)) : 0f;
        }

        private static float UsualArea(TyreConfig c)
            => Filled * LengthShare * c.Width * 2f * MathF.Sqrt(2f * c.Radius * AtLoad - AtLoad * AtLoad) * MathF.Pow(Flattening(c.Pressure) / AtLoad, WithAir);

        /// <summary>
        /// The body in the game weighs as much as the whole truck, because it carries the wheels along and to the side. Up and down they move by themselves. So what
        /// comes to the body through springs and stops counts that much more, and it moves as the body without its wheels would.
        /// </summary>
        /// <param name="mass">The whole truck, kg.</param>
        public static float WithoutWheels(float mass, int wheels) => mass / (mass - wheels * WheelMass);

        /// <summary>
        /// A wheel keeps its speed along the springs as one number. When truck or trailer nods or leans, the springs point another way and another share of the wheel's whole speed lies along them. This is how much more, m/s, in the
        /// step that has just gone by. It remembers nothing: whoever was just put down and stands still gets nothing, wherever it came from.
        /// </summary>
        /// <param name="speed">The whole speed of truck or trailer where the wheel is, m/s.</param>
        /// <param name="spin">How it turns, rad/s, and <paramref name="up"/> where its springs point now, both in the same axes as the speed.</param>
        public static float Turned(Point3 speed, Point3 spin, Point3 up, float dt)
        {
            // Halfway through the step: with where they point at its end, a fall at 30 m/s while nodding with 0.3 rad/s would gain 1 cm/s in each second.
            float h = 0.5f * dt;
            float x = up.X - h * (spin.Y * up.Z - spin.Z * up.Y), y = up.Y - h * (spin.Z * up.X - spin.X * up.Z), z = up.Z - h * (spin.X * up.Y - spin.Y * up.X);
            return dt * (speed.X * (spin.Y * z - spin.Z * y) + speed.Y * (spin.Z * x - spin.X * z) + speed.Z * (spin.X * y - spin.Y * x));
        }

        /// <summary>What the ground gives upwards, N. The tyre cannot stick to it.</summary>
        /// <param name="closing">How fast tyre and ground come together, m/s.</param>
        public static float Push(float treadRate, float volume, float closing) => volume > 0f ? MathF.Max(0f, treadRate * volume + Damping * closing) : 0f;

        /// <summary>What a wall beside the tyre gives, N, away from it.</summary>
        /// <param name="into">How far the wall stands inside the tyre, m, and how fast that grows, m/s.</param>
        public static float Side(float into, float speed) => into > 0f ? MathF.Max(0f, SideStiffness * into + SideDamping * speed) : 0f;
    }

    /// <summary>
    /// One wheel as a mass between spring and tyre. It moves along the axis of the spring only. Its order in a step: <see cref="Turn"/>, <see cref="Move"/>, then ask the ground
    /// and work out all forces, then <see cref="Drive"/>.
    /// </summary>
    public class GivingWheel
    {
        /// <summary>How far it is pushed up from hanging free, m.</summary>
        public float Compression { get; private set; }
        /// <summary>Its own speed along the axis, m/s, seen from the ground.</summary>
        public float Speed { get; private set; }
        /// <summary>Speed against the body, m/s; positive presses the spring.</summary>
        public float Pressing { get; private set; }

        /// <summary>Puts it somewhere, moving with the body.</summary>
        public void Place(float compression, float bodySpeed)
        {
            Compression = compression;
            Speed = bodySpeed;
            Pressing = 0f;
        }

        /// <summary>The springs point another way than a step ago; by how much faster that makes it along them, m/s, says <see cref="TyreGive.Turned"/>.</summary>
        public void Turn(float faster) => Speed += faster;

        /// <summary>Goes on by one step, after the body did.</summary>
        /// <param name="bodySpeed">Speed of the body along the axis, above the wheel, m/s.</param>
        /// <param name="most">As far as it can go up, m.</param>
        /// <returns>What the end of the travel did to the wheel, N, up. The body takes the opposite.</returns>
        public float Move(float bodySpeed, float most, float dt)
        {
            float next = Compression + (Speed - bodySpeed) * dt, stop = 0f;
            Compression = Mathx.Clamp(next, 0f, most);
            if (Compression != next)
            {
                stop = TyreGive.WheelMass * (bodySpeed - Speed) / dt;
                Speed = bodySpeed;
            }
            Pressing = Speed - bodySpeed;
            return stop;
        }

        /// <summary>
        /// The forces of a step move the wheel. The damper works with the speed after the step, as in <see cref="SolidAxle.Drive"/>: with the one before it, the hardest setup a player
        /// can choose makes a wheel under an empty truck swing up at 100 steps a second.
        /// </summary>
        /// <param name="ground">What the ground gives along the axis, N.</param>
        /// <param name="spring">What spring, damper and bar take with the speed before the step, N. Comes back as what they took; the body gets that.</param>
        /// <param name="damper"><see cref="SuspensionModel.DamperRate"/>, N s/m.</param>
        /// <param name="upright">Height of the axis' unit vector: 1 for a level truck.</param>
        public void Drive(float ground, ref float spring, float damper, float upright, float dt)
        {
            float alone = ground - TyreGive.WheelMass * Mathx.Gravity * upright; // without a spring
            float faster = spring > 0f ? (alone - spring) / (TyreGive.WheelMass / dt + damper) : 0f, took = spring > 0f ? spring + damper * faster : 0f;
            // A spring does not pull.
            if (took <= 0f) (took, faster) = (0f, alone * dt / TyreGive.WheelMass);
            Speed += faster;
            spring = took;
        }
    }
}
