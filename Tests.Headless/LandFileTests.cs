using System;
using System.IO;
using System.Linq;
using Offroad.Core;

/// <summary>Heights of a land from a file: the very same land, or none of it.</summary>
internal static class LandFileTests
{
    public static void Run(Action<string, bool, string> check)
    {
        Land Small(byte[] made = null, int drops = 900, float reach = 230f) => new Land(-1f, -1f, 1f, 1f, reach, Array.Empty<Route>(), new Grounds(On.List), null, drops, made);
        Land worked = Small();
        byte[] file = LandFile.Write(worked);
        Land read = Small(file);
        bool same = true;
        for (float x = -230f; x < 230f; x += 3.7f) for (float z = -230f; z < 230f; z += 3.7f) same &= worked.Natural(x, z).Equals(read.Natural(x, z));
        check("a land from its file is the land worked out, to the bit", !worked.FromFile && read.FromFile && same && LandFile.Write(read).SequenceEqual(file), $"{file.Length} bytes");

        check("a file of a land with other rain or of another size is refused", !Small(file, 901).FromFile && !Small(file, 900, 234f).FromFile, "");
        // The check over all bytes is made to fit again, so only the hills before the rain can tell.
        byte[] other = (byte[])file.Clone();
        Buffer.BlockCopy(new[] { 12.5f }, 0, other, 8 + 12 * 4 + 5 * 4, 4);
        uint sum = 2166136261;
        unchecked { for (int i = 0; i < other.Length - 4; i++) sum = (sum ^ other[i]) * 16777619; }
        Buffer.BlockCopy(new[] { sum }, 0, other, other.Length - 4, 4);
        check("and one made when the hills were shaped otherwise", !Small(other).FromFile, "");

        var random = new Random(3);
        int taken = 0;
        for (int i = 0; i < 300; i++)
        {
            byte[] bad = (byte[])file.Clone();
            if (i % 3 == 0) Array.Resize(ref bad, random.Next(bad.Length)); else bad[random.Next(bad.Length)] ^= (byte)(1 << random.Next(8));
            if (LandFile.Read(bad, worked) != null) taken++;
        }
        check("a damaged one is refused, wherever the damage is", taken == 0 && !Small(Array.Empty<byte>()).FromFile, "300 kinds of damage");

        const string kept = "Assets/Trial/World/Loaded/Large map.bytes";
        string path = File.Exists(kept) ? kept : "../" + kept;
        byte[] large = File.ReadAllBytes(path);
        Land made = Land.CreateWide(On.List, large), anew = Land.CreateWide(On.List);
        var apart = new System.Collections.Generic.List<float>();
        for (float x = made.MinX; x < made.MaxX; x += 9.3f) for (float z = made.MinZ; z < made.MaxZ; z += 9.3f) apart.Add(Math.Abs(made.Natural(x, z) - anew.Natural(x, z)));
        apart.Sort();
        // Not to the bit: a drop of rain that goes another way because of the last digit washes out another gully. The part "land-file" compares all bits, with the mathematics of Unity, which wrote it.
        float half = apart[apart.Count / 2], most = apart[apart.Count - 1], ninety = apart[apart.Count * 9 / 10];
        check("the file of the large map is up to date; if not, choose Offroad > Write the heights of the large map", made.FromFile && !anew.FromFile && ninety < 0.2f, $"half of the land within {half * 1000f:0.0} mm, nine tenths within {ninety * 1000f:0.0} mm, at most {most:0.00} m apart, {large.Length / 1024} KB");
    }
}
