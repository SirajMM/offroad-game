using System;

namespace Offroad.Core
{
    /// <summary>How a soil pushes back when it is pressed: pressure in kPa = (<see cref="Stick"/> / width + <see cref="Rub"/>) x depth^<see cref="Bend"/>, in kN and m. Bekker's formula, from plates pressed into the ground.</summary>
    public class Soil
    {
        public readonly float Stick, Rub, Bend;

        private Soil(float stick, float rub, float bend) { Stick = stick; Rub = rub; Bend = bend; }

        // Measured values with their sources: docs/reference-data.md, "Soil". Which of them is which ground of the game is judgement.
        public static readonly Soil Sand = new Soil(0.99f, 1520f, 1.10f), SandyLoam = new Soil(5.3f, 1515f, 0.7f), LeanClay = new Soil(1.52f, 119f, 0.15f), HeavyClay = new Soil(1.84f, 103f, 0.11f);
    }

    /// <summary>
    /// How deep one tyre stands in one soil, for every load, at the pressure it has now. The tyre is flat where the soil pushes hardest and round in front of that. With less air it is flat over a longer
    /// piece, so the same load presses less on each bit of ground and sinks less: nothing is set by hand for that. Worked out once, when the pressure changes.
    /// </summary>
    public class SoilBed
    {
        /// <summary>
        /// What a second wheel in the same track adds: the depths go together as depth^this. Judgement: no usable figure was found, docs/plans/soil-pressure.md. 4 makes the second equal wheel 19 % deeper
        /// and the third 32 %, between today's nothing and soil that gets no firmer at all.
        /// </summary>
        public const float Again = 4f;
        private const float Usual = 600f; // kN/m, up and down, at road pressure: docs/plans/tyre-contact.md
        private const float Deepest = 0.6f; // m
        private const int Steps = 48, Parts = 24;

        private readonly float[] _carries = new float[Steps + 1]; // N, at depths from 0 to Deepest
        private readonly float _hard, _bend, _width;

        public SoilBed(Soil soil, TyreConfig tyre)
        {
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
            }
        }

        /// <summary>From the middle of a circle's cut-off piece to its end, m. Below the hub a wheel gets no longer.</summary>
        private static float HalfChord(float radius, float height) => height >= radius ? radius : MathF.Sqrt(2f * radius * height - height * height);

        private static float Depth(int step) => Deepest * step * step / (Steps * Steps); // closer together where it is shallow

        /// <summary>How deep a rolling wheel with this load, N, stands in ground that is already pressed in by <paramref name="rut"/>, m.</summary>
        public float Sink(float load, float rut)
        {
            if (!(load > 0f)) return 0f;
            int i = 1;
            while (i < Steps && _carries[i] < load) i++;
            float part = Mathx.Clamp01((load - _carries[i - 1]) / (_carries[i] - _carries[i - 1]));
            float own = Mathx.Lerp(Depth(i - 1), Depth(i), part);
            if (!(rut > 0f)) return own;
            return MathF.Pow(MathF.Pow(own, Again) + MathF.Pow(rut, Again), 1f / Again);
        }

        /// <summary>What the ground could carry with the wheel this deep in it, N.</summary>
        public float Carries(float sink)
        {
            float step = Steps * MathF.Sqrt(Mathx.Clamp01(sink / Deepest));
            int i = Math.Min((int)step, Steps - 1);
            return Mathx.Lerp(_carries[i], _carries[i + 1], step - i);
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
            var loam = new SoilBed(Soil.SandyLoam, tyre);
            _all = new[]
            {
                (grounds.Of(Ground.Sand), new SoilBed(Soil.Sand, tyre)), (grounds.Of(Ground.WetEarth), loam), (grounds.Grass, loam),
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
