using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>Everything ahead of the cab: bonnet, grille with its slanted blades, mudguards with the lamps, bumper, winch, bar.</summary>
    public static class Nose
    {
        // Half the bonnet across, at the cab and at the front; its folds run through between them.
        private static readonly Vector2[] AtCab = { new Vector2(0.860f, 0.885f), new Vector2(0.845f, 1.300f), new Vector2(0.690f, 1.478f), new Vector2(0.300f, 1.512f), new Vector2(0.235f, 1.545f) };
        private static readonly Vector2[] AtFront = { new Vector2(0.672f, 0.885f), new Vector2(0.662f, 1.070f), new Vector2(0.520f, 1.222f), new Vector2(0.250f, 1.250f), new Vector2(0.195f, 1.280f) };
        private const float FromZ = 1.965f, ToZ = 3.565f, Curl = 0.045f;

        private static readonly Dictionary<int, Soft> Sections = new Dictionary<int, Soft>();
        private static readonly Soft Middle = Section((FromZ + ToZ) * 0.5f);

        private static Soft Section(float z)
        {
            float k = Mathf.InverseLerp(FromZ, ToZ, z), drop = 0.035f * k * k;
            var points = new Vector2[10];
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = AtCab[i] + (AtFront[i] - AtCab[i]) * k;
                if (i > 0) p.y -= drop - 0.035f * k * 0.4f;
                points[i] = p;
                points[9 - i] = new Vector2(-p.x, p.y);
            }
            return new Soft(0.05f, points);
        }

        /// <summary>From the flat bonnet (across, along) to its place.</summary>
        private static Vector3 Sheet(float u, float z)
        {
            float at = Mathf.Min(z, ToZ);
            int key = Mathf.RoundToInt(at * 20000f);
            Soft section;
            lock (Sections) if (!Sections.TryGetValue(key, out section)) Sections[key] = section = Section(at);
            // The folds stay folds: the pattern is stretched between them.
            float t = u;
            for (int i = 0; i < 9; i++)
                if (u <= Middle.At(i + 1) || i == 8) { t = section.At(i) + (u - Middle.At(i)) * (section.At(i + 1) - section.At(i)) / (Middle.At(i + 1) - Middle.At(i)); break; }
            Vector2 p = section[t];
            if (z <= ToZ) return new Vector3(p.x, p.y, z);
            // Over the front edge the sheet rolls down.
            Vector2 d = (section[t + 0.003f] - section[t - 0.003f]).Unit();
            float turn = (z - ToZ) / Curl;
            return new Vector3(p.x - d.y * Curl * (1f - Mathf.Cos(turn)), p.y + d.x * Curl * (1f - Mathf.Cos(turn)), ToZ + Curl * Mathf.Sin(turn));
        }

        private static readonly Func<Vector3, Vector3> OnBonnet = p =>
        {
            const float e = 0.002f;
            Vector3 u = Sheet(p.x + e, p.y) - Sheet(p.x - e, p.y), v = Sheet(p.x, p.y + e) - Sheet(p.x, p.y - e), n = Vector3.Cross(u, v).Unit(), at = Sheet(p.x, p.y);
            if (Vector3.Dot(n, at - new Vector3(0f, 0.6f, 2.6f)) < 0f) n = -n;
            return at + n * p.z;
        };

        public static void Build(Sculpt s)
        {
            Bonnet(s);
            s.Note("bonnet");
            Grille(s);
            s.Note("grille");
            s.Both(side => Guard(s));
            s.Note("mudguards and lamps");
            Bumper(s);
            s.Note("bumper");
            Winch(s);
            s.Note("winch");
            Bar(s);
            s.Note("bull bar");
        }

        private static void Bonnet(Sculpt s)
        {
            float[] xs = Middle.Cuts(s.Level), zs = s.Level == 0 ? new[] { 2.65f } : s.Level == 1 ? new[] { 2.8f } : null;
            float[] curl = s.Level >= 2 ? new[] { ToZ } : Plan.Steps(ToZ, ToZ + Curl * 1.2f, s.Level == 0 ? 3 : 2);
            zs = zs == null ? curl : Plan.Join(zs, curl);
            float end = ToZ + Curl * 1.35f, side = Middle.At(1) * 0.50f, fold = Middle.At(1) - 0.045f, wide = Middle.Length;
            Line Panel(float from, float to) => Line.Of(s.Level, true, new Vector3(from, FromZ, 0f), new Vector3(to, FromZ, 0f), new Vector3(to, end, 0f), new Vector3(from, end, 0f));
            s.Home();
            s.Skin = Skin.Paint;
            s.Bend = OnBonnet;
            // The lid, and two side panels screwed on below it. Vents in these lean like the blades of the grille.
            s.Plate(Panel(fold + 0.003f, wide - fold - 0.003f), 0.010f, 0.003f, null, xs, zs, true);
            foreach (float u in new[] { side, wide - side })
            {
                bool right = u == side;
                var holes = new List<Line>();
                if (s.Level < 2)
                    for (int i = 0; i < 7; i++)
                    {
                        float z = 2.33f + i * 0.085f, lean = 0.040f, h = 0.080f, w = 0.017f, m = right ? 1f : -1f;
                        holes.Add(Line.Of(s.Level == 0 ? 1 : 2, true, new Vector3(u - h * m, z - w - lean, 0.016f), new Vector3(u - h * m, z + w - lean, 0.016f), new Vector3(u + h * m, z + w + lean, 0.016f), new Vector3(u + h * m, z - w + lean, 0.016f)));
                    }
                s.Skin = Skin.Paint;
                s.Bend = OnBonnet;
                s.Home().Plate(right ? Panel(0f, fold - 0.003f) : Panel(wide - fold + 0.003f, wide), 0.010f, 0.003f, holes, null, curl, false);
                s.Skin = Skin.Zinc;
                s.Bend = null;
                foreach (float z in new[] { 2.03f, 2.27f, 3.00f, 3.42f }) s.Bolt(OnBonnet(new Vector3(right ? fold - 0.030f : wide - fold + 0.030f, z, 0.005f)), right ? Vector3.right : Vector3.left, 0.008f);
                // Gap filled by a rubber strip, seen dark.
                s.Skin = Skin.Rubber;
                s.Bend = p => OnBonnet(p + Vector3.back * 0.006f);
                float seam = right ? fold : wide - fold;
                s.Home().Plate(Line.Of(s.Level, true, new Vector3(seam - 0.02f, FromZ, 0f), new Vector3(seam + 0.02f, FromZ, 0f), new Vector3(seam + 0.02f, end, 0f), new Vector3(seam - 0.02f, end, 0f)), 0.004f, 0f, null, null, s.Level == 0 ? curl : null, false, false);
            }
            // What is seen of the side panels from below.
            s.Skin = Skin.Black;
            s.Bend = p => OnBonnet(p + Vector3.back * 0.045f);
            s.Plate(Panel(0f, fold), 0.004f, 0f, null, null, null, true, false, false);
            s.Plate(Panel(wide - fold, wide), 0.004f, 0f, null, null, null, true, false, false);
            // Raised frames round the vents, and dark behind them.
            foreach (float u in new[] { side, wide - side })
            {
                s.Skin = Skin.Mesh;
                s.Bend = p => OnBonnet(p + Vector3.back * 0.030f);
                s.Plate(Line.Rect(s.Level, 0.23f, 0.76f, 0.02f, u, 2.585f), 0.006f, 0f, null, null, null, false, false);
            }
            // Air intake for the cab at the rear edge.
            s.Skin = Skin.Black;
            s.Bend = p => OnBonnet(p + Vector3.forward * 0.006f);
            float middle = Middle.Length * 0.5f;
            var slots = new List<Line>();
            if (s.Level == 0) for (int i = 0; i < 9; i++) slots.Add(Line.Rect(1, 0.022f, 0.050f, 0.010f, middle - 0.144f + i * 0.036f, 2.075f));
            s.Plate(Line.Rect(s.Level, 0.38f, 0.090f, 0.018f, middle, 2.075f), 0.010f, 0.003f, slots, null, null, false);
            // Hinge line down the middle ridge, rubber catches on both sides.
            s.Bend = null;
            if (s.Level < 2)
                foreach (float u in new[] { Middle.At(1) * 0.16f, Middle.Length - Middle.At(1) * 0.16f })
                    foreach (float z in new[] { 2.12f, 3.36f })
                    {
                        Vector3 a = OnBonnet(new Vector3(u, z, 0.012f)), b = a + Vector3.down * 0.095f;
                        s.Skin = Skin.Rubber;
                        s.Bar(a, b, 0.011f, 0.003f, 8);
                        s.Skin = Skin.Black;
                        s.Place(a + Vector3.up * 0.012f, Quaternion.identity).Box(0.030f, 0.040f, 0.055f, 0.006f);
                        s.Place(b - Vector3.up * 0.010f, Quaternion.identity).Box(0.035f, 0.030f, 0.050f, 0.006f);
                    }
        }

        private static void Grille(Sculpt s)
        {
            const float z = 3.600f, low = 0.665f;
            float lean = 0.055f;
            // Upright plate; its outline follows the folds of the bonnet just below them.
            s.Bend = p => new Vector3(p.x, p.y, z + p.z - (p.y - 0.60f) * lean);
            s.Home();
            s.Skin = Skin.Paint;
            Vector3 P(float x, float y, float r) => new Vector3(x, y, r);
            Line opening = Line.Of(s.Level, true, P(-0.520f, low, 0.03f), P(0.520f, low, 0.03f), P(0.545f, 0.985f, 0.05f), P(0.440f, 1.120f, 0.05f), P(-0.440f, 1.120f, 0.05f), P(-0.545f, 0.985f, 0.05f));
            Line outline = Line.Of(s.Level, true, P(-0.650f, 0.600f, 0f), P(0.650f, 0.600f, 0f), P(0.645f, 1.035f, 0.05f), P(0.505f, 1.185f, 0.05f), P(0.245f, 1.212f, 0.03f), P(0.190f, 1.238f, 0.03f), P(-0.190f, 1.238f, 0.03f), P(-0.245f, 1.212f, 0.03f), P(-0.505f, 1.185f, 0.05f), P(-0.645f, 1.035f, 0.05f));
            s.Plate(outline, 0.030f, 0.007f, new[] { opening });
            s.Skin = Skin.Black;
            s.Bend = p => new Vector3(p.x, p.y, z + 0.016f + p.z - (p.y - 0.60f) * lean);
            s.Bead(opening.Grown(0.006f), 0.010f);
            // Radiator behind it.
            s.Skin = Skin.Mesh;
            s.Bend = p => new Vector3(p.x, p.y, z - 0.085f + p.z - (p.y - 0.60f) * lean);
            s.Plate(opening.Grown(0.03f), 0.01f, 0f, null, null, null, false, false);
            s.Bend = null;

            // Spine with blades that fall away from it to both sides, like the boughs of a fir.
            s.Within(new Vector3(0f, 0.60f, z - 0.018f), Quaternion.Euler(-Mathf.Atan(lean) * Mathf.Rad2Deg, 0f, 0f), () =>
            {
                s.Skin = Skin.Paint;
                s.Place(0f, 0.295f, 0.018f).Box(0.050f, 0.475f, 0.034f, 0.008f);
                s.Skin = Skin.Black;
                const float fall = 27f;
                float cos = Mathf.Cos(fall * Mathf.Deg2Rad), sin = Mathf.Sin(fall * Mathf.Deg2Rad);
                s.Both(side =>
                {
                    int blades = s.Level < 2 ? 9 : s.Level == 2 ? 5 : 0;
                    for (int i = 0; i < blades; i++)
                    {
                        // Where a blade that starts at the spine meets the edge of the opening.
                        float y0 = 0.120f + i * 0.738f / blades, from = 0.02f, to = from;
                        bool In(float t) { float x = t * cos, y = y0 + 0.60f - t * sin; return opening.Holds(new Vector2(x, y)); }
                        while (from < 0.7f && !In(from)) from += 0.004f;
                        to = from;
                        while (to < 0.7f && In(to)) to += 0.004f;
                        if (to - from < 0.05f) continue;
                        float middle = (from + to) * 0.5f, length = to - from;
                        s.Place(new Vector3(middle * cos, y0 - middle * sin, 0f), Quaternion.Euler(0f, 0f, -fall) * Quaternion.Euler(32f, 0f, 0f));
                        s.Kept(2, () => s.Box(length + 0.03f, 0.010f, s.Level < 2 ? 0.058f : 0.090f, 0.004f));
                    }
                });
            });
        }

        private static void Guard(Sculpt s)
        {
            const float inner = 0.655f, outer = 1.250f, top = 0.852f, front = 3.600f;
            Vector3 P(float x, float y, float r = 0f) => new Vector3(x, y, r);
            // The guard: a bent sheet drawn along the side view of the wheel arch. x is across, y away from the wheel.
            var way = s.Path(0.13f, new Vector3(0f, 0.095f, 1.795f), new Vector3(0f, 0.610f, 1.925f), new Vector3(0f, top, 2.150f), new Vector3(0f, top, front - 0.012f));
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 d = (way[Mathf.Min(i + 1, way.Count - 1)].O - way[Mathf.Max(i - 1, 0)].O).Unit();
                way[i] = new Sculpt.Frame(way[i].O, Vector3.right, Vector3.Cross(d, Vector3.right).Unit() * (Vector3.Cross(d, Vector3.right).y + Vector3.Cross(d, Vector3.right).z * -0.2f < 0f ? -1f : 1f));
            }
            s.Home();
            s.Skin = Skin.Paint;
            s.Sweep(Line.Sheet(s.Level, 0.005f, P(inner, 0.020f), P(inner + 0.012f, 0f, 0.01f), P(outer, 0f, 0.035f), P(outer, -0.075f, 0.008f), P(outer - 0.022f, -0.075f)), way);
            // Coated black inside, against stones.
            s.Skin = Skin.Black;
            s.Sweep(Line.Sheet(s.Level, 0.003f, P(inner + 0.004f, -0.008f), P(outer - 0.010f, -0.008f, 0.035f), P(outer - 0.010f, -0.073f)), way);
            // Black rubber lip that takes the mud.
            s.Skin = Skin.Rubber;
            s.Sweep(Line.Of(s.Level, true, P(outer - 0.004f, -0.030f), P(outer + 0.012f, -0.030f, 0.004f), P(outer + 0.060f, -0.062f, 0.008f), P(outer + 0.056f, -0.078f, 0.004f), P(outer + 0.004f, -0.052f)), way.GetRange(0, way.Count - 1));
            // Cheek in front of the wheel, closed box for the lamps.
            Line cheek = Line.Of(s.Level, true, P(front - 0.012f, 0.345f, 0.01f), P(front - 0.012f, top - 0.004f), P(3.180f, top - 0.004f), P(3.180f, top - 0.074f), P(3.285f, top - 0.090f, 0.05f), P(3.420f, 0.580f, 0.10f), P(3.470f, 0.345f));
            s.Skin = Skin.Paint;
            s.SideOn(outer - 0.004f).Plate(cheek, 0.010f, 0.003f);
            s.Skin = Skin.Black;
            s.SideOn(inner + 0.01f).Plate(cheek, 0.006f, 0f);
            var liner = Line.Sheet(s.Level, 0.004f, P(3.170f, top - 0.070f), P(3.285f, top - 0.094f, 0.05f), P(3.420f, 0.580f, 0.10f), P(3.470f, 0.348f, 0f), P(front - 0.02f, 0.348f));
            s.SideOn((inner + outer) * 0.5f).Extrude(liner, outer - inner - 0.012f, 0f, false);
            // Wall between wheel and engine.
            s.SideOn(inner - 0.005f).Plate(Line.Of(s.Level, true, P(1.960f, 0.560f, 0.02f), P(3.440f, 0.560f, 0.02f), P(3.440f, 0.905f), P(1.960f, 0.905f)), 0.006f, 0.001f);
            if (s.Level == 0) foreach (float z in new[] { 2.15f, 2.40f, 2.65f, 2.90f, 3.15f }) s.Place(inner + 0.004f, 0.72f, z).Box(0.014f, 0.28f, 0.030f, 0.005f);

            // Front of the guard: an opening cut along the slant of the grille, two lamps set back in it.
            Line bezel = Line.Of(s.Level, true, P(0.790f, 0.555f, 0.03f), P(1.210f, 0.555f, 0.03f), P(1.210f, 0.812f, 0.03f), P(0.700f, 0.812f, 0.03f), P(0.700f, 0.665f, 0.04f));
            s.Skin = Skin.Paint;
            s.FrontOn(front - 0.012f).Plate(Line.Of(s.Level, true, P(inner + 0.004f, 0.345f, 0.01f), P(outer, 0.345f, 0.02f), P(outer, top + 0.002f, 0.035f), P(inner + 0.004f, top + 0.002f, 0.006f)), 0.024f, 0.008f, new[] { bezel });
            s.Skin = Skin.Black;
            s.FrontOn(front - 0.050f).Extrude(bezel.Grown(0.004f).Flipped(), 0.090f, 0f, false);
            s.FrontOn(front - 0.082f).Plate(bezel.Grown(0.002f), 0.006f, 0f, null, null, null, false, false);
            // Kept on the third step too: without its lamps the front looks blind.
            s.Kept(2, () =>
            {
                Cab.RoundLamp(s, new Vector3(1.088f, 0.690f, front - 0.012f), 0.108f, 0.075f, false);
                Cab.RoundLamp(s, new Vector3(0.862f, 0.708f, front - 0.020f), 0.082f, 0.060f, false);
            });
            s.Skin = Skin.Zinc;
            foreach (Vector2 b in new[] { new Vector2(0.690f, 0.375f), new Vector2(1.220f, 0.375f), new Vector2(0.690f, 0.500f) }) s.Bolt(new Vector3(b.x, b.y, front), Vector3.forward, 0.007f);
            // Indicator on the outer corner, side lamp behind it.
            s.Skin = Skin.Black;
            s.Place(outer + 0.006f, 0.700f, 3.520f).Box(0.018f, 0.125f, 0.085f, 0.006f);
            s.Skin = Skin.Amber;
            s.Place(outer + 0.018f, 0.700f, 3.522f).Box(0.026f, 0.100f, 0.062f, 0.010f);
            s.Skin = Skin.Zinc;
            for (int i = 0; i < 6; i++) s.Bolt(new Vector3(outer + 0.001f, top - 0.030f, 2.20f + i * 0.19f), Vector3.right, 0.006f);
            // Tread plate to stand on while working on the engine.
            s.Skin = Skin.Tread;
            s.Lying(top + 0.005f).Plate(Line.Rect(s.Level, 0.36f, 0.95f, 0.02f, 0.995f, 2.72f), 0.005f, 0.0015f);
            s.Skin = Skin.Zinc;
            foreach (float z in new[] { 2.28f, 3.16f }) foreach (float x in new[] { 0.845f, 1.145f }) s.Bolt(new Vector3(x, top + 0.007f, z), Vector3.up, 0.006f);
            // Struts to the frame, flap behind the wheel.
            s.Skin = Skin.Black;
            foreach (float z in new[] { 2.06f, 3.36f }) s.Bar(new Vector3(0.46f, 0.30f, z), new Vector3(0.93f, z < 3f ? 0.66f : 0.60f, z < 3f ? 1.965f : 3.40f), 0.018f, 0f, 8);
            s.Skin = Skin.Rubber;
            s.FrontOn(1.790f).Plate(Line.Rect(s.Level, 0.50f, 0.30f, 0.02f, 0.975f, -0.020f), 0.010f, 0.002f);
        }

        private static float Swept(float x) => -0.27f * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - 0.70f) / 0.55f), 1.35f);

        private static void Bumper(Sculpt s)
        {
            const float z = 3.955f, deep = 0.170f;
            Vector3 P(float x, float y, float r = 0f) => new Vector3(x, y, r);
            s.Home();
            s.Skin = Skin.Black;
            s.Bend = p => new Vector3(p.x, p.y, z + p.z + Swept(p.x));
            var holes = new List<Line>();
            foreach (float side in new[] { 1f, -1f })
            {
                holes.Add(Line.Rect(s.Level, 0.190f, 0.085f, 0.015f, side * 1.045f, 0.470f)); // indicator
                holes.Add(Line.Circle(s.Level, 0.032f, side * 0.610f, 0.300f));               // shackle
            }
            // Low in the middle for the winch, wings that rise and sweep back for a steep bank.
            Line outline = Line.Of(s.Level, true, P(-0.780f, 0.185f, 0.03f), P(0.780f, 0.185f, 0.03f), P(1.245f, 0.360f, 0.03f), P(1.245f, 0.590f, 0.04f), P(0.560f, 0.590f, 0.04f), P(0.470f, 0.475f, 0.04f), P(-0.470f, 0.475f, 0.04f), P(-0.560f, 0.590f, 0.04f), P(-1.245f, 0.590f, 0.04f), P(-1.245f, 0.360f, 0.03f));
            float[] xs = s.Level == 0 ? new[] { -1.15f, -1.05f, -0.94f, -0.83f, -0.70f, 0.70f, 0.83f, 0.94f, 1.05f, 1.15f } : new[] { -0.98f, -0.70f, 0.70f, 0.98f };
            s.Plate(outline, deep, 0.012f, holes, xs, null);
            // Doubling plate in the middle, with bolts.
            s.Bend = p => new Vector3(p.x, p.y, z + deep * 0.5f + p.z);
            s.Plate(Line.Of(s.Level, true, P(-0.500f, 0.215f, 0.02f), P(0.500f, 0.215f, 0.02f), P(0.500f, 0.330f, 0.02f), P(0.400f, 0.445f, 0.02f), P(-0.400f, 0.445f, 0.02f), P(-0.500f, 0.330f, 0.02f)), 0.016f, 0.004f, null, null, null, false);
            s.Bend = null;
            s.Skin = Skin.Zinc;
            foreach (float x in new[] { -0.455f, -0.345f, 0.345f, 0.455f }) { s.Bolt(new Vector3(x, 0.250f, z + deep * 0.5f + 0.008f), Vector3.forward, 0.012f); if (Mathf.Abs(x) < 0.4f) s.Bolt(new Vector3(x, 0.415f, z + deep * 0.5f + 0.008f), Vector3.forward, 0.012f); }
            s.Both(side =>
            {
                // Indicator set into the wing.
                float at = z + Swept(1.045f) + deep * 0.5f;
                Quaternion turn = Quaternion.Euler(0f, 33f, 0f);
                s.Skin = Skin.Black;
                s.Place(new Vector3(1.045f, 0.470f, at - 0.050f), turn).Box(0.200f, 0.088f, 0.050f, 0.004f);
                s.Skin = Skin.Amber;
                s.Place(new Vector3(1.075f, 0.470f, at - 0.034f), turn).Box(0.095f, 0.062f, 0.036f, 0.010f);
                s.Skin = Skin.White;
                s.Place(new Vector3(0.990f, 0.470f, at + 0.014f), turn).Box(0.060f, 0.062f, 0.036f, 0.010f);
                // Towing eye: a plate through the bumper with a shackle.
                Shackle(s, new Vector3(0.610f, 0.300f, z + deep * 0.5f), Vector3.forward, Skin.Hook);
                // Arms to the frame.
                s.Skin = Skin.Black;
                s.Place(0.42f, 0.300f, 3.780f).Box(0.10f, 0.20f, 0.20f, 0.008f);
                // Tread plate on top of the wing.
                s.Skin = Skin.Tread;
                s.Bend = p => new Vector3(p.x, p.z, p.y + z + Swept(p.x));
                s.Home().Within(new Vector3(0f, 0.592f, 0f), Quaternion.identity, () => s.Plate(Line.Rect(s.Level, 0.560f, 0.130f, 0.015f, 0.900f, 0f), 0.006f, 0.0015f, null, s.Level == 0 ? new[] { 0.72f, 0.83f, 0.94f, 1.05f, 1.15f } : null, null, true));
                s.Bend = null;
            });
            // Plate that slides over stones, with openings for the air.
            s.Skin = Skin.Iron;
            var slots = new List<Line>();
            if (s.Level < 2) foreach (float x in new[] { -0.36f, -0.12f, 0.12f, 0.36f }) slots.Add(Line.Rect(s.Level, 0.130f, 0.110f, 0.02f, x, 0.300f));
            s.Bend = p => new Vector3(p.x * (1f - 0.30f * p.y), 0.196f - p.y * 0.36f - p.z * 0.9f, 4.020f - p.y * 0.95f + p.z * 0.3f);
            s.Home().Plate(Line.Rect(s.Level, 1.42f, 0.64f, 0.04f, 0f, 0.32f), 0.010f, 0.003f, slots);
            s.Bend = null;
        }

        /// <summary>A bow shackle hanging from an eye.</summary>
        public static void Shackle(Sculpt s, Vector3 at, Vector3 along, Skin colour)
        {
            s.Within(at, Quaternion.LookRotation(along, Vector3.up), () =>
            {
                Vector3 P(float x, float y, float r = 0f) => new Vector3(x, y, r);
                // Eye: a thick plate that is welded through the bumper, round at its end.
                s.Skin = Skin.Black;
                s.SideOn(0f).Plate(Line.Of(s.Level, true, P(-0.010f, -0.062f, 0.01f), P(0.062f, -0.046f, 0.04f), P(0.062f, 0.046f, 0.04f), P(-0.010f, 0.062f, 0.01f)), 0.034f, 0.005f);
                // Bow with ears, and a pin with its head, nut and split pin.
                s.Skin = colour;
                const float pin = 0.034f, lean = 0.24f;
                foreach (float x in new[] { -0.036f, 0.036f }) s.Bar(new Vector3(x - 0.010f, 0f, pin), new Vector3(x + 0.010f, 0f, pin), 0.024f, 0.004f, s.Level == 0 ? 10 : 6);
                if (s.Level < 2)
                {
                    var bow = new List<Vector3>();
                    void Add(float x, float y) => bow.Add(new Vector3(x, y, pin - y * lean));
                    Add(-0.036f, -0.012f);
                    if (s.Level == 0) Add(-0.043f, -0.055f);
                    int n = s.Level == 0 ? 9 : 4;
                    for (int i = 0; i <= n; i++) { float a = Mathf.PI * i / n; Add(-0.052f * Mathf.Cos(a), -0.112f - 0.052f * Mathf.Sin(a)); }
                    if (s.Level == 0) Add(0.043f, -0.055f);
                    Add(0.036f, -0.012f);
                    Forged(s, 0.0145f, bow, new Vector3(0f, lean, 1f).Unit(), t => 1f + 0.12f * Mathf.Sin(t * Mathf.PI), 1f);
                }
                s.Skin = Skin.Zinc;
                s.Bar(new Vector3(-0.060f, 0f, pin), new Vector3(0.062f, 0f, pin), 0.0135f, 0.003f, s.Level == 0 ? 10 : 5);
                if (s.Level > 0) return;
                s.Bar(new Vector3(-0.068f, 0f, pin), new Vector3(-0.050f, 0f, pin), 0.022f, 0.003f, 6);
                s.Bar(new Vector3(0.048f, 0f, pin), new Vector3(0.060f, 0f, pin), 0.021f, 0.003f, 6);
                s.Bar(new Vector3(0.0635f, -0.022f, pin + 0.004f), new Vector3(0.0635f, 0.020f, pin - 0.003f), 0.0025f, 0f, 4);
            });
        }

        /// <summary>Forged steel along points in one plane: as thick as said along its way, and flatter or not across the plane.</summary>
        private static void Forged(Sculpt s, float radius, List<Vector3> way, Vector3 axis, Func<float, float> thick, float flat)
        {
            var frames = new List<Sculpt.Frame>();
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 d = (way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]).Unit();
                float k = thick(i / (way.Count - 1f));
                frames.Add(new Sculpt.Frame(way[i], Vector3.Cross(d, axis).Unit() * k, axis * (k * flat)));
            }
            s.Home().Sweep(Line.Circle(s.Level, radius, 0f, 0f, s.Level == 0 ? 8 : s.Level == 1 ? 5 : 4), frames);
        }

        private static void Winch(Sculpt s)
        {
            Vector3 c = Plan.Drum;
            Vector3 V(float x, float y, float b = 0f) => new Vector3(x, y, b);
            // Bed plate, two side frames, tie bars.
            s.Skin = Skin.Black;
            s.Place(0f, 0.482f, 3.860f).Box(0.900f, 0.016f, 0.300f, 0.004f);
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                s.SideOn(0.262f).Plate(Line.Of(s.Level, true, V(3.735f, 0.490f, 0.01f), V(3.985f, 0.490f, 0.01f), V(3.985f, 0.600f, 0.04f), V(3.930f, 0.722f, 0.04f), V(3.790f, 0.722f, 0.04f), V(3.735f, 0.600f, 0.04f)), 0.026f, 0.005f);
                s.Skin = Skin.Zinc;
                foreach (float z in new[] { 3.765f, 3.955f }) s.Bolt(new Vector3(0.276f, 0.520f, z), Vector3.right, 0.010f);
            });
            s.Skin = Skin.Steel;
            foreach (Vector2 p in new[] { new Vector2(0.690f, 3.800f), new Vector2(0.690f, 3.922f) }) s.Bar(new Vector3(-0.255f, p.x, p.y), new Vector3(0.255f, p.x, p.y), 0.011f, 0f, 8);
            // Motor on the left, gearbox with ribs on the right.
            s.Skin = Skin.Black;
            s.Turned(new Vector3(-0.275f, c.y, c.z), Vector3.left, V(0f, 0.098f), V(0.030f, 0.098f, 0.006f), V(0.034f, 0.078f), V(0.215f, 0.078f), V(0.218f, 0.084f), V(0.240f, 0.084f, 0.008f), V(0.250f, 0.050f, 0.01f), V(0.250f, 0f));
            s.Skin = Skin.Iron;
            s.Turned(new Vector3(0.275f, c.y, c.z), Vector3.right, V(0f, 0.110f), V(0.050f, 0.110f, 0.006f), V(0.055f, 0.100f), V(0.070f, 0.100f), V(0.075f, 0.108f), V(0.090f, 0.108f), V(0.095f, 0.098f), V(0.150f, 0.094f, 0.02f), V(0.165f, 0.050f, 0.01f), V(0.170f, 0f));
            s.Skin = Skin.Zinc;
            s.Bolts(new Vector3(0.424f, c.y, c.z), Vector3.right, 0.070f, 6, 0.007f);
            s.Bolts(new Vector3(-0.309f, c.y, c.z), Vector3.left, 0.088f, 6, 0.006f, 30f);
            // Clutch lever, contactor box with two leads.
            s.Skin = Skin.Hook;
            s.Bar(new Vector3(0.385f, 0.690f, 3.840f), new Vector3(0.385f, 0.760f, 3.905f), 0.008f, 0.002f, 8);
            s.Skin = Skin.Plastic;
            s.Place(-0.395f, 0.720f, 3.800f).Box(0.170f, 0.075f, 0.110f, 0.012f);
            s.Skin = Skin.Rubber;
            s.Pipe(0.009f, 0.04f, new Vector3(-0.440f, 0.715f, 3.850f), new Vector3(-0.445f, 0.700f, 3.935f), new Vector3(-0.450f, 0.640f, 3.925f));
            s.Pipe(0.009f, 0.04f, new Vector3(-0.400f, 0.715f, 3.850f), new Vector3(-0.395f, 0.705f, 3.945f), new Vector3(-0.395f, 0.645f, 3.930f));
            // Fairlead: four rollers in a frame where the cable leaves the bumper.
            s.Skin = Skin.Black;
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                s.Place(0.235f, 0.600f, 4.020f).Box(0.018f, 0.220f, 0.070f, 0.004f);
                s.Skin = Skin.Steel;
                s.Bar(new Vector3(0.190f, 0.520f, 4.045f), new Vector3(0.190f, 0.680f, 4.045f), 0.022f, 0.004f, 12);
            });
            s.Skin = Skin.Black;
            foreach (float y in new[] { 0.497f, 0.703f }) s.Place(0f, y, 4.020f).Box(0.480f, 0.014f, 0.070f, 0.004f);
            s.Skin = Skin.Steel;
            foreach (float y in new[] { 0.527f, 0.673f }) s.Bar(new Vector3(-0.225f, y, 4.010f), new Vector3(0.225f, y, 4.010f), 0.022f, 0.004f, 12);
        }

        /// <summary>The drum with its layers of cable, round its own middle; it turns with the winch.</summary>
        public static void WinchDrum(Sculpt s)
        {
            Vector3 c = Plan.Drum;
            Vector3 V(float x, float y, float b = 0f) => new Vector3(x, y, b);
            s.Skin = Skin.Steel;
            s.Both(side => s.Turned(new Vector3(0.226f, c.y, c.z), Vector3.right, V(-0.004f, 0.050f), V(-0.004f, 0.112f), V(0.006f, 0.112f), V(0.006f, 0.030f)));
            s.Skin = Skin.Cable;
            // Turns of cable, each a round.
            var line = new Line();
            int turns = s.Level == 0 ? 16 : s.Level == 1 ? 8 : 1;
            float width = 0.444f / turns;
            for (int i = 0; i < turns; i++)
                for (int k = 0; k <= 2; k++)
                {
                    float a = Mathf.Lerp(155f, 25f, k / 2f) * Mathf.Deg2Rad;
                    line.Add(new Vector2(-0.222f + (i + 0.5f) * width + Mathf.Cos(a) * width * 0.55f, 0.068f + Mathf.Sin(a) * Mathf.Min(width, 0.03f) * 0.55f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                }
            s.Within(c, Quaternion.identity, () => s.Spin(line, 0f, 360f, s.Level == 0 ? 14 : 8));
        }

        /// <summary>The end of the cable, hung up in front of the fairlead while the winch is not in use.</summary>
        public static void StowedHook(Sculpt s)
        {
            s.Skin = Skin.Cable;
            s.Bar(new Vector3(0f, 0.600f, 3.960f), new Vector3(0f, 0.600f, 4.062f), 0.012f, 0f, 8);
            // Pressed sleeve, eye of the hook with the cable's thimble in it.
            s.Skin = Skin.Steel;
            s.Bar(new Vector3(0f, 0.602f, 4.046f), new Vector3(0f, 0.584f, 4.090f), 0.019f, 0.004f, 10);
            s.Skin = Skin.Hook;
            const float z = 4.096f;
            var ring = new List<Vector3>();
            int round = s.Level == 0 ? 12 : 6;
            for (int i = 0; i <= round; i++) { float a = i * Mathf.PI * 2f / round; ring.Add(new Vector3(0f, 0.560f + 0.023f * Mathf.Cos(a), z + 0.023f * Mathf.Sin(a))); }
            if (s.Level < 2) Forged(s, 0.0095f, ring, Vector3.right, t => 1f, 1.2f);
            // Forged hook: thin at the neck, thickest where it carries, pointed at its end.
            var way = new List<Vector3> { new Vector3(0f, 0.542f, z), new Vector3(0f, 0.505f, z) };
            int n = s.Level == 0 ? 13 : s.Level == 1 ? 6 : 4;
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(68f, -192f, i / (float)n) * Mathf.Deg2Rad; way.Add(new Vector3(0.004f + 0.056f * Mathf.Cos(a), 0.408f + 0.056f * Mathf.Sin(a), z)); }
            Forged(s, 0.0165f, way, Vector3.forward, t => t < 0.62f ? Mathf.Lerp(0.72f, 1.25f, t / 0.62f) : Mathf.Lerp(1.25f, 0.48f, (t - 0.62f) / 0.38f), 0.72f);
            // Spring latch that keeps the load in.
            s.Skin = Skin.Zinc;
            Vector3 top = new Vector3(0.010f, 0.478f, z), tip = new Vector3(-0.047f, 0.424f, z);
            s.Place((top + tip) * 0.5f, Sculpt.Facing(tip - top)).Box((tip - top).magnitude, 0.006f, 0.017f, 0.001f);
            s.Bar(top - Vector3.forward * 0.014f, top + Vector3.forward * 0.014f, 0.005f, 0f, 6);
        }

        private static void Bar(Sculpt s)
        {
            s.Skin = Skin.Black;
            s.Home();
            // Main hoop, leaning back a little, with cut shoulders.
            Vector3 a = new Vector3(0.545f, 0.585f, 3.945f), b = new Vector3(0.545f, 0.965f, 3.925f), c = new Vector3(0.400f, 1.120f, 3.905f);
            Vector3 L(Vector3 p) => new Vector3(-p.x, p.y, p.z);
            s.Kept(2, () =>
            {
                s.Pipe(0.028f, 0.09f, a, b, c, L(c), L(b), L(a));
                s.Bar(new Vector3(-0.545f, 0.860f, 3.930f), new Vector3(0.545f, 0.860f, 3.930f), 0.021f, 0f, 10);
            });
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                s.Home();
                s.Kept(2, () => s.Pipe(0.022f, 0.08f, new Vector3(0.545f, 0.945f, 3.925f), new Vector3(1.060f, 0.900f, 3.840f), new Vector3(1.205f, 0.800f, 3.745f), new Vector3(1.205f, 0.585f, 3.735f)));
                // Wires in front of the lamps.
                foreach (float x in new[] { 0.72f, 0.875f, 1.03f }) s.Bar(new Vector3(x, 0.590f, 3.930f + Swept(x) * 0.8f), new Vector3(x, 0.925f - (x - 0.545f) * 0.085f, 3.925f - (x - 0.545f) * 0.165f), 0.0075f, 0f, 6);
                // Feet with bolts, brace to the back.
                s.Place(0.545f, 0.594f, 3.945f).Box(0.115f, 0.012f, 0.115f, 0.003f);
                s.Bar(new Vector3(0.545f, 0.900f, 3.925f), new Vector3(0.560f, 0.590f, 3.880f), 0.014f, 0f, 8);
                s.Skin = Skin.Zinc;
                foreach (float x in new[] { 0.503f, 0.587f }) foreach (float z in new[] { 3.903f, 3.987f }) s.Bolt(new Vector3(x, 0.600f, z), Vector3.up, 0.009f);
            });
        }
    }
}
