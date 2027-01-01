using System;

namespace Offroad.Core
{
    /// <summary>
    /// A tyre that bends to the side and is kneaded as it rolls (A9), on trial: docs/plans/bending-tyres.md. Only together with the tyre that gives way, <see cref="TyreGive"/>. The spring that holds a wheel sideways
    /// has always been that of a whole tyre, tread and side together, so there is no second one behind it: it gets the stiffness that was measured, and the load follows it aside. Methods of its own,
    /// because those in <see cref="TyreModel"/> have to keep every bit.
    /// </summary>
    public static class BendingTyre
    {
        /// <summary>
        /// N/m, and at how much air, bar. Measured: a standing 16.00 R20 off-road tyre pulled aside, tread and side together. That tyre is larger than ours. At how much load is not said.
        /// </summary>
        public const float MeasuredSide = 223100f, MeasuredAt = 3f;
        /// <summary>What the tyre itself loses at road pressure, as a share of the load: all of the rolling resistance of dry asphalt in the list of grounds. Judgement; the road takes little of it.</summary>
        public const float Loses = 0.008f;

        /// <summary>Stiffness of the whole tyre to the side, N/m. That it goes with the air as the one up and down does is judgement: only one pressure was measured.</summary>
        public static float SideRate(float pressure) => MeasuredSide * TyreGive.Flattening(MeasuredAt) / TyreGive.Flattening(pressure);

        /// <summary>
        /// What less air than on the road adds to rolling resistance, as a share of the load. Measured on two truck tyres: the loss goes with one over the root of the pressure, and its share of the load
        /// stays the same up to four times the load. Below the lowest pressure it stays as there; what a tyre without air loses is <see cref="TyreConfig.Kneading"/>.
        /// </summary>
        public static float Kneaded(float pressure) => Loses * (MathF.Sqrt(TyreConfig.RoadPressure / MathF.Max(pressure, TyreConfig.LowestPressure)) - 1f);

        /// <summary>As <see cref="TyreModel.RollingTorque"/>. In soft ground too the tyre adds nothing, as today: there the ground gives way before it does.</summary>
        public static float RollingTorque(TyreConfig c, Wheel w)
        {
            if (!w.Grounded) return 0f;
            float flex = w.Surface.SinkDepth > 0f ? 0f : Kneaded(c.Pressure);
            return (w.Surface.RollingResistance + flex + c.Kneading) * w.Load * c.Radius;
        }

        /// <summary>
        /// As <see cref="TyreModel.Step"/>, with a stiffness of its own to the side. A softer tyre rolls further until its force is there, so that in a long bend it holds as much at the same slip as before:
        /// that is the tread's doing.
        /// </summary>
        public static void Step(TyreConfig c, Wheel w, float dt)
        {
            if (!w.Grounded || w.Load <= 0f)
            {
                TyreModel.Step(c, w, dt);
                return;
            }

            float side = SideRate(c.Pressure), share = side / c.Stiffness;
            float slipLong = w.AngularSpeed * c.Radius - w.VelLong, slipLat = -w.VelLat, rollSpeed = MathF.Abs(w.AngularSpeed * c.Radius), rolled = rollSpeed * dt / c.RelaxationLength;
            w.DeflectLong = (w.DeflectLong + slipLong * dt) / (1f + rolled);
            w.DeflectLat = (w.DeflectLat + slipLat * dt) / (1f + rolled * share);

            float damping = c.Damping / (1f + rollSpeed), fx = c.Stiffness * w.DeflectLong + damping * slipLong, fy = side * w.DeflectLat + damping * slipLat;
            float slip = MathF.Sqrt(slipLong * slipLong + slipLat * slipLat), limit = TyreModel.Holds(c, w, slip) * w.Load, force = MathF.Sqrt(fx * fx + fy * fy);
            if (force > limit)
            {
                fx *= limit / force;
                fy *= limit / force;
                w.DeflectLong = fx / c.Stiffness;
                w.DeflectLat = fy / side;
            }

            w.StepLong = fx;
            w.StepLat = fy;
            w.SlipSpeed = slip;
            w.StepGround = TyreModel.GroundPush(c, w, dt);
        }

        /// <summary>As <see cref="TyreModel.Hold"/>.</summary>
        public static void Hold(TyreConfig c, Wheel w, float forceLong, float forceLat)
        {
            TyreModel.Hold(c, w, forceLong, forceLat);
            w.DeflectLat = forceLat / SideRate(c.Pressure);
        }

        /// <summary>As <see cref="TyreModel.Standing"/>.</summary>
        public static (float Long, float Lat) Standing(TyreConfig c, Wheel w)
        {
            // The same force, said in the stretch that the other way of reckoning needs for it.
            float aside = w.DeflectLat;
            w.DeflectLat = aside * SideRate(c.Pressure) / c.Stiffness;
            var force = TyreModel.Standing(c, w);
            w.DeflectLat = aside;
            return force;
        }

        /// <summary>How far the ground under the tyre is from where it would be without this push to the side, m, towards where the ground pushes. The load is carried there.</summary>
        public static float Aside(float pressure, float forceLat) => forceLat / SideRate(pressure);
    }
}
