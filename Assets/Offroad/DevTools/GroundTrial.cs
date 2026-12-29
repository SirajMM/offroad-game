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
    /// "pictures" with names of parts and places: before and after from fixed places ("each": every part alone as well); "drive": all of it on, for a person to drive;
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
            if (asked.Contains("pictures")) yield return Pictures(asked);
        }

        private IEnumerator Pictures(HashSet<string> asked)
        {
            _view.GetComponent<TruckCamera>().enabled = false;
            yield return Ruts();
            Places();
            GroundPart parts = GroundPart.None;
            foreach (GroundPart p in Enum.GetValues(typeof(GroundPart))) if (asked.Contains(p.ToString().ToLowerInvariant())) parts |= p;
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
                    if (_ground.Count.Pieces > 0) Debug.Log($"DRIVECHECK ground {name} {p}: {_ground.Count.Pieces} small things, {_ground.Count.Triangles} triangles");
                }
            }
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
            Add("stones", new Vector3(-27.5f, 1.5f, 41f), new Vector3(-20f, 0.35f, 48f));
            Vector3 On(int route, float along, float side, float up)
            {
                _land.Routes[route].Sample(along, out float x, out _, out float z, out float dx, out float dz);
                x += dz * side;
                z -= dx * side;
                return new Vector3(x, _land.Height(x, z) + up, z);
            }
            Add("forest", On(0, 116f, -1.6f, 2.2f), On(0, 130f, 0.4f, 0.4f)); // the first mud hole
            Add("track", On(0, 214f, -1.6f, 2.2f), On(0, 228f, 0.4f, 0.4f));
            Add("canyon", On(1, 60f, 1.2f, 2.2f), On(1, 74f, 0f, 0.8f));
            Add("ridge", On(2, 90f, -1f, 3f), On(2, 106f, 0f, 0.6f));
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
