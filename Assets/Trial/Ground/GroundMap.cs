using System.Collections.Generic;
using System.Threading.Tasks;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// What grows and lies where, one value for each square metre: plants, fallen needles, ways worn across the field, light and dark. Plants are
    /// placed by it and the ground is coloured by it, so both always agree. Made at the start from the land, the trees and the roads.
    /// </summary>
    public class GroundMap
    {
        public readonly Texture2D Picture;
        /// <summary>Where water stays on the roads, and on the field where trucks have pressed the ground (r); how much of the sky trees and walls hide (g). Same places as <see cref="Picture"/>.</summary>
        public readonly Texture2D More;
        public readonly Vector4 Place; // corner, 1 / size
        /// <summary>
        /// Where roads begin on the field: the ground of the field is one mesh and that of the roads another, and what makes a road (its earth, its tracks) is known to the second only. Here the first
        /// finds the same values: road (r), distance from its middle (g), kind of ground (b), how near the edge of the field is (a).
        /// </summary>
        public readonly Texture2D Ends;
        public readonly Vector4 EndsPlace; // corner, 1 / size
        /// <summary>From which height on the simulation has snow, <see cref="Land.SnowFrom"/>, for every second metre of the same places as <see cref="Picture"/>: 0 to 1 is <see cref="SnowRange"/>, lowest and how far up.</summary>
        public readonly Texture2D Snow;
        public static readonly Vector4 SnowRange = new Vector4(40f, 13f, 0f, 0f);
        private const float Border = 2f; // m, the flat ground is laid out so much further than the land is flat (TestTrack.Flat)
        private readonly Color32[] _cells;
        private readonly byte[] _more;
        private readonly int _nx, _nz;
        private readonly Land _land;
        private readonly List<Vector4> _ways = new List<Vector4>(); // from x, z to x, z
        private readonly List<Vector3> _yards = new List<Vector3>(); // on the field, where trucks load and where roads begin: x, z and how far it reaches

        /// <param name="trees">Where firs stand, with their size.</param>
        /// <param name="walls">Bodies of huts and stacks on the field.</param>
        public GroundMap(Land land, Jobs jobs, List<Vector3> trees, List<BoxCollider> walls)
        {
            _land = land;
            _nx = Mathf.CeilToInt(land.MaxX - land.MinX);
            _nz = Mathf.CeilToInt(land.MaxZ - land.MinZ);
            Place = new Vector4(land.MinX, land.MinZ, 1f / _nx, 1f / _nz);
            FindWays(jobs);
            var litter = new float[_nx * _nz];
            foreach (Vector3 tree in trees)
            {
                float reach = 3.6f * tree.z;
                int cx = Mathf.RoundToInt(tree.x - land.MinX), cz = Mathf.RoundToInt(tree.y - land.MinZ), r = Mathf.CeilToInt(reach);
                for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(_nz - 1, cz + r); z++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(_nx - 1, cx + r); x++)
                {
                    float d = Vector2.Distance(new Vector2(land.MinX + x + 0.5f, land.MinZ + z + 0.5f), new Vector2(tree.x, tree.y)) / reach;
                    litter[z * _nx + x] = Mathf.Min(1.3f, litter[z * _nx + x] + Mathf.Clamp01(1.25f * (1f - d * d)));
                }
            }
            _cells = new Color32[_nx * _nz];
            Parallel.For(0, _nz, z => { for (int x = 0; x < _nx; x++) _cells[z * _nx + x] = Cell(land.MinX + x + 0.5f, land.MinZ + z + 0.5f, litter[z * _nx + x]); });
            Picture = new Texture2D(_nx, _nz, TextureFormat.RGBA32, true, true) { name = "Ground map", wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
            Picture.SetPixels32(_cells);
            Picture.Apply(true, true);
            Snow = SnowLine();
            _more = new byte[_nx * _nz * 2];
            Trees(trees);
            Walls(walls);
            Water();
            EndsPlace = new Vector4(land.FlatMinX - Border, land.FlatMinZ - Border, 1f / (land.FlatMaxX - land.FlatMinX + 2f * Border), 1f / (land.FlatMaxZ - land.FlatMinZ + 2f * Border));
            Ends = RoadEnds();
            Yards();
            More = new Texture2D(_nx, _nz, TextureFormat.RG16, true, true) { name = "Water and shade", wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
            More.SetPixelData(_more, 0);
            More.Apply(true, true);
        }

        private Texture2D SnowLine()
        {
            int nx = (_nx + 1) / 2, nz = (_nz + 1) / 2;
            var from = new byte[nx * nz];
            for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
                from[z * nx + x] = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((Land.SnowFrom(_land.MinX + (x + 0.5f) * _nx / nx, _land.MinZ + (z + 0.5f) * _nz / nz) - SnowRange.x) / SnowRange.y));
            var picture = new Texture2D(nx, nz, TextureFormat.R8, false, true) { name = "Where snow begins", wrapMode = TextureWrapMode.Clamp };
            picture.SetPixelData(from, 0);
            picture.Apply(false, true);
            return picture;
        }

        /// <summary>Below a tree most of the sky is hidden, and less so up to a few metres beside its crown.</summary>
        private void Trees(List<Vector3> trees)
        {
            var hidden = new float[_nx * _nz];
            foreach (Vector3 tree in trees)
            {
                float reach = 6.5f * tree.z;
                int cx = Mathf.RoundToInt(tree.x - _land.MinX), cz = Mathf.RoundToInt(tree.y - _land.MinZ), r = Mathf.CeilToInt(reach);
                for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(_nz - 1, cz + r); z++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(_nx - 1, cx + r); x++)
                {
                    float dx = _land.MinX + x + 0.5f - tree.x, dz = _land.MinZ + z + 0.5f - tree.y, d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dz * dz) / reach);
                    hidden[z * _nx + x] = 1f - (1f - hidden[z * _nx + x]) * (1f - 0.80f * d * Mathf.Sqrt(d));
                }
            }
            for (int i = 0; i < hidden.Length; i++) _more[i * 2 + 1] = (byte)Mathf.RoundToInt(hidden[i] * 255f);
        }

        /// <summary>Metres from the outer edge of the flat ground inwards; below 0 beside it.</summary>
        private float Inside(float x, float z) => Mathf.Min(Mathf.Min(x - _land.FlatMinX, _land.FlatMaxX - x), Mathf.Min(z - _land.FlatMinZ, _land.FlatMaxZ - z)) + Border;

        /// <summary>The colours that the mesh of the land has at its corners (LandMesh), for the outer metres of the field.</summary>
        private Texture2D RoadEnds()
        {
            const float cell = 0.5f, reach = 11f; // m; how far inwards the land and its roads go on
            int nx = Mathf.RoundToInt(1f / EndsPlace.z / cell), nz = Mathf.RoundToInt(1f / EndsPlace.w / cell);
            var points = new Color32[nx * nz];
            Parallel.For(0, nz, iz =>
            {
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = EndsPlace.x + (ix + 0.5f) * cell, z = EndsPlace.y + (iz + 0.5f) * cell, near = 1f - Mathf.Clamp01((Inside(x, z) - 0.5f * cell) / reach);
                    if (near <= 0f) continue;
                    Place p = _land.At(x, z);
                    points[iz * nx + ix] = new Color(p.Road, Mathf.Clamp01(p.Offset / 8f + 0.5f), p.Route < 0 ? 0f : (int)_land.Routes[p.Route].Ground * 0.25f, near);
                }
            });
            var ends = new Texture2D(nx, nz, TextureFormat.RGBA32, false, true) { name = "Where roads begin", wrapMode = TextureWrapMode.Clamp };
            ends.SetPixels32(points);
            ends.Apply(false, true);
            return ends;
        }

        /// <summary>Along the foot of a wall less light comes down, and it stays damp.</summary>
        private void Walls(List<BoxCollider> walls)
        {
            const float reach = 1.8f; // m
            foreach (BoxCollider wall in walls)
            {
                Bounds b = wall.bounds;
                Transform t = wall.transform;
                for (int z = Mathf.Max(0, Mathf.FloorToInt(b.min.z - reach - _land.MinZ)); z <= Mathf.Min(_nz - 1, Mathf.CeilToInt(b.max.z + reach - _land.MinZ)); z++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(b.min.x - reach - _land.MinX)); x <= Mathf.Min(_nx - 1, Mathf.CeilToInt(b.max.x + reach - _land.MinX)); x++)
                {
                    var at = new Vector3(_land.MinX + x + 0.5f, b.min.y, _land.MinZ + z + 0.5f);
                    Vector3 p = t.InverseTransformPoint(at) - wall.center;
                    float ox = Mathf.Max(0f, Mathf.Abs(p.x) - wall.size.x * 0.5f), oz = Mathf.Max(0f, Mathf.Abs(p.z) - wall.size.z * 0.5f), near = Mathf.Clamp01(1f - Mathf.Sqrt(ox * ox + oz * oz) / reach);
                    int i = (z * _nx + x) * 2 + 1;
                    _more[i] = (byte)Mathf.Max(_more[i], Mathf.RoundToInt(255f * 0.62f * near * Mathf.Clamp01(b.size.y * 0.6f)));
                }
            }
        }

        /// <summary>Where trucks turn and load, the ground is pressed and dark, and in patches it stays damp. Colour only: it is as flat and as firm as it was.</summary>
        private void Yards()
        {
            if (_yards.Count == 0) return;
            for (int z = 0; z < _nz; z++)
            for (int x = 0; x < _nx; x++)
            {
                float px = _land.MinX + x + 0.5f, pz = _land.MinZ + z + 0.5f, worked = Worked(px, pz);
                if (worked > 0f && !(Inside(px, pz) < 5f && _land.At(px, pz).Road > 0.1f)) // else the hollows of the road count
                    _more[(z * _nx + x) * 2] = (byte)Mathf.RoundToInt(255f * worked * Mathf.Clamp01(0.62f + 0.75f * Land.Noise(px * 0.17f + 61f, pz * 0.17f + 23f)));
            }
        }

        /// <summary>How much a place on the field is driven over by trucks that load there, 0 to 1. Nothing higher than grass grows in it.</summary>
        public float Worked(float x, float z)
        {
            float inside = Inside(x, z);
            if (inside <= Border) return 0f;
            float most = 0f;
            foreach (Vector3 yard in _yards)
            {
                float dx = x - yard.x, dz = z - yard.y, away = dx * dx + dz * dz;
                float reach = yard.z;
                if (away < reach * reach * 1.6f) most = Mathf.Max(most, Smooth(reach, reach * 0.5f, Mathf.Sqrt(away) + 0.22f * reach * Land.Noise(x * 0.13f + 9f, z * 0.13f + 44f)));
            }
            // Beside the roads that lead away grass takes over again before the field ends: in the hills nobody turns.
            return most * Smooth(Border, 9f, inside + 2.2f * Land.Noise(x * 0.21f + 3f, z * 0.21f + 12f));
        }

        /// <summary>
        /// Rain stays in the hollows that the road really has: a place that lies lower than what is round it. Nothing is made up here; a road without
        /// hollows stays dry.
        /// </summary>
        private void Water()
        {
            foreach (Route route in _land.Routes)
            {
                if (route.Ground != Core.Ground.WetEarth && route.Ground != Core.Ground.Earth) continue;
                var seen = new HashSet<int>();
                for (float along = 4f; along < route.Length - 4f; along += 0.7f)
                {
                    route.Sample(along, out float x, out _, out float z, out float dx, out float dz);
                    for (float side = -2.1f; side <= 2.11f; side += 0.7f)
                    {
                        int cx = Mathf.FloorToInt(x + dz * side - _land.MinX), cz = Mathf.FloorToInt(z - dx * side - _land.MinZ), i = cz * _nx + cx;
                        if (cx < 0 || cz < 0 || cx >= _nx || cz >= _nz || !seen.Add(i)) continue;
                        float px = _land.MinX + cx + 0.5f, pz = _land.MinZ + cz + 0.5f, here = _land.Height(px, pz), round = 0f;
                        // Along the road and across it, so that a slope is not taken for a hollow.
                        foreach (float step in new[] { -2.2f, -1.2f, 1.2f, 2.2f }) round += _land.Height(px + dx * step, pz + dz * step) * 0.17f;
                        foreach (float step in new[] { -1f, 1f }) round += _land.Height(px + dz * step, pz - dx * step) * 0.16f;
                        _more[i * 2] = (byte)Mathf.RoundToInt(Mathf.Clamp01((round - here) * 9f) * 255f); // full at 11 cm
                    }
                }
            }
        }

        /// <summary>How much of the sky trees hide here, 0 to 1.</summary>
        public float Hidden(float x, float z)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt(x - _land.MinX), 0, _nx - 1), cz = Mathf.Clamp(Mathf.FloorToInt(z - _land.MinZ), 0, _nz - 1);
            return _more[(cz * _nx + cx) * 2 + 1] / 255f;
        }

        private Color32 Cell(float x, float z, float litter)
        {
            float broad = Land.Noise(x * 0.031f + 40f, z * 0.031f + 9f), middle = Land.Noise(x * 0.11f + 3f, z * 0.11f + 70f), fine = Land.Noise(x * 0.37f + 21f, z * 0.37f);
            float height = _land.Natural(x, z), dx = _land.Natural(x + 1f, z) - height, dz = _land.Natural(x, z + 1f) - height, slope = Mathf.Sqrt(dx * dx + dz * dz);
            bool field = x > _land.FlatMinX && x < _land.FlatMaxX && z > _land.FlatMinZ && z < _land.FlatMaxZ;
            float plants = Smooth(-0.35f, 0.35f, broad * 0.75f + middle * 0.6f + fine * 0.35f + (field ? Mathf.Lerp(0.22f, -0.02f, Smooth(Border, 12f, Inside(x, z))) : 0.22f));
            // Little grows on steep, high or trodden ground, and grass gets thin in the shade of firs.
            plants *= 1f - Smooth(0.55f, 0.95f, slope + fine * 0.1f);
            plants *= 1f - Land.Snow(x, height, z);
            plants *= 1f - 0.65f * Mathf.Clamp01(litter);
            // Trucks do not stop where the flat ground ends: a road that goes on there is trodden on both sides of that line.
            float inside = Inside(x, z), way = inside > -10f ? Mathf.Lerp(Way(x, z), 9f, Mathf.Clamp01(-inside / 10f)) : 9f;
            plants *= Smooth(1.7f, 3.6f, way + fine * 0.8f);
            float tone = 0.5f + broad * 0.28f + middle * 0.22f + fine * 0.16f;
            // Bark and chips lie about where wood is loaded.
            float worked = field ? Worked(x, z) : 0f;
            plants *= 1f - 0.92f * worked;
            litter = Mathf.Max(litter, 0.55f * worked * Smooth(-0.05f, 0.35f, middle + 0.5f * fine));
            litter = Mathf.Clamp01(litter - 0.12f + fine * 0.35f) * (1f - Land.Snow(x, height, z)) * Smooth(0.9f, 2.6f, way);
            return new Color(plants, litter, Mathf.Clamp01(1f - way * 0.25f), Mathf.Clamp01(tone));
        }

        private static float Smooth(float from, float to, float v)
        {
            v = Mathf.Clamp01((v - from) / (to - from));
            return v * v * (3f - 2f * v);
        }

        /// <summary>The ways trucks take across the field, from the same rule that the jobs use, and the test lane through the mud.</summary>
        private void FindWays(Jobs jobs)
        {
            _ways.Add(new Vector4(0f, -34f, 0f, 118f));
            foreach (Job job in jobs.All)
            {
                List<Jobs.Way> way = jobs.Path(job.From.X, job.From.Z, job.From.Route, job.From.Along, job.To);
                for (int i = 1; i < way.Count; i++)
                {
                    if (!Inside(way[i - 1]) || !Inside(way[i])) continue;
                    var leg = new Vector4(way[i - 1].X, way[i - 1].Z, way[i].X, way[i].Z);
                    if (!_ways.Contains(leg) && !_ways.Contains(new Vector4(leg.z, leg.w, leg.x, leg.y))) _ways.Add(leg);
                }
            }
            // A road begins a few metres inside the field, and trucks come to it from there.
            foreach (Route route in _land.Routes)
                foreach (bool end in new[] { false, true })
                {
                    Vector3 last = default; // where it leaves the field: from there wheels carry its earth on
                    for (float along = 0f; along < 30f; along += 3f)
                    {
                        route.Sample(end ? route.Length - along : along, out float ax, out _, out float az, out _, out _);
                        route.Sample(end ? route.Length - along - 3f : along + 3f, out float bx, out _, out float bz, out _, out _);
                        if (!Inside(new Jobs.Way { X = ax, Z = az })) break;
                        _ways.Add(new Vector4(ax, az, bx, bz));
                        last = new Vector3(ax, az, 12f);
                    }
                    if (last.z > 0f) _yards.Add(last);
                }
            foreach (Stop stop in jobs.Stops) if (stop.Route < 0 && !stop.Alone) _yards.Add(new Vector3(stop.X, stop.Z, 16f));
            bool Inside(Jobs.Way p) => p.X >= _land.FlatMinX - 3f && p.X <= _land.FlatMaxX + 3f && p.Z >= _land.FlatMinZ - 3f && p.Z <= _land.FlatMaxZ + 3f;
        }

        /// <summary>Metres to the middle of the nearest way across the field.</summary>
        public float Way(float x, float z)
        {
            float best = 9f;
            foreach (Vector4 w in _ways)
            {
                float dx = w.z - w.x, dz = w.w - w.y, t = Mathf.Clamp01(((x - w.x) * dx + (z - w.y) * dz) / Mathf.Max(0.01f, dx * dx + dz * dz));
                float ox = x - w.x - dx * t, oz = z - w.y - dz * t;
                best = Mathf.Min(best, Mathf.Sqrt(ox * ox + oz * oz));
            }
            return best;
        }

        public int Ways => _ways.Count;

        /// <summary>
        /// Grass grows in patches: how dry it is (0 to 1), how high (0.6 to 1.45) and how dense (0.6 to 1.8, on average 1) at a place. Patches of about
        /// 9 m and of 2 m, not at the same places for the three.
        /// </summary>
        /// <param name="own">How dry this one plant is by itself, 0 to 1.</param>
        public static (float Dry, float High, float Dense) Patch(float x, float z, float own)
        {
            float wide = Land.Noise(x * 0.11f + 91f, z * 0.11f + 17f), small = Land.Noise(x * 0.47f + 5f, z * 0.47f + 63f), other = Land.Noise(x * 0.13f + 33f, z * 0.13f + 71f), near = Land.Noise(x * 0.60f + 77f, z * 0.60f + 29f);
            return (Mathf.Clamp01(0.08f + 0.42f * own + 0.95f * wide + 0.40f * small), Mathf.Clamp(1f + 0.75f * other + 0.45f * near - 0.35f * wide, 0.6f, 1.45f), Mathf.Clamp(1f + 0.80f * small - 0.75f * other, 0.6f, 1.8f));
        }

        /// <summary>Plants (r), needles (g), closeness of a way (b), tone (a), 0 to 1.</summary>
        public Color At(float x, float z)
        {
            float gx = Mathf.Clamp(x - _land.MinX - 0.5f, 0f, _nx - 1.001f), gz = Mathf.Clamp(z - _land.MinZ - 0.5f, 0f, _nz - 1.001f);
            int ix = (int)gx, iz = (int)gz, i = iz * _nx + ix;
            return Color.Lerp(Color.Lerp(_cells[i], _cells[i + 1], gx - ix), Color.Lerp(_cells[i + _nx], _cells[i + _nx + 1], gx - ix), gz - iz);
        }
    }

    /// <summary>Pictures that repeat without a seam, worked out from noise at the start.</summary>
    public static class GroundPictures
    {
        /// <summary>Smooth noise that repeats after <paramref name="round"/> steps, about -1 to 1.</summary>
        internal static float Noise(float x, float y, int round, int seed, int roundY = 0)
        {
            if (roundY == 0) roundY = round;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy, u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), v = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
            float a = Slope(ix, iy, fx, fy, round, roundY, seed), b = Slope(ix + 1, iy, fx - 1f, fy, round, roundY, seed), c = Slope(ix, iy + 1, fx, fy - 1f, round, roundY, seed), d = Slope(ix + 1, iy + 1, fx - 1f, fy - 1f, round, roundY, seed);
            return (a + (b - a) * u + (c + (d - c) * u - a - (b - a) * u) * v) * 1.5f;
        }

        private static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        private static float Slope(int x, int y, float fx, float fy, int round, int roundY, int seed)
        {
            float angle = (Hash(((x % round) + round) % round, ((y % roundY) + roundY) % roundY, seed) & 4095u) * (2f * Mathf.PI / 4096f);
            return fx * Mathf.Cos(angle) + fy * Mathf.Sin(angle);
        }

        /// <summary>Distance to the nearest and the second nearest of scattered points: crumbs and cracks.</summary>
        private static Vector2 Cells(float x, float y, int round, int seed, out float which)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float first = 9f, second = 9f;
            which = 0f;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                uint h = Hash((((ix + ox) % round) + round) % round, (((iy + oy) % round) + round) % round, seed);
                float px = ix + ox + (h & 1023u) / 1023f - x, py = iy + oy + ((h >> 10) & 1023u) / 1023f - y, d = Mathf.Sqrt(px * px + py * py);
                if (d < first) { second = first; first = d; which = ((h >> 20) & 1023u) / 1023f; }
                else if (d < second) second = d;
            }
            return new Vector2(first, second);
        }

        private static Texture2D Make(string name, int size, System.Func<float, float, Vector3> height, float steep)
        {
            var values = new Vector3[size * size];
            Parallel.For(0, size, y => { for (int x = 0; x < size; x++) values[y * size + x] = height(x / (float)size, y / (float)size); });
            var pixels = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    Vector3 v = values[y * size + x];
                    float dx = values[y * size + (x + size - 1) % size].x - values[y * size + (x + 1) % size].x, dy = values[(y + size - 1) % size * size + x].x - values[(y + 1) % size * size + x].x;
                    pixels[y * size + x] = new Color(Mathf.Clamp01(0.5f + dx * steep), Mathf.Clamp01(0.5f + dy * steep), Mathf.Clamp01(v.y), Mathf.Clamp01(v.z));
                }
            });
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            picture.SetPixels32(pixels);
            picture.Apply(true, true);
            return picture;
        }

        /// <summary>For land from a few metres on, one picture for 21 m: slope (r, g), clumps of plants (b), layers and cracks of rock (a).</summary>
        public static Texture2D Broad(int size)
        {
            return Make("Ground, broad", size, (x, y) =>
            {
                float bend = Noise(x * 4f, y * 4f, 4, 1) * 0.06f;
                float worn = 0f, weight = 1f, scale = 5f;
                for (int i = 0; i < 5; i++)
                {
                    float ridge = 1f - Mathf.Abs(Noise((x + bend) * scale, (y - bend) * scale, (int)scale, 10 + i));
                    worn += ridge * ridge * weight;
                    weight *= 0.52f;
                    scale *= 2f;
                }
                float clumps = 0f;
                weight = 1f;
                scale = 9f;
                for (int i = 0; i < 3; i++) { Vector2 c = Cells((x + bend) * scale, (y + bend) * scale, (int)scale, 30 + i, out float which); clumps += Mathf.Clamp01(1.15f - c.x * 1.6f) * (0.55f + 0.45f * which) * weight; weight *= 0.6f; scale *= 2f; }
                Vector2 wrapped = Cells(x * 14f, y * 14f, 14, 51, out float block);
                float layers = 0.5f + 0.5f * Noise(x * 2f, y * 26f, 2, 52, 26);
                float rock = Mathf.Clamp01(layers * 0.6f + block * 0.35f) * Mathf.Clamp01(0.35f + (wrapped.y - wrapped.x) * 4f);
                return new Vector3(worn * 0.5f, clumps * 0.72f, rock);
            }, size / 256f * 1.6f);
        }

        /// <summary>Crumbled mud, one picture for 0.8 m: slope (r, g), height (b), cracks between the crumbs (a).</summary>
        public static Texture2D Crumbs(int size)
        {
            return Make("Ground, crumbs", size, (x, y) =>
            {
                float bx = x + 0.018f * Noise(x * 9f, y * 9f, 9, 3), by = y + 0.018f * Noise(x * 9f, y * 9f, 9, 4), height = 0f, weight = 1f, gaps = 1f;
                int scale = 7;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 c = Cells(bx * scale, by * scale, scale, 70 + i, out float which);
                    float lump = Mathf.Sqrt(Mathf.Clamp01(1.05f - c.x * c.x * 1.7f)) * (0.35f + 0.65f * which);
                    height += lump * weight;
                    if (i < 3) gaps *= Mathf.Lerp(1f, Mathf.Clamp01(0.25f + (c.y - c.x) * 3.2f), 0.75f - 0.18f * i);
                    weight *= 0.52f;
                    scale = scale * 2 + 1;
                }
                height = height * 0.52f + 0.12f * Noise(x * 3f, y * 3f, 3, 90);
                return new Vector3(height, height, gaps);
            }, size / 256f * 0.62f);
        }
    }
}
