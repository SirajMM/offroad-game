using System;

namespace Offroad.Core
{
    /// <summary>How a soil pushes back when it is pressed: pressure in kPa = (<see cref="Stick"/> / width + <see cref="Rub"/>) x depth^<see cref="Bend"/>, in kN and m. Bekker's formula, from plates pressed into the ground.</summary>
    public class Soil
    {
        public readonly float Stick, Rub, Bend;
        /// <summary>What holds it together without any load, kPa, and what more it holds for each newton pressed on it. 0: grip as today.</summary>
        public readonly float Cohesion, Friction;
        /// <summary>Grip of what lies below the soft layer; 0 when it is the same all the way down.</summary>
        public readonly float Below;

        private Soil(float stick, float rub, float bend, float cohesion = 0f, float friction = 0f, float below = 0f) { Stick = stick; Rub = rub; Bend = bend; Cohesion = cohesion; Friction = friction; Below = below; }

        // Measured values with their sources: docs/reference-data.md, "Soil". Which of them is which ground of the game is judgement.
        public static readonly Soil Sand = new Soil(0.99f, 1520f, 1.10f, 0.7f, 0.555f), SandyLoam = new Soil(5.3f, 1515f, 0.7f, 1.7f, 0.554f),
            Turf = new Soil(5.3f, 1515f, 0.7f), LeanClay = new Soil(1.52f, 119f, 0.15f, 4.14f, 0.231f, 0.57f), HeavyClay = new Soil(1.84f, 103f, 0.11f, 4.14f, 0.231f, 0.57f);
        // Friction is the tangent of the angle: sand 29 degrees, between the two that were found; loam 29; both clays 13, that of the only clay with a value. Wet grass keeps the grip of today:
        // it slides on the blades, not in the soil. Below the mud lies wet loam.
    }

    /// <summary>
    /// How deep one tyre stands in one soil, for every load, at the pressure it has now. The tyre is flat where the soil pushes hardest and round in front of that. With less air it is flat over a longer
    /// piece, so the same load presses less on each bit of ground and sinks less: nothing is set by hand for that. Worked out once, when the pressure changes.
    /// </summary>
    public class SoilBed
    {
        /// <summary>How high the lugs of the tyre are, m: a tyre of our size, docs/plans/soil-pressure.md. They hold on to the firm ground below only as far as they are in it.</summary>
        public const float Lugs = 0.025f;
        private const float Usual = 600f; // kN/m, up and down, at road pressure: docs/plans/tyre-contact.md
        private const float Deepest = 0.6f; // m
        private const int Steps = 48, Parts = 24;

        private readonly float[] _carries = new float[Steps + 1], _long = new float[Steps + 1]; // N, and the length on the ground, m, at depths from 0 to Deepest
        private readonly Soil _soil;
        private readonly float _hard, _bend, _width;

        public SoilBed(Soil soil, TyreConfig tyre)
        {
            _soil = soil;
            _bend = soil.Bend;
            _width = tyre.Width;
            _hard = soil.Stick / tyre.Width + soil.Rub;
            float stiff = Usual * TyreGive.AtLoad / TyreGive.Flattening(tyre.Pressure), r = tyre.Radius;
            for (int i = 1; i <= Steps; i++)
            {
                float depth = Depth(i), under = _hard * MathF.Pow(depth, _bend);
                // What the flat piece carries, under x width x 2 x sqrt(2 r pressed), is what presses the tyre in: pressed = that / stiff.
                float root = 2f * under * _width * MathF.Sqrt(2f * r) / stiff, pressed = MathF.Min(root * root, 0.25f * r);
                float flat = HalfChord(r, pressed), end = HalfChord(r, depth + pressed), sum = under * 2f * flat;
                for (int k = 0; k < Parts; k++)
                {
                    float x = flat + (end - flat) * (k + 0.5f) / Parts, there = depth + pressed - r + MathF.Sqrt(r * r - x * x);
                    if (there > 0f) sum += _hard * MathF.Pow(there, _bend) * (end - flat) / Parts;
                }
                _carries[i] = sum * _width * 1000f;
                _long[i] = flat + end;
            }
        }

        /// <summary>From the middle of a circle's cut-off piece to its end, m. Below the hub a wheel gets no longer.</summary>
        private static float HalfChord(float radius, float height) => height >= radius ? radius : MathF.Sqrt(2f * radius * height - height * height);

        private static float Depth(int step) => Deepest * step * step / (Steps * Steps); // closer together where it is shallow

        /// <summary>How deep a rolling wheel with this load, N, stands in ground that is already pressed in by <paramref name="rut"/>, m.</summary>
        public float Sink(float load, float rut)
        {
            if (!(load > 0f)) return 0f;
            int i = 1, last = Steps;
            while (i < last)
            {
                int middle = (i + last) / 2;
                if (_carries[middle] < load) i = middle + 1;
                else last = middle;
            }
            float part = Mathx.Clamp01((load - _carries[i - 1]) / (_carries[i] - _carries[i - 1]));
            float own = Mathx.Lerp(Depth(i - 1), Depth(i), part);
            if (!(rut > 0f)) return own;
            // The depths go together as depth^4. Judgement: no usable figure was found, docs/plans/soil-pressure.md. The second equal wheel goes 19 % deeper and the third 32 %, between today's nothing and
            // soil that gets no firmer at all.
            own *= own;
            rut *= rut;
            return MathF.Sqrt(MathF.Sqrt(own * own + rut * rut));
        }

        /// <summary>What the ground could carry with the wheel this deep in it, N.</summary>
        public float Carries(float sink) => At(_carries, sink);

        private static float At(float[] table, float sink)
        {
            float step = Steps * MathF.Sqrt(Mathx.Clamp01(sink / Deepest));
            int i = Math.Min((int)step, Steps - 1);
            return Mathx.Lerp(table[i], table[i + 1], step - i);
        }

        /// <summary>
        /// Most the soil holds against a tyre, as a share of the load; 0 when it is not known. A soft tyre stands on more ground, and what sticks together holds for each bit of it. At the end of the
        /// soft layer the lugs stand in what is below; above that the soft soil is all there is to hold on to.
        /// </summary>
        /// <param name="sink">Where the wheel stands in it, m, and how deep the soft layer lets it go.</param>
        public float Grip(float load, float sink, float end)
        {
            if (!(_soil.Friction > 0f)) return 0f;
            float held = _soil.Friction + MathF.Min(0.3f, _soil.Cohesion * 1000f * _width * At(_long, sink) / MathF.Max(1f, load));
            if (!(_soil.Below > held)) return held;
            return Mathx.Lerp(held, _soil.Below, Mathx.Clamp01((sink - end) / Lugs + 1f));
        }

        /// <summary>
        /// What holds the wheel back while it presses the track from <paramref name="rut"/> down to <paramref name="sink"/>, N: the work for each metre of way. A wheel that dug itself in deeper than its
        /// load needs presses less hard, so it is held back less.
        /// </summary>
        public float Bank(float load, float sink, float rut)
        {
            if (!(sink > rut)) return 0f;
            float work = _width * _hard * (MathF.Pow(sink, _bend + 1f) - (rut > 0f ? MathF.Pow(rut, _bend + 1f) : 0f)) / (_bend + 1f) * 1000f;
            return work * MathF.Min(1f, load / MathF.Max(1f, Carries(sink)));
        }
    }

    /// <summary>The soils under one kind of tyre. Ground that is hard, or that no source fits, has none and stays as it is.</summary>
    public class SoilBeds
    {
        private readonly (Surface Ground, SoilBed Bed)[] _all;

        public SoilBeds(TyreConfig tyre, Grounds grounds)
        {
            _all = new[]
            {
                (grounds.Of(Ground.Sand), new SoilBed(Soil.Sand, tyre)), (grounds.Of(Ground.WetEarth), new SoilBed(Soil.SandyLoam, tyre)), (grounds.Grass, new SoilBed(Soil.Turf, tyre)),
                (grounds.Mud, new SoilBed(Soil.LeanClay, tyre)), (grounds.DeepMud, new SoilBed(Soil.HeavyClay, tyre)),
            };
        }

        /// <summary>Null: today's way. Snow is left out: that of the game is packed, the published one soft and deep.</summary>
        public SoilBed Under(in Surface ground)
        {
            if (!(ground.SinkDepth > 0f)) return null;
            for (int i = 0; i < _all.Length; i++)
            {
                Surface s = _all[i].Ground;
                if (s.SinkDepth == ground.SinkDepth && s.Grip == ground.Grip && s.RollingResistance == ground.RollingResistance) return _all[i].Bed;
            }
            return null;
        }
    }
}
