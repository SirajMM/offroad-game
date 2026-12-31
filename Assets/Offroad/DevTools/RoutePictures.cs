#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// "route-pictures": the first delivery as a player sees it with all looks on trial, from fixed places, cameras and light, for a person to compare two states of the code: the camera behind the truck,
    /// trees and banks close by, and the seat of the driver with the mirror. Writes down what the forest is made of in each. Judges only that it is all there.
    /// </summary>
    internal class RoutePictures
    {
        private const int Wide = 2316, High = 1080;
        private readonly DriveCheck _check;
        private readonly string _folder;
        private readonly TruckController _truck;
        private readonly Camera _view;
        private readonly Land _land;
        private readonly GroundLook _ground;
        private int _taken;

        private RoutePictures(DriveCheck check, string folder)
        {
            #if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; // else the editor leaves out what it has not compiled yet
            #endif
            (_check, _folder) = (check, folder);
            _truck = Object.FindFirstObjectByType<TruckController>();
            _view = Camera.main;
            _land = Object.FindFirstObjectByType<RouteMap>().land;
            _ground = GroundLook.Begin(_truck, _land, Object.FindFirstObjectByType<DeliveryRun>().jobs, Object.FindFirstObjectByType<TestTrack>().look);
            _ground.Show(GroundPart.All);
            TruckPrototype.Show(_truck, true);
            Debug.Log("DRIVECHECK route pictures, forest " + _ground.Told);
        }

        public static IEnumerator Run(DriveCheck check, string folder) => new RoutePictures(check, folder).All();

        private IEnumerator All()
        {
            PhoneQuality.On = false;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            while (!WarmUp.Done) yield return null;
            var follow = _view.GetComponent<TruckCamera>();

            // Behind the truck, on its way from the camp to the depot.
            Job job = Object.FindFirstObjectByType<DeliveryRun>().jobs.All.First(j => j.Id == "logs-depot");
            Debug.Log($"DRIVECHECK route pictures: from {job.From.X:0}, {job.From.Z:0} to {job.To.X:0}, {job.To.Z:0}; the Forest Track is {_land.Routes[0].Length:0} m long");
            foreach ((string name, float along) in new[] { ("camp", -1f), ("road", 236f), ("bank", 214f), ("hole", 131f), ("wood", 100f) })
            {
                float x = job.From.X, z = job.From.Z, dx = 0f, dz = 1f;
                if (along >= 0f) _land.Routes[0].Sample(along, out x, out _, out z, out dx, out dz);
                else if (_land.At(x, z).Route == 0) _land.Routes[0].Sample(_land.At(x, z).Along, out _, out _, out _, out dx, out dz);
                Time.timeScale = 1f;
                follow.enabled = true;
                _truck.MoveTo(new Vector3(x, _land.Height(x, z) + 0.2f, z), Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg);
                _truck.Input = new DriverInput { Handbrake = true };
                yield return new WaitForSeconds(4f);
                Time.timeScale = 0f;
                follow.enabled = false;
                yield return Shot("drive-" + name);
                if (name == "bank" || name == "hole")
                {
                    // From the seat, straight on and at the mirror on the left.
                    float lens = _view.fieldOfView, near = _view.nearClipPlane;
                    Vector3 eye = _truck.transform.TransformPoint(new Vector3(-0.52f, 1.80f, 0.84f));
                    _view.nearClipPlane = 0.05f;
                    _view.fieldOfView = 58f;
                    _view.transform.SetPositionAndRotation(eye, _truck.transform.rotation * Quaternion.Euler(12f, 0f, 0f));
                    yield return Shot("cab-" + name);
                    _view.fieldOfView = 34f;
                    _view.transform.rotation = _truck.transform.rotation * Quaternion.Euler(8f, -47f, 0f);
                    yield return Shot("mirror-" + name);
                    if (name == "bank") Mirrors();
                    (_view.fieldOfView, _view.nearClipPlane) = (lens, near);
                }
            }

            // Out of the pictures that follow.
            _truck.MoveTo(new Vector3(0f, 0.2f, -40f), 0f);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(1f);
            Time.timeScale = 0f;

            // Banks, from the road.
            foreach ((string name, float along, float side, float on) in new[] { ("left", 214f, -4.2f, 5f), ("right", 214f, 4.2f, 5f), ("steep", 180f, -4f, 4f), ("far", 250f, -5f, 9f) })
            {
                Vector3 eye = On(along, side > 0f ? -1.2f : 1.2f, 2.2f), at = On(along + on, side, 0.4f);
                _view.transform.position = eye;
                _view.transform.LookAt(at);
                yield return Shot("bank-" + name);
            }

            // Trees that stand nearest to the road, each from the road at three distances: fine, plain and as a picture of itself.
            var firs = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID).Where(f => f.name == "Fir").Select(f => f.transform.position).ToList();
            var chosen = new List<float>();
            foreach (Vector3 fir in firs.Where(f => _land.At(f.x, f.z).Route == 0).OrderBy(f => Mathf.Abs(_land.At(f.x, f.z).Offset)).ThenBy(f => f.x))
            {
                Place place = _land.At(fir.x, fir.z);
                if (place.Along < 70f || place.Along > 280f || chosen.Any(c => Mathf.Abs(c - place.Along) < 45f)) continue;
                chosen.Add(place.Along);
                foreach (float back in new[] { 7f, 24f, 50f })
                {
                    Vector3 eye = On(Mathf.Max(5f, place.Along - back), 0f, 3f);
                    _view.transform.position = eye;
                    _view.transform.LookAt(fir + Vector3.up * (back < 10f ? 5f : 6f));
                    yield return Shot($"fir-{chosen.Count}-{back:0}");
                }
                if (chosen.Count == 3) break;
            }
            // Down the road, where trees stand in all distances.
            foreach (float along in new[] { 100f, 160f, 262f })
            {
                _view.transform.position = On(along, 0f, 3.4f);
                _view.transform.LookAt(On(along - 18f, 0f, 3.0f));
                yield return Shot($"forest-{along:0}");
            }
            Time.timeScale = 1f;
            _check.Report("pictures of the logging route, with the new truck, ground and forest", _taken == 25 && _ground.Shown == GroundPart.All && Object.FindFirstObjectByType<TruckRig>() != null, $"{_taken} pictures");
        }

        /// <summary>The mirrors know the land behind the truck while somebody sits in the cab, and cost nothing worth naming.</summary>
        private void Mirrors()
        {
            var seen = Shader.GetGlobalVectorArray("_MirrorLand");
            Vector4 on = Shader.GetGlobalVector("_MirrorBack");
            // The bank beside the road stands higher than the mirror sees level: at the edge of what the mirror on that side shows, the land goes up.
            float left = seen == null ? -9f : seen.Take(MirrorView.Ways).Max(w => w.x), right = seen == null ? -9f : seen.Skip(MirrorView.Ways).Max(w => w.x), trees = seen == null ? -9f : seen.Max(w => w.y);
            Transform truck = _truck.transform;
            MirrorView.Follow(truck, true);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) MirrorView.Follow(truck, true);
            double each = clock.Elapsed.TotalMilliseconds / 1000;
            long made = System.GC.GetAllocatedBytesForCurrentThread() - before;
            MirrorView.Follow(truck, false);
            Vector4 off = Shader.GetGlobalVector("_MirrorBack");
            MirrorView.Follow(truck, true);
            _check.Report("the mirrors show land and trees while somebody sits in the cab, and nothing is asked otherwise", on.z == 1f && off == Vector4.zero && Mathf.Max(left, right) > 0f && trees > 0.1f && made < 2000,
                $"land up to {left:0.00} left and {right:0.00} right, trees {trees:0.00} (slopes); {each:0.0000} ms a picture on this computer, {made} bytes in 1000");
        }

        private Vector3 On(float along, float side, float up)
        {
            _land.Routes[0].Sample(along, out float x, out _, out float z, out float dx, out float dz);
            (x, z) = (x + dz * side, z - dx * side);
            return new Vector3(x, _land.Height(x, z) + up, z);
        }

        private IEnumerator Shot(string name)
        {
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = pipeline.msaaSampleCount };
            _view.targetTexture = target;
            yield return null;
            for (int i = 0; i < 600 && !_ground.Ready; i++) yield return null;
            for (int i = 0; i < 3; i++) yield return null;
            _ground.Draw(); // as in GroundTrial: without a window what was ordered for one picture is forgotten before it is drawn
            _view.Render();
            RenderTexture.active = target;
            var copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = null;
            _view.targetTexture = null;
            File.WriteAllBytes(Path.Combine(_folder, "route-" + name + ".png"), copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
            _taken++;
            Debug.Log($"DRIVECHECK route picture {name}: {_ground.Count.Pieces} things, {_ground.Count.Triangles} triangles,{_ground.Tell()}");
        }
    }
}
#endif
