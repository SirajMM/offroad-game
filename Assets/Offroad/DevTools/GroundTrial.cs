#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// Trial, never merged: pictures and cost of the richer ground, part by part. The words after "ground":
    /// nothing: measures every part alone and all together at two places, twice, forwards and backwards;
    /// "missing" and "sheets": whether what is left out can be seen; "ends": whether a line is seen where a road begins on the field ("why", "pictures"); "places": the loading places ("pictures");
    /// "pictures" with names of parts and places: before and after from fixed places ("each": every part alone as well); "drive": all of it on, for a person to drive;
    /// "pictures walk": all of it on while the camera goes along the Forest Track in small steps ("slowly": 5 cm, "far": 5.5 m);
    /// "vehicle": all of it on during the scripted drive, whose checksum must stay the same.
    /// </summary>
    public class GroundTrial
    {
        private readonly TruckController _truck;
        private readonly string _folder;
        private readonly GroundLook _ground;
        private readonly Land _land;
        private readonly Camera _view;
        private readonly List<(string Name, Vector3 Eye, Vector3 At)> _places = new List<(string, Vector3, Vector3)>();

        public GroundTrial(TruckController truck, string folder)
        {
            #if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; // else the editor leaves out what it has not compiled yet
            #endif
            _truck = truck;
            _folder = folder;
            _view = Camera.main;
            _land = UnityEngine.Object.FindFirstObjectByType<RouteMap>().land;
            _ground = GroundLook.Begin(truck, _land, UnityEngine.Object.FindFirstObjectByType<DeliveryRun>().jobs, UnityEngine.Object.FindFirstObjectByType<TestTrack>().look);
            Debug.Log("DRIVECHECK ground " + _ground.Told);
        }

        public IEnumerator Run(DriveCheck check, string words)
        {
            var asked = new HashSet<string>(words.Split(' ', '-'));
            if (asked.Contains("drive")) { _ground.Show(GroundPart.All); yield break; }
            PhoneQuality.On = false;
            foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (b is TruckInput || b is RouteMap || b is TruckSetup || b is DeliveryScreen) b.enabled = false;
            while (!WarmUp.Done) yield return null;
            if (asked.Contains("vehicle")) { _ground.Show(GroundPart.All); yield return VehicleCheck.Run(check, _folder); }
            else if (asked.Contains("missing")) yield return Missing(check);
            else if (asked.Contains("sheets")) yield return SheetCheck.Run(check, _ground, _land, _view, _folder);
            else if (asked.Contains("ends")) yield return RoadEndCheck.Run(check, _ground, _land, _view, _folder, asked);
            else if (asked.Contains("snow")) yield return SnowCheck.Run(check, _ground, _land, _view, _folder);
            else if (asked.Contains("places")) yield return PlaceCheck.Run(check, _ground, _land, _view, _folder, asked);
            else if (asked.Contains("pictures")) yield return Pictures(asked);
            else yield return Cost();
        }

        /// <summary>
        /// What each part costs alone and all together, seen by the camera of the game: on the forest road just before a mud hole, and in the
        /// canyon at the place of the graphics trial. Twice, forwards and backwards, so that a phone that warms up does not favour one. The
        /// clock of the graphics chip is read from outside; without it milliseconds say little.
        /// </summary>
        private IEnumerator Cost()
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Application.targetFrameRate = 60;
            pipeline.renderScale = 0.85f;
            pipeline.msaaSampleCount = 2;
            pipeline.shadowDistance = 45f;
            var ways = new List<(string Name, GroundPart Parts)> { ("today", GroundPart.None) };
            foreach (GroundPart p in Enum.GetValues(typeof(GroundPart))) if (p != GroundPart.None) ways.Add((p.ToString().ToLowerInvariant(), p));
            ways.Add(("today again", GroundPart.None));
            var follow = _view.GetComponent<TruckCamera>();
            for (int place = 0; place < 2; place++)
            {
                float along = place == 0 ? 122f : 60f;
                _land.Routes[place].Sample(along, out float x, out _, out float z, out float dx, out float dz);
                _truck.MoveTo(new Vector3(x, _land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                follow.enabled = true;
                yield return new WaitForSecondsRealtime(5f);
                follow.enabled = false; // the same picture for every part
                Debug.Log($"DRIVECHECK trial place {place}: camera {_view.transform.position} looking {_view.transform.forward}, {Screen.width} x {Screen.height}, {SystemInfo.graphicsDeviceType}, small things possible {Scatter.Possible}");
                for (int round = 0; round < 2; round++)
                    for (int n = 0; n < ways.Count; n++)
                    {
                        (string name, GroundPart parts) = ways[round == 0 ? n : ways.Count - 1 - n];
                        _ground.Show(parts);
                        yield return new WaitForSecondsRealtime(1.2f);
                        for (int i = 0; i < 600 && !_ground.Ready; i++) yield return null;
                        yield return Measure($"{place} {round} {name}");
                        if (round != 0) continue;
                        Debug.Log($"DRIVECHECK trial {place} {name}: {_ground.Count.Pieces} small things, {_ground.Count.Triangles} triangles");
                        if (!Application.isMobilePlatform) { yield return Shot($"trial-{place}-{name.Replace(' ', '-')}"); continue; }
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot($"trial-{place}-{name.Replace(' ', '-')}.png");
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
            }
            Debug.Log("DRIVECHECK trial PASSED");
        }

        private static IEnumerator Measure(string what)
        {
            var timing = new FrameTiming[1];
            Debug.Log("DRIVECHECK trial from " + what);
            float since = Time.realtimeSinceStartup, main = 0f, gpu = 0f, render = 0f, worst = 0f;
            int frames = 0, counted = 0;
            while (Time.realtimeSinceStartup - since < 3.5f)
            {
                yield return null;
                frames++;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0 || timing[0].gpuFrameTime > 1000.0) continue;
                main += (float)timing[0].cpuMainThreadFrameTime;
                render += (float)timing[0].cpuRenderThreadFrameTime;
                gpu += (float)timing[0].gpuFrameTime;
                counted++;
            }
            counted = Mathf.Max(1, counted);
            Debug.Log($"DRIVECHECK trial result {what}: {(Time.realtimeSinceStartup - since) * 1000f / frames:0.00} ms a frame, GPU {gpu / counted:0.00}, main {main / counted:0.00}, render {render / counted:0.00}, worst {worst * 1000f:0}");
        }

        /// <summary>
        /// Is anything left out that can be seen? Along all roads, the camera goes a little further than where things were chosen, and the picture
        /// is compared with one of everything there is.
        /// </summary>
        private IEnumerator Missing(DriveCheck check)
        {
            const int wide = 960, high = 540, places = 16;
            _view.GetComponent<TruckCamera>().enabled = false;
            Time.timeScale = 0f; // no wind between two pictures
            _ground.Show(GroundPart.Cover | GroundPart.Floor | GroundPart.Trees); // of the trees: whether a shadow is missing
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
            Color32[] Now()
            {
                _view.Render();
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                RenderTexture.active = null;
                return copy.GetPixels32();
            }
            int worst = 0, worstAt = 0, bad = 0;
            long fewer = 0, more = 0;
            double took = 0;
            for (int n = 0; n < _land.Routes.Length * places; n++)
            {
                int route = n / places;
                float along = (n % places + 0.5f) / places * _land.Routes[route].Length;
                _land.Routes[route].Sample(along, out float x, out _, out float z, out float dx, out float dz);
                float turn = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + (n * 67 % 120 - 60), up = n % 3 == 0 ? 1.6f : n % 3 == 1 ? 3.2f : 6f;
                var eye = new Vector3(x, _land.Height(x, z) + up, z);
                _view.targetTexture = target;
                Scatter.Everything = false;
                _view.transform.SetPositionAndRotation(eye, Quaternion.Euler(6f, turn, 0f));
                for (int i = 0; i < 900; i++) { _ground.Draw(); if (_ground.Ready) break; }
                yield return null; // chosen here
                _ground.Draw();
                took += _ground.Plants.Took;
                yield return null;
                _view.transform.SetPositionAndRotation(eye + Quaternion.Euler(0f, turn, 0f) * new Vector3(0.14f, 0.02f, 0.18f), Quaternion.Euler(6f, turn + (n % 2 == 0 ? 1.4f : -1.4f), 0f));
                _ground.Draw();
                fewer += _ground.Plants.Triangles;
                Color32[] a = Now();
                yield return null;
                Scatter.Everything = true;
                _ground.Draw();
                more += _ground.Plants.Triangles;
                Color32[] b = Now();
                int other = 0;
                for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) other++;
                if (other > 60) { bad++; Debug.Log($"DRIVECHECK ground missing at route {route}, {along:0} m: {other} points of the picture"); }
                if (other > worst)
                {
                    worst = other;
                    worstAt = n;
                    copy.SetPixels32(a); File.WriteAllBytes(Path.Combine(_folder, "missing-without.png"), copy.EncodeToPNG());
                    copy.SetPixels32(b); File.WriteAllBytes(Path.Combine(_folder, "missing-with.png"), copy.EncodeToPNG());
                }
                Scatter.Everything = false;
                yield return null;
            }
            _view.targetTexture = null;
            int all = _land.Routes.Length * places;
            check.Report("nothing that can be seen is left out", bad == 0, $"{all} places, {bad} with more than 60 of {wide * high} points different, worst {worst} at {worstAt}; {fewer / all} triangles in place of {more / all}; choosing takes {took / all:0.00} ms");
        }

        private IEnumerator Pictures(HashSet<string> asked)
        {
            _view.GetComponent<TruckCamera>().enabled = false;
            yield return Ruts();
            Places();
            GroundPart parts = GroundPart.None;
            foreach (GroundPart p in Enum.GetValues(typeof(GroundPart))) if (asked.Contains(p.ToString().ToLowerInvariant())) parts |= p;
            foreach (MudSkin mud in _ground.Muds)
            {
                if (mud.Tread == null) continue;
                mud.Draw(_view);
                Debug.Log($"DRIVECHECK ground {mud.Mud.name}: {mud.Prints} pieces of tread printed");
                RenderTexture.active = mud.Tread;
                var tread = new Texture2D(mud.Tread.width, mud.Tread.height, TextureFormat.RGBA32, false);
                tread.ReadPixels(new Rect(0, 0, tread.width, tread.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(_folder, "ground-tread.png"), tread.EncodeToPNG());
            }
            if (asked.Contains("walk")) { _ground.Show(parts == GroundPart.None ? GroundPart.All : parts); yield return Walk(asked.Contains("slowly") ? 0.05f : asked.Contains("far") ? 5.5f : 0.30f); yield break; }
            bool some = _places.Exists(p => asked.Contains(p.Name));
            foreach ((string name, Vector3 eye, Vector3 at) in _places)
            {
                if (some && !asked.Contains(name)) continue;
                _view.transform.position = eye;
                _view.transform.LookAt(at);
                if (!asked.Contains("after")) { _ground.Show(GroundPart.None); yield return Shot(name + "-before"); }
                foreach (GroundPart p in Enum.GetValues(typeof(GroundPart)))
                {
                    // Each part by itself, then all that were asked for.
                    if (p == GroundPart.None || p != GroundPart.All && (!asked.Contains("each") || (parts & p) == 0)) continue;
                    _ground.Show(p & parts);
                    yield return Shot(name + "-" + (p == GroundPart.All ? "after" : p.ToString().ToLowerInvariant()));
                    if (p == GroundPart.All) Debug.Log($"DRIVECHECK ground {name} made of: {_ground.Tell()}");
                    if (_ground.Count.Pieces > 0) Debug.Log($"DRIVECHECK ground {name} {p}: {_ground.Count.Pieces} small things, {_ground.Count.Triangles} triangles");
                }
            }
        }

        /// <summary>The camera goes along the road in small steps, a picture for each, to see what jumps from one to the next.</summary>
        private IEnumerator Walk(float step)
        {
            foreach ((string name, float from) in step > 1f ? new[] { ("far", 84f) } : new[] { ("forest", 104f), ("track", 204f) })
                for (int i = 0; i < 36; i++)
                {
                    float along = from + i * step;
                    // The height of the planned road: that of the ground has small steps at a mud hole, and the camera would jump there.
                    Vector3 eye = On(0, along, -1.6f, 0f), at = On(0, along + 14f, 0.4f, 0f);
                    _land.Routes[0].Sample(along, out _, out eye.y, out _, out _, out _);
                    _land.Routes[0].Sample(along + 14f, out _, out at.y, out _, out _, out _);
                    _view.transform.position = eye + Vector3.up * 2.2f;
                    _view.transform.LookAt(at + Vector3.up * 0.4f);
                    yield return Shot($"walk-{name}-{i:00}");
                }
        }

        private Vector3 On(int route, float along, float side, float up)
        {
            _land.Routes[route].Sample(along, out float x, out _, out float z, out float dx, out float dz);
            x += dz * side;
            z -= dx * side;
            return new Vector3(x, _land.Height(x, z) + up, z);
        }

        /// <summary>Drives into the first mud and stops there, the same way every time.</summary>
        private IEnumerator Ruts()
        {
            Time.timeScale = 5f;
            _truck.MoveTo(new Vector3(0f, 0f, 0f), 0f);
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < 30f && _truck.transform.position.z < 27f; t += Time.fixedDeltaTime)
            {
                _truck.SteerInput = t < 2f ? 0f : 0.10f * Mathf.Sin(t * 0.9f);
                _truck.Input = new DriverInput { Drive = t < 2f ? 0f : 1f, AllWheelDrive = true, DiffLock = true };
                yield return step;
            }
            for (float t = 0f; t < 3f; t += Time.fixedDeltaTime)
            {
                _truck.SteerInput = 0f;
                _truck.Input = new DriverInput { Handbrake = true };
                yield return step;
            }
            Time.timeScale = 0f;
            Debug.Log($"DRIVECHECK ground truck stands at {_truck.transform.position}");
        }

        private void Places()
        {
            Transform t = _truck.transform;
            void Add(string name, Vector3 eye, Vector3 at) => _places.Add((name, eye, at));
            Add("truck", t.position + t.forward * 7.2f + t.right * -4.4f + Vector3.up * 1.3f, t.position + Vector3.up * 0.55f);
            Add("behind", t.position - t.forward * 11f + t.right * 3.2f + Vector3.up * 1.7f, t.position + Vector3.up * 0.3f);
            Add("rut", new Vector3(-0.2f, 1.45f, t.position.z - 8.6f), new Vector3(-0.95f, -0.05f, t.position.z - 7.2f));
            Add("tread", new Vector3(1.05f, 1.3f, t.position.z - 4.9f), new Vector3(0.1f, -0.2f, t.position.z - 5.9f));
            Add("stones", new Vector3(-27.5f, 1.5f, 41f), new Vector3(-20f, 0.35f, 48f));
            Add("forest", On(0, 116f, -1.6f, 2.2f), On(0, 130f, 0.4f, 0.4f)); // the first mud hole
            Add("track", On(0, 214f, -1.6f, 2.2f), On(0, 228f, 0.4f, 0.4f));
            Add("hole", On(0, 121f, 0f, 1.9f), On(0, 131f, 0f, 0f)); // the same from the seat of the truck
            Add("bank", On(0, 218f, 0.6f, 1.6f), On(0, 221f, -4f, 0.6f)); // the left bank, close by
            Add("canyon", On(1, 60f, 1.2f, 2.2f), On(1, 74f, 0f, 0.8f));
            Add("ridge", On(2, 90f, -1f, 3f), On(2, 106f, 0f, 0.6f));
            Add("depot", new Vector3(-20f, 2.6f, -24f), new Vector3(-38f, 0.4f, -41f)); // the yard, as a driver comes to it
            Add("yard", new Vector3(-33f, 1.5f, -27f), new Vector3(-35f, 0.2f, -40f));
            Add("entry", On(0, 5f, -1.4f, 2.2f), On(0, 20f, 0.4f, 0.4f)); // where the field ends and a road begins
            Add("valley", On(2, 150f, 0f, 7f), new Vector3(0f, 2f, 60f));
            Vector3 sun = -RenderSettings.sun.transform.forward;
            sun.y = 0f;
            Add("light", new Vector3(9.8f, 1.7f, 36f) - sun.normalized * 9f, new Vector3(9.8f, 5.2f, 36f));
        }

        private IEnumerator Shot(string name)
        {
            const int wide = 1600, high = 900;
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _view.targetTexture = target;
            yield return null;
            for (int i = 0; i < 400 && !_ground.Ready; i++) yield return null;
            for (int i = 0; i < 3; i++) yield return null;
            // Without a window Unity draws this camera only after it has forgotten what was ordered for one picture; so both are done here.
            _ground.Draw();
            _view.Render();
            RenderTexture.active = target;
            var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            File.WriteAllBytes(Path.Combine(_folder, "ground-" + name + ".png"), copy.EncodeToPNG());
            RenderTexture.active = null;
            _view.targetTexture = null;
            UnityEngine.Object.Destroy(copy);
            target.Release();
        }
    }
}
#endif
