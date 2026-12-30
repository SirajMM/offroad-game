using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>A trunk or post a cable can lie against, seen from above.</summary>
    public readonly struct Post
    {
        public readonly float X, Z, Radius;
        public Post(float x, float z, float radius) { X = x; Z = z; Radius = radius; }
    }

    /// <summary>
    /// On trial: the way of a tight cable from its hook to the truck, seen from above, round the trunks it was drawn against. It remembers on which side it
    /// passes each of them, and how often round. docs/plans/winch-path.md.
    /// </summary>
    public class CablePath
    {
        private struct Turn
        {
            public Post Post;
            /// <summary>1 when the post is on the left on the way from the hook to the truck, -1 on the right.</summary>
            public int Side;
            /// <summary>How far the cable goes round it, radians.</summary>
            public float Angle;
        }

        private readonly List<Turn> _turns = new List<Turn>();
        private float _hookX, _hookZ, _x, _z;

        /// <summary>Of the whole cable, m.</summary>
        public float Length { get; private set; }
        /// <summary>Of the stretch from the truck to the first post, or to the hook, m.</summary>
        public float Free { get; private set; }
        /// <summary>From the truck along that stretch: where the cable pulls it.</summary>
        public float TowardsX { get; private set; }
        public float TowardsZ { get; private set; }
        /// <summary>Posts it lies against.</summary>
        public int Count => _turns.Count;
        /// <summary>Round all of them together, radians.</summary>
        public float Around { get { float sum = 0f; foreach (Turn t in _turns) sum += t.Angle; return sum; } }

        /// <summary>A straight cable.</summary>
        public void Hook(float hookX, float hookZ, float x, float z)
        {
            (_hookX, _hookZ, _x, _z) = (hookX, hookZ, x, z);
            _turns.Clear();
            Measure();
        }

        /// <summary>For a saved game: four values for each post it lies against, from the hook on: x, z, the side it passes and how far round, radians.</summary>
        public float[] Keep()
        {
            var kept = new float[_turns.Count * 4];
            for (int i = 0; i < _turns.Count; i++) (kept[i * 4], kept[i * 4 + 1], kept[i * 4 + 2], kept[i * 4 + 3]) = (_turns[i].Post.X, _turns[i].Post.Z, _turns[i].Side, _turns[i].Angle);
            return kept;
        }

        /// <summary>Lays the cable as it was kept, for a truck that stands where it stood.</summary>
        /// <returns>False when a post is not there any more; the cable is then straight.</returns>
        public bool Lay(IReadOnlyList<float> kept, IReadOnlyList<Post> posts)
        {
            _turns.Clear();
            for (int i = 0; i + 3 < kept.Count; i += 4)
            {
                int found = -1;
                for (int k = 0; k < posts.Count && found < 0; k++) if (MathF.Abs(posts[k].X - kept[i]) < 0.1f && MathF.Abs(posts[k].Z - kept[i + 1]) < 0.1f) found = k;
                if (found < 0) { _turns.Clear(); Measure(); return false; }
                _turns.Add(new Turn { Post = posts[found], Side = kept[i + 2] < 0f ? -1 : 1, Angle = kept[i + 3] });
            }
            Measure();
            return true;
        }

        /// <summary>The truck has moved. Posts are those anywhere near the cable; the one it is hooked to must not be among them.</summary>
        public void Move(float x, float z, IReadOnlyList<Post> posts)
        {
            float far = MathF.Sqrt((x - _x) * (x - _x) + (z - _z) * (z - _z));
            if (!(far < 1e4f)) return;
            // In small steps, so that it cannot jump over a post.
            int steps = Math.Max(1, Math.Min((int)MathF.Ceiling(far / 0.05f), 400));
            float fromX = _x, fromZ = _z;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                _x = fromX + (x - fromX) * t;
                _z = fromZ + (z - fromZ) * t;
                Settle(posts);
            }
        }

        private void Settle(IReadOnlyList<Post> posts)
        {
            Measure();
            for (int guard = 0; guard < 16; guard++)
            {
                // Off the last post again, when the cable no longer bends round it.
                if (_turns.Count > 0 && _turns[_turns.Count - 1].Angle < 0f) { _turns.RemoveAt(_turns.Count - 1); Measure(); continue; }
                if (!Catch(posts)) return;
            }
        }

        /// <summary>Lays the free stretch against the post it is furthest inside of. Only this stretch can move.</summary>
        private bool Catch(IReadOnlyList<Post> posts)
        {
            float endX = _x + TowardsX * Free, endZ = _z + TowardsZ * Free, dx = -TowardsX, dz = -TowardsZ, deepest = 1e-4f;
            int found = -1, side = 0;
            for (int i = 0; i < posts.Count; i++)
            {
                Post p = posts[i];
                if (_turns.Count > 0 && Same(_turns[_turns.Count - 1].Post, p)) continue;
                float ox = p.X - endX, oz = p.Z - endZ, along = ox * dx + oz * dz;
                if (along <= 0f || along >= Free) continue;
                float left = oz * dx - ox * dz, inside = p.Radius - MathF.Abs(left);
                if (inside <= deepest) continue;
                deepest = inside;
                found = i;
                side = left >= 0f ? 1 : -1;
            }
            if (found < 0) return false;
            _turns.Add(new Turn { Post = posts[found], Side = side, Angle = 0f });
            Measure();
            return true;
        }

        private static bool Same(Post a, Post b) => a.X == b.X && a.Z == b.Z;

        /// <summary>From the hook on: straight from circle to circle, and round each of them.</summary>
        private void Measure()
        {
            var at = new Post(_hookX, _hookZ, 0f);
            int side = 0;
            float inX = 0f, inZ = 0f;
            Length = 0f;
            for (int i = 0; i <= _turns.Count; i++)
            {
                bool last = i == _turns.Count;
                Post next = last ? new Post(_x, _z, 0f) : _turns[i].Post;
                int nextSide = last ? 0 : _turns[i].Side;
                float cx = next.X - at.X, cz = next.Z - at.Z, q = nextSide * next.Radius - side * at.Radius, d2 = MathF.Max(cx * cx + cz * cz, 1e-8f);
                float straight = MathF.Sqrt(MathF.Max(d2 - q * q, 0f));
                // The way d and its left side n give the line between the middles: c = straight * d + q * n.
                float outX = (straight * cx + q * cz) / d2, outZ = (straight * cz - q * cx) / d2, size = MathF.Sqrt(outX * outX + outZ * outZ);
                if (size > 1e-6f) { outX /= size; outZ /= size; }
                if (i > 0)
                {
                    Turn turn = _turns[i - 1];
                    float angle = turn.Side * MathF.Atan2(inX * outZ - inZ * outX, inX * outX + inZ * outZ);
                    // The nearest to what it was before, so that it counts on when the cable goes round more than once.
                    turn.Angle = angle + 2f * MathF.PI * MathF.Round((turn.Angle - angle) / (2f * MathF.PI));
                    _turns[i - 1] = turn;
                    Length += MathF.Max(0f, turn.Angle) * at.Radius;
                }
                Length += straight;
                Free = straight;
                (inX, inZ) = (outX, outZ);
                at = next;
                side = nextSide;
            }
            TowardsX = -inX;
            TowardsZ = -inZ;
        }

        /// <summary>Points to draw it by, from the truck to the hook, at most this far apart where it goes round.</summary>
        public void Points(List<(float X, float Z)> into, float apart = 0.08f)
        {
            into.Clear();
            into.Add((_x, _z));
            float x = _x + TowardsX * Free, z = _z + TowardsZ * Free;
            for (int i = _turns.Count - 1; i >= 0; i--)
            {
                Turn t = _turns[i];
                int steps = Math.Max(1, Math.Min((int)MathF.Ceiling(t.Angle * t.Post.Radius / apart), 60));
                float rx = x - t.Post.X, rz = z - t.Post.Z;
                for (int k = 0; k <= steps; k++)
                {
                    float a = -t.Side * t.Angle * k / steps, c = MathF.Cos(a), s = MathF.Sin(a);
                    (x, z) = (t.Post.X + rx * c - rz * s, t.Post.Z + rx * s + rz * c);
                    into.Add((x, z));
                }
                if (i == 0) break;
                // On to the next post: the end of the straight piece between the two.
                Post from = _turns[i - 1].Post, to = t.Post;
                float cx = to.X - from.X, cz = to.Z - from.Z, q = t.Side * to.Radius - _turns[i - 1].Side * from.Radius, straight = MathF.Sqrt(MathF.Max(cx * cx + cz * cz - q * q, 0f));
                float d2 = MathF.Max(cx * cx + cz * cz, 1e-8f);
                x -= (straight * cx + q * cz) / d2 * straight;
                z -= (straight * cz - q * cx) / d2 * straight;
            }
            into.Add((_hookX, _hookZ));
        }
    }

    /// <summary>On trial: what a drum pulls with cable on it. The more layers, the longer the lever and the weaker the pull.</summary>
    public static class DrumPull
    {
        /// <summary>
        /// Share of the pull of the lowest layer. 0.1 for each layer above it fits a published table of a 20,000 lb winch (20,000, 18,173, 16,663, 15,361
        /// and 14,254 lb) to 0.2 %. Source in docs/plans/winch-path.md.
        /// </summary>
        /// <param name="layer">1 is the lowest, on the drum itself.</param>
        public static float Share(int layer) => 1f / (1f + 0.1f * (Math.Max(layer, 1) - 1));

        /// <summary>The layer the cable leaves from, when all layers hold the same length.</summary>
        public static int Layer(float outside, float whole, int layers) => Math.Max(1, Math.Min(layers, (int)MathF.Ceiling((1f - Mathx.Clamp01(outside / whole)) * layers)));
    }
}
