#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Offroad.Core;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// What one physics step costs, and which part of it how much: the whole step, each script by the marks Unity sets itself, and the parts of the truck's own step by doing each many times in
    /// the place where the truck is. It changes nothing in the game and measures this machine, not a phone. docs/plans/step-cost.md.
    /// </summary>
    internal static class StepCostCheck
    {
        private const int Rounds = 5;

        [DefaultExecutionOrder(-32000)]
        private class StepBegins : MonoBehaviour
        {
            public StepEnds End;
            public readonly List<double> Whole = new List<double>(), Scripts = new List<double>();
            public double At;
            private int _frame = -1;

            private void FixedUpdate()
            {
                double now = Stopwatch.GetTimestamp() * 1e6 / Stopwatch.Frequency;
                if (Time.frameCount == _frame) { Whole.Add(now - At); Scripts.Add(End.At - At); }
                _frame = Time.frameCount;
                At = Stopwatch.GetTimestamp() * 1e6 / Stopwatch.Frequency;
            }
        }

        [DefaultExecutionOrder(32000)]
        private class StepEnds : MonoBehaviour
        {
            public double At;
            private void FixedUpdate() => At = Stopwatch.GetTimestamp() * 1e6 / Stopwatch.Frequency;
        }

        private class CostPlace { public string Name; public Route Road; public Vector3 From; public float Yaw, Speed, Steer; public readonly List<double> Whole = new List<double>(), Scripts = new List<double>(); }

        private static TruckController _truck;
        private static Rigidbody _body;
        private static Land _land;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            _land = Object.FindFirstObjectByType<RouteGuide>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _truck.GetComponent<TruckSetup>().SetLogs(1);
            _garbage = "";
            var begins = new GameObject("Step begins").AddComponent<StepBegins>();
            begins.End = begins.gameObject.AddComponent<StepEnds>();
#if UNITY_EDITOR
            Debug.Log($"DRIVECHECK COST editor, scripts compiled for {UnityEditor.Compilation.CompilationPipeline.codeOptimization}, {SystemInfo.processorType}");
#endif
            CostPlace[] places =
            {
                new CostPlace { Name = "standing on the field", From = new Vector3(-50f, 0.3f, -30f) },
                new CostPlace { Name = "driving on the field", From = new Vector3(-50f, 0.3f, -30f), Speed = 5f, Steer = 0.6f },
                new CostPlace { Name = "mud", From = new Vector3(0f, 0.3f, -8f), Speed = 3f },
                new CostPlace { Name = _land.Routes[0].Name, Road = _land.Routes[0], Speed = 4f },
                new CostPlace { Name = _land.Routes[1].Name, Road = _land.Routes[1], Speed = 2.5f },
            };
            Time.timeScale = 3f;
            // Unity makes the mark of a script when it first runs.
            for (int i = 0; i < 200; i++) yield return new WaitForFixedUpdate();
            var marks = new List<(string Name, ProfilerRecorder Watch)>();
            var known = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(known);
            foreach (ProfilerRecorderHandle handle in known)
            {
                ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(handle);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                if (d.Name.Contains("FixedUpdate") || d.Name.StartsWith("Physics.")) marks.Add((d.Name, new ProfilerRecorder(handle, 4096)));
            }
            Debug.Log($"DRIVECHECK COST marks: {string.Join(", ", marks.Select(m => m.Name))}");

            var spent = new Dictionary<string, List<double>>();
            var parts = new Dictionary<string, List<double>>();
            var samples = new List<ProfilerRecorderSample>();
            for (int round = 0; round < Rounds; round++)
                foreach (CostPlace place in places)
                {
                    float along = 25f;
                    if (place.Road != null) Set(place.Road, along); else _truck.MoveTo(place.From, place.Yaw);
                    for (int i = 0; i < 300; i++) { _truck.Input = new DriverInput { Handbrake = true }; yield return new WaitForFixedUpdate(); }
                    begins.Whole.Clear();
                    begins.Scripts.Clear();
                    foreach (var (_, watch) in marks) { watch.Reset(); watch.Start(); }
                    for (int i = 0; i < 900; i++)
                    {
                        if (place.Road != null) Steer(place.Road, ref along);
                        else _truck.SteerInput = place.Steer;
                        _truck.Input = place.Speed > 0f ? new DriverInput { Drive = Mathf.Clamp((place.Speed - _truck.Speed) * 0.9f, 0f, 1f), AllWheelDrive = true } : new DriverInput { Handbrake = true };
                        yield return new WaitForFixedUpdate();
                    }
                    foreach (var (name, watch) in marks)
                    {
                        watch.Stop();
                        samples.Clear();
                        watch.CopyTo(samples);
                        double all = samples.Sum(s => (double)s.Value), times = samples.Sum(s => (double)s.Count);
                        if (times > 0) Add(spent, $"{place.Name} | {name}", all / 900.0 * 0.001);
                    }
                    place.Whole.Add(Middle(begins.Whole));
                    place.Scripts.Add(Middle(begins.Scripts));
                    Alone(place.Name, parts);
                }
            foreach (var (_, watch) in marks) watch.Dispose();
            yield return Without();
            yield return Same();

            foreach (CostPlace place in places)
            {
                double rest = Middle(place.Whole) - Middle(place.Scripts);
                Debug.Log($"DRIVECHECK COST {place.Name}: a step {Text(place.Whole)} µs, of it all scripts {Text(place.Scripts)}, Unity's own physics and the rest {rest:0}");
                foreach (var one in spent.Where(s => s.Key.StartsWith(place.Name + " | ") && Middle(s.Value) >= 0.3).OrderByDescending(s => Middle(s.Value)))
                    Debug.Log($"DRIVECHECK COST {one.Key}: {Text(one.Value)} µs a step");
                foreach (var one in parts.Where(s => s.Key.StartsWith(place.Name + " / ")).OrderByDescending(s => Middle(s.Value)))
                    Debug.Log($"DRIVECHECK COST {one.Key}: {Text(one.Value)} µs for all six wheels");
            }
            check.Report("every place was measured", places.All(p => p.Whole.Count == Rounds && p.Whole.All(w => w > 0.0)), $"{places.Length} places, {Rounds} rounds");
            check.Report("the parts of a step leave no garbage", _garbage == "", _garbage == "" ? "none in the quietest of nine times" : _garbage);
            Object.Destroy(begins.gameObject);
            Time.timeScale = 1f;
        }

        /// <summary>What the other scripts of a step cost: the same stretch without each of them.</summary>
        private static IEnumerator Without()
        {
            var ends = Object.FindFirstObjectByType<StepBegins>();
            var with = new List<double>();
            var others = new List<(string Name, Behaviour Part, List<double> Cost)>();
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (part.enabled && part.GetType().Namespace == "Offroad" && !(part is TruckController) && !(part is StepBegins) && !(part is StepEnds)
                    && part.GetType().GetMethod("FixedUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) != null)
                    others.Add((part.GetType().Name, part, new List<double>()));
            _truck.MoveTo(new Vector3(-50f, 0.3f, -30f), 0f);
            for (int round = 0; round < Rounds; round++)
                for (int k = -1; k < others.Count; k++)
                {
                    if (k >= 0) others[k].Part.enabled = false;
                    ends.Scripts.Clear();
                    for (int i = 0; i < 400; i++) { _truck.Input = new DriverInput { Handbrake = true }; yield return new WaitForFixedUpdate(); }
                    (k < 0 ? with : others[k].Cost).Add(Middle(ends.Scripts));
                    if (k >= 0) others[k].Part.enabled = true;
                }
            Debug.Log($"DRIVECHECK COST all scripts, standing on the field: {Text(with)} µs a step");
            foreach (var (name, _, cost) in others) Debug.Log($"DRIVECHECK COST without {name}: {Middle(cost) - Middle(with):+0.0;-0.0} µs");
        }

        /// <summary>Fingerprints of what the parts of a step work out, to compare two states of the code: they may cost less and must give the same.</summary>
        private static IEnumerator Same()
        {
            uint heights = 2166136261, grounds = 2166136261, ruts = 2166136261, picture = 2166136261;
            void Mix(ref uint sum, float value) => sum = unchecked((sum ^ (uint)BitConverter.SingleToInt32Bits(value)) * 16777619);
            void Look(float x, float z)
            {
                Mix(ref heights, _land.Height(x, z));
                Surface s = _land.SurfaceAt(x, z);
                Mix(ref grounds, s.Grip);
                Mix(ref grounds, s.SinkDepth);
            }
            for (float z = _land.MinZ - 3f; z < _land.MaxZ + 3f; z += 2.37f)
                for (float x = _land.MinX - 3f; x < _land.MaxX + 3f; x += 2.11f) Look(x, z);
            foreach (Route road in _land.Routes)
                for (float a = 0f; a < road.Length; a += 0.7f)
                {
                    road.Sample(a, out float x, out _, out float z, out _, out _);
                    for (float off = -6f; off <= 6f; off += 0.6f) Look(x + off, z + off * 0.3f);
                }

            // Wheels through a mud of its own, crosswise and along its edge too.
            MudField old = Object.FindFirstObjectByType<MudField>();
            MudField mud = MudField.Create("Mud to compare", new Vector3(400f, 0f, 400f), 12f, 20f, old.GetComponentInChildren<MeshRenderer>().sharedMaterial, old.GetComponent<SurfaceZone>().surface);
            var field = new RutField(12f, 20f, 0.1f);
            float heading = 0f, px = 0f, pz = -8f;
            for (int i = 0; i < 1500; i++)
            {
                heading += 0.004f * Mathf.Sin(i * 0.013f);
                px += Mathf.Sin(heading) * 0.04f;
                pz += Mathf.Cos(heading) * 0.04f;
                if (Mathf.Abs(px) > 6.2f || Mathf.Abs(pz) > 10.2f) { px *= -0.5f; pz *= -0.9f; heading += 1.1f; }
                float sink = 0.2f + 0.2f * Mathf.Sin(i * 0.01f);
                mud.Press(new Vector3(400f + px, 0f, 400f + pz), new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)), sink, 0.55f, 0.4f);
                field.Press(px + 6f, pz + 10f, Mathf.Sin(heading), Mathf.Cos(heading), sink, 0.55f, 0.4f);
                if (i % 300 == 299) yield return new WaitForSecondsRealtime(0.15f); // the picture is made between two steps
            }
            yield return new WaitForSecondsRealtime(0.3f);
            foreach (float height in field.Heights) Mix(ref ruts, height);
            foreach (MeshFilter piece in mud.GetComponentsInChildren<MeshFilter>())
            {
                foreach (Vector3 v in piece.sharedMesh.vertices) Mix(ref picture, v.y);
                foreach (Vector3 n in piece.sharedMesh.normals) { Mix(ref picture, n.x); Mix(ref picture, n.z); }
            }
            foreach (Color32 c in ((Texture2D)mud.GetComponentInChildren<MeshRenderer>().sharedMaterial.GetTexture("_MudMask")).GetPixels32()) picture = unchecked((picture ^ (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24)) * 16777619);
            Object.Destroy(mud.gameObject);
            Debug.Log($"DRIVECHECK COST the same: heights of the land {heights:x8}, grounds {grounds:x8}, ruts {ruts:x8}, picture of the mud {picture:x8}");
        }

        private const string Nothing = "nothing, the measurement itself";
        private static string _garbage;

        private static void Add(Dictionary<string, List<double>> to, string key, double value)
        {
            if (!to.TryGetValue(key, out List<double> list)) to[key] = list = new List<double>();
            list.Add(value);
        }

        private static double Middle(List<double> of)
        {
            if (of.Count == 0) return 0.0;
            double[] sorted = of.OrderBy(v => v).ToArray();
            return sorted[sorted.Length / 2];
        }

        private static string Text(List<double> rounds) => $"{Middle(rounds):0.0} ({rounds.Min():0.0} to {rounds.Max():0.0})";

        private static void Set(Route road, float along)
        {
            road.Sample(along, out float x, out _, out float z, out _, out _);
            road.Sample(along + 3f, out float nx, out _, out float nz, out _, out _);
            _truck.MoveTo(new Vector3(x, _land.Height(x, z), z), Mathf.Atan2(nx - x, nz - z) * Mathf.Rad2Deg);
        }

        private static void Steer(Route road, ref float along)
        {
            Vector3 p = _truck.transform.position;
            float nearest = float.MaxValue, best = along;
            for (float a = along - 3f; a < along + 6f; a += 0.5f)
            {
                road.Sample(a, out float x, out _, out float z, out _, out _);
                float d = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                if (d < nearest) (nearest, best) = (d, a);
            }
            along = best;
            road.Sample(along + 8f, out float tx, out _, out float tz, out _, out _);
            Vector3 to = _truck.transform.InverseTransformPoint(new Vector3(tx, p.y, tz));
            _truck.SteerInput = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 20f, -1f, 1f);
        }

        /// <summary>Each part of the truck's step many times over, on wheels of its own that stand where the real ones do.</summary>
        private static void Alone(string place, Dictionary<string, List<double>> parts)
        {
            const float dt = 0.01f;
            int count = _truck.WheelCount;
            Transform t = _truck.transform;
            TyreConfig tyre = _truck.tyre;
            SuspensionConfig springs = _truck.suspension;
            var ground = new WheelOnGround();
            var wheels = new Wheel[count];
            var contacts = new WheelContact[count];
            var hits = new RaycastHit[count];
            var mounts = new Vector3[count];
            float[] compression = new float[count], spring = new float[count];
            for (int i = 0; i < count; i++)
            {
                Wheel real = _truck.Wheels[i];
                wheels[i] = new Wheel { Grounded = real.Grounded, Load = real.Load, VelLong = real.VelLong, VelLat = real.VelLat, Surface = real.Surface, RutAhead = real.RutAhead, AngularSpeed = real.AngularSpeed, Sink = real.Sink, SlipSpeed = real.SlipSpeed, Stretch = real.Stretch };
                AxleSetup axle = _truck.axles[i / 2];
                mounts[i] = new Vector3(axle.trackWidth * (i % 2 == 0 ? -0.5f : 0.5f), axle.mountHeight, axle.z);
                compression[i] = ground.Find(t.TransformPoint(mounts[i]), t.up, t.forward, tyre, springs.Travel, _truck.groundMask, _truck.defaultSurface, wheels[i], ref contacts[i]);
                Physics.Raycast(t.TransformPoint(mounts[i]) + t.up * tyre.Radius, -t.up, out hits[i], 3f, _truck.groundMask, QueryTriggerInteraction.Ignore);
            }
            var engine = new Powertrain(_truck.powertrain, tyre, Array.ConvertAll(_truck.axles, a => a.drive));
            DriverInput input = _truck.Input;
            Vector3 up = t.up, ahead = t.forward;
            float usual = _body.mass / count * Mathx.Gravity, sprung = _truck.designMass / count, speed = _truck.Speed;

            void Time1(string name, int times, Action work)
            {
                work();
                var each = new List<double>();
                using (var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.CollectOnlyOnCurrentThread))
                {
                    long least = long.MaxValue; // other threads ask for memory now and then, these parts would in every block
                    for (int block = 0; block < 9; block++)
                    {
                        long before = garbage.CurrentValue;
                        long start = Stopwatch.GetTimestamp();
                        for (int k = 0; k < times; k++) work();
                        long ticks = Stopwatch.GetTimestamp() - start;
                        least = Math.Min(least, garbage.CurrentValue - before);
                        each.Add(ticks * 1e6 / Stopwatch.Frequency / times);
                    }
                    if (least > 0) _garbage += $"{place}, {name}: {least}; ";
                }
                Add(parts, $"{place} / {name}", Middle(each));
            }

            Time1(Nothing, 400, () => { });
            Time1("thirty rays", 100, () =>
            {
                for (int i = 0; i < count; i++)
                    for (int r = 0; r < 5; r++) Physics.Raycast(t.position + up, -up, out _, 2f, _truck.groundMask, QueryTriggerInteraction.Ignore);
            });
            Time1("finding the ground, rays and all", 100, () =>
            {
                for (int i = 0; i < count; i++) ground.Find(t.TransformPoint(mounts[i]), t.up, Quaternion.AngleAxis(3f, t.up) * t.forward, tyre, springs.Travel, _truck.groundMask, _truck.defaultSurface, wheels[i], ref contacts[i]);
            });
            SurfaceZone[] zones = hits.Select(h => h.collider != null ? ground.ZoneOf(h.collider) : null).ToArray();
            Time1("what the ground is made of", 100, () => { for (int i = 0; i < count; i++) if (zones[i] != null) zones[i].At(hits[i].point); });
            Time1("how deep the rut ahead is", 200, () => { for (int i = 0; i < count; i++) if (contacts[i].Mud != null) contacts[i].Mud.DepthAt(contacts[i].Point); });
            Time1("springs, dampers, bars", 200, () =>
            {
                for (int i = 0; i < count; i++) spring[i] = SuspensionModel.Force(springs, sprung, compression[i], 0.01f);
                WheelOnGround.AntiRoll(springs, sprung, wheels, compression, spring);
            });
            Time1("sinking", 200, () => { for (int i = 0; i < count; i++) TyreModel.StepSink(tyre, wheels[i], usual, dt); });
            Time1("how the ground goes by", 200, () => { for (int i = 0; i < count; i++) WheelOnGround.Feel(_body, contacts[i], wheels[i]); });
            Time1("engine, gears and tyres, all substeps", 100, () => engine.Step(wheels, input, speed, dt));
            Time1("of it the tyres", 100, () =>
            {
                for (int s = 0; s < _truck.powertrain.Substeps; s++)
                    for (int i = 0; i < count; i++) { TyreModel.Step(tyre, wheels[i], dt / _truck.powertrain.Substeps); TyreModel.RollingTorque(tyre, wheels[i]); }
            });
            var seen = new WheelState[count];
            Time1("writing down what others may read", 200, () => { for (int i = 0; i < count; i++) seen[i] = Core.WheelState.Of(wheels[i], tyre, compression[i], 0f, false); });
            float sign = 1f;
            Time1("twelve pushes on the body", 200, () =>
            {
                sign = -sign;
                for (int i = 0; i < count; i++)
                {
                    _body.AddForceAtPosition(up * (sign * 0.001f), contacts[i].Point);
                    _body.AddForceAtPosition(ahead * (sign * 0.001f), contacts[i].Point + t.up * 0.3f);
                }
            });
            if (contacts[0].Mud == null) return;
            // The wheels go on by 4 cm each time, as in a step at 4 m/s, over the same 8 m to and fro.
            var field = new RutField(12f, 40f, 0.1f);
            int way = 0;
            float Next() => 0.04f * Mathf.PingPong(way++, 200f);
            Time1("pressing the mud", 20, () => { float on = Next(); for (int i = 0; i < count; i++) if (contacts[i].Mud != null) contacts[i].Mud.Press(contacts[i].Point - ahead * on, contacts[i].Forward, 0.15f, tyre.Radius, tyre.Width); });
            way = 0;
            Time1("of it the heights, without the picture", 20, () => { float on = Next(); for (int i = 0; i < count; i++) field.Press(5f + i % 2 * 2f, 15f + mounts[i].z - on, 0f, 1f, 0.15f, tyre.Radius, tyre.Width); });
        }
    }
}
#endif
