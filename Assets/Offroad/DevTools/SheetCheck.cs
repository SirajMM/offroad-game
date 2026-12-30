#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "ground-sheets": far trees are painted only where they are, and near ones first. That may save work but change nothing, so along all roads each
    /// picture is compared with one painted as before: whole sheets, in any order.
    /// </summary>
    public static class SheetCheck
    {
        public static IEnumerator Run(DriveCheck check, GroundLook ground, Land land, Camera view, string folder)
        {
            const int wide = 1158, high = 540, places = 12;
            view.GetComponent<TruckCamera>().enabled = false;
            Time.timeScale = 0f; // no wind between two pictures
            ground.Show(GroundPart.All);
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
            Color32[] Now()
            {
                view.Render();
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                RenderTexture.active = null;
                return copy.GetPixels32();
            }
            const int few = 30;
            int most = 0, mostAt = 0, seen = 0, all = land.Routes.Length * places;
            double sum = 0;
            var middle = new double[3];
            int timed = 0;
            var watch = new System.Diagnostics.Stopwatch();
            for (int n = 0; n < all; n++)
            {
                Route route = land.Routes[n / places];
                route.Sample((n % places + 0.5f) / places * route.Length, out float x, out _, out float z, out float dx, out float dz);
                float turn = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + (n * 67 % 120 - 60);
                view.targetTexture = target;
                view.transform.SetPositionAndRotation(new Vector3(x, land.Height(x, z) + 2f + n % 3 * 3f, z), Quaternion.Euler(4f, turn, 0f));
                for (int i = 0; i < 900; i++) { ground.Draw(); if (ground.Ready) break; }
                Color32[][] taken = new Color32[4][];
                for (int way = 0; way < 4; way++) // the first only lets everything settle at the new place; the last has sheets that are too narrow
                {
                    Grove.Whole = Grove.AnyOrder = way < 2;
                    Grove.Narrower = way == 3 ? 0.5f : 1f;
                    yield return null;
                    ground.Draw();
                    taken[way] = Now();
                }
                Grove.Narrower = 1f;
                if (n % 4 == 0) // what it saves here, by turns
                {
                    var took = new[] { new List<double>(), new List<double>(), new List<double>() };
                    for (int round = 0; round < 7; round++)
                        for (int way = 0; way < 3; way++)
                        {
                            (Grove.Whole, Grove.AnyOrder) = (way < 2, way < 1);
                            yield return null;
                            ground.Draw();
                            Now();
                            watch.Restart();
                            for (int i = 0; i < 6; i++) Now();
                            took[way].Add(watch.Elapsed.TotalMilliseconds / 6.0);
                        }
                    for (int way = 0; way < 3; way++) { took[way].Sort(); middle[way] += took[way][3]; }
                    timed++;
                }
                int other = Other(taken[1], taken[2], out double by);
                seen = Mathf.Max(seen, Other(taken[1], taken[3], out _));
                sum += by;
                if (other <= most) continue;
                (most, mostAt) = (other, n);
                copy.SetPixels32(taken[1]); File.WriteAllBytes(Path.Combine(folder, "sheets-whole.png"), copy.EncodeToPNG());
                copy.SetPixels32(taken[2]); File.WriteAllBytes(Path.Combine(folder, "sheets-cut.png"), copy.EncodeToPNG());
            }
            view.targetTexture = null;
            Time.timeScale = 1f;
            check.Report("far trees on narrow sheets, near ones first: the same picture", most <= few, $"{all} places; at most {most} of {wide * high} points differ by more than 24 of 765 (at {mostAt}); {sum / all:0.0000} of 765 on average; {ground.Told}");
            check.Report("what it saves is written down", timed > 0, $"ms a picture of {wide} x {high} on this computer, {timed} places: as before {middle[0] / timed:0.00}, near trees first {middle[1] / timed:0.00}, narrow sheets as well {middle[2] / timed:0.00}");
            check.Report("sheets that are too narrow would be noticed", seen > few, $"{seen} points");
        }

        private static int Other(Color32[] a, Color32[] b, out double by)
        {
            int other = 0;
            long sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int d = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                sum += d;
                if (d > 24) other++;
            }
            by = sum / (double)a.Length;
            return other;
        }
    }
}
#endif
