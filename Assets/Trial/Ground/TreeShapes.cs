using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Spruces of several ages, made by code. The boughs are drawn once by a seed and then built twice, fine and plain, so that both have the same
    /// outline. Trunks are as thick as the bodies that trucks touch today, and boughs begin no lower than those of today.
    /// The fine shape also knows where each of its corners lies in the plain one: it bends into that before the two change places, so that no dots are needed.
    /// The picture of a bough lies turned over on every second one and is cut shorter on two of three, so that no two beside each other are the same.
    /// Colours of needles: how open to the sky (r), how young (g), tone (b), how much wind moves them (a).
    /// Colours of wood: tone (r), light inner wood (g), how open (b).
    /// </summary>
    public class TreeShapes
    {
        public class Kind { public string Name; public float Height, Reach, /* of the lowest boughs */ Low; public Mesh Needles, Wood, PlainNeedles, PlainWood; }

        private struct Bough { public float Y, Turn, Length, Half, Rise, Droop, Lift, Roll, Tone; }

        private struct Form { public string Name; public float Height, Crown, Reach, Narrow, Ragged, Hang; public int Boughs, Dry; public bool Dead; }

        private const float PlainWide = 1.4f;
        private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>(), _moves = new List<Vector3>(); // moves: from here to the place in the plain shape
        private readonly List<Vector2> _places = new List<Vector2>();
        private readonly List<Color32> _colors = new List<Color32>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Four that live and one that died standing. Heights at size 1; trees of the land are 0.75 to 1.45 times that.</summary>
        public static Kind[] All() => new[]
        {
            Make(new Form { Name = "full", Height = 11f, Crown = 2.3f, Reach = 2.9f, Narrow = 0.80f, Ragged = 0.25f, Hang = 1f, Boughs = 150, Dry = 4 }, 51),
            Make(new Form { Name = "tall", Height = 17f, Crown = 5.6f, Reach = 2.7f, Narrow = 0.62f, Ragged = 0.40f, Hang = 1.2f, Boughs = 150, Dry = 16 }, 52),
            Make(new Form { Name = "slim", Height = 14f, Crown = 3.4f, Reach = 1.95f, Narrow = 0.66f, Ragged = 0.35f, Hang = 1.1f, Boughs = 140, Dry = 10 }, 53),
            Make(new Form { Name = "ragged", Height = 15f, Crown = 4.4f, Reach = 3.0f, Narrow = 0.55f, Ragged = 0.75f, Hang = 1.3f, Boughs = 105, Dry = 18 }, 54),
            Make(new Form { Name = "dead", Height = 11.5f, Crown = 2.6f, Reach = 1.9f, Narrow = 0.6f, Ragged = 0.6f, Dry = 46, Dead = true }, 55),
        };

        private static Kind Make(Form f, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var boughs = new List<Bough>();
            float turn = R(0f, 6.28f), lean = R(0f, 6.28f), lobes = R(0f, 6.28f);
            for (int i = 0; i < f.Boughs; i++)
            {
                // A spiral, loosely gathered into the rings that a spruce grows each year. Closer together towards the top.
                float t = Mathf.Pow(Mathf.Max(0f, i + R(-0.4f, 0.4f)) / f.Boughs, 0.86f);
                t = Mathf.Clamp01(t);
                float ring = Mathf.Round(t * 15f) / 15f, y = Mathf.Lerp(f.Crown, f.Height - 0.8f, Mathf.Lerp(t, ring, 0.45f));
                turn += 2.39996f + R(-0.35f, 0.35f);
                float reach = f.Reach * Mathf.Pow(1f - t * 0.93f, f.Narrow + 0.15f) * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(t * 7f));
                // Fuller on the side with more light; some boughs broke, some reach further.
                float side = 1f + f.Ragged * (0.32f * Mathf.Cos(turn - lean) + 0.22f * Mathf.Sin(turn * 2f + lobes + t * 9f)), luck = R(0f, 1f);
                float length = Mathf.Max(0.35f, reach * side * (luck < f.Ragged * 0.22f ? R(0.35f, 0.6f) : R(0.82f, 1.14f)));
                boughs.Add(new Bough
                {
                    Y = y, Turn = turn, Length = length, Half = Mathf.Min(length * R(0.34f, 0.42f), 0.85f) + 0.05f,
                    Rise = Mathf.Lerp(0.02f, 0.75f, t * t) + R(-0.08f, 0.08f), Droop = Mathf.Lerp(0.62f, 0.10f, t) * R(0.75f, 1.25f), Lift = Mathf.Lerp(0.30f, 0.05f, t) * R(0.6f, 1.2f),
                    Roll = R(-0.35f, 0.35f), Tone = R(0f, 1f),
                });
            }
            var sticks = new List<Bough>();
            for (int i = 0; i < f.Dry; i++)
            {
                turn += 2.39996f + R(-0.5f, 0.5f);
                float t = (i + R(0f, 1f)) / f.Dry, y = f.Dead ? Mathf.Lerp(f.Crown, f.Height - 0.5f, t) : Mathf.Lerp(Mathf.Min(2.3f, f.Crown), f.Crown + 1.2f, t);
                float length = f.Dead ? f.Reach * (1.1f - 0.75f * t) * (R(0f, 1f) < 0.35f ? R(0.12f, 0.4f) : R(0.6f, 1.1f)) : R(0.35f, 1.5f);
                sticks.Add(new Bough { Y = y, Turn = turn, Length = length, Half = 0.028f * (1.15f - 0.6f * t), Rise = R(-0.25f, 0.15f), Droop = R(0.05f, 0.35f), Lift = R(0f, 0.15f), Roll = R(-0.5f, 0.5f), Tone = R(0.8f, 1.2f) });
            }
            var kind = new Kind { Name = f.Name, Height = f.Height, Reach = f.Reach * 1.3f, Low = Mathf.Max(0.5f, f.Crown - f.Reach * 0.5f) };
            for (int level = 0; level < 2; level++)
            {
                bool plain = level == 1;
                var wood = new TreeShapes();
                wood.Trunk(f, plain, seed);
                foreach (Bough b in sticks) wood.Dry(b, plain, f.Dead);
                Mesh trunk = wood.Build("Trunk, " + f.Name, f), needles = null;
                if (!f.Dead)
                {
                    var green = new TreeShapes();
                    for (int i = 0; i < boughs.Count; i++) if (!plain || Stays(i)) green.Green(boughs[i], f, plain, Stays(i), i);
                    green.Heart(f, plain);
                    green.Tip(f);
                    needles = green.Build("Needles, " + f.Name, f);
                }
                if (plain) { kind.PlainWood = trunk; kind.PlainNeedles = needles; } else { kind.Wood = trunk; kind.Needles = needles; }
            }
            return kind;
        }

        /// <summary>Whether a bough is there in the plain shape as well; those that are not draw back into the trunk.</summary>
        private static bool Stays(int bough) => bough % 5 != 1 && bough % 5 != 3;

        private int Point(Vector3 p, Vector3 n, Vector2 place, float r, float g, float b, float a)
        {
            _points.Add(p);
            _normals.Add(n);
            _moves.Add(Vector3.zero);
            _places.Add(place);
            _colors.Add(new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), Mathf.Clamp01(a)));
            return _points.Count - 1;
        }

        private void Quad(int a, int b, int c, int d) { _triangles.Add(a); _triangles.Add(b); _triangles.Add(c); _triangles.Add(a); _triangles.Add(c); _triangles.Add(d); }

        private Mesh Build(string name, Form f)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _places);
            mesh.SetUVs(1, _moves);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0);
            mesh.bounds = new Bounds(Vector3.up * f.Height * 0.5f, new Vector3(f.Reach * 3f, f.Height + 1f, f.Reach * 3f));
            return mesh;
        }

        private static Vector3 Out(float turn) => new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));

        private static Vector3 Way(Bough b, float t) => Out(b.Turn) * (b.Length * t * (1f - 0.12f * t)) + Vector3.up * (b.Y + b.Length * (b.Rise * t - b.Droop * t * t + b.Lift * t * t * t));

        /// <summary>How far out in the crown a place is: 0 at the trunk, 1 at its outside.</summary>
        private static float Open(Form f, Vector3 p)
        {
            float t = Mathf.Clamp01((p.y - f.Crown) / (f.Height - f.Crown)), reach = Mathf.Max(0.45f, f.Reach * Mathf.Pow(1f - t * 0.93f, f.Narrow + 0.15f));
            return Mathf.Clamp01(new Vector2(p.x, p.z).magnitude / reach);
        }

        /// <summary>How much light is left there: next to none at the trunk.</summary>
        private static float Lit(float open) => 0.20f + 0.80f * open;

        /// <summary>
        /// A bough: two sides that hang from its stem like a tent, and below the stem a curtain of twigs, as old spruces have. The curtain keeps the
        /// crown closed when it is seen from the side.
        /// </summary>
        private void Green(Bough b, Form f, bool plain, bool stays, int number)
        {
            bool turned = number % 2 == 1;
            float from = number % 3 == 1 ? 0.22f : number % 3 == 2 ? 0.10f : 0f, hangs = 0.50f * (0.7f + 0.6f * b.Tone);
            Vector2 On(float across, float t) => new Vector2(turned ? 1f - across : across, Mathf.Lerp(from, 1f, t));
            int steps = plain ? 2 : 3;
            float wide = plain ? PlainWide : 1f;
            Vector3 root = Way(b, 0f), half_ = Way(b, 0.5f), end = Way(b, 1f);
            Vector3 Plain(float t) => t < 0.5f ? Vector3.Lerp(root, half_, t * 2f) : Vector3.Lerp(half_, end, t * 2f - 1f);
            void Goes(int point, Vector3 to) { if (!plain) _moves[point] = (stays ? to : root) - _points[point]; }
            Vector3 out_ = Out(b.Turn), side = new Vector3(out_.z, 0f, -out_.x);
            int row = -1;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                Vector3 p = Way(b, t), half = side * (b.Half * wide), sag = Vector3.down * (b.Half * wide * hangs), roll = Vector3.up * (b.Roll * b.Half);
                float far = Open(f, p), open = Lit(far);
                Vector3 round = (out_ * (0.25f + 0.45f * far) + Vector3.up * 0.65f).normalized;
                int first = Point(p - half + sag - roll, (round - side * 0.6f).normalized, On(0f, t), 0.10f + 0.90f * open, t * t * 0.9f, b.Tone, t);
                Point(p, round, On(0.5f, t), open, t * t * 0.8f, b.Tone, t);
                Point(p + half + sag + roll, (round + side * 0.6f).normalized, On(1f, t), 0.10f + 0.90f * open, t * t * 0.9f, b.Tone, t);
                Vector3 later = Plain(t), beside = side * (b.Half * PlainWide), below = Vector3.down * (b.Half * PlainWide * hangs);
                Goes(first, later - beside + below - roll);
                Goes(first + 1, later);
                Goes(first + 2, later + beside + below + roll);
                if (row >= 0) { Quad(row, first, first + 1, row + 1); Quad(row + 1, first + 1, first + 2, row + 2); }
                row = first;
            }
            if (plain || b.Length < 0.9f) return;
            row = -1;
            for (int s = 0; s <= 2; s++)
            {
                float t = 0.12f + s * 0.40f;
                Vector3 p = Way(b, t);
                float open = Lit(Open(f, p));
                Vector3 n = (out_ * 0.5f + side * (b.Tone < 0.5f ? 0.6f : -0.6f) + Vector3.up * 0.2f).normalized;
                int first = Point(p, n, new Vector2(0.5f, t), 0.55f * open, 0.05f, b.Tone, t * 0.6f);
                Point(p + Vector3.down * (b.Half * 0.95f * f.Hang) + out_ * 0.06f, n, new Vector2(turned ? 0.02f : 0.98f, t), 0.80f * open, 0.35f * open, b.Tone, t);
                Goes(first, Plain(t));
                Goes(first + 1, Plain(t));
                if (row >= 0) Quad(row, first, first + 1, row + 1);
                row = first;
            }
        }

        /// <summary>Dark twigs round the trunk, so that no sky shows through the middle of the crown.</summary>
        private void Heart(Form f, bool plain)
        {
            int planes = plain ? 2 : 3, steps = 3;
            for (int k = 0; k < planes; k++)
            {
                Vector3 side = Out(k * Mathf.PI / planes + 0.4f), n = new Vector3(side.z, 0.5f, -side.x).normalized;
                int row = -1;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps, y = Mathf.Lerp(f.Crown + 0.3f, f.Height - 0.9f, t), half = f.Reach * Mathf.Pow(1f - t * 0.9f, f.Narrow + 0.2f) * 0.40f;
                    int first = Point(side * -half + Vector3.up * (y - half * 0.4f), n, new Vector2(0f, t * 2f), 0.10f, 0f, 0.3f, 0f);
                    Point(Vector3.up * y, n, new Vector2(0.5f, t * 2f), 0.02f, 0f, 0.3f, 0f);
                    Point(side * half + Vector3.up * (y - half * 0.4f), n, new Vector2(1f, t * 2f), 0.10f, 0f, 0.3f, 0f);
                    if (row >= 0) { Quad(row, first, first + 1, row + 1); Quad(row + 1, first + 1, first + 2, row + 2); }
                    row = first;
                }
            }
        }

        private void Tip(Form f)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 side = Out(i * 1.0472f) * 0.30f, at = Vector3.up * (f.Height - 1.35f), up = Vector3.up * 1.4f, n = (Vector3.up + side).normalized;
                Quad(Point(at - side, n, new Vector2(0f, 0f), 0.8f, 0.3f, 0.5f, 0.2f), Point(at - side + up, n, new Vector2(0f, 1f), 1f, 1f, 0.5f, 0.6f), Point(at + side + up, n, new Vector2(1f, 1f), 1f, 1f, 0.5f, 0.6f), Point(at + side, n, new Vector2(1f, 0f), 0.8f, 0.3f, 0.5f, 0.2f));
            }
        }

        private void Trunk(Form f, bool plain, int seed)
        {
            // 0.25 m at the foot and 0.225 at 1 m, like the bodies that the truck and the winch touch.
            var height = new List<float> { -0.4f, 0.15f, 1f, 2.2f };
            for (int i = 1; i <= (plain ? 2 : 5); i++) height.Add(Mathf.Lerp(2.2f, f.Dead ? f.Height : f.Height - 0.6f, i / (plain ? 2f : 5f)));
            int sides = plain ? 6 : 10, row = -1;
            for (int i = 0; i < height.Count; i++)
            {
                float y = height[i], t = Mathf.Clamp01((y - 1f) / (f.Height - 1f)), radius = y < 1f ? Mathf.Lerp(0.25f, 0.225f, Mathf.Clamp01(y)) : Mathf.Lerp(0.225f, f.Dead ? 0.055f : 0.015f, Mathf.Pow(t, 0.9f));
                // Only above the reach of the winch does it bend.
                float bow = Mathf.Max(0f, y - 2.2f) / f.Height;
                Vector3 middle = new Vector3(Mathf.Sin(seed), 0f, Mathf.Cos(seed)) * (bow * bow * (f.Dead ? 0.5f : 0.15f)) + Vector3.up * y;
                int first = _points.Count;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k % sides * 6.28318f / sides, uneven = 1f + 0.035f * Mathf.Sin(a * 3f + seed + y) + 0.025f * Mathf.Sin(a * 5f - y * 2f);
                    bool broken = f.Dead && i == height.Count - 1;
                    Vector3 o = Out(a);
                    float jag = broken ? 0.35f * Mathf.Abs(Mathf.Sin(a * 2.5f + seed)) : 0f;
                    // Below the crown the trunk is half in the open, inside it dark.
                    float open = f.Dead ? 0.9f : Mathf.Lerp(0.75f, 0.12f, Mathf.Clamp01((y - f.Crown + 1.2f) / 1.6f));
                    Point(middle + o * (radius * uneven) + Vector3.up * jag, o, new Vector2(k / (float)sides, y / 1.6f), 0.5f + 0.1f * Mathf.Sin(a * 2f + seed), f.Dead ? 0.65f : broken ? 1f : 0f, open * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(y / 0.9f)), 0f);
                }
                if (row >= 0) for (int k = 0; k < sides; k++) Quad(row + k, row + k + 1, first + k + 1, first + k);
                row = first;
            }
        }

        /// <summary>A bare branch with a few twigs.</summary>
        private void Dry(Bough b, bool plain, bool dead)
        {
            Vector3 out_ = Out(b.Turn), side = new Vector3(out_.z, 0f, -out_.x);
            float grey = dead ? 0.75f : 0.35f, open = dead ? 0.9f : 0.45f;
            void Stick(Vector3 from, Vector3 to, float thick)
            {
                Vector3 along = (to - from).normalized, u = Vector3.Cross(along, Vector3.up).normalized, v = Vector3.Cross(u, along);
                if (plain)
                {
                    // One flat sliver; the shader shows both sides.
                    int first = Point(from + v * thick, u, new Vector2(0f, 0f), 0.5f * b.Tone, grey, open, 0f);
                    Point(from - v * thick, u, new Vector2(0.1f, 0f), 0.4f * b.Tone, grey, open, 0f);
                    Point(to, u, new Vector2(0.05f, 0.5f), 0.5f * b.Tone, grey, open, 0f);
                    _triangles.Add(first); _triangles.Add(first + 1); _triangles.Add(first + 2);
                    return;
                }
                int ring = _points.Count;
                for (int e = 0; e < 2; e++)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 n = u * Mathf.Cos(k * 2.0944f) + v * Mathf.Sin(k * 2.0944f);
                        Point((e == 0 ? from : to) + n * (e == 0 ? thick : thick * 0.45f), n, new Vector2(k * 0.05f, e * 0.6f), 0.5f * b.Tone, grey, open * (0.8f + 0.2f * n.y), 0f);
                    }
                for (int k = 0; k < 3; k++) { int m = (k + 1) % 3; Quad(ring + k, ring + 3 + k, ring + 3 + m, ring + m); }
            }
            Vector3 a = Way(b, 0f), c = Way(b, 0.55f) + side * (b.Roll * 0.12f * b.Length), d = Way(b, 1f);
            if (plain) Stick(a, d, b.Half * 1.2f); else { Stick(a, c, b.Half); Stick(c, d, b.Half * 0.6f); }
            if (b.Length < 0.6f) return;
            for (int i = 0; i < (dead ? 4 : 2); i++)
            {
                float t = 0.35f + 0.16f * i, way = i % 2 == 0 ? 1f : -1f, length = b.Length * (0.42f - 0.06f * i);
                Vector3 from = Way(b, t) + side * (b.Roll * 0.12f * b.Length * Mathf.Clamp01(1f - Mathf.Abs(t - 0.55f) * 2f));
                Stick(from, from + (out_ * 0.7f + side * way * 0.75f + Vector3.down * (0.15f + 0.4f * b.Droop)) * length, b.Half * 0.38f);
            }
        }
    }
}
