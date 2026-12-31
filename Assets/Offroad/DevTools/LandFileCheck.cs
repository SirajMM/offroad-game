#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "land-file": the heights of the large map from the file are the ones worked out, to the bit, on the computer that wrote it; the picture of the map is the same with all cores
    /// as with one; and what each of them takes.
    /// </summary>
    internal static class LandFileCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            while (!WarmUp.Done) yield return null;
            GroundList grounds = Object.FindFirstObjectByType<TestTrack>().grounds.Copy();
            byte[] file = TestTrack.LargeMap();
            check.Report("the file is in this build", file != null, "");
            if (file == null) yield break;
            var clock = Stopwatch.StartNew();
            Land worked = Land.CreateWide(grounds);
            double slow = clock.Elapsed.TotalSeconds;
            clock.Restart();
            Land read = Land.CreateWide(grounds, file);
            double fast = clock.Elapsed.TotalSeconds;
            check.Report("the large map is read from its file, and faster", read.FromFile && !worked.FromFile && fast < slow, $"{fast:0.00} s, worked out {slow:0.00} s");
            // A phone may work out the last digit otherwise. It takes the file, so it has the land of the computer.
            bool same = LandFile.Write(worked).SequenceEqual(file);
            if (Application.isEditor) check.Report("and is the one worked out, to the bit", same && LandFile.Write(read).SequenceEqual(file), $"{file.Length / 1024} KB");
            else UnityEngine.Debug.Log($"DRIVECHECK land-file worked out here it would be {(same ? "the same to the bit" : "different in the last digits")}");

            // The usual land is worked out at every start, everywhere. Whether a phone gets the land of the computer is only seen by comparing these files.
            byte[] usual = LandFile.Write(Land.Create(grounds));
            File.WriteAllBytes(Path.Combine(folder, "land-usual.bytes"), usual);
            UnityEngine.Debug.Log($"DRIVECHECK land-file the usual land, worked out here, is land-usual.bytes, {BitConverter.ToUInt32(usual, usual.Length - 4):x8}");

            foreach ((string name, Land land) in new[] { ("usual", Land.Create(grounds)), ("large", read) })
            {
                byte[] Picture(int threads, out double seconds)
                {
                    MapPicture.Threads = threads;
                    MapPicture.KeepCopy = true;
                    clock.Restart();
                    var picture = new MapPicture(land);
                    seconds = clock.Elapsed.TotalSeconds;
                    byte[] all = picture.Map.GetRawTextureData();
                    picture.Free();
                    (MapPicture.Threads, MapPicture.KeepCopy) = (-1, false);
                    return all;
                }
                byte[] one = Picture(1, out double alone), many = Picture(-1, out double together);
                check.Report($"the picture of the {name} map is the same with all cores", one.Length > 100000 && one.SequenceEqual(many), $"{together:0.00} s with {Environment.ProcessorCount} cores, {alone:0.00} s with one");
            }
        }
    }
}
#endif
