using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// What covers the ground so that none of it lies bare: in the shade of trees bilberries, ferns, moss, dead wood, roots and litter, in the open
    /// rough grass. A second list dresses the roads: loose stones, and tufts and crumbs that break up the line of the edge.
    /// None of it has a body, so hard things stand up less than 8 cm. Higher ones are only where no wheel can be: on banks steeper than 45 degrees,
    /// between two trunks closer together than the truck is wide, and the fallen trunks of <see cref="Stands"/>, which keep 6 m from every road.
    /// Soft plants bend under wheels.
    /// </summary>
    public class ForestFloor
    {
        private enum K { Carpet, Meadow, Fern, Bush, Sapling, Branch, Log, Stump, Roots, Moss, Stone, Litter, Shade, BankRoots }
        private enum E { Coarse, Fine, Tuft, Litter }

        private const float Step = 0.5f, EdgeStep = 0.4f, Highest = 0.070f, Wall = 0.70f, TruckWidth = 2.5f;
        private readonly Land _land;
        private readonly GroundMap _map;
        private readonly Dictionary<Collider, int> _floors = new Dictionary<Collider, int>(); // 0 not ground, 1 field, 2 land
        private readonly Dictionary<Vector2Int, List<Vector4>> _trunks = new Dictionary<Vector2Int, List<Vector4>>(); // x, z, size, turn; per square
        private readonly Dictionary<Vector2Int, List<Vector2>> _between = new Dictionary<Vector2Int, List<Vector2>>();
        private readonly Scatter.Kind _shade;
        private readonly GroundCover _cover;
        private readonly Scatter.Kind[] _own;
        private readonly List<Vector4> _taken = new List<Vector4>();
        private readonly Dictionary<Vector2Int, List<Stands.Log>> _logs = new Dictionary<Vector2Int, List<Stands.Log>>();
        private readonly Dictionary<Vector2Int, List<Vector4>> _boulders = new Dictionary<Vector2Int, List<Vector4>>(); // x, z, size, turn
        private readonly Stands _stands;
        private readonly List<Vector3> _near = new List<Vector3>(), _solid = new List<Vector3>();
        private bool _shades;
        public readonly Scatter Floor, Roads;
        public int Safe { get; private set; }

        /// <summary>Whether the round shades below things are drawn.</summary>
        public bool Shades { set => _shades = value; }

        /// <summary>Which of the two layers of plants are drawn. They are one list, so that they do not stand inside each other.</summary>
        public void Show(bool floor, bool cover)
        {
            foreach (Scatter.Kind k in _own) k.Hidden = !floor;
            _shade.Hidden = !floor || !_shades;
            foreach (Scatter.Kind k in _cover.Kinds) k.Hidden = !cover;
        }

        /// <param name="trees">x, z, size of every tree that has a body.</param>
        /// <param name="stands">Trees, boulders and trunks without one: they get roots and shade, but no place counts as safe because of them.</param>
        public ForestFloor(Land land, GroundMap map, GroundCover cover, List<Vector3> trees, Stands stands, Material plant, Material stone, Material wood, Material moss, Material gravel, Material shade)
        {
            _land = land;
            _map = map;
            foreach (Vector3 t in trees) Put(_trunks, t.x, t.y, new Vector4(t.x, t.y, t.z, t.x * 7.3f + t.y * 3.1f));
            _stands = stands;
            foreach (Stands.Tree t in stands.Trees) Put(_trunks, t.At.x, t.At.z, new Vector4(t.At.x, t.At.z, t.Size, t.Turn));
            foreach (Stands.Boulder b in stands.Boulders) Put(_boulders, b.At.x, b.At.z, new Vector4(b.At.x, b.At.z, b.Size, b.Turn));
            foreach (Stands.Log l in stands.Logs) Put(_logs, l.At.x, l.At.z, l);
            for (int i = 0; i < trees.Count; i++)
                for (int k = i + 1; k < trees.Count; k++)
                {
                    // The truck cannot get between these two, so a stump there needs no body.
                    float dx = trees[k].x - trees[i].x, dz = trees[k].y - trees[i].y, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < 1.1f || d > TruckWidth - 0.1f) continue;
                    Put(_between, trees[i].x + dx * 0.5f, trees[i].y + dz * 0.5f, new Vector2(trees[i].x + dx * 0.5f, trees[i].y + dz * 0.5f));
                    Safe++;
                }

            Scatter.Kind Of(Mesh near, Mesh far, float swap, float end, Material m, Mesh plainest = null, float last = float.MaxValue) => new Scatter.Kind { Near = near, Far = far, Plainest = plainest, Swap = swap, Last = last, End = end, Material = m };
            var kinds = new Scatter.Kind[14];
            kinds[(int)K.Carpet] = Of(GroundShapes.Carpet(61, 95, 22, 1f, false), GroundShapes.Carpet(61, 46, 12, 1.75f, true), 8.5f, 46f, plant, GroundShapes.Carpet(61, 15, 5, 3.0f, true), 19f);
            kinds[(int)K.Meadow] = Of(GroundShapes.Meadow(62, 60, 2, 0.0050f), GroundShapes.Meadow(62, 34, 1, 0.0080f), 7.5f, 46f, plant, GroundShapes.Meadow(62, 14, 1, 0.016f), 19f);
            kinds[(int)K.Fern] = Of(GroundShapes.TallFern(63, 9, 15, false), GroundShapes.TallFern(63, 8, 8, true), 9f, 44f, plant, GroundShapes.TallFern(63, 6, 4, true), 21f);
            kinds[(int)K.Bush] = Of(GroundShapes.Bush(64, 11, 17, 1f, false), GroundShapes.Bush(64, 11, 9, 1.45f, true), 10f, 48f, plant, GroundShapes.Bush(64, 9, 4, 2.3f, true), 24f);
            kinds[(int)K.Sapling] = Of(GroundShapes.YoungFir(65, 10, 7, 7), GroundShapes.YoungFir(65, 8, 5, 3), 13f, 60f, plant, GroundShapes.YoungFir(65, 8, 4, 2), 27f);
            kinds[(int)K.Branch] = Of(GroundShapes.Branch(66, false), GroundShapes.Branch(66, true), 8f, 34f, plant);
            kinds[(int)K.Log] = Of(GroundShapes.DeadLog(67, 8, 11), GroundShapes.DeadLog(67, 4, 6), 13f, 55f, wood);
            kinds[(int)K.Stump] = Of(GroundShapes.Stump(68, 16), GroundShapes.Stump(68, 8), 12f, 50f, wood);
            kinds[(int)K.Roots] = Of(GroundShapes.Roots(69, 7, 6), GroundShapes.Roots(69, 6, 2), 9f, 34f, wood);
            kinds[(int)K.Moss] = Of(GroundShapes.Moss(70, 4, 13), GroundShapes.Moss(70, 2, 8), 8f, 36f, moss);
            kinds[(int)K.Stone] = Of(GroundShapes.Stone(71, 2, 0.6f, 0.05f), GroundShapes.Stone(71, 1, 0.6f, 0f), 8f, 38f, stone, GroundShapes.Stone(71, 0, 0.6f, 0f), 18f);
            kinds[(int)K.Litter] = Of(GroundShapes.Litter(72, 70, 26, 1), GroundShapes.Litter(72, 12, 22, 0), 4.5f, 13f, plant);
            kinds[(int)K.Shade] = _shade = Of(GroundShapes.Shadow(), GroundShapes.Shadow(), 60f, 50f, shade);
            kinds[(int)K.BankRoots] = Of(GroundShapes.BankRoots(73, 5, 5), GroundShapes.BankRoots(73, 4, 2), 7f, 26f, wood);
            kinds[(int)K.Sapling].High = 2.2f;
            kinds[(int)K.Sapling].Hides = true;
            kinds[(int)K.Bush].High = kinds[(int)K.Log].High = kinds[(int)K.Roots].High = kinds[(int)K.BankRoots].High = 2.0f;
            _own = kinds;
            _cover = cover;
            var both = new Scatter.Kind[kinds.Length + cover.Kinds.Length];
            kinds.CopyTo(both, 0);
            cover.Kinds.CopyTo(both, kinds.Length);
            Floor = new Scatter(both, (x, z, found) =>
            {
                Fill(x, z, found);
                _taken.Clear();
                foreach ((int kind, Piece p) in found)
                {
                    (float wide, float share) = (K)kind == K.Meadow ? (0.35f, 0.15f) : (K)kind == K.Carpet ? (0.45f, 0.45f) : (K)kind == K.Fern ? (0.35f, 0.5f) : (K)kind == K.Bush ? (0.40f, 0.6f) : (K)kind == K.Moss || (K)kind == K.Stone ? (0.42f, 1f) : (0f, 0f);
                    if (wide > 0f) _taken.Add(new Vector4(p.At.x, p.At.z, wide * p.Size, share));
                }
                cover.Fill(x, z, kinds.Length, _taken, found);
            });

            var edges = new Scatter.Kind[4];
            edges[(int)E.Coarse] = Of(GroundShapes.Pebbles(81, 11, 5, 0.045f), GroundShapes.Pebbles(81, 7, 4, 0.050f), 6f, 28f, gravel);
            edges[(int)E.Fine] = Of(GroundShapes.Pebbles(82, 15, 4, 0.018f), GroundShapes.Pebbles(82, 8, 3, 0.020f), 5f, 15f, gravel);
            edges[(int)E.Tuft] = Of(GroundShapes.Grass(83, 30, 3, 0.0040f, 0.19f), GroundShapes.Grass(83, 13, 1, 0.0080f, 0.19f), 6.5f, 34f, plant);
            edges[(int)E.Litter] = Of(GroundShapes.Litter(84, 34, 24, 0), GroundShapes.Litter(84, 6, 16, 0), 4.5f, 13f, plant);
            Roads = new Scatter(edges, FillRoads);
        }

        private static void Put<T>(Dictionary<Vector2Int, List<T>> into, float x, float z, T what)
        {
            var square = new Vector2Int(Mathf.FloorToInt(x / Scatter.Side), Mathf.FloorToInt(z / Scatter.Side));
            if (!into.TryGetValue(square, out List<T> here)) into[square] = here = new List<T>();
            here.Add(what);
        }

        private static uint Next(ref uint state)
        {
            unchecked { state = state * 1664525u + 1013904223u; uint h = state; h = (h ^ (h >> 15)) * 2246822519u; return h ^ (h >> 13); }
        }

        /// <summary>Where the ground is that wheels touch. False where something else stands, or mud lies.</summary>
        private bool Ground(float x, float z, out RaycastHit hit)
        {
            if (!Physics.Raycast(new Vector3(x, 260f, z), Vector3.down, out hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
            if (_floors.TryGetValue(hit.collider, out int floor)) return floor != 0;
            var zone = hit.collider.GetComponentInParent<SurfaceZone>();
            floor = zone == null || zone.mud != null ? 0 : zone.land != null ? 2 : hit.collider.name == "Ground" || hit.collider.name == "Mound" ? 1 : 0;
            return (_floors[hit.collider] = floor) != 0;
        }

        /// <summary>How far the ground falls below the plane at a place, at most, along a line of this half length: there a flat thing would stand up.</summary>
        private float Hollow(RaycastHit at, float turn, float half)
        {
            float most = 0f;
            for (int i = 0; i < 27; i++)
            {
                float way = half * (i % 9 - 4) * 0.25f, beside = (i / 9 - 1) * 0.16f;
                // The long side of a log or branch is its x axis.
                float x = at.point.x + Mathf.Cos(turn) * way + Mathf.Sin(turn) * beside, z = at.point.z - Mathf.Sin(turn) * way + Mathf.Cos(turn) * beside;
                if (!Ground(x, z, out RaycastHit there)) return 9f;
                most = Mathf.Max(most, Vector3.Dot(at.point - there.point, at.normal));
            }
            return most;
        }

        /// <summary>The same for something round: how far the ground falls below its plane anywhere up to this radius.</summary>
        private float Drop(RaycastHit at, float radius)
        {
            float most = 0f;
            for (int i = 0; i < 16; i++)
            {
                float turn = i * 0.7854f, away = i < 8 ? radius : radius * 0.55f, x = at.point.x + Mathf.Cos(turn) * away, z = at.point.z + Mathf.Sin(turn) * away;
                if (!Ground(x, z, out RaycastHit there)) return 9f;
                most = Mathf.Max(most, Vector3.Dot(at.point - there.point, at.normal));
            }
            return most;
        }

        private bool Field(float x, float z) => x > _land.FlatMinX && x < _land.FlatMaxX && z > _land.FlatMinZ && z < _land.FlatMaxZ;

        /// <summary>Metres beyond the edge of the nearest road, and that road's ground.</summary>
        private float Edge(float x, float z, bool field, out float offset, out Core.Ground road)
        {
            offset = 9f;
            road = Core.Ground.Gravel;
            if (field) { offset = _map.Way(x, z); return offset - 1.9f; }
            Place place = _land.At(x, z);
            if (place.Route < 0) return 9f;
            Route route = _land.Routes[place.Route];
            road = route.Ground;
            offset = Mathf.Abs(place.Offset);
            return offset - route.Half(place.Along, place.Offset);
        }

        private void Fill(float x0, float z0, List<(int, Piece)> found)
        {
            unchecked
            {
                uint state = (uint)(Mathf.RoundToInt(x0) * 83492791 ^ Mathf.RoundToInt(z0) * 27644437);
                float R() => (Next(ref state) & 0xffffffu) / 16777216f;
                var square = new Vector2Int(Mathf.RoundToInt(x0 / Scatter.Side), Mathf.RoundToInt(z0 / Scatter.Side));
                if (_trunks.TryGetValue(square, out List<Vector4> trunks)) foreach (Vector4 t in trunks) Foot(t, R(), found);
                if (_between.TryGetValue(square, out List<Vector2> between))
                    foreach (Vector2 b in between)
                    {
                        if (!Ground(b.x, b.y, out RaycastHit hit)) continue;
                        found.Add(((int)K.Stump, new Piece { At = hit.point, Size = 0.8f + 0.4f * R(), Turn = R() * 6.283f, LeanX = hit.normal.x * 0.3f, LeanZ = hit.normal.z * 0.3f, Look = Piece.Looks(R(), _map.Hidden(b.x, b.y), R()) }));
                        Dark(found, hit, 1.5f, 0f);
                    }

                if (_boulders.TryGetValue(square, out List<Vector4> boulders))
                    foreach (Vector4 b in boulders) if (Ground(b.x, b.y, out RaycastHit hit)) Dark(found, hit, b.z * 1.7f, b.w);
                if (_logs.TryGetValue(square, out List<Stands.Log> logs))
                    foreach (Stands.Log l in logs) found.Add(((int)K.Log, new Piece { At = l.At, Size = l.Size, Turn = l.Turn, LeanX = l.Up.x, LeanZ = l.Up.z, Look = Piece.Looks(0.2f, _map.Hidden(l.At.x, l.At.z), R()) }));
                _near.Clear();
                foreach (Vector3 g in _stands.Groups) if (Mathf.Abs(g.x - x0 - 2f) < g.z + 6f && Mathf.Abs(g.y - z0 - 2f) < g.z + 6f) _near.Add(g);
                _solid.Clear();
                foreach (Stands.Boulder b in _stands.Boulders) if (Mathf.Abs(b.At.x - x0 - 2f) < 4f && Mathf.Abs(b.At.z - z0 - 2f) < 4f) _solid.Add(new Vector3(b.At.x, b.At.z, b.Size * 0.36f));

                for (float dz = 0f; dz < Scatter.Side - 0.01f; dz += Step)
                for (float dx = 0f; dx < Scatter.Side - 0.01f; dx += Step)
                {
                    float x = x0 + dx + R() * Step, z = z0 + dz + R() * Step, pick = R(), size = R(), turn = R() * 6.2831f, tone = R(), dry = R();
                    bool field = Field(x, z);
                    float edge = Edge(x, z, field, out _, out Core.Ground road);
                    if (edge < 0.2f) continue; // the road has its own list
                    Color here = _map.At(x, z);
                    float hidden = _map.Hidden(x, z), poor = !field && road == Core.Ground.Sand && edge < 14f ? 0.12f : !field && road == Core.Ground.Rock && edge < 14f ? 0.30f : 1f;
                    // The forest is where trees hide the sky, and the strip between them; right below the boughs little grows.
                    // Thickets stand between them as well: where one bush grows, more do.
                    float thicket = field ? 0f : Mathf.Clamp01((Land.Noise(x * 0.075f + 7f, z * 0.075f + 53f) + 0.45f * Land.Noise(x * 0.21f, z * 0.21f + 11f) + 0.02f) * 3.2f), grouped = Grouped(x, z), forest, below = Mathf.Clamp01(here.g * 1.5f - 0.35f), patch = Mathf.Clamp01(0.5f + 1.1f * Land.Noise(x * 0.23f + 13f, z * 0.23f + 31f));
                    if (Inside(x, z)) continue;
                    // Undergrowth is thickest at the feet of a group.
                    thicket = Mathf.Max(thicket, grouped);
                    forest = Mathf.Clamp01(hidden * 2.4f + 0.55f * thicket);
                    float green = Mathf.Clamp01(here.r * 0.9f + 0.45f) * poor * (field ? 0.75f : 1f), beside = Mathf.Clamp01(1.6f - edge * 0.5f);

                    float carpet = 0.36f * green * Mathf.Clamp01(forest * 0.95f + 0.12f) * Mathf.Lerp(0.45f, 1f, patch) * (1f - 0.62f * below);
                    float meadow = 0.40f * green * (1f - forest) * Mathf.Lerp(0.55f, 1f, 1f - patch);
                    float fern = 0.060f * green * Mathf.Clamp01(forest * 1.2f + 0.10f + 0.35f * beside) * (0.25f + 0.75f * patch) * (1f + 1.4f * thicket) * (1f - 0.35f * below);
                    float bush = edge < 1.5f ? 0f : 0.016f * green * Mathf.Clamp01(0.25f + forest) * (0.4f + 2.6f * thicket);
                    float sapling = edge < 2.5f || field ? 0f : 0.0060f * poor * (0.35f + 2.9f * thicket);
                    float branch = 0.030f * (0.12f + forest) * poor, log = field ? 0f : 0.0050f * (0.08f + forest) * poor, stump = field ? 0f : 0.0030f * forest;
                    float moss = 0.095f * forest * poor * Mathf.Clamp01(1.25f - patch), stone = 0.028f + 0.02f * forest, litter = 0.30f * forest * poor * (0.45f + 0.8f * below);
                    // Rain and light come down on the edge of the road: it is the greenest strip, and there earth and stones show in the banks.
                    float more = field ? 1f : 1f + 0.9f * beside;
                    (float dried, float high, float dense) = GroundMap.Patch(x, z, dry);
                    float free = field ? 1f - _map.Worked(x, z) : 1f; // of trucks that load there
                    carpet *= more * free;
                    meadow *= more * (0.12f + 0.88f * free);
                    fern *= free;
                    bush *= free;
                    stone *= more * more;
                    K kind;
                    if ((pick -= carpet) < 0f) kind = K.Carpet;
                    else if ((pick -= meadow) < 0f) kind = K.Meadow;
                    else if ((pick -= fern) < 0f) kind = K.Fern;
                    else if ((pick -= bush) < 0f) kind = K.Bush;
                    else if ((pick -= sapling) < 0f) kind = K.Sapling;
                    else if ((pick -= branch) < 0f) kind = K.Branch;
                    else if ((pick -= log) < 0f) kind = K.Log;
                    else if ((pick -= stump) < 0f) kind = K.Stump;
                    else if ((pick -= moss) < 0f) kind = K.Moss;
                    else if ((pick -= stone) < 0f) kind = K.Stone;
                    else if ((pick -= litter) < 0f) kind = K.Litter;
                    else if (pick < meadow * (dense - 1f)) kind = K.Meadow; // what is dense takes places that were free, so that all else stays where it is
                    else
                    {
                        if (!field && road == Core.Ground.WetEarth && edge < 4.5f) Bank(x, z, edge, turn, size, tone, hidden, found);
                        continue;
                    }

                    if (kind == K.Meadow && tone * 3.77f % 1f > dense) continue;
                    if (!Ground(x, z, out RaycastHit hit)) continue;
                    Vector3 up = hit.normal;
                    bool wall = up.y < Wall; // steeper than 45 degrees: no tyre holds there
                    if (Land.Snow(x, hit.point.y, z) > 0.3f && kind != K.Stone) continue;
                    // On cut banks only what holds on with its roots, and stones that stick in the earth.
                    if (up.y < 0.42f || up.y < 0.56f && (kind == K.Bush || kind == K.Sapling || kind == K.Branch || kind == K.Log || kind == K.Litter)) continue;
                    var piece = new Piece { At = hit.point, Size = 1f, Turn = turn, Look = Piece.Looks(kind == K.Carpet || kind == K.Meadow || kind == K.Fern || kind == K.Bush ? dried * (kind == K.Fern ? 0.5f : 1f) * (1f - 0.5f * hidden) : dry, hidden, tone) };
                    float lean = 1f, dark = 0f;
                    switch (kind)
                    {
                        case K.Carpet: piece.Size = Mathf.Lerp(0.75f, 1.25f, size) * (0.75f + 0.35f * green); lean = wall ? 0.6f : 1f; break;
                        case K.Meadow: piece.Size = Mathf.Lerp(0.75f, 1.35f, size) * (0.65f + 0.45f * green) * (0.66f + 0.55f * (1f - patch)) * high; lean = wall ? 0.4f : 0.8f; break; // knee-high here, short there
                        case K.Fern: piece.Size = Mathf.Lerp(0.65f, 1.25f, size) * (edge < 0.8f ? 0.75f : 1f); lean = 0.4f; dark = 1.15f; break;
                        case K.Bush: piece.Size = Mathf.Lerp(0.6f, 1.2f, size); lean = 0.2f; dark = 1.2f; break;
                        case K.Sapling: piece.Size = Mathf.Lerp(0.45f, 1.6f, size * size); lean = 0f; dark = 1.0f; break;
                        case K.Branch:
                            piece.Size = Mathf.Lerp(0.6f, 2.0f, size);
                            if (Mathf.Max(Hollow(hit, turn, piece.Size * 0.55f), Drop(hit, piece.Size * 0.4f)) + GroundShapes.BranchHeight * piece.Size > Highest) continue;
                            break;
                        case K.Log:
                        {
                            piece.Size = Mathf.Lerp(0.6f, 1.15f, size);
                            float thick = GroundShapes.LogRadius * piece.Size * 1.13f, hollow = Hollow(hit, turn, 1.85f * piece.Size);
                            if (wall ? hollow > 0.5f || edge < 0.8f : hollow > 0.05f) continue;
                            piece.At += up * (wall ? thick * 0.55f - hollow : Highest - hollow - thick);
                            dark = wall ? 0f : 0.9f;
                            break;
                        }
                        case K.Stump:
                            piece.Size = Mathf.Lerp(0.75f, 1.35f, size);
                            if (wall && edge < 0.8f) continue;
                            lean = wall ? 0.35f : 1f;
                            dark = wall ? 0f : 1.3f;
                            if (wall) break;
                            float falls = Drop(hit, 0.5f * piece.Size);
                            if (falls > 0.12f) continue;
                            piece.At += up * (Highest - falls - (GroundShapes.StumpHeight + 0.09f) * piece.Size); // rotted down to the roots
                            break;
                        case K.Moss: piece.Size = Mathf.Lerp(0.18f, 0.55f, size * size); piece.At += up * (-0.004f - Drop(hit, piece.Size * 0.5f)); break;
                        case K.Stone:
                            piece.Size = Mathf.Lerp(0.09f, 0.62f, size * size * size);
                            // Half as high as wide at most, and the larger the deeper in the ground.
                            piece.At += up * (Mathf.Min(piece.Size * 0.30f * Mathf.Lerp(0.5f, 1f, dry), Highest) - piece.Size * 0.30f - Drop(hit, piece.Size * 0.5f));
                            if (piece.Size > 0.25f) dark = piece.Size * 1.5f;
                            break;
                        case K.Litter: piece.Size = Mathf.Lerp(0.8f, 1.4f, size); break;
                    }
                    piece.LeanX = up.x * lean;
                    piece.LeanZ = up.z * lean;
                    found.Add(((int)kind, piece));
                    if (dark > 0f) Dark(found, hit, dark * (kind == K.Stone ? 1f : piece.Size), turn);
                }
            }
        }

        /// <summary>What a cut bank beside a road of wet earth shows where nothing grows: thin roots that hang down it, and stones that stick in the earth.</summary>
        private void Bank(float x, float z, float edge, float turn, float size, float tone, float hidden, List<(int, Piece)> found)
        {
            bool roots = tone < 0.52f;
            if (!roots && tone > 0.85f || !Ground(x, z, out RaycastHit hit) || hit.normal.y > 0.88f || hit.normal.y < 0.35f) return;
            Vector3 up = hit.normal;
            var piece = new Piece { At = hit.point, LeanX = up.x, LeanZ = up.z, Look = Piece.Looks(size, hidden, tone * 13f % 1f) };
            if (roots)
            {
                piece.Size = Mathf.Lerp(0.6f, 1.15f, size);
                float falls = edge < 0.5f ? 9f : Drop(hit, 0.5f * piece.Size);
                if (falls > 0.08f) return; // where the bank bends away they would hang in the air
                piece.At -= up * (falls * 0.4f);
                piece.Turn = Mathf.Atan2(up.x, up.z) + (turn - 3.14f) * 0.08f; // down the slope
                found.Add(((int)K.BankRoots, piece));
                return;
            }
            piece.Size = Mathf.Lerp(0.07f, 0.42f, size * size * size);
            piece.Turn = turn;
            piece.At += up * (Mathf.Min(piece.Size * 0.12f, Highest) - piece.Size * 0.30f - Drop(hit, piece.Size * 0.5f));
            found.Add(((int)K.Stone, piece));
        }

        /// <summary>1 inside a group of trees, 0 from 2.5 m beside it on.</summary>
        private float Grouped(float x, float z)
        {
            float most = 0f;
            foreach (Vector3 g in _near) most = Mathf.Max(most, Mathf.Clamp01((g.z + 2.5f - Mathf.Sqrt((g.x - x) * (g.x - x) + (g.y - z) * (g.y - z))) / 3f));
            return most;
        }

        /// <summary>Nothing grows inside a boulder.</summary>
        private bool Inside(float x, float z)
        {
            foreach (Vector3 s in _solid) if ((s.x - x) * (s.x - x) + (s.y - z) * (s.y - z) < s.z * s.z) return true;
            return false;
        }

        /// <summary>Roots round the foot of a tree, and the dark place where it stands.</summary>
        private void Foot(Vector4 t, float tone, List<(int, Piece)> found)
        {
            // The trunk itself is in the way of a ray from above, so the ground is felt round it.
            Vector3 middle = Vector3.zero, normal = Vector3.zero;
            float low = float.MaxValue, high = float.MinValue;
            RaycastHit hit = default;
            for (int i = 0; i < 4; i++)
            {
                if (!Ground(t.x + (i == 0 ? 0.9f : i == 1 ? -0.9f : 0f), t.y + (i == 2 ? 0.9f : i == 3 ? -0.9f : 0f), out hit)) return;
                middle += hit.point * 0.25f;
                normal += hit.normal;
            }
            normal.Normalize();
            for (int i = 0; i < 4; i++)
            {
                Ground(t.x + (i == 0 ? 0.9f : i == 1 ? -0.9f : 0f), t.y + (i == 2 ? 0.9f : i == 3 ? -0.9f : 0f), out hit);
                float over = Vector3.Dot(hit.point - middle, normal);
                low = Mathf.Min(low, over);
                high = Mathf.Max(high, over);
            }
            hit.point = middle;
            hit.normal = normal;
            float size = Mathf.Min(1.35f, t.z);
            // The roots reach out up to 1.8: where the ground bends away below them, none are shown.
            if (!Lies(hit)) size = 0f;
            bool Lies(RaycastHit at)
            {
                for (int i = 0; i < 48; i++)
                {
                    float turn = i * 0.5236f, away = (1.8f - 0.4f * (i / 12)) * size;
                    if (!Ground(at.point.x + Mathf.Cos(turn) * away, at.point.z + Mathf.Sin(turn) * away, out RaycastHit there) || Vector3.Dot(at.point - there.point, at.normal) > Highest - GroundShapes.RootHeight * size * Mathf.Min(1f, i / 12 * 0.45f)) return false;
                }
                return true;
            }
            if (size > 0f && GroundShapes.RootHeight * size - low < Highest && Land.Snow(t.x, middle.y, t.y) < 0.3f)
                found.Add(((int)K.Roots, new Piece { At = middle, Size = size, Turn = t.w, LeanX = normal.x, LeanZ = normal.z, Look = Piece.Looks(0f, _map.Hidden(t.x, t.y), tone) }));
            Dark(found, hit, 2.0f * t.z, t.w);
        }

        private static void Dark(List<(int, Piece)> found, RaycastHit hit, float size, float turn)
            => found.Add(((int)K.Shade, new Piece { At = hit.point + hit.normal * 0.015f, Size = size, Turn = turn, LeanX = hit.normal.x, LeanZ = hit.normal.z }));

        /// <summary>Loose stones between and beside the tracks, fewer and finer ones in them, and tufts and crumbs over the edge.</summary>
        private void FillRoads(float x0, float z0, List<(int, Piece)> found)
        {
            unchecked
            {
                uint state = (uint)(Mathf.RoundToInt(x0) * 49979687 ^ Mathf.RoundToInt(z0) * 67867967);
                float R() => (Next(ref state) & 0xffffffu) / 16777216f;
                if (!Field(x0 + 2f, z0 + 2f) && _land.FromRoad(x0 + 2f, z0 + 2f) > 4.5f) return;
                for (float dz = 0f; dz < Scatter.Side - 0.01f; dz += EdgeStep)
                for (float dx = 0f; dx < Scatter.Side - 0.01f; dx += EdgeStep)
                {
                    float x = x0 + dx + R() * EdgeStep, z = z0 + dz + R() * EdgeStep, pick = R(), size = R(), turn = R() * 6.2831f, tone = R(), dry = R();
                    float edge = Edge(x, z, Field(x, z), out float offset, out Core.Ground road);
                    // The line of the edge wanders, as wheels and water leave it.
                    edge += 0.28f * Land.Noise(x * 0.9f + 5f, z * 0.9f) + 0.35f * Land.Noise(x * 0.27f, z * 0.27f + 17f);
                    if (edge > 1.1f) continue;
                    bool wheels = edge < 0f && (offset > 0.60f && offset < 1.5f || offset > 2.6f);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(edge - 0.05f) * 1.5f), much = road == Core.Ground.Sand ? 0.15f : road == Core.Ground.Rock ? 1.3f : 1f, hidden = _map.Hidden(x, z);
                    float coarse = (wheels ? 0f : 0.10f + 0.26f * rim) * much, fine = (wheels ? 0.07f : 0.17f) * much, tuft = road == Core.Ground.Sand || road == Core.Ground.Rock || edge < -0.45f ? 0f : 0.42f * rim, litter = edge < -0.5f ? 0.04f * hidden : 0.30f * hidden * rim;
                    E kind;
                    if ((pick -= coarse) < 0f) kind = E.Coarse;
                    else if ((pick -= fine) < 0f) kind = E.Fine;
                    else if ((pick -= tuft) < 0f) kind = E.Tuft;
                    else if ((pick -= litter) < 0f) kind = E.Litter;
                    else continue;
                    if (!Ground(x, z, out RaycastHit hit) || hit.normal.y < 0.62f || Land.Snow(x, hit.point.y, z) > 0.3f) continue;
                    (float dried, float high, _) = GroundMap.Patch(x, z, dry);
                    float lean = kind == E.Tuft ? 0.4f : 1f;
                    if ((kind == E.Coarse || kind == E.Fine) && Drop(hit, 0.5f) > 0.028f) continue; // at a break of the ground they would hang in the air
                    found.Add(((int)kind, new Piece
                    {
                        At = hit.point, Turn = turn, LeanX = hit.normal.x * lean, LeanZ = hit.normal.z * lean, Look = Piece.Looks(kind == E.Tuft ? dried : dry, hidden, tone),
                        Size = kind == E.Tuft ? Mathf.Lerp(0.55f, 1.1f, size) * high : Mathf.Lerp(0.75f, 1.3f, size),
                    }));
                }
            }
        }
    }
}
