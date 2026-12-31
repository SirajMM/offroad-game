#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Single points that are far brighter than anything lit by the sun: the glow around bright things makes a white ball of each. Looks
    /// at the truck of the trial from many sides, as the menu does, before the glow, with each part of the new land alone and with all.
    /// </summary>
    internal static class GlintCheck
    {
        private const int Wide = 1158, High = 540, Sides = 48, Places = 3;
        private const float TooBright = 12f; // the sun on white paint gives about 3

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            PhoneQuality.On = false;
            #if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            BranchCheck.Run(check);
            #endif
            while (!WarmUp.Done) yield return null;
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            Camera view = Camera.main;
            yield return new WaitForSeconds(2f);
            view.GetComponent<TruckCamera>().enabled = false;
            // The first picture a player sees: the field with its mud and its built hills.
            Vector3 startAt = truck.transform.position, startEye = view.transform.position;
            float startTurn = truck.transform.eulerAngles.y, startWide = view.fieldOfView;
            Quaternion startWay = view.transform.rotation;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            GroundLook ground = GroundLook.Begin(truck, land, Object.FindFirstObjectByType<DeliveryRun>().jobs, Object.FindFirstObjectByType<TestTrack>().look);
            truck.Input = new DriverInput { Handbrake = true };
            var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 2 };
            var copy = new Texture2D(Wide, High, TextureFormat.RGBAHalf, false);
            // Truck: 0 none, 1 today's, 2 the new one.
            var ways = new List<(string Name, int Truck, GroundPart Part)> { ("nothing new, no truck", 0, GroundPart.None), 
                ("the new truck", 2, GroundPart.None), ("the new land, no truck", 0, GroundPart.All), ("everything new", 2, GroundPart.All) };
            Route route = land.Routes[0];
            foreach ((string name, int kind, GroundPart part) in ways)
            {
                TruckPrototype.Show(truck, kind == 2);
                ground.Show(part);
                yield return null;
                var hidden = new List<Renderer>();
                if (kind == 0) foreach (Renderer r in truck.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
                float most = 0f;
                int points = 0, pictures = 0;
                float brightest = 0f;
                string where = "";
                for (int place = 0; place < Places; place++)
                {
                    // On the forest road, and across the hill beside it, where plants stand around the truck.
                    route.Sample(122f, out float x, out _, out float z, out float dx, out float dz);
                    float turn = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    if (place == 1) (x, z, turn) = (89.2f, 164.2f, 86f);
                    Time.timeScale = 1f;
                    if (place == 2) truck.MoveTo(startAt, startTurn);
                    else truck.MoveTo(new Vector3(x, land.Height(x, z) + 0.2f, z), turn);
                    yield return new WaitForSeconds(1.5f);
                    Time.timeScale = 0f;
                    for (int n = 0; n < Sides; n++)
                    {
                        Vector3 middle = truck.transform.position + 0.55f * Vector3.up, eye = middle + Quaternion.Euler(0f, n * 360f / Sides, 0f) * Vector3.forward * 8.5f;
                        eye.y = Mathf.Max(land.Height(eye.x, eye.z) + 0.95f, middle.y + 0.1f);
                        view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
                        view.fieldOfView = 34f;
                        if (place == 2) // which points fall on the edge of a triangle changes with every centimetre
                        {
                            view.transform.SetPositionAndRotation(startEye + startWay * Vector3.right * (n * 0.013f), startWay);
                            view.fieldOfView = startWide;
                        }
                        ground.Draw();
                        yield return null;
                        ground.Draw();
                        view.targetTexture = target;
                        view.Render();
                        RenderTexture.active = target;
                        copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
                        RenderTexture.active = null;
                        view.targetTexture = null;
                        var all = copy.GetPixelData<ushort>(0);
                        int here = 0;
                        (int X, int Y) at = (-1, 0);
                        for (int i = 0; i < all.Length; i++)
                        {
                            if (i % 4 == 3) continue;
                            float v = Mathf.HalfToFloat(all[i]);
                            if (v <= TooBright) { if (v > brightest) brightest = v; continue; }
                            here++; // also what is no number at all
                            if (!(v <= most)) { most = float.IsNaN(v) ? float.MaxValue : v; at = (i / 4 % Wide, i / 4 / Wide); }
                            if (where.Length < 160) where += $" {place}/{n}:{i / 4 % Wide},{i / 4 / Wide}={v:0}";
                            i |= 3;
                        }
                        points += here;
                        if (at.X >= 0) Near(copy, at.X, at.Y, Path.Combine(folder, $"glint-{name.Replace(' ', '-').Replace(",", "")}.png"));
                        if (here > 0) pictures++;
                    }
                }
                foreach (Renderer r in hidden) if (r != null) r.enabled = true;
                check.Report($"no point is far too bright: {name}", points == 0, $"{points} points in {pictures} of {Sides * Places} pictures, brightest {Mathf.Max(most, brightest):0.0};{where}");
            }
            Time.timeScale = 1f;
            target.Release();
        }

        /// <summary>What is around the brightest point, as a picture to look at.</summary>
        private static void Near(Texture2D all, int x, int y, string file)
        {
            const int half = 60;
            var part = new Texture2D(half * 2, half * 2, TextureFormat.RGB24, false);
            for (int v = 0; v < half * 2; v++)
                for (int u = 0; u < half * 2; u++) part.SetPixel(u, v, all.GetPixel(Mathf.Clamp(x + u - half, 0, Wide - 1), Mathf.Clamp(y + v - half, 0, High - 1)).gamma);
            File.WriteAllBytes(file, part.EncodeToPNG());
            Object.Destroy(part);
        }
    }
}
#endif
