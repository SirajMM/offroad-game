using System;

namespace Offroad.Core
{
    [Serializable]
    public class SuspensionConfig
    {
        /// <summary>Full wheel travel, m.</summary>
        public float Travel = 0.45f;
        /// <summary>Bounce frequency, Hz. Lower is softer.</summary>
        public float Frequency = 1.6f;
        /// <summary>Damping ratio while the wheel moves up.</summary>
        public float BumpDamping = 0.30f;
        /// <summary>Damping ratio while the wheel moves down.</summary>
        public float ReboundDamping = 0.45f;
        /// <summary>Anti-roll stiffness as a share of the spring. Low values flex more off-road.</summary>
        public float AntiRoll = 0.25f;
        /// <summary>Share of the travel, at the top, where the bump stop works.</summary>
        public float BumpStopZone = 0.20f;

        public SuspensionConfig Copy() => (SuspensionConfig)MemberwiseClone();
    }

    /// <summary>How far a player can turn each setting. Tyre pressure has its limits in <see cref="TyreConfig"/>.</summary>
    public static class SetupLimits
    {
        public const float LeastTravel = 0.30f, MostTravel = 0.60f;       // m
        public const float LeastFrequency = 1.0f, MostFrequency = 2.4f;   // Hz
        public const float LeastDamping = 0.10f, MostBump = 0.80f, MostRebound = 0.90f; // damping ratio
        public const float MostAntiRoll = 1f;                             // share of the spring
    }

    /// <summary>Ready-made suspension and tyre settings.</summary>
    public class SuspensionPreset
    {
        public readonly string Name;
        public readonly SuspensionConfig Suspension;
        public readonly float Pressure;

        private SuspensionPreset(string name, float travel, float frequency, float bump, float rebound, float antiRoll, float pressure)
        {
            Name = name;
            Pressure = pressure;
            Suspension = new SuspensionConfig { Travel = travel, Frequency = frequency, BumpDamping = bump, ReboundDamping = rebound, AntiRoll = antiRoll };
        }

        public static readonly SuspensionPreset[] All =
        {
            new SuspensionPreset("Standard", 0.45f, 1.60f, 0.30f, 0.45f, 0.25f, 2.4f),
            new SuspensionPreset("Road", 0.38f, 1.90f, 0.35f, 0.50f, 0.60f, 3.2f),
            new SuspensionPreset("Rocks", 0.55f, 1.35f, 0.35f, 0.45f, 0.08f, 1.4f),
            new SuspensionPreset("Mud", 0.50f, 1.55f, 0.30f, 0.45f, 0.20f, 1.0f),
            new SuspensionPreset("Heavy load", 0.42f, 1.95f, 0.35f, 0.50f, 0.45f, 3.0f),
        };
    }

    public static class SuspensionModel
    {
        private const float MaxDamperSpeed = 3f;

        public static float SpringRate(SuspensionConfig c, float sprungMass)
        {
            float w = 2f * MathF.PI * c.Frequency;
            return w * w * sprungMass;
        }

        /// <summary>Force pushing the truck up, N. Compression is metres from full droop.</summary>
        public static float Force(SuspensionConfig c, float sprungMass, float compression, float speed)
            => compression <= 0f ? 0f : Force(c, sprungMass, compression, speed, compression);

        /// <param name="pressed">How far the spring itself is pressed, m: something else than its axle moved when two axles share it, <see cref="AxlePair"/>.</param>
        public static float Force(SuspensionConfig c, float sprungMass, float compression, float speed, float pressed)
        {
            float k = SpringRate(c, sprungMass);
            float critical = 2f * MathF.Sqrt(k * sprungMass);
            float ratio = speed > 0f ? c.BumpDamping : c.ReboundDamping;
            float force = k * pressed + ratio * critical * Mathx.Clamp(speed, -MaxDamperSpeed, MaxDamperSpeed);

            float zone = c.Travel * c.BumpStopZone;
            float into = compression - (c.Travel - zone);
            if (into > 0f && zone > 0f) force += 2f * k * into * (into / zone);

            return MathF.Max(0f, force); // a wheel cannot pull the truck down
        }

        /// <summary>What the damper gives more for each m/s more, N s/m, as long as the spring presses at all.</summary>
        public static float DamperRate(SuspensionConfig c, float sprungMass, float speed)
            => MathF.Abs(speed) >= MaxDamperSpeed ? 0f : (speed > 0f ? c.BumpDamping : c.ReboundDamping) * 2f * MathF.Sqrt(SpringRate(c, sprungMass) * sprungMass);

        /// <summary>
        /// How much more <see cref="Force"/> gives for each metre the spring is pushed in further within this step, N/m. Nearly all of it is the
        /// damper: a metre more in one step is a hundred metres a second.
        /// </summary>
        public static float Answer(SuspensionConfig c, float sprungMass, float compression, float speed, float dt)
        {
            if (compression <= 0f) return 0f;
            float k = SpringRate(c, sprungMass), zone = c.Travel * c.BumpStopZone, into = compression - (c.Travel - zone);
            float answer = k + (speed > 0f ? c.BumpDamping : c.ReboundDamping) * 2f * MathF.Sqrt(k * sprungMass) / dt;
            return into > 0f && zone > 0f ? answer + 4f * k * into / zone : answer;
        }

        /// <summary>Force to add on the left wheel and take from the right one, N.</summary>
        public static float AntiRollForce(SuspensionConfig c, float sprungMass, float left, float right)
            => SpringRate(c, sprungMass) * c.AntiRoll * (left - right);
    }

    public static class Steering
    {
        /// <summary>
        /// Ackermann angle for one wheel, degrees. <paramref name="wheelbase"/> is the distance from the
        /// steered axle to the turning centre line (negative for rear-steer axles), <paramref name="side"/>
        /// the wheel's sideways offset, positive to the right.
        /// </summary>
        public static float WheelAngle(float centreAngleDeg, float wheelbase, float side)
        {
            if (MathF.Abs(centreAngleDeg) < 0.01f || MathF.Abs(wheelbase) < 0.01f) return centreAngleDeg;
            float tan = MathF.Tan(centreAngleDeg * MathF.PI / 180f);
            float turnRadius = MathF.Abs(wheelbase) / tan; // positive: centre is on the right
            return MathF.Atan(MathF.Abs(wheelbase) / (turnRadius - side)) * 180f / MathF.PI;
        }

        public static float MaxAngle(float lowSpeedDeg, float highSpeedDeg, float speed, float fadeSpeed)
            => Mathx.Lerp(lowSpeedDeg, highSpeedDeg, MathF.Abs(speed) / fadeSpeed);
    }
}
