using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Deliberate groups along one stretch of the Forest Track: old and young trees close together, some dead ones, boulders and fallen trunks, with
    /// open gaps between that frame the road. Only for the picture. The trees of the land keep place, count, size and bodies; a group forms round one
    /// of them where one is near.
    /// None of these things has a body, so all of them, whatever their height, stand at least <see cref="Free"/> metres beyond the edge of every road
    /// and lay-by, and none in the field: <see cref="Clear"/> is asked for each single one. That is twice the strip that the land keeps free of
    /// its own trees. A truck that leaves the road by more than two of its own widths can still drive through them.
    /// </summary>
    public class Stands
    {
        /// <summary>Metres between the edge of a road and the nearest side of anything here that is hard.</summary>
        public const float Free = 6f;
        private const int Track = 0; // the Forest Track
        private const float From = 78f, To = 292f; // m along it

        public struct Tree { public Vector3 At; public float Size, Turn, Tone; public int Kind; }
        public struct Boulder { public Vector3 At; public float Size, Turn; public int Seed; }
        public struct Log { public Vector3 At, Up; public float Size, Turn; }

        public readonly List<Tree> Trees = new List<Tree>();
        public readonly List<Boulder> Boulders = new List<Boulder>();
        public readonly List<Log> Logs = new List<Log>();
        /// <summary>x, z and radius of each group; undergrowth is thickest there.</summary>
        public readonly List<Vector3> Groups = new List<Vector3>();
        /// <summary>The smallest distance between the side of a hard thing and the edge of a road, m.</summary>
        public float Nearest { get; private set; } = float.MaxValue;

        private readonly Land _land;
        private readonly System.Random _random = new System.Random(421);
        private readonly List<Vector3> _taken = new List<Vector3>(); // x, z, radius that nothing else may stand in

        private float R(float a, float b) => a + (float)_random.NextDouble() * (b - a);

        /// <param name="trees">x, z, size of the trees of the land.</param>
        /// <param name="rocks">x, z, half width of its rocks.</param>
        public Stands(Land land, List<Vector3> trees, List<Vector3> rocks)
        {
            _land = land;
            foreach (Vector3 t in trees) _taken.Add(new Vector3(t.x, t.y, 1.0f));
            _taken.AddRange(rocks);
            // Four rows on both sides. The first frames the road, the last ones close the view between the hills.
            float[] near = { 9.5f, 23f, 46f, 82f }, far = { 13f, 36f, 74f, 135f }, apart = { 21f, 19f, 17f, 13f };
            for (int row = 0; row < near.Length; row++)
            for (int side = -1; side <= 1; side += 2)
                for (float along = From + R(0f, apart[row]); along < To; along += apart[row] * R(0.75f, 1.35f))
                {
                    Route route = land.Routes[Track];
                    route.Sample(along, out float x, out _, out float z, out float dx, out float dz);
                    float beside = side * (route.Half(along, side) + R(near[row], far[row]));
                    Group(new Vector2(x + dz * beside, z - dx * beside), row, new Vector2(-dz * side, dx * side), trees);
                }
        }

        /// <summary>Whether something this wide may stand here: far enough from every road, outside the field, on ground that is neither steep nor white.</summary>
        private bool Clear(float x, float z, float half)
        {
            if (x < _land.MinX + 20f || x > _land.MaxX - 20f || z < _land.MinZ + 20f || z > _land.MaxZ - 20f) return false;
            if (x > _land.FlatMinX - 8f - half && x < _land.FlatMaxX + 8f + half && z > _land.FlatMinZ - 8f - half && z < _land.FlatMaxZ + 8f + half) return false;
            // The land knows only the nearest road of a place, so it is asked round the thing as well.
            for (int i = 0; i < 9; i++)
            {
                float turn = i * 0.7854f, away = i == 8 ? 0f : half;
                if (_land.FromRoad(x + Mathf.Cos(turn) * away, z + Mathf.Sin(turn) * away) < Free) return false;
            }
            float y = _land.Height(x, z);
            return Slope(x, z, y) < 0.75f && Land.Snow(x, y, z) < 0.2f;
        }

        private float Slope(float x, float z, float y) => Mathf.Max(Mathf.Abs(_land.Height(x + 1.5f, z) - y), Mathf.Abs(_land.Height(x, z + 1.5f) - y)) / 1.5f;

        private bool Room(float x, float z, float radius)
        {
            foreach (Vector3 t in _taken) if ((t.x - x) * (t.x - x) + (t.y - z) * (t.y - z) < (t.z + radius) * (t.z + radius)) return false;
            return true;
        }

        private void Take(float x, float z, float half, float room)
        {
            _taken.Add(new Vector3(x, z, room));
            Nearest = Mathf.Min(Nearest, _land.FromRoad(x, z) - half);
        }

        /// <param name="road">Towards the road.</param>
        private void Group(Vector2 middle, int row, Vector2 road, List<Vector3> trees)
        {
            float best = 8f;
            Vector2 at = middle;
            foreach (Vector3 t in trees)
            {
                float d = Vector2.Distance(middle, new Vector2(t.x, t.y));
                if (d < best && _land.FromRoad(t.x, t.y) > 4f) { best = d; at = new Vector2(t.x, t.y); }
            }
            float radius = row == 0 ? R(3.2f, 4.8f) : R(4.5f, 7.5f) + row;
            int old = row == 0 ? 1 : R(0f, 1f) < 0.5f ? 1 : 2, middling = row + Mathf.RoundToInt(R(2f, 3.4f)), young = row == 3 ? 0 : Mathf.RoundToInt(R(2f, 5f));
            int before = Trees.Count;
            // Boulders lie on the side of the road, where they are seen, then the old trees, the younger ones round them.
            if (R(0f, 1f) < (row == 0 ? 0.75f : row == 1 ? 0.4f : 0f))
            {
                float size = R(1.5f, 3.1f);
                Vector2 b = at + road * R(1.5f, 3.5f) + new Vector2(road.y, -road.x) * R(-3f, 3f);
                if (Stone(b, size)) for (int i = 0; i < 2; i++) { float turn = R(0f, 6.283f); Stone(b + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (size * 0.5f + R(0.3f, 0.7f)), size * R(0.25f, 0.45f)); }
            }
            for (int i = 0; i < old; i++) Plant(at, radius * 0.5f, R(1.10f, 1.45f), R(0f, 1f) < 0.65f ? 1 : 3, 1.3f);
            for (int i = 0; i < middling; i++) { float pick = R(0f, 1f); Plant(at, radius, R(0.60f, 1.05f), pick < 0.35f ? 0 : pick < 0.75f ? 2 : 1, 1.0f); }
            for (int i = 0; i < young; i++) Plant(at, radius * 1.25f, R(0.22f, 0.48f), 0, 0.5f);
            if (R(0f, 1f) < (row == 0 ? 0.6f : 0.4f)) Plant(at, radius, R(0.75f, 1.25f), 4, 0.8f);
            if (Trees.Count == before) return;
            Groups.Add(new Vector3(at.x, at.y, radius));
            if (row < 2 && R(0f, 1f) < 0.8f) Fallen(at + road * R(0f, 3f), radius);
        }

        private void Plant(Vector2 middle, float radius, float size, int kind, float room)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                float turn = R(0f, 6.283f), away = radius * Mathf.Sqrt(R(0.02f, 1f)), x = middle.x + Mathf.Cos(turn) * away, z = middle.y + Mathf.Sin(turn) * away;
                if (!Room(x, z, room * 0.6f) || !Clear(x, z, 0.25f * size)) continue;
                float y = _land.Height(x, z);
                Trees.Add(new Tree { At = new Vector3(x, y - 0.15f - Slope(x, z, y) * 0.2f, z), Size = size, Turn = R(0f, 6.283f), Kind = kind, Tone = R(0f, 1f) });
                Take(x, z, 0.25f * size, room);
                return;
            }
        }

        private bool Stone(Vector2 at, float size)
        {
            float half = size * 0.55f;
            if (!Room(at.x, at.y, half) || !Clear(at.x, at.y, half)) return false;
            Boulders.Add(new Boulder { At = new Vector3(at.x, _land.Height(at.x, at.y) + size * 0.10f, at.y), Size = size, Turn = R(0f, 360f), Seed = _random.Next(10000) });
            Take(at.x, at.y, half, half);
            return true;
        }

        /// <summary>A whole trunk on the ground, sunk in as far as the ground is uneven below it.</summary>
        private void Fallen(Vector2 middle, float radius)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                float turn = R(0f, 6.283f), size = R(1.2f, 2.0f), half = 1.8f * size, x = middle.x + R(-radius, radius), z = middle.y + R(-radius, radius);
                var way = new Vector2(Mathf.Cos(turn), -Mathf.Sin(turn)); // its long side is x
                bool free = Clear(x, z, half);
                for (int i = -2; i <= 2 && free; i++) free = Room(x + way.x * half * i * 0.5f, z + way.y * half * i * 0.5f, 0.3f);
                if (!free) continue;
                float y = _land.Height(x, z), hollow = 0f;
                Vector3 up = new Vector3(_land.Height(x - 1.5f, z) - _land.Height(x + 1.5f, z), 3f, _land.Height(x, z - 1.5f) - _land.Height(x, z + 1.5f)).normalized;
                var at = new Vector3(x, y, z);
                for (int i = -4; i <= 4; i++)
                {
                    float px = x + way.x * half * i * 0.25f, pz = z + way.y * half * i * 0.25f;
                    hollow = Mathf.Max(hollow, Vector3.Dot(at - new Vector3(px, _land.Height(px, pz), pz), up));
                }
                float thick = GroundShapes.LogRadius * size;
                if (hollow > thick) continue;
                Logs.Add(new Log { At = at + up * (thick * 0.72f - hollow * 0.7f), Up = up, Size = size, Turn = turn });
                for (int i = -2; i <= 2; i++) Take(x + way.x * half * i * 0.5f, z + way.y * half * i * 0.5f, thick, 0.3f);
                return;
            }
        }

        public string Told => $"{Groups.Count} groups with {Trees.Count} trees, {Boulders.Count} boulders and {Logs.Count} fallen trunks without bodies, none closer than {Nearest:0.0} m to the edge of a road";
    }
}
