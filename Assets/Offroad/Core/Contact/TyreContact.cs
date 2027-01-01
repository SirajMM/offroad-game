using System;

namespace Offroad.Core
{
    /// <summary>Height of the ground at a place, m.</summary>
    public interface IGround
    {
        float Height(float x, float z);
    }

    /// <summary>Where a wheel is. X to the right, Y up, Z forward; the heading is a unit vector along the ground.</summary>
    public struct WheelPose
    {
        public float X, Y, Z, HeadX, HeadZ;
        /// <summary>Lean of the wheel, rad. Positive when its right side is higher.</summary>
        public float Tilt;
    }

    /// <summary>What presses on a wheel when every part of the tread that is below the ground counts, by how deep it is.</summary>
    public struct TyreTouch
    {
        /// <summary>How far the hub has to go up until the tyre only just touches, m. Negative: that much air is below it.</summary>
        public float Lift;
        /// <summary>How far the ground stands inside the round of the tyre where it is highest, m, towards the hub. At a step ahead less than <see cref="Lift"/>, which counts straight up. For the rim: <see cref="DamageModel"/>.</summary>
        public float Pressed;
        /// <summary>Depth added up over the tread, m³. Times a stiffness in N/m³ it is the force of the tyre upwards.</summary>
        public float Volume;
        /// <summary>The middle of the load, m from the middle of the wheel: forward, and to its right along the axle.</summary>
        public float Along, Across;
        /// <summary>Rise of the contact forward and to the right, m per m. The force of the ground is (-SlopeLong, -SlopeLat, 1) for each newton upwards.</summary>
        public float SlopeLong, SlopeLat;
        /// <summary>How far a wall stands inside the side of the tyre, m.</summary>
        public float WallLeft, WallRight;
        public int Queries;
    }

    /// <summary>
    /// What the tread of a tyre that gives way touches: lines across the tread, points round its lower arc. Not the highest point counts but the depth of
    /// the whole tread, so when the wheel moves from one stone to the next, the load moves over bit by bit. It keeps nothing from one step to the next, so it
    /// cannot lag behind the ground, and its force comes from a stored energy and creates none: each bit of tread is a spring that pushes towards the hub.
    /// </summary>
    public class TyreContact
    {
        private const float Arc = 60f;           // degrees either side of straight down
        private const float Doubtful = 0.015f;   // m between two points; more may be a step and is looked at
        private const float Kept = 0.8f;          // share of the difference that has to stay in ever smaller pieces, or it is only a slope
        private const int Halvings = 12;         // until the place of a step is far finer than 0.1 mm: a wheel on its edge trembles by about as much as this is wrong
        private const float LeastWall = 0.05f;   // m, judgement
        private const float Beyond = 2f;         // judgement: at 1 the ground leaves the tyre half way to the next line, where the width of this one ends; twice that leaves slopes and stones as they were

        private struct Piece
        {
            public float From, To, First, Last;
            public Piece(float from, float to, float first, float last) { From = from; To = to; First = first; Last = last; }
        }

        private readonly float _radius, _width;
        private readonly int _lines, _points;
        private readonly float[] _s, _c, _height, _across, _lift, _along;
        private readonly Piece[] _pieces;        // up to two for each gap between two points
        private readonly int[] _count;

        public TyreContact(float radius, float width, int lines, int points)
        {
            _radius = radius;
            _width = width;
            _lines = lines;
            _points = points;
            _s = new float[points];
            _c = new float[points];
            for (int i = 0; i < points; i++)
            {
                float angle = (2f * i / (points - 1f) - 1f) * Arc * MathF.PI / 180f;
                _s[i] = radius * MathF.Sin(angle);
                _c[i] = radius * MathF.Cos(angle);
            }
            _height = new float[points];
            _across = new float[lines];
            for (int j = 0; j < lines; j++) _across[j] = width * (j / (lines - 1f) - 0.5f);
            _lift = new float[lines];
            _along = new float[lines];
            _count = new int[lines];
            _pieces = new Piece[lines * (points - 1) * 2];
        }

        private float Below(float s) => MathF.Sqrt(MathF.Max(0f, _radius * _radius - s * s));

        private float Ground<T>(T ground, in WheelPose p, float cos, float sin, float across, float s, float c) where T : IGround
        {
            float side = across * cos + c * sin;
            return ground.Height(p.X + p.HeadX * s + p.HeadZ * side, p.Z + p.HeadZ * s - p.HeadX * side) - p.Y - across * sin;
        }

        public TyreTouch Find<T>(T ground, in WheelPose pose) where T : IGround
        {
            float cos = MathF.Cos(pose.Tilt), sin = MathF.Sin(pose.Tilt), top = float.MinValue;
            var touch = new TyreTouch { Queries = _lines * _points };
            for (int j = 0; j < _lines; j++) Line(ground, pose, cos, sin, j, ref touch.Queries);

            // The part of the width that each line stands for: half way to the next one, or up to a step between them.
            Span<float> edge = stackalloc float[_lines + 1], rise = stackalloc float[_lines + 1];
            edge[0] = _across[0];
            edge[_lines] = _across[_lines - 1];
            int first = 0, last = _lines - 1;
            for (int j = 1; j < _lines; j++)
            {
                edge[j] = 0.5f * (_across[j - 1] + _across[j]);
                rise[j] = Rise(_lift[j - 1], _lift[j]) / (_across[j] - _across[j - 1]);
                if (MathF.Abs(_lift[j] - _lift[j - 1]) <= Doubtful || !Step(ground, pose, cos, sin, j, ref edge[j], ref touch.Queries)) continue;
                rise[j] = 0f;
                // Shorter to push the wheel aside than to lift it out from where it is now: a wall, which carries nothing.
                float left = edge[j] - edge[0], right = edge[_lines] - edge[j];
                if (_lift[j - 1] > _lift[j] && _lift[0] > LeastWall && left < _lift[0]) { first = j; touch.WallLeft = left; }
                if (_lift[j] > _lift[j - 1] && _lift[_lines - 1] > LeastWall && right < _lift[_lines - 1] && last == _lines - 1) { last = j - 1; touch.WallRight = right; }
            }
            if (first > last) { first = 0; last = _lines - 1; touch.WallLeft = touch.WallRight = 0f; }
            int highest = first;
            for (int j = first; j <= last; j++) if (_lift[j] > top) (top, highest) = (_lift[j], j);
            touch.Lift = top;
            float at = _along[highest], under = Below(at) - top / cos;
            touch.Pressed = top <= 0f ? 0f : under > 0f ? _radius - MathF.Sqrt(at * at + under * under) : _radius;

            for (int j = first; j <= last; j++)
            {
                float area = 0f, moment = 0f, slope = 0f, width = edge[j + 1] - edge[j];
                for (int n = 0; n < _count[j]; n++) Add(_pieces[j * (_points - 1) * 2 + n], cos, ref area, ref moment, ref slope);
                float volume = area * width;
                touch.Volume += volume;
                touch.Along += moment * width;
                touch.SlopeLong += slope * width;
                touch.Across += volume * 0.5f * (edge[j] + edge[j + 1]);
                touch.SlopeLat += volume * (j == 0 ? rise[1] : j == _lines - 1 ? rise[j] : 0.5f * (rise[j] + rise[j + 1]));
            }
            if (touch.Volume <= 0f) return touch;
            touch.Along /= touch.Volume;
            touch.Across /= touch.Volume;
            touch.SlopeLat = (touch.SlopeLat / touch.Volume + sin) / cos;
            touch.SlopeLong *= (cos + touch.SlopeLat * sin) / touch.Volume;
            return touch;
        }

        /// <summary>Adds up how deep one piece is in the ground. The round of the wheel counts as a parabola through three points of it.</summary>
        private void Add(in Piece p, float cos, ref float area, ref float moment, ref float slope)
        {
            float length = p.To - p.From, middle = 0.5f * (p.From + p.To);
            if (length <= 0f) return;
            float a = p.First + Below(p.From) * cos, b = p.Last + Below(p.To) * cos, m = 0.5f * (p.First + p.Last) + Below(middle) * cos;
            float bow = 2f * (2f * m - a - b), rise = b - a + bow; // a + rise u - bow u^2, u from 0 to 1; bow is never negative
            float from = 0f, to = 1f;
            if (a <= 0f || b <= 0f)
            {
                if (bow < 1e-9f)
                {
                    if (a <= 0f && b <= 0f) return;
                    if (a < 0f) from = -a / rise; else if (b < 0f) to = -a / rise;
                }
                else
                {
                    float inside = rise * rise + 4f * bow * a;
                    if (inside <= 0f) return;
                    float root = MathF.Sqrt(inside);
                    from = MathF.Max(0f, (rise - root) / (2f * bow));
                    to = MathF.Min(1f, (rise + root) / (2f * bow));
                    if (from >= to) return;
                }
            }
            float u2 = to * to - from * from, u3 = to * to * to - from * from * from, u4 = to * to * to * to - from * from * from * from;
            float sum = a * (to - from) + rise * u2 / 2f - bow * u3 / 3f, first = a * u2 / 2f + rise * u3 / 3f - bow * u4 / 4f;
            if (sum <= 0f) return;
            float at = Math.Clamp(p.From + length * first / sum, p.From, p.To);
            area += sum * length;
            moment += sum * length * at;
            slope += sum * length * at / Below(at); // each bit of tread pushes towards the hub
        }

        private void Line<T>(T ground, in WheelPose pose, float cos, float sin, int j, ref int queries) where T : IGround
        {
            int count = 0, start = j * (_points - 1) * 2;
            float across = _across[j], best = float.MinValue, at = 0f;
            for (int i = 0; i < _points; i++) _height[i] = Ground(ground, pose, cos, sin, across, _s[i], _c[i]);
            for (int i = 0; i + 1 < _points; i++)
            {
                float s0 = _s[i], s1 = _s[i + 1], h0 = _height[i], h1 = _height[i + 1];
                float upper = MathF.Max(h0, h1) + (s0 < 0f && s1 > 0f ? _radius : MathF.Max(_c[i], _c[i + 1])) * cos;
                if (upper < 0f && upper < best - 0.1f) continue; // far from the wheel
                if (MathF.Abs(h1 - h0) > Doubtful)
                {
                    float low = h0, high = h1, x0 = s0, x1 = s1;
                    bool step = true;
                    for (int n = 0; n <= Halvings && step; n++)
                    {
                        float middle = 0.5f * (x0 + x1), h = Ground(ground, pose, cos, sin, across, middle, Below(middle));
                        queries++;
                        if (MathF.Abs(h - low) < MathF.Abs(h - high)) { x0 = middle; low = h; } else { x1 = middle; high = h; }
                        step = MathF.Abs(high - low) > Kept * MathF.Abs(h1 - h0);
                    }
                    if (step)
                    {
                        float cut = 0.5f * (x0 + x1);
                        _pieces[start + count++] = new Piece(s0, cut, h0, low);
                        _pieces[start + count++] = new Piece(cut, s1, high, h1);
                        Highest(_pieces[start + count - 2], cos, ref best, ref at);
                        Highest(_pieces[start + count - 1], cos, ref best, ref at);
                        continue;
                    }
                    // Only steep or bent: it stays one straight piece. Using what was just learned would be closer, but the force would jump each
                    // time the ground passes the limit for asking, and a standing wheel would never come to rest.
                }
                _pieces[start + count++] = new Piece(s0, s1, h0, h1);
                Highest(_pieces[start + count - 1], cos, ref best, ref at);
            }
            _count[j] = count;
            _lift[j] = best;
            _along[j] = at;
        }

        private void Highest(in Piece p, float cos, ref float best, ref float at)
        {
            float slope = p.To > p.From ? (p.Last - p.First) / (p.To - p.From) : 0f, tan = slope / cos, s = Math.Clamp(_radius * tan / MathF.Sqrt(1f + tan * tan), p.From, p.To);
            float up = p.First + slope * (s - p.From) + Below(s) * cos;
            if (up > best) { best = up; at = s; }
        }

        /// <summary>
        /// From one line to the next, but not down to where no tread is. Beside a rock the next line hangs a metre above the ground; that drop says nothing about the direction of the force, and taken whole it
        /// turned all of it sideways for one step, at ten times the load. <see cref="Beyond"/> times as far below the tyre as the other line is pressed in, and no further.
        /// </summary>
        private static float Rise(float from, float to)
        {
            float least = -Beyond * MathF.Max(from, to);
            return least >= 0f ? to - from : MathF.Max(to, least) - MathF.Max(from, least);
        }

        /// <summary>Whether there is a step between two lines, and where.</summary>
        private bool Step<T>(T ground, in WheelPose pose, float cos, float sin, int j, ref float edge, ref int queries) where T : IGround
        {
            // Both lines are asked at the same place round the wheel. Their highest points lie elsewhere, and would look like a step that is none.
            bool right = _lift[j] > _lift[j - 1];
            float s = _along[right ? j : j - 1], c = Below(s), a = _across[j - 1], b = _across[j], other = Ground(ground, pose, cos, sin, right ? a : b, s, c) + c * cos;
            float low = right ? other : _lift[j - 1], high = right ? _lift[j] : other, whole = MathF.Abs(high - low);
            queries++;
            if (whole <= Doubtful) return false;
            for (int n = 0; n <= Halvings; n++)
            {
                float middle = 0.5f * (a + b), l = Ground(ground, pose, cos, sin, middle, s, c) + c * cos;
                queries++;
                if (MathF.Abs(l - low) < MathF.Abs(l - high)) { a = middle; low = l; } else { b = middle; high = l; }
                if (MathF.Abs(high - low) < Kept * whole) return false;
            }
            edge = 0.5f * (a + b);
            return true;
        }
    }
}
