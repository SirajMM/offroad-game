using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>One tree or rock of a large map.</summary>
    public struct Plant
    {
        public float X, Z;
        /// <summary>Of a tree times its usual height, of a rock its width, m.</summary>
        public float Size;
        /// <summary>Degrees.</summary>
        public float Turn, LeanX, LeanZ;
        /// <summary>Which of the shapes.</summary>
        public int Kind;
        public bool Rock;
    }

    /// <summary>
    /// On trial: which trees and rocks stand beside the roads. Every 4 m there may be one; whether there is, and which, follows from the
    /// place alone. So it is the same whatever square is asked for, in whatever order and by whatever thread. docs/plans/forest-stream.md.
    /// </summary>
    public class Planting
    {
        public const int TreeKinds = 4, RockKinds = 6;
        /// <summary>One place for a plant in each such square, m. The squares asked for have to be made of whole ones.</summary>
        public const float Grid = 4f;
        /// <summary>No two stand nearer to each other, m.</summary>
        public const float Apart = 1.8f;
        private const float FromRoad = 3f, Step = 8f, FromField = 8f, FromPlace = 18f;

        public readonly float Reach;
        private readonly Land _land;
        private readonly float[] _x, _z; // points of the roads
        private readonly bool _free;     // the field and the places at the roads stay free

        /// <summary>Along all roads of the land. Its flat field and the places at the roads, with their buildings, stay free.</summary>
        /// <param name="reach">How far from the middle of a road, m.</param>
        public Planting(Land land, float reach)
        {
            _land = land;
            Reach = reach;
            _free = true;
            var x = new List<float>();
            var z = new List<float>();
            foreach (Route road in land.Routes)
                for (float along = 0f; along < road.Length + Step; along += Step)
                {
                    road.Sample(along, out float px, out _, out float pz, out _, out _);
                    x.Add(px);
                    z.Add(pz);
                }
            (_x, _z) = (x.ToArray(), z.ToArray());
        }

        /// <summary>Along a stretch of one road.</summary>
        /// <param name="reach">How far from the middle of the road, m.</param>
        public Planting(Land land, Route road, float from, float to, float reach)
        {
            _land = land;
            Reach = reach;
            int count = (int)MathF.Ceiling((to - from) / Step) + 1;
            _x = new float[count];
            _z = new float[count];
            for (int i = 0; i < count; i++) road.Sample(MathF.Min(from + i * Step, to), out _x[i], out _, out _z[i], out _, out _);
        }

        /// <summary>Adds what stands in a square.</summary>
        public void In(float minX, float minZ, float size, List<Plant> into)
        {
            if (!Any(minX, minZ, size)) return;
            int x0 = (int)MathF.Round(minX / Grid), z0 = (int)MathF.Round(minZ / Grid), n = (int)MathF.Round(size / Grid);
            for (int z = z0; z < z0 + n; z++)
            for (int x = x0; x < x0 + n; x++)
                if (At(x, z, out Plant plant)) into.Add(plant);
        }

        private bool Any(float minX, float minZ, float size)
        {
            for (int i = 0; i < _x.Length; i++)
            {
                float dx = MathF.Max(MathF.Max(minX - _x[i], _x[i] - minX - size), 0f), dz = MathF.Max(MathF.Max(minZ - _z[i], _z[i] - minZ - size), 0f);
                if (dx * dx + dz * dz < Reach * Reach) return true;
            }
            return false;
        }

        private bool At(int ix, int iz, out Plant plant)
        {
            plant = default;
            uint seed = Mix((uint)(ix * 374761393) ^ (uint)(iz * 668265263) ^ 0x5bd1e995u);
            float Next(float a, float b)
            {
                seed = Mix(seed + 0x9e3779b9u);
                return a + (b - a) * ((seed >> 8) * (1f / 16777216f));
            }
            float pick = Next(0f, 1f);
            bool rock = pick < 0.012f;
            const float room = (Grid - Apart) * 0.5f;
            float x = (ix + 0.5f) * Grid + Next(-room, room), z = (iz + 0.5f) * Grid + Next(-room, room);
            // Thick and thin, as the forest of the test track, but thicker.
            if (!rock && pick > 0.012f + 0.32f * Mathx.Clamp01(0.45f + 1.3f * Land.Noise(x * 0.02f + 70f, z * 0.02f + 40f))) return false;

            float near = float.MaxValue;
            for (int i = 0; i < _x.Length; i++) near = MathF.Min(near, (x - _x[i]) * (x - _x[i]) + (z - _z[i]) * (z - _z[i]));
            if (near > Reach * Reach || (_free && !Free(x, z))) return false;

            float size = rock ? 0.5f + 2f * MathF.Pow(Next(0f, 1f), 2.5f) : Next(0.75f, 1.45f);
            if (_land.FromRoad(x, z) < (rock ? FromRoad + size * 0.5f : FromRoad)) return false;
            float y = _land.Height(x, z), slope = MathF.Max(MathF.Abs(_land.Height(x + 1.5f, z) - y), MathF.Abs(_land.Height(x, z + 1.5f) - y)) / 1.5f;
            if (!rock && (slope > Next(0.5f, 0.9f) || Land.Snow(x, y, z) > Next(0.1f, 1f))) return false; // few on rock and in the snow
            plant = new Plant
            {
                X = x, Z = z, Size = size, Rock = rock, Turn = Next(0f, 360f), LeanX = Next(-3f, 3f), LeanZ = Next(-3f, 3f),
                Kind = Math.Min((int)Next(0f, rock ? RockKinds : TreeKinds), (rock ? RockKinds : TreeKinds) - 1),
            };
            return true;
        }

        private bool Free(float x, float z)
        {
            if (x > _land.FlatMinX - FromField && x < _land.FlatMaxX + FromField && z > _land.FlatMinZ - FromField && z < _land.FlatMaxZ + FromField) return false;
            foreach (Route road in _land.Routes)
            foreach (LayBy stop in road.Stops)
            {
                road.Sample(stop.At, out float px, out _, out float pz, out _, out _);
                if ((x - px) * (x - px) + (z - pz) * (z - pz) < FromPlace * FromPlace) return false;
            }
            return true;
        }

        private static uint Mix(uint h)
        {
            unchecked
            {
                h = (h ^ (h >> 16)) * 0x7feb352du;
                h = (h ^ (h >> 15)) * 0x846ca68bu;
                return h ^ (h >> 16);
            }
        }
    }
}
