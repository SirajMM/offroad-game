using System;

namespace Offroad.Core
{
    [Serializable]
    public class TyreConfig
    {
        /// <summary>m.</summary>
        public float Radius;
        /// <summary>Bar. Less spreads the load: it sinks less and holds better on soft ground, but rolls harder on a road.</summary>
        public float Pressure;
        public const float RoadPressure = 3.2f, LowestPressure = 1f;
        /// <summary>0 at road pressure, 1 at the lowest.</summary>
        public float Softness => Mathx.Clamp01((RoadPressure - Pressure) / (RoadPressure - LowestPressure));
        /// <summary>m.</summary>
        public float Width;
        /// <summary>Spin inertia of wheel, tyre and hub, kg m².</summary>
        public float Inertia;
        /// <summary>Tread stiffness along the ground, N/m.</summary>
        public float Stiffness;
        /// <summary>Tread damping, N s/m. Fades out as the wheel rolls faster.</summary>
        public float Damping;
        /// <summary>Distance the tyre rolls while its force builds up, m.</summary>
        public float RelaxationLength;
        /// <summary>Slip speed over which grip falls from peak to sliding, m/s.</summary>
        public float SlideSpeed;
        /// <summary>Push-back from soft ground, as a share of load, per (sink / radius).</summary>
        public float SinkResistance;
        /// <summary>Share of the push-back that goes away when rolling in a rut that is already there.</summary>
        public float RutRelief;
        /// <summary>How fast a spinning wheel digs into soft ground, m/s.</summary>
        public float DigRate;

        // Properties, not fields, on purpose: Unity does not keep them, so they are 0 in every truck. They become fields, and get their place
        // in the asset, when the owner agrees to them: docs/plans/tyres.md.
        /// <summary>
        /// How much grip per kilo a heavily loaded wheel loses on hard ground: grip goes with (load / <see cref="ReferenceLoad"/>) to the
        /// power of minus this. 0 is no loss. Truck tyres on dry concrete: 0.179, docs/reference-data.md.
        /// </summary>
        public float LoadLoss { get; set; }
        /// <summary>Load at which the grip in the list of grounds counts, N. Only used with <see cref="LoadLoss"/>.</summary>
        public float ReferenceLoad { get; set; }
        /// <summary>What a tyre without its air loses by being kneaded, as a share of the load, besides rolling resistance. Only for a damaged one, <see cref="DamageModel"/>.</summary>
        public float Kneading { get; set; }

        public TyreConfig Copy() => (TyreConfig)MemberwiseClone();
    }

    /// <summary>Everything about one wheel. Index is axle * 2 + side (0 left, 1 right).</summary>
    public class Wheel
    {
        // Set by the vehicle before each step.
        public bool Grounded;
        public float Load;       // N, along the ground normal
        public float VelLong;    // m/s, contact point along the wheel heading
        public float VelLat;     // m/s, contact point to the wheel's right
        public Surface Surface;
        /// <summary>How deep the ground just ahead is already pressed, m.</summary>
        public float RutAhead;
        /// <summary>The measured soil it stands in. Null, as in every game today: depth and bank follow the shares in <see cref="TyreConfig"/>.</summary>
        public SoilBed Soil;
        /// <summary>A tyre of its own, damaged, or null, as in every game today: the one of the truck. Radius and inertia are the same either way.</summary>
        public TyreConfig Own;

        // State.
        public float AngularSpeed; // rad/s, positive rolls forward
        public float Sink;         // m
        internal float DeflectLong;
        internal float DeflectLat;
        internal float DeflectGround;

        /// <summary>
        /// How far tread and ground are stretched, m: along the wheel, sideways, and in the bank of soft ground. On uneven ground the
        /// wheels of a standing truck push against each other, so this cannot be worked out from its weight.
        /// </summary>
        public (float Long, float Lat, float Ground) Stretch
        {
            get => (DeflectLong, DeflectLat, DeflectGround);
            set => (DeflectLong, DeflectLat, DeflectGround) = value;
        }

        // Results, averaged over the step.
        public float ForceLong;    // N, on the truck
        public float ForceLat;     // N, on the truck
        public float SlipSpeed;    // m/s

        // Per-substep force.
        internal float StepLong;
        internal float StepLat;
        /// <summary>Push of the soft ground on the truck in the last substep, N.</summary>
        public float PushBack => StepGround;
        internal float StepGround;

        public void Reset()
        {
            AngularSpeed = Sink = DeflectLong = DeflectLat = DeflectGround = 0f;
            ForceLong = ForceLat = SlipSpeed = StepLong = StepLat = StepGround = 0f;
        }
    }

    /// <summary>
    /// Tread modelled as a spring that stretches as the contact patch slips and relaxes as the wheel
    /// rolls. Unlike a slip-ratio formula it works at zero speed, so a parked truck stays put on a hill.
    /// </summary>
    public static class TyreModel
    {
        /// <summary>Loads for which the loss of grip is believed, as a share of the reference load. Outside of them it stays as at the limit.</summary>
        public const float LeastLoad = 0.5f, MostLoad = 4f;

        // What the trial of it uses, docs/plans/tyres.md. The loss is from a published curve through measurements of truck tyres on dry concrete.
        // The load is that on a wheel of the loaded truck, 12.4 t on six: with it our stops and climbs were compared with published ones.
        public const float PublishedLoss = 0.179f, ComparedLoad = 12400f * Mathx.Gravity / 6f;

        /// <summary>A wheel sinks deeper with its load up to this many times the usual one.</summary>
        private const float HeaviestSink = 1.6f;

        /// <summary>
        /// What the load does to the grip of a wheel: 1 at the reference load, less above. A power of the load, because the force still
        /// grows with every newton of load then, as it does in measurements; a straight line would let it fall again. Soft ground is left
        /// out: there the soil gives way, not the rubber, and a heavy wheel already pays by sinking deeper.
        /// </summary>
        public static float LoadFactor(TyreConfig c, Wheel w)
        {
            if (!(c.LoadLoss > 0f) || w.Surface.SinkDepth > 0f) return 1f; // times 1 changes no bit
            return MathF.Pow(Mathx.Clamp(w.Load / c.ReferenceLoad, LeastLoad, MostLoad), -c.LoadLoss);
        }

        /// <summary>Most grip here before it slides.</summary>
        private static float Peak(TyreConfig c, Wheel w)
        {
            float held = w.Soil != null ? w.Soil.Grip(w.Load, w.Sink, MostSink(c, w.Surface)) : 0f;
            if (held > 0f) return held;
            return w.Surface.Grip * (w.Surface.SinkDepth > 0f ? 1f + 0.12f * c.Softness : 1f);
        }

        /// <summary>Grip at this slip speed, m/s, as <see cref="Step"/> has it: for <see cref="BendingTyre"/>.</summary>
        internal static float Holds(TyreConfig c, Wheel w, float slip) => Peak(c, w) * Mathx.Lerp(w.Surface.SlideRatio, 1f, MathF.Exp(-slip / c.SlideSpeed)) * LoadFactor(c, w);

        public static void Step(TyreConfig c, Wheel w, float dt)
        {
            if (!w.Grounded || w.Load <= 0f)
            {
                w.DeflectLong = w.DeflectLat = w.DeflectGround = 0f;
                w.StepLong = w.StepLat = w.StepGround = w.SlipSpeed = 0f;
                return;
            }

            float slipLong = w.AngularSpeed * c.Radius - w.VelLong;
            float slipLat = -w.VelLat;
            float rollSpeed = MathF.Abs(w.AngularSpeed * c.Radius);
            float relax = 1f + rollSpeed * dt / c.RelaxationLength;

            w.DeflectLong = (w.DeflectLong + slipLong * dt) / relax;
            w.DeflectLat = (w.DeflectLat + slipLat * dt) / relax;

            float damping = c.Damping / (1f + rollSpeed);
            float fx = c.Stiffness * w.DeflectLong + damping * slipLong;
            float fy = c.Stiffness * w.DeflectLat + damping * slipLat;

            float slip = MathF.Sqrt(slipLong * slipLong + slipLat * slipLat);
            float mu = Peak(c, w) * Mathx.Lerp(w.Surface.SlideRatio, 1f, MathF.Exp(-slip / c.SlideSpeed)) * LoadFactor(c, w);
            float limit = mu * w.Load;
            float force = MathF.Sqrt(fx * fx + fy * fy);
            if (force > limit)
            {
                float scale = limit / force;
                fx *= scale;
                fy *= scale;
                w.DeflectLong = fx / c.Stiffness;
                w.DeflectLat = fy / c.Stiffness;
            }

            w.StepLong = fx;
            w.StepLat = fy;
            w.SlipSpeed = slip;
            w.StepGround = GroundPush(c, w, dt);
        }

        /// <summary>
        /// The bank of soft ground a sunken wheel must push through. It acts on the truck, not on the wheel's
        /// spin, so more engine power does not beat it; only grip does. Works at zero speed like the tread.
        /// </summary>
        internal static float GroundPush(TyreConfig c, Wheel w, float dt)
        {
            float bank = w.Sink - c.RutRelief * MathF.Min(w.RutAhead, w.Sink);
            float limit = w.Soil != null ? w.Soil.Bank(w.Load, w.Sink, w.RutAhead) : c.SinkResistance * bank / c.Radius * w.Load;
            w.DeflectGround -= w.VelLong * dt;
            float force = c.Stiffness * w.DeflectGround - c.Damping * w.VelLong;
            if (MathF.Abs(force) <= limit) return force;
            force = MathF.Sign(force) * limit;
            w.DeflectGround = force / c.Stiffness;
            return force;
        }

        /// <summary>Rolling resistance torque, N m, always against the spin.</summary>
        public static float RollingTorque(TyreConfig c, Wheel w)
        {
            if (!w.Grounded) return 0f;
            float flex = w.Surface.SinkDepth > 0f ? 0f : 0.012f * c.Softness; // the tyre itself bending
            return (w.Surface.RollingResistance + flex + c.Kneading) * w.Load * c.Radius;
        }

        /// <summary>Stretches the tread of a standing wheel as far as it is when it gives this force, N. Beyond its grip it slips as always.</summary>
        public static void Hold(TyreConfig c, Wheel w, float forceLong, float forceLat)
        {
            w.DeflectLong = forceLong / c.Stiffness;
            w.DeflectLat = forceLat / c.Stiffness;
        }

        /// <summary>What a standing wheel gives the truck with its tyres stretched as they are, N, along the wheel and to its right.</summary>
        public static (float Long, float Lat) Standing(TyreConfig c, Wheel w)
        {
            float fx = c.Stiffness * w.DeflectLong, fy = c.Stiffness * w.DeflectLat;
            float limit = Peak(c, w) * LoadFactor(c, w) * w.Load;
            float force = MathF.Sqrt(fx * fx + fy * fy);
            if (force > limit) { fx *= limit / force; fy *= limit / force; }
            float bank = w.Soil != null ? w.Soil.Bank(w.Load, w.Sink, w.RutAhead) : c.SinkResistance * (w.Sink - c.RutRelief * MathF.Min(w.RutAhead, w.Sink)) / c.Radius * w.Load;
            return (fx + Mathx.Clamp(c.Stiffness * w.DeflectGround, -bank, bank), fy);
        }

        /// <summary>The deepest a wheel can be in this ground, m; the limit <see cref="StepSink"/> keeps.</summary>
        public static float MostSink(TyreConfig c, Surface ground) => MathF.Min(ground.SinkDepth * (1f - 0.35f * c.Softness) * 2.5f, 0.8f * c.Radius);

        /// <summary>
        /// Out of deep ground onto ground that lets it in less, for tyres that give way: it climbs out while it rolls, as it always did onto hard ground, within about the length of its radius. For today's
        /// wheels the limit of the new ground counts at once: from one step to the next the ground stands 20 cm higher under the wheel.
        /// </summary>
        public static void StepSinkClimbing(TyreConfig c, Wheel w, float referenceLoad, float dt)
        {
            float was = w.Sink;
            StepSink(c, w, referenceLoad, dt);
            if (!w.Grounded || w.Surface.SinkDepth <= 0f) return;
            float most = MostSink(c, w.Surface);
            if (was > most) w.Sink = MathF.Max(w.Sink, was + (most - was) * Mathx.Clamp01(MathF.Abs(w.VelLong) / c.Radius * dt));
        }

        /// <summary>Sinks a wheel into soft ground: by load, deeper while it spins, less on fresh ground.</summary>
        public static void StepSink(TyreConfig c, Wheel w, float referenceLoad, float dt)
        {
            if (!w.Grounded)
            {
                w.Sink = Mathx.MoveTowards(w.Sink, 0f, 2f * dt);
                return;
            }

            float depth = w.Surface.SinkDepth * (1f - 0.35f * c.Softness);
            float target = depth * Mathx.Clamp(w.Load / referenceLoad, 0f, 1.6f);
            float max = MathF.Min(MathF.Max(depth * 2.5f, target), 0.8f * c.Radius);
            target = MathF.Max(target, MathF.Min(w.RutAhead, max)); // an existing rut leads the wheel down
            if (w.Soil != null) target = MathF.Min(w.Soil.Sink(w.Load, w.RutAhead), max); // the soft layer ends there, whatever the load
            float freshGround = MathF.Abs(w.VelLong) / c.Radius;
            float settle = w.Sink < target || depth <= 0f ? 1.5f : 0f;
            w.Sink += (target - w.Sink) * Mathx.Clamp01((freshGround + settle) * dt);
            if (depth > 0f)
                w.Sink += c.DigRate * Mathx.Clamp01(w.SlipSpeed / 4f) * dt;

            if (depth > 0f) w.Sink = Mathx.Clamp(w.Sink, 0f, max);
        }

        /// <summary>
        /// The same with a spring above that answers at once. A wheel that sinks lets its damper out and is pressed less, so it sinks less: both are worked out
        /// together here. In the way above, which the truck uses, the sinking hears of the damper one step late and overshoots. Where speed, soft ground and
        /// damper together are too much, the wheel then presses hard and lightly in turn with every step: docs/results/2026-12-30-computer-trailer-trembling.md.
        /// Not for measured soils yet. It is a method of its own because the other one has to keep every bit: a line more in it, and Unity's compiler rounds
        /// in other places.
        /// </summary>
        /// <param name="still">What would press on the wheel if it sank no further in this step, N.</param>
        /// <param name="answer">What the spring takes off that for each metre it does sink within this step, N/m, <see cref="SuspensionModel.Answer"/>.</param>
        public static void StepSink(TyreConfig c, Wheel w, float referenceLoad, float dt, float still, float answer)
        {
            float depth = w.Surface.SinkDepth * (1f - 0.35f * c.Softness);
            if (!w.Grounded || depth <= 0f || answer <= 0f || w.Soil != null)
            {
                StepSink(c, w, referenceLoad, dt);
                return;
            }

            float target = depth * Mathx.Clamp(still / referenceLoad, 0f, HeaviestSink), max = MathF.Min(MathF.Max(depth * 2.5f, target), 0.8f * c.Radius), rut = MathF.Min(w.RutAhead, max);
            float share = Mathx.Clamp01((MathF.Abs(w.VelLong) / c.Radius + (w.Sink < MathF.Max(target, rut) ? 1.5f : 0f)) * dt);
            // By the load that is left once it has sunk, but no less than a rut leads it down and no more than the most a load does.
            float given = depth / referenceLoad, both = (given * still - w.Sink) * share / (1f + share * given * answer);
            w.Sink += MathF.Max((rut - w.Sink) * share, MathF.Min((HeaviestSink * depth - w.Sink) * share, both));
            w.Sink = Mathx.Clamp(w.Sink + c.DigRate * Mathx.Clamp01(w.SlipSpeed / 4f) * dt, 0f, max);
        }
    }
}
