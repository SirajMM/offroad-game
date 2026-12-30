#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;

namespace Offroad.Trial
{
    /// <summary>
    /// Pictures of today's truck and of the prototype from the same places, taken by the camera of the game, and the measures of the
    /// prototype against the description of the vehicle.
    /// </summary>
    internal static class TruckModelCheck
    {
        public const string Word = "+prototype";
        private static string _folder;
        private static TruckController _truck;

        /// <summary>Any part of the tests can run with the prototype shown: "vehicle+prototype".</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Choose() => TruckPrototype.On = CheckMode.On && CheckMode.Parts.EndsWith(Word);

        /// <summary>At the end of a part that was asked for with the prototype: was it really there?</summary>
        public static void Shown(DriveCheck check)
        {
            if (TruckPrototype.On) check.Report("the prototype was shown during this part", TruckRig.Followed > 100, $"{TruckRig.Followed} frames");
        }

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            if (CheckMode.Parts.Contains("cab")) { yield return CabCheck.Run(check, folder); yield break; }
            if (CheckMode.Parts.Contains("far")) { yield return FarCheck.Run(check, folder); yield break; }
            _folder = folder;
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            Camera view = Camera.main;
            float near = view.nearClipPlane, angle = view.fieldOfView;

            yield return Place(-60f, -40f);
            yield return Drive(default, 0.35f, 2f);
            TruckRig rig = TruckPrototype.Show(_truck, true);
            check.Report("the prototype is there", rig != null, "");
            if (rig == null) yield break;
            foreach (SkinnedMeshRenderer skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { skin.updateWhenOffscreen = true; skin.forceMatrixRecalculationPerRender = true; }
            Measure(check, rig);
            Sound(check, rig);
            // The front wheels are turned here: swivels and steering wheel have to go along.
            float turned = 0f, wrong = 0f;
            for (int side = 0; side < 2; side++)
            {
                Vector3 across = Hub(1 - side).localRotation * Vector3.right;
                float hub = Mathf.Atan2(-across.z, across.x) * Mathf.Rad2Deg;
                turned = Mathf.Max(turned, Mathf.Abs(hub));
                wrong = Mathf.Max(wrong, Mathf.Abs(Mathf.DeltaAngle(rig.bones[rig.knuckleBone + side].localEulerAngles.y, hub)));
            }
            float handwheel = Quaternion.Angle(rig.steeringWheel.localRotation, rig.steeringTilt);
            check.Report("swivels and steering wheel turn with the front wheels", turned > 3f && wrong < 1f && handwheel > 5f, $"wheels {turned:0.0}, swivels {wrong:0.00} off, steering wheel {handwheel:0} degrees");
            yield return Freeze();
            view.fieldOfView = 34f;
            yield return Both("1-front", new Vector3(5.6f, 0.15f, 9.4f), new Vector3(0.1f, 0.55f, 0.6f));
            yield return Both("2-side", new Vector3(14.5f, 0.5f, 0.1f), new Vector3(0f, 0.62f, 0.1f));
            yield return Both("3-rear", new Vector3(5.4f, 0.10f, -9.0f), new Vector3(0f, 0.55f, -0.9f));
            yield return Both("8-above", new Vector3(-6.6f, 3.4f, 8.2f), new Vector3(0f, 0.55f, 0.3f));
            view.fieldOfView = 40f;
            yield return Both("6-close", new Vector3(3.35f, 0.42f, 5.75f), new Vector3(0.78f, 0.10f, 3.05f));
            yield return Both("9-back-of-cab", new Vector3(3.3f, 2.5f, -2.4f), new Vector3(0.35f, 1.15f, 0.55f));
            view.nearClipPlane = 0.05f;
            view.fieldOfView = 68f;
            yield return Both("7-cab", new Vector3(-0.42f, 1.80f, 0.86f), new Vector3(-0.20f, 1.44f, 1.86f));
            // From the driver's eye, then what a reviewer looks at first: lamps, winch, wheel, screen.
            view.fieldOfView = 66f;
            yield return Both("10-cab-eye", new Vector3(-0.52f, 1.80f, 0.90f), new Vector3(-0.40f, 1.50f, 1.90f));
            view.fieldOfView = 30f;
            yield return Both("11-lamps", new Vector3(1.75f, 1.05f, 5.55f), new Vector3(0.88f, 0.70f, 3.45f));
            yield return Both("12-winch", new Vector3(-0.95f, 1.05f, 6.05f), new Vector3(0.05f, 0.50f, 3.95f));
            yield return Both("13-wheel", new Vector3(3.55f, 0.15f, 3.65f), new Vector3(1.10f, -0.22f, 2.65f));
            yield return Both("14-screen", new Vector3(0.90f, 2.05f, 5.20f), new Vector3(-0.05f, 1.65f, 1.80f));
            view.fieldOfView = 34f;
            view.nearClipPlane = near;
            Steps(check, rig);

            // Driving with everything on, so that the signs in the cab have something to say.
            Time.timeScale = 1f;
            yield return Drive(new DriverInput { Drive = 0.8f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, -0.2f, 4f);
            yield return Freeze();
            view.nearClipPlane = 0.05f;
            view.fieldOfView = 30f;
            yield return Both("15-cab-signs", new Vector3(-0.42f, 1.78f, 1.02f), new Vector3(-0.30f, 1.44f, 1.62f));
            view.fieldOfView = 34f;
            view.nearClipPlane = near;
            CabDisplay display = rig.display;
            check.Report("the display shows what the simulation says", display.Drawn > 0 && display.Gear == _truck.Powertrain.GearLabel && Mathf.Abs(display.Speed - Mathf.Abs(_truck.Speed) * 3.6f) <= 0.51f && display.Locked && display.AllDriven, $"gear {display.Gear}, {display.Speed} km/h of {_truck.Speed * 3.6f:0.0}, drawn {display.Drawn} times");
            if (CheckMode.Parts.Contains("look")) yield break;
            foreach (int step in new[] { 1, 2, 3 })
            {
                rig.GetComponent<LODGroup>().ForceLOD(step);
                Cab(rig).gameObject.SetActive(step < 2);
                yield return null;
                Take("step-" + step, new Vector3(5.6f, 0.15f, 9.4f), new Vector3(0.1f, 0.55f, 0.6f));
            }
            rig.GetComponent<LODGroup>().ForceLOD(-1);
            Cab(rig).gameObject.SetActive(true);

            // Rocks: one lane after another, until the axles are twisted against each other.
            Time.timeScale = 5f;
            var crawl = new DriverInput { Drive = 0.55f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
            float most = 0f, twist = 0f;
            foreach (float lane in new[] { -18.8f, -21.2f, -17.9f, -22.1f, -20f })
            {
                yield return Place(lane, 32f);
                for (float t = 0f; t < 40f && _truck.transform.position.z < 66f && twist <= 8.5f; t += Time.fixedDeltaTime)
                {
                    Input(crawl);
                    yield return new WaitForFixedUpdate();
                    twist = Mathf.Max(Mathf.Abs(Roll(0) - Roll(1)), Mathf.Abs(Roll(0) - Roll(2)));
                    most = Mathf.Max(most, twist);
                }
                if (twist > 8.5f) break;
            }
            yield return Freeze();
            view.fieldOfView = 46f;
            yield return Both("4-under", new Vector3(3.4f, -0.42f, 5.3f), new Vector3(0f, -0.10f, 0.9f));
            yield return Both("4b-under-side", new Vector3(3.6f, -0.45f, 0.5f), new Vector3(-0.2f, -0.05f, -1.3f));
            check.Report("the axles are twisted for the picture", twist > 8f, $"{twist:0} degrees, most {most:0}");
            float off = 0f;
            for (int i = 0; i < 6; i++) off = Mathf.Max(off, Vector3.Distance(rig.wheels[i].position, Hub(i).position));
            float lean = 0f;
            for (int a = 0; a < _truck.axles.Length; a++) lean = Mathf.Max(lean, Mathf.Abs(Mathf.DeltaAngle(rig.bones[rig.axleBone + a].localEulerAngles.z, Roll(a))));
            check.Report("the axles lean with their wheels", lean < 0.5f, $"{lean:0.00} degrees off");
            check.Report("the steering rod reaches both its ends", Rod(rig, out string rod), rod);
            check.Report("no moving part is torn", Torn(rig, out string torn), torn);
            check.Report("the wheels follow on rocks", off < 0.001f, $"{off * 1000f:0.0} mm");

            // Deep mud, until it is stuck.
            Time.timeScale = 5f;
            yield return Place(0f, 57f);
            yield return Drive(new DriverInput { Drive = 1f, Mode = GearMode.Auto }, 0f, 9f);
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, Mode = GearMode.Low }, 0.4f, 5f);
            yield return Freeze();
            view.fieldOfView = 34f;
            yield return Both("5-mud", new Vector3(5.4f, 0.9f, 8.6f), new Vector3(0.1f, 0.45f, 0.7f));
            yield return Both("5b-mud-side", new Vector3(8.6f, 1.2f, -5.2f), new Vector3(0f, 0.35f, -0.4f));
            view.fieldOfView = angle;
            Time.timeScale = 1f;
        }

        private static Transform Hub(int i) => i % 2 == 0 ? _truck.axles[i / 2].leftVisual : _truck.axles[i / 2].rightVisual;
        private static float Roll(int axle) { Vector3 d = _truck.axles[axle].rightVisual.localPosition - _truck.axles[axle].leftVisual.localPosition; return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; }

        private static void Measure(DriveCheck check, TruckRig rig)
        {
            float axle = 0f, track = 0f;
            for (int a = 0; a < _truck.axles.Length; a++)
            {
                Vector3 l = rig.transform.InverseTransformPoint(rig.wheels[a * 2].position), r = rig.transform.InverseTransformPoint(rig.wheels[a * 2 + 1].position);
                axle = Mathf.Max(axle, Mathf.Max(Mathf.Abs(l.z - _truck.axles[a].z), Mathf.Abs(r.z - _truck.axles[a].z)));
                track = Mathf.Max(track, Mathf.Abs(r.x - l.x - _truck.axles[a].trackWidth));
            }
            check.Report("axles are where the vehicle has them", axle < 0.01f && rig.wheels.Length == _truck.axles.Length * 2, $"{axle * 1000f:0.0} mm off");
            check.Report("the track is that of the vehicle", track < 0.01f, $"{track * 1000f:0.0} mm off");
            // The shape of the wheel itself, from its corners.
            Mesh shape = rig.wheels[1].GetComponentInChildren<MeshFilter>().sharedMesh;
            float radius = 0f, low = 0f, high = 0f;
            foreach (Vector3 p in shape.vertices)
            {
                float from = new Vector2(p.y, p.z).magnitude;
                radius = Mathf.Max(radius, from);
                if (from < 0.30f) continue; // the width is that of the tyre, not of the hub
                low = Mathf.Min(low, p.x);
                high = Mathf.Max(high, p.x);
            }
            check.Report("the wheel has its radius", Mathf.Abs(radius - _truck.tyre.Radius) < 0.01f, $"{radius:0.000} m, {_truck.tyre.Radius:0.000} m");
            check.Report("the wheel has its width", Mathf.Abs(high - low - _truck.tyre.Width) < 0.01f, $"{high - low:0.000} m, {_truck.tyre.Width:0.000} m");
        }

        /// <summary>Every corner has a place and knows which way it faces: a zero or a not-a-number there is drawn black.</summary>
        private static void Sound(DriveCheck check, TruckRig rig)
        {
            int meshes = 0, corners = 0, bad = 0;
            string first = "";
            var seen = new HashSet<Mesh>();
            foreach (Renderer look in rig.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = look is SkinnedMeshRenderer skin ? skin.sharedMesh : look.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null || !seen.Add(mesh)) continue; // the display draws its mesh when an eye is near
                Vector3[] places = mesh.vertices, normals = mesh.normals;
                meshes++;
                corners += places.Length;
                int here = places.Length == normals.Length ? 0 : places.Length;
                // Written so that not-a-number fails too.
                for (int i = 0; i < normals.Length; i++) if (!(places[i].sqrMagnitude < 1000f) || !(Mathf.Abs(normals[i].sqrMagnitude - 1f) < 0.02f)) here++;
                if (here > 0 && bad == 0) first = ", first in " + mesh.name;
                bad += here;
            }
            check.Report("every corner has a place and a normal", bad == 0 && corners > 0, $"{bad} bad of {corners} in {meshes} meshes{first}");
        }

        /// <summary>The rod between the arm on the steering box and the left swivel must not end in the air.</summary>
        private static bool Rod(TruckRig rig, out string told)
        {
            Transform arm = rig.bones[rig.dropBone], swivel = rig.bones[rig.knuckleBone + 1];
            Vector3 from = arm.localPosition + arm.localRotation * (rig.dropEnd - rig.rest[rig.dropBone]), to = swivel.localPosition + swivel.localRotation * (rig.steerArm - rig.rest[rig.knuckleBone + 1]);
            float off = Mathf.Abs((to - from).magnitude - (rig.steerArm - rig.dropEnd).magnitude);
            told = $"{off * 1000f:0.0} mm";
            return off < 0.005f;
        }

        /// <summary>Triangles that hang on one bone keep their size, however the axles stand.</summary>
        private static bool Torn(TruckRig rig, out string told)
        {
            float worst = 0f;
            int looked = 0;
            foreach (SkinnedMeshRenderer skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var now = new Mesh();
                skin.BakeMesh(now);
                Vector3[] a = skin.sharedMesh.vertices, b = now.vertices;
                BoneWeight[] weights = skin.sharedMesh.boneWeights;
                int[] t = skin.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    BoneWeight x = weights[t[i]], y = weights[t[i + 1]], z = weights[t[i + 2]];
                    if (x.weight0 < 0.999f || y.weight0 < 0.999f || z.weight0 < 0.999f) continue;
                    looked++;
                    for (int k = 0; k < 3; k++)
                    {
                        int from = t[i + k], to = t[i + (k + 1) % 3];
                        worst = Mathf.Max(worst, Mathf.Abs((a[from] - a[to]).magnitude - (b[from] - b[to]).magnitude));
                    }
                }
                Object.Destroy(now);
            }
            told = $"{worst * 1000f:0.0} mm in {looked} triangles";
            return looked > 0 && worst < 0.001f;
        }

        /// <summary>The cab inside has steps of its own.</summary>
        private static LODGroup Cab(TruckRig rig)
        {
            foreach (LODGroup group in rig.GetComponentsInChildren<LODGroup>(true)) if (group.gameObject != rig.gameObject) return group;
            return null;
        }

        // Triangles a step may have, with a tenth more than the plan in DESIGN.md names.
        private static readonly long[] Budget = { 132000, 44000, 11000, 3300 }, CabBudget = { 44000, 5500 };

        /// <summary>What each step of detail costs, and that it stays within the plan.</summary>
        private static void Steps(DriveCheck check, TruckRig rig)
        {
            Count(check, "outside", rig.GetComponent<LODGroup>().GetLODs(), Budget);
            LODGroup cab = Cab(rig);
            check.Report("the cab has steps of its own", cab != null, "");
            if (cab != null) Count(check, "cab inside", cab.GetLODs(), CabBudget);
        }

        private static void Count(DriveCheck check, string name, LOD[] lods, long[] most)
        {
            bool kept = lods.Length == most.Length;
            string told = "";
            for (int i = 0; i < lods.Length; i++)
            {
                long triangles = 0, corners = 0, memory = 0;
                var materials = new HashSet<Material>();
                var pictures = new HashSet<Texture>();
                foreach (Renderer look in lods[i].renderers)
                {
                    Mesh mesh = look is SkinnedMeshRenderer skin ? skin.sharedMesh : look.GetComponent<MeshFilter>().sharedMesh;
                    triangles += mesh.GetIndexCount(0) / 3;
                    corners += mesh.vertexCount;
                    materials.Add(look.sharedMaterial);
                    foreach (string slot in look.sharedMaterial.GetTexturePropertyNames()) { Texture t = look.sharedMaterial.GetTexture(slot); if (t != null) pictures.Add(t); }
                }
                foreach (Texture t in pictures) memory += Profiler.GetRuntimeMemorySizeLong(t);
                if (i < most.Length) kept &= triangles <= most[i];
                told += (i > 0 ? " / " : "") + triangles;
                Debug.Log($"DRIVECHECK INFO {name}, step {i}: {triangles} triangles, {lods[i].renderers.Length} draws, {materials.Count} materials, {corners} corners; textures {memory / 1048576f:0.0} MB here");
            }
            check.Report($"triangles {name} are within the plan", kept, told);
        }

        // ---- Driving and pictures, as in DriveCheck

        private static void Input(DriverInput input) => _truck.Input = input;

        private static IEnumerator Place(float x, float z)
        {
            _truck.transform.SetPositionAndRotation(new Vector3(x, 0.3f, z), Quaternion.identity);
            Physics.SyncTransforms();
            _truck.Recover();
            yield return Drive(default, 0f, 2f);
        }

        private static IEnumerator Drive(DriverInput input, float steer, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                yield return new WaitForFixedUpdate();
            }
        }

        private static IEnumerator Freeze() { Time.timeScale = 0f; yield return null; yield return null; }

        /// <summary>The same place twice: today's truck, then the prototype.</summary>
        private static IEnumerator Both(string name, Vector3 from, Vector3 at)
        {
            foreach (bool prototype in new[] { false, true })
            {
                TruckPrototype.Show(_truck, prototype);
                yield return null;
                yield return null;
                Take(name + (prototype ? "-prototype" : "-today"), from, at);
            }
        }

        private static void Take(string name, Vector3 from, Vector3 at)
        {
            Camera view = Camera.main;
            Transform t = _truck.transform;
            // Turns with the truck but stands upright; heights count from its frame.
            Quaternion yaw = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            bool inside = name.Contains("cab-") && from.z > 0f;
            view.transform.position = inside ? t.TransformPoint(from) : t.position + yaw * from;
            view.transform.LookAt(inside ? t.TransformPoint(at) : t.position + yaw * at, inside ? t.up : Vector3.up);
            var rig = _truck.GetComponentInChildren<TruckRig>();
            if (rig != null) rig.Follow(); // the display is there only for an eye that is near
            var target = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            view.targetTexture = target;
            view.Render();
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            view.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(target);
            Object.Destroy(image);
        }
    }
}
#endif
