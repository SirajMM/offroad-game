#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// Writes down every value of the truck as it was built, and a drive of 40 s bit by bit, so that a change of the code around it
    /// can be compared exactly. The files land in the folder of the test: vehicle-values.txt and vehicle-trace.txt.
    /// </summary>
    internal static class VehicleCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            UnityEngine.Object.DontDestroyOnLoad(check.gameObject);
            Time.timeScale = 5f;
            string first = null;
            for (int n = 0; n < 2; n++)
            {
                TraceDriver driver = null;
                string values = null, described = null;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    var truck = PlayersTruck.Find();
                    values = Values(truck);
                    described = Values(UnityEngine.Object.FindFirstObjectByType<TestTrack>().vehicle.Copy());
                    UnityEngine.Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    driver = truck.gameObject.AddComponent<TraceDriver>();
                    if (CheckMode.Breaking) truck.gameObject.AddComponent<Mender>();
                    if (CheckMode.Fuelled) truck.gameObject.AddComponent<Filler>();
                }
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                while (!driver.Done) yield return null;
                if (CheckMode.Breaking) check.Report("it could break all the way, and was mended before each step", driver.GetComponent<Mender>().Mended > 0, driver.GetComponent<TruckController>().Damage?.InWords());
                if (CheckMode.Fuelled) check.Report("it burned fuel, and was filled up before each step", driver.GetComponent<Filler>().Filled > 0.05f, $"{driver.GetComponent<Filler>().Filled * 1000f:0} ml");
                string trace = driver.Text.ToString();
                if (n == 0)
                {
                    first = trace;
                    File.WriteAllText(Path.Combine(folder, "vehicle-values.txt"), values);
                    File.WriteAllText(Path.Combine(folder, "vehicle-trace.txt"), trace);
                    int lines = values.Split('\n').Length - 1;
                    check.Report("the values of the truck are written down", lines > 100, $"{lines} values");
                    check.Report("the truck has every value of its description", values == described, "");
                    string zones = Zones(out int count, out int bare);
                    File.WriteAllText(Path.Combine(folder, "vehicle-grounds.txt"), zones);
                    check.Report("every surface in the scene says what it is", bare == 0 && count > 200, $"{count} surfaces, {bare} without");
                    check.Report("the drive covers ground", driver.Way > 60f, $"{driver.Way:0.0} m, last {driver.Last}; {driver.Wheels}");
                }
                else check.Report("the same drive gives the same bits again", trace == first, driver.Last);
            }
        }

        /// <summary>One line for each value, by the names used in the description of a vehicle.</summary>
        public static string Values(TruckController truck)
        {
            var text = new StringBuilder();
            var body = truck.GetComponent<Rigidbody>();
            var winch = truck.GetComponent<Winch>();
            Add(text, "KerbMass", body.mass);
            Add(text, "DesignMass", truck.designMass);
            Add(text, "CentreOfMass", truck.centreOfMass);
            Add(text, "DragArea", truck.dragArea);
            Add(text, "RollAssist", truck.rollAssist);
            Add(text, "Steering.LowSpeedAngle", truck.lowSpeedAngle);
            Add(text, "Steering.HighSpeedAngle", truck.highSpeedAngle);
            Add(text, "Steering.HighSpeed", truck.highSpeed);
            Add(text, "Steering.Rate", truck.steerRate);
            for (int i = 0; i < truck.axles.Length; i++)
            {
                AxleSetup a = truck.axles[i];
                Add(text, $"Axles[{i}].Z", a.z);
                Add(text, $"Axles[{i}].MountHeight", a.mountHeight);
                Add(text, $"Axles[{i}].TrackWidth", a.trackWidth);
                Add(text, $"Axles[{i}].Steer", a.steer);
                Add(text, $"Axles[{i}].Drive", a.drive);
            }
            BoxCollider[] boxes = truck.GetComponents<BoxCollider>();
            for (int i = 0; i < boxes.Length; i++)
            {
                Add(text, $"Boxes[{i}].Centre", boxes[i].center);
                Add(text, $"Boxes[{i}].Size", boxes[i].size);
            }
            Add(text, "Tyre", truck.tyre);
            Add(text, "Powertrain", truck.powertrain);
            Add(text, "Winch.Motor", winch.config);
            Add(text, "Winch.Fairlead", winch.fairlead);
            Add(text, "Winch.DrumTop", winch.drumTop);
            Add(text, "Winch.MaxAngle", winch.maxAngle);
            Add(text, "Bed.Load", truck.loadPosition);
            Add(text, "Bed.LogMass", truck.GetComponent<TruckSetup>().logMass);
            return text.ToString();
        }

        /// <summary>What every obstacle, rock, building and road is made of, one line for each kind of thing.</summary>
        private static string Zones(out int count, out int bare)
        {
            var kinds = new SortedDictionary<string, int>(StringComparer.Ordinal);
            count = bare = 0;
            foreach (SurfaceZone zone in UnityEngine.Object.FindObjectsByType<SurfaceZone>(FindObjectsSortMode.None))
            {
                Surface s = zone.surface;
                count++;
                if (zone.land == null && s.Grip <= 0f) bare++;
                string line = FormattableString.Invariant($"{zone.name}: {(zone.land != null ? "the land" : $"grip {s.Grip:R}, sliding {s.SlideRatio:R}, rolling {s.RollingResistance:R}, sinks {s.SinkDepth:R}")}");
                kinds[line] = kinds.TryGetValue(line, out int n) ? n + 1 : 1;
            }
            var text = new StringBuilder();
            foreach (KeyValuePair<string, int> kind in kinds) text.Append(kind.Value).Append(" x ").Append(kind.Key).Append('\n');
            return text.ToString();
        }

        /// <summary>The same lines from a description.</summary>
        public static string Values(VehicleSpec vehicle)
        {
            var text = new StringBuilder();
            foreach (FieldInfo field in typeof(VehicleSpec).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (field.FieldType != typeof(string)) Add(text, field.Name, field.GetValue(vehicle));
            return text.ToString();
        }

        private static void Add(StringBuilder text, string name, object value)
        {
            switch (value)
            {
                case float f: text.Append(name).Append(" = ").Append(f.ToString("R", CultureInfo.InvariantCulture)).Append('\n'); return;
                case int _: case bool _: text.Append(name).Append(" = ").Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n'); return;
                case Vector3 v: Add(text, name + ".X", v.x); Add(text, name + ".Y", v.y); Add(text, name + ".Z", v.z); return;
                case Array list: for (int i = 0; i < list.Length; i++) Add(text, $"{name}[{i}]", list.GetValue(i)); return;
            }
            foreach (FieldInfo field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)) Add(text, name + "." + field.Name, field.GetValue(value));
        }
    }

    /// <summary>
    /// The scripted drive runs into something at 28 km/h, which breaks the engine. Mended before each step the truck has to drive as if it could not break. So this shows that the damage which is switched on, and
    /// feels everything, changes no bit by itself.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the blows were felt, before the truck's step
    internal class Mender : MonoBehaviour
    {
        /// <summary>How often something was broken.</summary>
        public int Mended { get; private set; }
        private TruckController _truck;

        private void Awake() => _truck = GetComponent<TruckController>();

        private void FixedUpdate()
        {
            if (_truck.Damage == null || _truck.Damage.Harm.Whole) return;
            Mended++;
            _truck.Damage.Repair();
        }
    }

    /// <summary>Fills the tank before every step: the truck then weighs what it always did, and all that feels the fuel may change no bit.</summary>
    [DefaultExecutionOrder(-5)]
    internal class Filler : MonoBehaviour
    {
        /// <summary>Litres.</summary>
        public float Filled { get; private set; }
        private TruckController _truck;

        private void Awake() => _truck = GetComponent<TruckController>();

        private void FixedUpdate()
        {
            if (_truck.Fuel == null) return;
            Filled += _truck.Fuel.Used;
            _truck.Fuel.Used = 0f;
        }
    }

    /// <summary>Drives by the number of the physics step, never by time or frames, and keeps what comes out as bits.</summary>
    [DefaultExecutionOrder(-200)]
    internal class TraceDriver : MonoBehaviour
    {
        public readonly StringBuilder Text = new StringBuilder();
        public bool Done { get; private set; }
        public float Way { get; private set; }
        public string Last { get; private set; }

        /// <summary>What the wheels carry and how deep they stand where the drive ends; and over all of it how deep they were, and how far the load of the worst one jumped to and fro between steps (root mean square, as GivingSinkTests counts it). Not part of the checksum.</summary>
        public string Wheels { get; private set; }

        private string Felt()
        {
            var loads = new List<string>();
            var depths = new List<string>();
            double worst = 0;
            for (int i = 0; i < _truck.Wheels.Count; i++)
            {
                loads.Add(FormattableString.Invariant($"{_truck.Wheels[i].Load / 1000f:0.0}"));
                depths.Add(FormattableString.Invariant($"{_truck.Wheels[i].Sink * 100f:0.0}"));
                worst = Math.Max(worst, _jumps[i]);
            }
            return FormattableString.Invariant($"at the end the wheels carry {string.Join(" ", loads)} kN and stand {string.Join(" ", depths)} cm deep; on the way {_sunk / Math.Max(1, _kept) * 100:0.0} cm in the mean and {_deepest * 100f:0.0} at most, the load of the worst wheel to and fro {Math.Sqrt(worst / Math.Max(1, _kept)) / 1000:0.00} kN");
        }

        private const int Steps = 4000;
        private float[] _load, _loadBefore;
        private double[] _jumps;
        private double _sunk;
        private float _deepest;
        private int _kept;
        private TruckController _truck;
        private Rigidbody _body;
        private Vector3 _before;
        private int _step;
        private uint _sum = 2166136261;

        private void Awake()
        {
            _truck = GetComponent<TruckController>();
            _body = GetComponent<Rigidbody>();
            _before = _body.position;
        }

        private void FixedUpdate()
        {
            if (Done) return;
            Keep();
            if (_step == Steps) { Wheels = Felt(); Done = true; return; }
            float t = _step++ * 0.01f;
            var input = new DriverInput { Mode = GearMode.Auto };
            float steer = 0f;
            if (t < 2f) input.Handbrake = true;
            else if (t < 14f) { input.Drive = 1f; input.AllWheelDrive = true; steer = Mathf.Sin(t) * 0.3f; }
            else if (t < 17f) input.Drive = -1f;
            else if (t < 24f) { input.Drive = -0.7f; steer = 0.8f; input.AllWheelDrive = true; }
            else if (t < 36f) { input.Drive = 0.9f; input.Mode = GearMode.Low; input.AllWheelDrive = input.DiffLock = true; steer = -0.6f; }
            else input.Handbrake = true;
            _truck.Input = input;
            _truck.SteerInput = steer;
        }

        private void Feel()
        {
            int count = _truck.Wheels.Count;
            if (_load == null) (_load, _loadBefore, _jumps) = (new float[count], new float[count], new double[count]);
            for (int i = 0; i < count; i++)
            {
                Wheel w = _truck.Wheels[i];
                float jump = (w.Load - 2f * _load[i] + _loadBefore[i]) * 0.25f;
                (_loadBefore[i], _load[i]) = (_load[i], w.Load);
                _sunk += w.Sink / count;
                _deepest = Mathf.Max(_deepest, w.Sink);
                if (_kept > 1) _jumps[i] += jump * jump;
            }
            _kept++;
        }

        private void Keep()
        {
            Vector3 p = _body.position, v = _body.linearVelocity, w = _body.angularVelocity;
            Quaternion q = _body.rotation;
            Way += (p - _before).magnitude;
            _before = p;
            var bits = new List<float> { p.x, p.y, p.z, q.x, q.y, q.z, q.w, v.x, v.y, v.z, w.x, w.y, w.z, _truck.Powertrain.Rpm, _body.mass, _body.inertiaTensor.x, _body.inertiaTensor.y, _body.inertiaTensor.z };
            foreach (Wheel wheel in _truck.Wheels) { bits.Add(wheel.Load); bits.Add(wheel.Sink); bits.Add(wheel.AngularSpeed); bits.Add(wheel.ForceLong); bits.Add(wheel.ForceLat); }
            Feel();
            foreach (float f in bits) _sum = (_sum ^ (uint)BitConverter.SingleToInt32Bits(f)) * 16777619;
            if (_step % 100 != 0) return;
            Last = $"{_step * 0.01f:0} s: {p.x:0.000} {p.y:0.000} {p.z:0.000}, {v.magnitude:0.000} m/s, all steps {_sum:x8}";
            Text.Append(Last).Append(" |");
            foreach (float f in bits) Text.Append(' ').Append(BitConverter.SingleToInt32Bits(f).ToString("x8"));
            Text.Append('\n');
        }
    }
}
#endif
