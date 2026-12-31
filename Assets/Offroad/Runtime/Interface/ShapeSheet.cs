using System;

namespace Offroad
{
    /// <summary>Every shape and icon of the interface. The sheet is drawn by Editor/Interface/ShapeDrawing in the order of this list.</summary>
    public enum Shape
    {
        Fill, Panel, Edge, Disc, Ring, BigWheel,
        Play, Gear, Flag, Leave, Pause, Map, Hook, Upright, Axles, Lock, Park, Box, Left, Right, Wheel, Back, Clock, Warning, Check, Pin, Pointer,
        Screen, Person, Wrench, Road, PullIn, LetOut, Close, HookUp, LetGo, Loud,
    }

    /// <summary>Where each shape lies on the one picture that holds them all. Whoever draws it and whoever shows it work it out the same way.</summary>
    public static class ShapeSheet
    {
        public const int Width = 1024, Height = 512;
        /// <summary>Pixels of the sheet for one point on the screen, for shapes with corners that keep their size.</summary>
        public const float Density = 3f;
        /// <summary>The square an icon is drawn in, pixels. Its lines are thought out on a grid of 24.</summary>
        public const int Icon = 96;
        private const int Gap = 4; // so that no shape bleeds into the next one when it is drawn smaller

        public struct Cell
        {
            /// <summary>Pixels, from the top left.</summary>
            public int X, Y, Width, Height;
            /// <summary>What stays as it is at each side when the shape is stretched, pixels.</summary>
            public int Border;
        }

        public static readonly Cell[] Cells = Lay();

        private static Cell[] Lay()
        {
            var cells = new Cell[Enum.GetValues(typeof(Shape)).Length];
            int x = Gap, y = Gap, high = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                (int size, int border) = Size((Shape)i);
                if (x + size + Gap > Width) { x = Gap; y += high + Gap; high = 0; }
                cells[i] = new Cell { X = x, Y = y, Width = size, Height = size, Border = border };
                x += size + Gap;
                high = Math.Max(high, size);
            }
            if (y + high + Gap > Height) throw new InvalidOperationException("the shapes do not fit on their sheet");
            return cells;
        }

        private static (int, int) Size(Shape shape)
        {
            switch (shape)
            {
                case Shape.Fill: return (12, 0);
                case Shape.Panel: case Shape.Edge: return (40, 16);
                case Shape.Disc: case Shape.Ring: return (168, 83);
                case Shape.BigWheel: return (168, 0);
                default: return (Icon, 0);
            }
        }
    }
}
