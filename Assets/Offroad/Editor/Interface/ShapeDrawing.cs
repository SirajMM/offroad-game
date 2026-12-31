using System;

namespace Offroad.EditorTools
{
    /// <summary>
    /// Draws the shapes and icons of the interface from lines, arcs and corners: one style, one stroke, no outside icon set. Without
    /// Unity, so that it can be looked at quickly.
    /// </summary>
    public static class ShapeDrawing
    {
        private const float Line = 1.7f; // of an icon, on its grid of 24

        /// <summary>The whole sheet, one byte for each pixel, from the top left: how much of it is covered.</summary>
        public static byte[] Sheet()
        {
            var sheet = new byte[ShapeSheet.Width * ShapeSheet.Height];
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
            {
                ShapeSheet.Cell cell = ShapeSheet.Cells[(int)shape];
                var pen = new Pen(cell.Width, cell.Height, cell.Width / 24f);
                Draw(shape, pen);
                for (int y = 0; y < cell.Height; y++)
                for (int x = 0; x < cell.Width; x++)
                    sheet[(cell.Y + y) * ShapeSheet.Width + cell.X + x] = (byte)MathF.Round(pen.Covered(x, y) * 255f);
            }
            return sheet;
        }

        private static void Draw(Shape shape, Pen p)
        {
            float size = p.Width;
            switch (shape)
            {
                case Shape.Fill: p.Everything(); break;
                case Shape.Panel: p.Pixels(); p.Box(0f, 0f, size, size, 12f); break;
                case Shape.Edge: p.Pixels(); p.Box(1.5f, 1.5f, size - 1.5f, size - 1.5f, 10.5f, 3f); break;
                case Shape.Disc: p.Pixels(); p.Dot(size * 0.5f, size * 0.5f, size * 0.5f - 0.5f); break;
                case Shape.Ring: p.Pixels(); p.Circle(size * 0.5f, size * 0.5f, size * 0.5f - 2.5f, 4f); break;
                case Shape.BigWheel: SteeringWheel(p, 1.5f, 9.8f); break;
                case Shape.Wheel: SteeringWheel(p, Line, 9.2f); break;
                case Shape.Play: p.Area(7.5f, 4.6f, 20f, 12f, 7.5f, 19.4f); break;
                case Shape.Gear:
                    p.Circle(12f, 12f, 3f, Line);
                    p.Circle(12f, 12f, 6.9f, Line);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * MathF.PI / 4f + MathF.PI / 8f, c = MathF.Cos(a), s = MathF.Sin(a);
                        p.Segment(12f + c * 7.4f, 12f + s * 7.4f, 12f + c * 9.2f, 12f + s * 9.2f, 3f);
                    }
                    break;
                case Shape.Flag: p.Path(Line, 6f, 21f, 6f, 3.5f, 19f, 3.5f, 16f, 8f, 19f, 12.5f, 6f, 12.5f); break;
                case Shape.Leave: p.Path(Line, 13f, 3.5f, 4.5f, 3.5f, 4.5f, 20.5f, 13f, 20.5f); p.Path(Line, 10f, 12f, 20.5f, 12f); p.Path(Line, 16.5f, 8f, 20.5f, 12f, 16.5f, 16f); break;
                case Shape.Pause: p.Segment(8.2f, 5.6f, 8.2f, 18.4f, 3.4f); p.Segment(15.8f, 5.6f, 15.8f, 18.4f, 3.4f); break;
                case Shape.Map:
                    p.Path(Line, 3f, 6f, 9f, 3.8f, 15f, 6f, 21f, 3.8f, 21f, 18f, 15f, 20.2f, 9f, 18f, 3f, 20.2f, 3f, 6f);
                    p.Path(Line, 9f, 3.8f, 9f, 18f);
                    p.Path(Line, 15f, 6f, 15f, 20.2f);
                    break;
                case Shape.Hook:
                    p.Circle(12f, 4.6f, 2.2f, Line);
                    p.Path(Line, 12f, 6.8f, 12f, 10f);
                    p.Arc(12f, 15.2f, 5.2f, -90f, 185f, Line);
                    p.Path(Line, 6.8f, 14.8f, 9.3f, 13.2f);
                    break;
                case Shape.Upright: // a truck, and an arrow round it
                    p.Arc(12f, 12f, 9.3f, -215f, 40f, Line);
                    p.Path(Line, 15.4f, 18.9f, 19.2f, 18f, 20.4f, 21.8f);
                    p.Path(Line, 7f, 13.4f, 7f, 8.6f, 13.2f, 8.6f, 13.2f, 13.4f);
                    p.Path(Line, 13.2f, 10.2f, 15.6f, 10.2f, 17f, 12f, 17f, 13.4f, 7f, 13.4f);
                    p.Dot(9.3f, 15f, 1.6f);
                    p.Dot(14.8f, 15f, 1.6f);
                    break;
                case Shape.Axles: // from above: three axles on one shaft
                    p.Path(Line, 12f, 5f, 12f, 19f);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 5f + i * 7f;
                        p.Path(Line, 5.5f, y, 18.5f, y);
                        p.Segment(4.8f, y - 1.3f, 4.8f, y + 1.3f, 3f);
                        p.Segment(19.2f, y - 1.3f, 19.2f, y + 1.3f, 3f);
                        p.Dot(12f, y, 2.1f);
                    }
                    break;
                case Shape.Lock:
                    p.Box(5f, 10.4f, 19f, 20.6f, 1.6f, Line);
                    p.Path(Line, 8f, 10.4f, 8f, 7.4f);
                    p.Path(Line, 16f, 10.4f, 16f, 7.4f);
                    p.Arc(12f, 7.4f, 4f, 180f, 360f, Line);
                    p.Segment(12f, 14.4f, 12f, 16.6f, 2.2f);
                    break;
                case Shape.Park: // as on the switch of a real truck
                    p.Circle(12f, 12f, 6.7f, Line);
                    p.Arc(12f, 12f, 10f, 135f, 225f, Line);
                    p.Arc(12f, 12f, 10f, -45f, 45f, Line);
                    p.Path(Line, 10.4f, 15.6f, 10.4f, 8.6f, 12.6f, 8.6f);
                    p.Arc(12.6f, 10.5f, 1.9f, -90f, 90f, Line);
                    p.Path(Line, 12.6f, 12.4f, 10.4f, 12.4f);
                    break;
                case Shape.Box:
                    p.Path(Line, 12f, 2.8f, 20.2f, 7.4f, 20.2f, 16.6f, 12f, 21.2f, 3.8f, 16.6f, 3.8f, 7.4f, 12f, 2.8f);
                    p.Path(Line, 3.8f, 7.4f, 12f, 12f, 20.2f, 7.4f);
                    p.Path(Line, 12f, 12f, 12f, 21.2f);
                    break;
                case Shape.Left: p.Path(2.2f, 15f, 4.5f, 7.5f, 12f, 15f, 19.5f); break;
                case Shape.Right: p.Path(2.2f, 9f, 4.5f, 16.5f, 12f, 9f, 19.5f); break;
                case Shape.Back: p.Path(Line, 20f, 12f, 4f, 12f); p.Path(Line, 10.5f, 5.5f, 4f, 12f, 10.5f, 18.5f); break;
                case Shape.Clock: p.Circle(12f, 12f, 9.2f, Line); p.Path(Line, 12f, 6.5f, 12f, 12f, 15.8f, 14.2f); break;
                case Shape.Warning: p.Path(Line, 12f, 3.4f, 21.6f, 20.2f, 2.4f, 20.2f, 12f, 3.4f); p.Path(2f, 12f, 9.4f, 12f, 13.8f); p.Dot(12f, 17f, 1.3f); break;
                case Shape.Check: p.Path(2.2f, 4f, 12.6f, 9.6f, 18.2f, 20f, 6.4f); break;
                case Shape.Pin: p.Arc(12f, 9.4f, 6.4f, 150f, 390f, Line); p.Path(Line, 6.46f, 12.6f, 12f, 21.4f, 17.54f, 12.6f); p.Dot(12f, 9.4f, 2.2f); break;
                case Shape.Pointer: p.Area(12f, 2f, 19.5f, 21f, 12f, 17f); p.Area(12f, 2f, 12f, 17f, 4.5f, 21f); break;
                case Shape.Screen: p.Box(3f, 4f, 21f, 16.4f, 1.6f, Line); p.Path(Line, 12f, 16.4f, 12f, 20f); p.Path(Line, 7.5f, 20f, 16.5f, 20f); break;
                case Shape.Person:
                    p.Circle(12f, 12f, 9.6f, Line);
                    p.Dot(12f, 6.9f, 1.6f);
                    p.Path(Line, 7f, 10.2f, 12f, 10.8f, 17f, 10.2f);
                    p.Path(Line, 12f, 10.8f, 12f, 14f);
                    p.Path(Line, 9.4f, 18.2f, 12f, 14f, 14.6f, 18.2f);
                    break;
                case Shape.Wrench: p.Arc(16.2f, 7.8f, 4.3f, -20f, 290f, 2.2f); p.Segment(12.9f, 11.1f, 5f, 19f, 3.4f); break;
                case Shape.Road:
                    p.Path(Line, 8.4f, 3f, 3.6f, 21f);
                    p.Path(Line, 15.6f, 3f, 20.4f, 21f);
                    p.Path(Line, 12f, 4f, 12f, 6.4f);
                    p.Path(Line, 12f, 10.2f, 12f, 13.2f);
                    p.Path(Line, 12f, 17f, 12f, 20.8f);
                    break;
                case Shape.PullIn: p.Path(Line, 4f, 4f, 4f, 20f); p.Path(Line, 20.5f, 12f, 8f, 12f); p.Path(Line, 13f, 7f, 8f, 12f, 13f, 17f); break;
                case Shape.LetOut: p.Path(Line, 4f, 4f, 4f, 20f); p.Path(Line, 8f, 12f, 20.5f, 12f); p.Path(Line, 15.5f, 7f, 20.5f, 12f, 15.5f, 17f); break;
                case Shape.Loud:
                    p.Path(Line, 3.5f, 9.2f, 7.4f, 9.2f, 12.4f, 4.8f, 12.4f, 19.2f, 7.4f, 14.8f, 3.5f, 14.8f, 3.5f, 9.2f);
                    p.Arc(12.4f, 12f, 4.2f, -48f, 48f, Line);
                    p.Arc(12.4f, 12f, 8f, -48f, 48f, Line);
                    break;
                case Shape.Close: p.Path(Line, 5.5f, 5.5f, 18.5f, 18.5f); p.Path(Line, 18.5f, 5.5f, 5.5f, 18.5f); break;
                case Shape.HookUp: // a trailer from the side; its ring and the ring of the truck hold each other
                    Trailer(p);
                    p.Circle(17f, 14f, 2.5f, Line);
                    p.Circle(20.4f, 14f, 2.5f, Line);
                    break;
                case Shape.LetGo: // the same, and the truck's ring goes away
                    Trailer(p);
                    p.Circle(17f, 14f, 2.5f, Line);
                    p.Path(Line, 14f, 5.2f, 21.6f, 5.2f);
                    p.Path(Line, 18.6f, 2.2f, 21.6f, 5.2f, 18.6f, 8.2f);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(shape), shape, "nobody draws it");
            }
        }

        private static void Trailer(Pen p)
        {
            p.Path(Line, 1.6f, 8f, 1.6f, 14f, 14.5f, 14f);
            p.Path(Line, 11.6f, 14f, 11.6f, 8f);
            p.Path(Line, 1.6f, 10.6f, 11.6f, 10.6f);
            p.Circle(4.4f, 17.2f, 1.8f, Line);
            p.Circle(9f, 17.2f, 1.8f, Line);
        }

        private static void SteeringWheel(Pen p, float line, float radius)
        {
            p.Circle(12f, 12f, radius, line * 1.25f);
            p.Circle(12f, 12.4f, 2.7f, line);
            p.Path(line, 12f - radius, 10.6f, 9.4f, 11.8f);
            p.Path(line, 12f + radius, 10.6f, 14.6f, 11.8f);
            p.Path(line, 12f, 15.1f, 12f, 12f + radius);
        }

        /// <summary>Collects what is covered. Coordinates are on a grid of 24, unless <see cref="Pixels"/> was called.</summary>
        internal class Pen
        {
            public readonly int Width, Height;
            private readonly float[] _far; // how far each pixel is from the nearest thing drawn, in pixels; negative inside
            private float _scale;

            public Pen(int width, int height, float scale)
            {
                Width = width;
                Height = height;
                _scale = scale;
                _far = new float[width * height];
                Array.Fill(_far, 1e6f);
            }

            public void Pixels() => _scale = 1f;
            public void Everything() => Array.Fill(_far, -1f);
            public float Covered(int x, int y) => Math.Clamp(0.5f - _far[y * Width + x], 0f, 1f);

            private void Add(Func<float, float, float> far)
            {
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    _far[y * Width + x] = MathF.Min(_far[y * Width + x], far((x + 0.5f) / _scale, (y + 0.5f) / _scale) * _scale);
            }

            public void Segment(float ax, float ay, float bx, float by, float line) => Add((x, y) => Shapes.Segment(x, y, ax, ay, bx, by) - line * 0.5f);

            public void Path(float line, params float[] points)
            {
                for (int i = 2; i < points.Length; i += 2) Segment(points[i - 2], points[i - 1], points[i], points[i + 1], line);
            }

            public void Dot(float cx, float cy, float radius) => Add((x, y) => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius);
            public void Circle(float cx, float cy, float radius, float line) => Add((x, y) => MathF.Abs(MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius) - line * 0.5f);

            /// <param name="from">Degrees; 0 is to the right, 90 down.</param>
            public void Arc(float cx, float cy, float radius, float from, float to, float line)
            {
                float middle = (from + to) * 0.5f * MathF.PI / 180f, half = (to - from) * 0.5f * MathF.PI / 180f;
                Add((x, y) =>
                {
                    float dx = x - cx, dy = y - cy, a = MathF.Atan2(dy, dx) - middle;
                    a -= MathF.Round(a / (2f * MathF.PI)) * 2f * MathF.PI;
                    if (MathF.Abs(a) <= half) return MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - radius) - line * 0.5f;
                    float end = middle + MathF.Sign(a) * half, ex = cx + MathF.Cos(end) * radius - x, ey = cy + MathF.Sin(end) * radius - y;
                    return MathF.Sqrt(ex * ex + ey * ey) - line * 0.5f;
                });
            }

            /// <summary>Filled, or only its edge when a line is given.</summary>
            public void Box(float x0, float y0, float x1, float y1, float corner, float line = 0f) => Add((x, y) =>
            {
                float d = Shapes.Box(x, y, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (x1 - x0) * 0.5f, (y1 - y0) * 0.5f, corner);
                return line > 0f ? MathF.Abs(d) - line * 0.5f : d;
            });

            /// <summary>A filled triangle with slightly rounded corners, clockwise.</summary>
            public void Area(float ax, float ay, float bx, float by, float cx, float cy) => Add((x, y) =>
            {
                float Side(float px, float py, float qx, float qy) => ((qy - py) * (x - px) - (qx - px) * (y - py)) / MathF.Sqrt((qx - px) * (qx - px) + (qy - py) * (qy - py));
                float inside = MathF.Max(Side(ax, ay, bx, by), MathF.Max(Side(bx, by, cx, cy), Side(cx, cy, ax, ay)));
                if (inside <= 0f) return inside - 0.4f;
                return MathF.Min(Shapes.Segment(x, y, ax, ay, bx, by), MathF.Min(Shapes.Segment(x, y, bx, by, cx, cy), Shapes.Segment(x, y, cx, cy, ax, ay))) - 0.4f;
            });
        }
    }

    /// <summary>How far a point is from a simple shape; negative inside.</summary>
    internal static class Shapes
    {
        public static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / MathF.Max(dx * dx + dy * dy, 1e-9f), 0f, 1f);
            float ex = x - ax - dx * t, ey = y - ay - dy * t;
            return MathF.Sqrt(ex * ex + ey * ey);
        }

        public static float Box(float x, float y, float cx, float cy, float halfX, float halfY, float corner)
        {
            float dx = MathF.Abs(x - cx) - halfX + corner, dy = MathF.Abs(y - cy) - halfY + corner;
            return MathF.Sqrt(MathF.Pow(MathF.Max(dx, 0f), 2f) + MathF.Pow(MathF.Max(dy, 0f), 2f)) + MathF.Min(MathF.Max(dx, dy), 0f) - corner;
        }
    }
}
