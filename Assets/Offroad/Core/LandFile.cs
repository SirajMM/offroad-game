using System;

namespace Offroad.Core
{
    /// <summary>
    /// The heights of a land in a file, so that a large one need not be worked out at every start. They are the very numbers, not rounded, so the land is the same to the bit as the one worked out.
    /// A file that is damaged, or made for another land or by other rules, is refused, and the land is worked out. Roads are not in it: they are laid on the heights at every start,
    /// so another road needs no new file. docs/plans/map-cells.md, M2.
    /// </summary>
    public static class LandFile
    {
        private const int Word = 0x4C414E44, Samples = 64;
        /// <summary>Goes up when the rain in <see cref="Land"/> changes. A change of the hills before the rain is noticed by itself.</summary>
        private const int Rules = 1;
        // Other processors may work out the last digits otherwise; a phone has to take the file of a computer.
        private const float Same = 0.001f; // m

        public static byte[] Write(Land land)
        {
            float[] told = land.Told;
            var bytes = new byte[8 + (told.Length + Samples + land.Points) * 4 + 4];
            Buffer.BlockCopy(new[] { Word, Rules }, 0, bytes, 0, 8);
            Buffer.BlockCopy(told, 0, bytes, 8, told.Length * 4);
            var dry = new float[Samples];
            for (int i = 0; i < Samples; i++) dry[i] = land.Dry(Sample(land, i));
            Buffer.BlockCopy(dry, 0, bytes, 8 + told.Length * 4, Samples * 4);
            Buffer.BlockCopy(land.Heights, 0, bytes, 8 + (told.Length + Samples) * 4, land.Points * 4);
            Buffer.BlockCopy(new[] { Sum(bytes, bytes.Length - 4) }, 0, bytes, bytes.Length - 4, 4);
            return bytes;
        }

        /// <summary>The heights, or null when these are not the ones of this land.</summary>
        internal static float[] Read(byte[] bytes, Land land)
        {
            float[] told = land.Told;
            if (bytes.Length != 8 + (told.Length + Samples + land.Points) * 4 + 4) return null;
            var head = new int[2];
            Buffer.BlockCopy(bytes, 0, head, 0, 8);
            var sum = new int[1];
            Buffer.BlockCopy(bytes, bytes.Length - 4, sum, 0, 4);
            if (head[0] != Word || head[1] != Rules || sum[0] != Sum(bytes, bytes.Length - 4)) return null;
            var said = new float[told.Length + Samples];
            Buffer.BlockCopy(bytes, 8, said, 0, said.Length * 4);
            for (int i = 0; i < told.Length; i++) if (said[i] != told[i]) return null;
            for (int i = 0; i < Samples; i++) if (!(MathF.Abs(said[told.Length + i] - land.Dry(Sample(land, i))) < Same)) return null;
            var heights = new float[land.Points];
            Buffer.BlockCopy(bytes, 8 + said.Length * 4, heights, 0, heights.Length * 4);
            return heights;
        }

        // Spread over all of the land; the step has no factor in common with any size it is used for.
        private static int Sample(Land land, int i) => (int)((i * 7919L * 211L + 97L) % land.Points);

        private static int Sum(byte[] bytes, int count)
        {
            unchecked
            {
                uint sum = 2166136261;
                for (int i = 0; i < count; i++) sum = (sum ^ bytes[i]) * 16777619;
                return (int)sum;
            }
        }
    }
}
