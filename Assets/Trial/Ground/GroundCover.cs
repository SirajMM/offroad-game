using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The rules for what stands and lies on the ground: grass between and beside the wheel tracks, ferns and low plants in the shade, stones on
    /// gravel and below slopes, twigs and needles under firs. Nothing where wheels go. Looks only: nothing here is taller than what a truck
    /// rolls over without noticing, but for young firs, which stand well off the road.
    /// </summary>
    public class GroundCover
    {
        private enum K { Grass, Tall, Fern, Low, YoungFir, Stone, Slab, Twig, FirTwig, Needles }

        private const float Step = 0.4f;
        private readonly Land _land;
        private readonly GroundMap _map;
        private readonly Dictionary<Collider, int> _floors = new Dictionary<Collider, int>(); // 0 not ground, 1 field, 2 land
        /// <summary>The kinds of this layer; <see cref="ForestFloor"/> draws them together with its own.</summary>
        public readonly Scatter.Kind[] Kinds;

        public GroundCover(Land land, GroundMap map, Material plant, Material stone)
        {
            _land = land;
            _map = map;
            Scatter.Kind Of(Mesh near, Mesh far, float swap, float end, Material m, Mesh plainest = null, float last = float.MaxValue) => new Scatter.Kind { Near = near, Far = far, Plainest = plainest, Swap = swap, Last = last, End = end, Material = m };
            Scatter.Kind[] kinds = Kinds = new Scatter.Kind[10];
            kinds[(int)K.Grass] = Of(GroundShapes.Grass(1, 26, 3, 0.0042f, 0.17f), GroundShapes.Grass(1, 18, 2, 0.0056f, 0.17f), 5.5f, 32f, plant, GroundShapes.Grass(1, 11, 1, 0.0080f, 0.17f), 11f);
            kinds[(int)K.Tall] = Of(GroundShapes.Grass(2, 26, 4, 0.0045f, 0.36f), GroundShapes.Grass(2, 20, 2, 0.0055f, 0.36f), 7f, 44f, plant, GroundShapes.Grass(2, 10, 2, 0.008f, 0.36f), 12f);
            kinds[(int)K.Fern] = Of(GroundShapes.Fern(3, 8, 11), GroundShapes.Fern(3, 6, 4), 8f, 36f, plant);
            kinds[(int)K.Low] = Of(GroundShapes.Low(4, 12, 6), GroundShapes.Low(4, 7, 3), 6f, 26f, plant);
            kinds[(int)K.YoungFir] = Of(GroundShapes.YoungFir(5, 9, 7, 7), GroundShapes.YoungFir(5, 7, 5, 3), 12f, 50f, plant, GroundShapes.YoungFir(5, 7, 4, 2), 27f);
            kinds[(int)K.Stone] = Of(GroundShapes.Stone(6, 1, 0.75f, 0f), GroundShapes.Stone(6, 0, 0.75f, 0f), 9f, 30f, stone);
            kinds[(int)K.Slab] = Of(GroundShapes.Stone(7, 1, 0.45f, 0f), GroundShapes.Stone(7, 0, 0.45f, 0f), 9f, 30f, stone);
            kinds[(int)K.Twig] = Of(GroundShapes.Twig(8, 5, false), GroundShapes.Twig(8, 3, false), 6f, 20f, plant);
            kinds[(int)K.FirTwig] = Of(GroundShapes.Twig(9, 3, true), GroundShapes.Twig(9, 3, true), 6f, 15f, plant);
            kinds[(int)K.Needles] = Of(GroundShapes.Needles(10, 46), GroundShapes.Needles(10, 20), 4f, 9f, plant);
            kinds[(int)K.YoungFir].High = 2.2f;
            kinds[(int)K.YoungFir].Hides = true;
        }

        private static uint Next(ref uint state)
        {
            unchecked { state = state * 1664525u + 1013904223u; uint h = state; h = (h ^ (h >> 15)) * 2246822519u; return h ^ (h >> 13); }
        }

        /// <param name="first">Number of the first kind of this layer in the list.</param>
        /// <param name="taken">Where dense plants of the forest floor stand already (x, z, radius, share that is left out): grass inside them would hardly be seen.</param>
        public void Fill(float x0, float z0, int first, List<Vector4> taken, List<(int, Piece)> found)
        {
            unchecked
            {
                uint state = (uint)(Mathf.RoundToInt(x0) * 73856093 ^ Mathf.RoundToInt(z0) * 19349663);
                float R() => (Next(ref state) & 0xffffffu) / 16777216f;
                // How the ground lies here, once for the square: below a slope, stones collect.
                float middle = _land.Natural(x0 + 2f, z0 + 2f), foot = Mathf.Clamp01((_land.Natural(x0 + 8f, z0 + 2f) + _land.Natural(x0 - 4f, z0 + 2f) + _land.Natural(x0 + 2f, z0 + 8f) + _land.Natural(x0 + 2f, z0 - 4f) - 4f * middle - 0.6f) * 0.35f);
                for (float dz = 0f; dz < Scatter.Side - 0.01f; dz += Step)
                for (float dx = 0f; dx < Scatter.Side - 0.01f; dx += Step)
                {
                    float x = x0 + dx + R() * Step, z = z0 + dz + R() * Step, pick = R(), size = R(), turn = R() * 6.2831f, tone = R(), dry = R();
                    Color here = _map.At(x, z);
                    bool field = x > _land.FlatMinX && x < _land.FlatMaxX && z > _land.FlatMinZ && z < _land.FlatMaxZ;
                    float offset = 9f, edge = 9f;
                    Core.Ground road = Core.Ground.Gravel;
                    if (field) { offset = _map.Way(x, z); edge = offset - 1.9f; }
                    else
                    {
                        Place place = _land.At(x, z);
                        if (place.Route >= 0)
                        {
                            Route route = _land.Routes[place.Route];
                            road = route.Ground;
                            offset = Mathf.Abs(place.Offset);
                            edge = offset - route.Half(place.Along, place.Offset);
                        }
                    }
                    // Wheels stand 1.05 m from the middle and are 0.4 m wide. In a lay-by they go everywhere.
                    bool ways = edge < 0.1f, wheels = ways && (offset > 0.55f && offset < 1.6f || offset > 2.6f);
                    if (wheels) continue;
                    float plants = here.r, litter = here.g;
                    bool sand = !field && road == Core.Ground.Sand && edge < 3f, rocky = !field && road == Core.Ground.Rock && edge < 4f;
                    if (ways) { plants = sand || rocky ? 0f : Mathf.Max(plants, 0.55f * Mathf.Clamp01(here.a * 1.6f)); litter *= 0.4f; }
                    else if (edge < 3.5f && !sand && !rocky && !field) plants = Mathf.Min(1f, plants + 0.45f * Mathf.Clamp01(3.5f - edge) * Mathf.Clamp01(here.a * 2f - 0.3f)); // most light and water is beside the road
                    if (sand) plants *= 0.25f;
                    if (rocky) plants *= 0.5f;

                    float grass = plants * Mathf.Lerp(plants, 1f, 0.6f) * 0.95f, tall = ways ? 0f : plants * plants * 0.15f * Mathf.Clamp01(edge * 1.5f), fern = ways || sand ? 0f : 0.055f * Mathf.Clamp01(plants + litter * 0.8f) * Mathf.Clamp01(litter * 2.5f + 0.15f), low = ways ? 0f : 0.10f * plants * Mathf.Clamp01(1.3f - here.a);
                    float fir = edge < 2.5f || field ? 0f : 0.0045f * Mathf.Clamp01(plants + litter), stones = (rocky ? 0.10f : sand ? 0.012f : 0.030f) + 0.16f * foot + (field ? 0.03f * (1f - plants) : 0f), twig = 0.05f * litter, firTwig = 0.04f * litter, needles = 0.22f * litter;
                    float free = field ? 1f - _map.Worked(x, z) : 1f; // of trucks that load there
                    tall *= free;
                    fern *= free;
                    low *= free;
                    (float dried, float high, float dense) = GroundMap.Patch(x, z, dry);
                    K kind;
                    if ((pick -= grass) < 0f) kind = K.Grass;
                    else if ((pick -= tall) < 0f) kind = K.Tall;
                    else if ((pick -= fern) < 0f) kind = K.Fern;
                    else if ((pick -= low) < 0f) kind = K.Low;
                    else if ((pick -= fir) < 0f) kind = K.YoungFir;
                    else if ((pick -= stones) < 0f) kind = tone < 0.6f ? K.Stone : K.Slab;
                    else if ((pick -= twig) < 0f) kind = K.Twig;
                    else if ((pick -= firTwig) < 0f) kind = K.FirTwig;
                    else if ((pick -= needles) < 0f) kind = K.Needles;
                    else if (!ways && pick < grass * (dense - 1f)) kind = K.Grass; // what is dense takes places that were free, so that all else stays where it is
                    else continue;
                    if (kind == K.Grass && !ways && tone * 3.77f % 1f > dense) continue;

                    if (kind == K.Grass || kind == K.Tall || kind == K.Low || kind == K.Fern)
                    {
                        float left = 1f;
                        foreach (Vector4 t in taken) if ((t.x - x) * (t.x - x) + (t.y - z) * (t.y - z) < t.z * t.z) left *= 1f - t.w;
                        if (tone * 7.13f % 1f > left) continue;
                    }
                    // Where the ground that wheels touch really is: a house, a rock, a trunk or mud there means nothing grows.
                    if (!Physics.Raycast(new Vector3(x, 260f, z), Vector3.down, out RaycastHit hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    if (Floor(hit.collider) == 0) continue;
                    Vector3 up = hit.normal;
                    if (Land.Snow(x, hit.point.y, z) > 0.35f && kind != K.Stone && kind != K.Slab) continue;
                    float steep = 1f - up.y;
                    if (steep > 0.30f && kind != K.Grass && kind != K.Stone) continue;
                    if (steep > 0.42f) continue;
                    var piece = new Piece { At = hit.point, Turn = turn, Look = Mathf.Floor((kind == K.Stone || kind == K.Slab ? dry : dried) * 15.99f) + tone * 0.98f };
                    float lean = 1f; // lies along the ground
                    switch (kind)
                    {
                        case K.Grass: piece.Size = Mathf.Lerp(0.65f, 1.35f, size) * (0.5f + 0.6f * plants) * (ways ? 0.7f : high); lean = 0.35f; break;
                        case K.Tall: piece.Size = Mathf.Lerp(0.7f, 1.35f, size) * (0.4f + 0.6f * high); lean = 0.2f; break;
                        case K.Fern: piece.Size = Mathf.Lerp(0.7f, 1.5f, size); lean = 0.4f; break;
                        case K.Low: piece.Size = Mathf.Lerp(0.8f, 1.5f, size); lean = 0.4f; break;
                        case K.YoungFir: piece.Size = Mathf.Lerp(0.5f, 1.6f, size * size); lean = 0f; break;
                        case K.Twig: piece.Size = Mathf.Lerp(0.25f, 1.1f, size * size); break;
                        case K.FirTwig: piece.Size = Mathf.Lerp(0.25f, 0.5f, size); break;
                        case K.Needles: piece.Size = Mathf.Lerp(0.8f, 1.6f, size); break;
                        default:
                            piece.Size = Mathf.Lerp(0.035f, 0.20f, Mathf.Pow(size, 4f)) * (ways ? 0.6f : 1f + foot);
                            if (field) piece.Size *= 0.8f;
                            piece.At += up * Mathf.Min(piece.Size * Mathf.Lerp(-0.12f, 0.10f, dry), 0.08f - piece.Size * 0.375f); // wheels pass through it: no more than 8 cm stand up
                            break;
                    }
                    piece.LeanX = up.x * lean;
                    piece.LeanZ = up.z * lean;
                    found.Add((first + (int)kind, piece));
                }
            }
        }

        private int Floor(Collider c)
        {
            if (_floors.TryGetValue(c, out int floor)) return floor;
            var zone = c.GetComponentInParent<SurfaceZone>();
            floor = zone == null || zone.mud != null ? 0 : zone.land != null ? 2 : c.name == "Ground" || c.name == "Mound" ? 1 : 0;
            return _floors[c] = floor;
        }
    }
}
