using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>What a place on the land is like.</summary>
    public struct Place
    {
        public float Height;
        /// <summary>The route it is on or near, or -1.</summary>
        public int Route;
        /// <summary>Metres from the middle of that route, positive to its right, and along it.</summary>
        public float Offset, Along;
        /// <summary>1 on the road, fading to 0 beside it.</summary>
        public float Road;
    }

    /// <summary>
    /// Hills round a flat field, worn by rain, with the routes cut into them the way real tracks are: a level
    /// strip, a bank cut into the slope above and loose fill below.
    /// </summary>
    public class Land
    {
        public const float Cell = 4f;        // m, grid of the natural land
        public const float SnowLine = 44f;   // m
        private const float Reach = 44f;     // m, furthest a route reshapes the land
        private const float Bucket = 8f;

        public readonly float MinX, MinZ, MaxX, MaxZ;
        public readonly float FlatMinX, FlatMinZ, FlatMaxX, FlatMaxZ;
        public readonly Route[] Routes;
        public readonly Grounds Grounds;
        /// <summary>The usual land, and the large one on trial.</summary>
        public const string Usual = "proving-ground", Large = "large-map";
        /// <summary>Written in saved games and never shown. Do not change it.</summary>
        public string Id { get; private set; } = Usual;
        /// <summary>On trial: too large to be there as a whole. docs/plans/large-map.md.</summary>
        public bool IsLarge => Id == Large;

        private readonly int _nx, _nz, _bx, _bz, _drops;
        private readonly float[] _height;
        // The stretches of road near a square of 8 m: those of square b are _near[_first[b]] to _near[_first[b + 1] - 1].
        private readonly int[] _first;
        private readonly Stretch[] _near;

        /// <summary>The heights came from a file, <see cref="LandFile"/>, and were not worked out.</summary>
        public bool FromFile { get; }

        /// <param name="drops">Of rain that wear the hills. A larger land needs more for the same look.</param>
        /// <param name="made">The heights of this very land, worked out before by <see cref="LandFile.Write"/>. When it does not fit they are worked out as without it.</param>
        public Land(float flatMinX, float flatMinZ, float flatMaxX, float flatMaxZ, float reach, Route[] routes, Grounds grounds, Brook brook = null, int drops = 26000, byte[] made = null)
        {
            FlatMinX = flatMinX; FlatMinZ = flatMinZ; FlatMaxX = flatMaxX; FlatMaxZ = flatMaxZ;
            MinX = flatMinX - reach; MinZ = flatMinZ - reach; MaxX = flatMaxX + reach; MaxZ = flatMaxZ + reach;
            Routes = routes;
            Grounds = grounds;
            _nx = (int)MathF.Ceiling((MaxX - MinX) / Cell) + 1;
            _nz = (int)MathF.Ceiling((MaxZ - MinZ) / Cell) + 1;
            _drops = drops;
            _height = made != null && brook == null ? LandFile.Read(made, this) : null;
            FromFile = _height != null;
            if (!FromFile)
            {
                _height = new float[_nx * _nz];
                for (int i = 0; i < _height.Length; i++) _height[i] = Shape(MinX + i % _nx * Cell, MinZ + i / _nx * Cell);
                Rain(drops);
            }
            if (brook != null) for (int i = 0; i < _height.Length; i++) _height[i] = brook.Cut(_height[i], MinX + i % _nx * Cell, MinZ + i / _nx * Cell);

            foreach (Route route in routes) route.Grade(Natural, Snow);
            _bx = (int)MathF.Ceiling((MaxX - MinX) / Bucket);
            _bz = (int)MathF.Ceiling((MaxZ - MinZ) / Bucket);
            (_first, _near) = Index();
        }

        /// <summary>The routes and hills of the test track.</summary>
        /// <param name="grounds">Checked before.</param>
        public static Land Create(GroundList grounds) => new Land(-78f, -48f, 78f, 208f, 230f, TestRoutes(), new Grounds(grounds));

        /// <summary>
        /// On trial: 2 by 2 km round the same field, with the routes of the test track, without their mud, and one long way round the outside
        /// that leaves the field in the south and comes back to it in the west. docs/plans/large-map.md.
        /// </summary>
        /// <param name="made">Its heights from a file, or null.</param>
        public static Land CreateWide(GroundList grounds, byte[] made = null)
        {
            var routes = new List<Route>(TestRoutes());
            foreach (Route route in routes) route.Mud = Array.Empty<MudHole>();
            routes.Add(new Route("Long Way", "Round the outside of the map", new[]
            {
                -20f, -40f, -40f, -90f, -130f, -210f, -290f, -310f, -480f, -360f, -640f, -470f, -760f, -640f, -720f, -800f, -520f, -850f, -280f, -790f, -40f, -720f,
                220f, -760f, 480f, -800f, 740f, -740f, 890f, -560f, 860f, -320f, 780f, -80f, 860f, 180f, 900f, 430f, 800f, 680f, 600f, 880f, 340f, 960f,
                60f, 920f, -160f, 800f, -330f, 620f, -400f, 420f, -350f, 250f, -240f, 215f, -150f, 215f, -70f, 188f,
            }) { Id = "long-way", Width = 5f, MaxGrade = 0.12f, Ground = Ground.Gravel, Roughness = 0.04f, Stops = new[] { new LayBy(1500f, 18f, 1) } });
            const float reach = 946f, small = 616f * 716f, wide = (156f + 2f * reach) * (256f + 2f * reach);
            return new Land(-78f, -48f, 78f, 208f, reach, routes.ToArray(), new Grounds(grounds), drops: (int)(26000f * wide / small), made: made) { Id = Large };
        }

        private static Route[] TestRoutes()
        {
            return new[]
            {
                new Route("Forest Track", "Wet earth, mud holes, crossed ruts", new[]
                {
                    20f, -40f, 26f, -62f, 48f, -88f, 84f, -98f, 118f, -84f, 146f, -58f, 152f, -20f, 136f, 14f, 142f, 48f, 122f, 74f, 96f, 72f, 72f, 70f,
                }) { Id = "forest-track", Width = 4f, MaxGrade = 0.16f, Ground = Ground.WetEarth, Roughness = 0.10f, Mud = new[] { new MudHole(134f, 18f, false), new MudHole(230f, 16f, true) }, Stops = new[] { new LayBy(184f, 18f, 1) } },
                new Route("Rock Canyon", "Boulders between steep walls", new[]
                {
                    -70f, 16f, -96f, 12f, -124f, 22f, -146f, 46f, -176f, 58f, -196f, 86f, -186f, 118f, -156f, 126f, -130f, 146f, -100f, 150f, -70f, 146f,
                }) { Id = "rock-canyon", Width = 4.2f, MaxGrade = 0.15f, CutSlope = 2.6f, Ground = Ground.Rock, Roughness = 0.14f, Stops = new[] { new LayBy(150f, 18f, 1) } },
                new Route("Ridge Ledge", "One truck wide, a long drop on one side", new[]
                {
                    34f, 200f, 38f, 226f, 14f, 246f, -30f, 250f, -76f, 254f, -122f, 266f, -150f, 290f, -142f, 316f, -112f, 322f, -72f, 310f, -30f, 304f, 14f, 306f,
                    52f, 318f, 92f, 340f, 134f, 338f, 158f, 312f, 150f, 280f, 124f, 256f, 96f, 236f, 70f, 220f, 60f, 200f,
                }) { Id = "ridge-ledge", Width = 3.2f, MaxGrade = 0.19f, CutSlope = 1.5f, FillSlope = 0.85f, Ground = Ground.Gravel, Roughness = 0.05f, Stops = new[] { new LayBy(380f, 18f, 1) } },
                new Route("Sand Pit Climb", "Loose sand and a 30 % climb", new[]
                {
                    70f, 118f, 98f, 116f, 128f, 108f, 160f, 116f, 188f, 138f, 200f, 170f, 184f, 200f, 154f, 206f, 124f, 194f, 98f, 178f, 70f, 176f,
                }) { Id = "sand-pit", Width = 4.4f, MaxGrade = 0.33f, Ground = Ground.Sand, Roughness = 0.06f, UpWithTrailer = false, Stops = new[] { new LayBy(160f, 18f, 1) } },
            };
        }

        /// <summary>On trial, not in the game: a small land with a road that goes through a brook. docs/plans/water.md.</summary>
        public static Land CreateFord(GroundList grounds, out Brook brook)
        {
            brook = new Brook { X = 128f, Level = 8f, Half = 17f, Depth = 1.3f };
            return new Land(-1f, -1f, 1f, 1f, 230f, new[]
            {
                new Route("Ford", "Through the brook", new[] { 68f, -22f, 84f, -10f, 102f, -3f, 120f, 0f, 140f, 1f, 158f, 6f, 176f, 18f, 190f, 34f })
                    { Id = "ford", Width = 4.5f, MaxGrade = 0.16f, Ground = Ground.Gravel, Roughness = 0.05f, FreeEnds = true },
            }, new Grounds(grounds), brook);
        }

        // For the file with the heights.

        internal int Points => _nx * _nz;
        internal float[] Heights => _height;

        /// <summary>What the heights follow from, as numbers: size, field, rain.</summary>
        internal float[] Told => new[] { Cell, MinX, MinZ, MaxX, MaxZ, FlatMinX, FlatMinZ, FlatMaxX, FlatMaxZ, _nx, _nz, _drops };

        /// <summary>The land before the rain at one of the points, worked out anew.</summary>
        internal float Dry(int point) => Shape(MinX + point % _nx * Cell, MinZ + point / _nx * Cell);

        // The untouched land.

        private float FromFlat(float x, float z)
        {
            float dx = MathF.Max(MathF.Max(FlatMinX - x, x - FlatMaxX), 0f), dz = MathF.Max(MathF.Max(FlatMinZ - z, z - FlatMaxZ), 0f);
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>On the flat field or close beside it.</summary>
        public bool OnField(float x, float z) => FromFlat(x, z) < 8f;

        private float Shape(float x, float z)
        {
            float away = FromFlat(x, z);
            if (away <= 0f) return 0f;
            // Bending the coordinates makes ridges wander instead of following the grid.
            float wx = x + 34f * Noise(x * 0.008f + 11f, z * 0.008f + 3f), wz = z + 34f * Noise(x * 0.008f + 47f, z * 0.008f + 29f);
            float rolling = 0f, size = 1f, scale = 0.0062f;
            for (int i = 0; i < 5; i++) { rolling += Noise(wx * scale + i * 17f, wz * scale + i * 31f) * size; size *= 0.5f; scale *= 2.03f; }
            float sharp = 0f, weight = 1f;
            size = 1f;
            scale = 0.0068f;
            for (int i = 0; i < 5; i++)
            {
                float ridge = 1f - MathF.Abs(Noise(wx * scale + 90f + i * 13f, wz * scale + 60f + i * 7f));
                ridge *= ridge * weight;
                sharp += ridge * size;
                weight = Mathx.Clamp01(ridge * 1.6f);
                size *= 0.5f;
                scale *= 2.1f;
            }
            float north = Bump(x, z, -20f, 345f, 210f, 78f), west = Bump(x, z, -178f, 82f, 78f, 92f), east = Bump(x, z, 172f, 168f, 74f, 78f);
            float h = 7f + 9f * rolling + 6f * sharp + north * (30f + 24f * sharp) + west * (18f + 15f * sharp) + east * (14f + 13f * sharp);
            float rise = Mathx.Clamp01(away / 62f);
            return MathF.Max(0f, h) * rise * rise * (3f - 2f * rise);
        }

        private static float Bump(float x, float z, float cx, float cz, float rx, float rz)
        {
            float dx = (x - cx) / rx, dz = (z - cz) / rz;
            return MathF.Exp(-(dx * dx + dz * dz));
        }

        /// <summary>Smooth noise, about -1 to 1.</summary>
        public static float Noise(float x, float z)
        {
            int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z);
            float fx = x - ix, fz = z - iz;
            float u = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f), v = fz * fz * fz * (fz * (fz * 6f - 15f) + 10f);
            float a = Slope(ix, iz, fx, fz), b = Slope(ix + 1, iz, fx - 1f, fz), c = Slope(ix, iz + 1, fx, fz - 1f), d = Slope(ix + 1, iz + 1, fx - 1f, fz - 1f);
            float near = a + (b - a) * u, far = c + (d - c) * u;
            return (near + (far - near) * v) * 1.5f;
        }

        private static float Slope(int ix, int iz, float fx, float fz)
        {
            unchecked
            {
                uint h = (uint)(ix * 374761393 + iz * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                float angle = (h & 4095u) * (2f * MathF.PI / 4096f);
                return fx * MathF.Cos(angle) + fz * MathF.Sin(angle);
            }
        }

        /// <summary>Lets drops run downhill, carrying soil. This carves gullies and leaves fans at the bottom.</summary>
        private void Rain(int drops)
        {
            var random = new Random(5);
            for (int d = 0; d < drops; d++)
            {
                float x = 1f + (float)random.NextDouble() * (_nx - 3), z = 1f + (float)random.NextDouble() * (_nz - 3);
                float dirX = 0f, dirZ = 0f, speed = 1f, water = 1f, soil = 0f;
                for (int step = 0; step < 34; step++)
                {
                    int ix = (int)x, iz = (int)z, i = iz * _nx + ix;
                    float fx = x - ix, fz = z - iz;
                    float h00 = _height[i], h10 = _height[i + 1], h01 = _height[i + _nx], h11 = _height[i + _nx + 1];
                    float gx = (h10 - h00) * (1f - fz) + (h11 - h01) * fz, gz = (h01 - h00) * (1f - fx) + (h11 - h10) * fx;
                    float here = h00 * (1f - fx) * (1f - fz) + h10 * fx * (1f - fz) + h01 * (1f - fx) * fz + h11 * fx * fz;
                    dirX = dirX * 0.25f - gx * 0.75f;
                    dirZ = dirZ * 0.25f - gz * 0.75f;
                    float length = MathF.Sqrt(dirX * dirX + dirZ * dirZ);
                    if (length < 1e-4f) break;
                    dirX /= length;
                    dirZ /= length;
                    x += dirX;
                    z += dirZ;
                    if (x < 1f || z < 1f || x >= _nx - 2 || z >= _nz - 2) break;
                    float drop = here - Grid(x, z);
                    float room = MathF.Max(drop, 0.02f) * speed * water * 1.1f;
                    float move = drop < 0f ? -MathF.Min(-drop, soil) : soil > room ? -(soil - room) * 0.3f : MathF.Min((room - soil) * 0.22f, drop);
                    soil += move;
                    if (FromFlat(MinX + ix * Cell, MinZ + iz * Cell) > 14f)
                    {
                        _height[i] -= move * (1f - fx) * (1f - fz);
                        _height[i + 1] -= move * fx * (1f - fz);
                        _height[i + _nx] -= move * (1f - fx) * fz;
                        _height[i + _nx + 1] -= move * fx * fz;
                    }
                    speed = MathF.Min(MathF.Sqrt(MathF.Max(0f, speed * speed + drop * 0.6f)), 2.5f);
                    water *= 0.97f;
                }
            }
        }

        private float Grid(float gx, float gz)
        {
            int ix = Math.Min((int)gx, _nx - 2), iz = Math.Min((int)gz, _nz - 2), i = iz * _nx + ix;
            float fx = gx - ix, fz = gz - iz;
            float near = _height[i] + (_height[i + 1] - _height[i]) * fx, far = _height[i + _nx] + (_height[i + _nx + 1] - _height[i + _nx]) * fx;
            return near + (far - near) * fz;
        }

        /// <summary>Height without routes: a smooth surface through the grid.</summary>
        public float Natural(float x, float z)
        {
            float gx = Mathx.Clamp((x - MinX) / Cell, 0f, _nx - 1.001f), gz = Mathx.Clamp((z - MinZ) / Cell, 0f, _nz - 1.001f);
            int ix = (int)gx, iz = (int)gz;
            float fx = gx - ix, fz = gz - iz, result = 0f;
            for (int r = -1; r <= 2; r++)
            {
                int row = Math.Min(Math.Max(iz + r, 0), _nz - 1) * _nx;
                float line = 0f;
                for (int c = -1; c <= 2; c++) line += _height[row + Math.Min(Math.Max(ix + c, 0), _nx - 1)] * Weight(fx - c);
                result += line * Weight(fz - r);
            }
            return result;
        }

        private static float Weight(float d) // cubic B-spline: smooth, slightly rounds sharp points
        {
            d = MathF.Abs(d);
            if (d < 1f) return 2f / 3f - d * d + 0.5f * d * d * d;
            d = 2f - d;
            return d > 0f ? d * d * d / 6f : 0f;
        }

        // Routes.

        /// <summary>Points of a road that follow each other, both ends counted, as route * 65536 + point.</summary>
        private struct Stretch { public int From, To; }

        /// <summary>A road goes past a square in one to five stretches of about forty points each, so only where they begin and end is kept.</summary>
        private (int[], Stretch[]) Index()
        {
            var found = new List<(int Square, Stretch Points)>();
            var last = new int[_bx * _bz]; // of each square the place in the list + 1
            var first = new int[last.Length + 1];
            int reach = (int)MathF.Ceiling(Reach / Bucket) + 1;
            for (int r = 0; r < Routes.Length; r++)
            for (int p = 0; p < Routes[r].Count - 1; p++)
            {
                int id = r * 65536 + p, cx = (int)((Routes[r].X[p] - MinX) / Bucket), cz = (int)((Routes[r].Z[p] - MinZ) / Bucket);
                for (int z = Math.Max(0, cz - reach); z <= Math.Min(_bz - 1, cz + reach); z++)
                for (int x = Math.Max(0, cx - reach); x <= Math.Min(_bx - 1, cx + reach); x++)
                {
                    int square = z * _bx + x, at = last[square] - 1;
                    if (at >= 0 && found[at].Points.To == id - 1)
                    {
                        found[at] = (square, new Stretch { From = found[at].Points.From, To = id });
                        continue;
                    }
                    found.Add((square, new Stretch { From = id, To = id }));
                    last[square] = found.Count;
                    first[square + 1]++;
                }
            }
            for (int i = 1; i < first.Length; i++) first[i] += first[i - 1];
            // Square by square, and in each in the order of the roads, as they were found.
            var near = new Stretch[found.Count];
            var next = (int[])first.Clone();
            foreach ((int square, Stretch points) in found) near[next[square]++] = points;
            return (first, near);
        }

        private struct Leg { public int Route; public float Distance, Offset, Along, Height; }

        [ThreadStatic] private static Leg[] _legs;

        public Place At(float x, float z) => At(x, z, Passing(x, z));

        /// <param name="count">From <see cref="Passing"/>, for this very point.</param>
        private Place At(float x, float z, int count)
        {
            var place = new Place { Height = Natural(x, z), Route = -1 };
            float away = FromFlat(x, z);
            if (away <= 0f) place.Height = 0f;
            if (count == 0) return place;

            // The closest road is applied last, so it always wins.
            for (int i = count - 1; i >= 0; i--)
            {
                Leg leg = _legs[i];
                Route route = Routes[leg.Route];
                float beyond = leg.Distance - route.Half(leg.Along, leg.Offset) - 0.5f;
                if (beyond > 0f)
                {
                    // Banks bulge and recede, more so the further up.
                    float uneven = Noise(x * 0.13f + 5f, z * 0.13f) * 1.5f + Noise(x * 0.37f, z * 0.37f + 8f) * 0.7f;
                    beyond = MathF.Max(0.01f, beyond + uneven * Mathx.Clamp01(beyond / 2.5f));
                }
                if (beyond <= 0f) place.Height = leg.Height;
                else place.Height = Mathx.Clamp(place.Height, leg.Height - route.FillSlope * beyond, leg.Height + route.CutSlope * beyond);
            }
            Leg first = _legs[0];
            Route on = Routes[first.Route];
            place.Route = first.Route;
            place.Offset = first.Offset;
            place.Along = first.Along;
            place.Road = Mathx.Clamp01(1.4f - (first.Distance - on.Half(first.Along, first.Offset) + 0.4f) / 1.2f);
            if (away < 7f) place.Height *= Mathx.Clamp01(away / 7f);
            if (away > 0f) place.Height += Bumps(on, first, x, z) * place.Road * Mathx.Clamp01(away / 8f);
            return place;
        }

        /// <summary>Each stretch of road that passes by, by its closest point: the nearest first, in <see cref="_legs"/>. How many there are.</summary>
        private int Passing(float x, float z)
        {
            int bx = (int)((x - MinX) / Bucket), bz = (int)((z - MinZ) / Bucket);
            if (bx < 0 || bz < 0 || bx >= _bx || bz >= _bz) return 0;
            int count = 0, end = _first[bz * _bx + bx + 1];
            for (int n = _first[bz * _bx + bx]; n < end; n++)
            {
                Stretch points = _near[n];
                Leg best = Closest(points.From, x, z);
                float previous = best.Distance;
                bool falling = true;
                for (int id = points.From + 1; id <= points.To; id++)
                {
                    Leg leg = Closest(id, x, z);
                    if (leg.Distance > previous && falling)
                    {
                        Keep(best, ref count);
                        falling = false;
                    }
                    if (leg.Distance < previous) { best = leg; falling = true; }
                    previous = leg.Distance;
                }
                if (falling) Keep(best, ref count);
            }
            return count;
        }

        private void Keep(Leg leg, ref int count)
        {
            if (leg.Distance > Reach) return;
            _legs ??= new Leg[8];
            if (count == _legs.Length)
            {
                if (_legs[count - 1].Distance <= leg.Distance) return;
                count--; // the furthest gives way
            }
            int at = count++;
            while (at > 0 && _legs[at - 1].Distance > leg.Distance) { _legs[at] = _legs[at - 1]; at--; }
            _legs[at] = leg;
        }

        private Leg Closest(int id, float x, float z)
        {
            int r = id / 65536, p = id % 65536;
            Route route = Routes[r];
            float ax = route.X[p], az = route.Z[p], dx = route.X[p + 1] - ax, dz = route.Z[p + 1] - az;
            float length = dx * dx + dz * dz, t = Mathx.Clamp01(((x - ax) * dx + (z - az) * dz) / length);
            float ox = x - ax - dx * t, oz = z - az - dz * t, distance = MathF.Sqrt(ox * ox + oz * oz);
            return new Leg
            {
                Route = r,
                Distance = distance,
                Offset = ox * dz - oz * dx >= 0f ? distance : -distance,
                Along = (p + t) * Route.Step,
                Height = route.Y[p] + (route.Y[p + 1] - route.Y[p]) * t,
            };
        }

        /// <summary>Bumps on the road. On wet earth they also twist from side to side, as heavy trucks leave them.</summary>
        private static float Bumps(Route route, Leg leg, float x, float z)
        {
            foreach (MudHole hole in route.Mud) if (MathF.Abs(leg.Along - hole.At) < hole.Length * 0.5f + 3f) return 0f;
            foreach (LayBy stop in route.Stops) if (MathF.Abs(leg.Along - stop.At) < stop.Length * 0.5f + 3f) return 0f;
            float bumps = (Noise(x * 0.33f, z * 0.33f) + 0.5f * Noise(x * 0.71f + 9f, z * 0.71f)) * route.Roughness;
            if (route.Ground == Ground.WetEarth)
                bumps += MathF.Sin(leg.Along * 0.62f) * Mathx.Clamp(leg.Offset / 1.05f, -1f, 1f) * 0.13f * Mathx.Clamp01(Noise(leg.Along * 0.021f, 3f) * 4f);
            return bumps;
        }

        public float Height(float x, float z) => At(x, z).Height;

        /// <summary>Metres to the edge of the nearest road; large when there is none about.</summary>
        public float FromRoad(float x, float z)
        {
            Place p = At(x, z);
            return p.Route < 0 ? float.MaxValue : MathF.Max(0f, MathF.Abs(p.Offset) - Routes[p.Route].Half(p.Along, p.Offset));
        }

        /// <summary>The nearest point of all roads, however far away. Looks at every point of every road, so not for every step.</summary>
        public (int Route, float Along) NearestRoad(float x, float z)
        {
            (int route, int point) = (-1, 0);
            float nearest = float.MaxValue;
            for (int r = 0; r < Routes.Length; r++)
            for (int p = 0; p < Routes[r].Count; p++)
            {
                float dx = Routes[r].X[p] - x, dz = Routes[r].Z[p] - z, away = dx * dx + dz * dz;
                if (away < nearest) (nearest, route, point) = (away, r, p);
            }
            return (route, point * Route.Step);
        }

        /// <summary>0 to 1: how much snow lies here.</summary>
        public static float Snow(float x, float height, float z) => Mathx.Clamp01((height - SnowLine + 5f * Noise(x * 0.045f, z * 0.045f)) / 5f);

        /// <summary>From which height on wheels grip as on snow here: where <see cref="Snow"/> passes one half. For whoever draws the snow, so that it begins where it begins for the wheels.</summary>
        public static float SnowFrom(float x, float z) => SnowLine + 2.5f - 5f * Noise(x * 0.045f, z * 0.045f);

        public Surface SurfaceAt(float x, float z)
        {
            // Asked for each wheel in every step. On a road the ground follows from the road, unless snow lies on it; so far below the snow nobody needs to know the height to the millimetre. A road
            // is at most 4 m off the height of its line, bumps and banks counted, and the noise in the edge of the snow moves it by 11 m at most.
            int count = Passing(x, z);
            if (count > 0)
            {
                Leg first = _legs[0];
                Route on = Routes[first.Route];
                float road = Mathx.Clamp01(1.4f - (first.Distance - on.Half(first.Along, first.Offset) + 0.4f) / 1.2f); // as in At
                if (road >= 0.5f && first.Height < SnowLine - 16f) return Grounds.Of(on.Ground);
            }
            Place p = At(x, z, count);
            if (Snow(x, p.Height, z) > 0.5f) return Grounds.Snow;
            if (p.Road < 0.5f)
            {
                float slope = MathF.Abs(Height(x + 1f, z) - p.Height) + MathF.Abs(Height(x, z + 1f) - p.Height);
                return slope > 0.85f ? Grounds.Rock : Grounds.Grass;
            }
            return Grounds.Of(Routes[p.Route].Ground);
        }
    }
}
