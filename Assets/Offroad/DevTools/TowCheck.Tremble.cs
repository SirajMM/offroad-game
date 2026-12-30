#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    internal static partial class TowCheck
    {
        /// <summary>
        /// Finds what jumps to and fro with every step: of three values in a row, how far the middle one is from the mean of its neighbours, halved. For a value
        /// that goes up and down by as much each step that is how far; for anything a body does by itself, slower than a few steps, next to nothing.
        /// </summary>
        private class Jump
        {
            private float _last, _before;
            private double _sum;
            private int _seen, _count;
            public float Now { get; private set; }
            public float Usual => _count > 0 ? (float)Math.Sqrt(_sum / _count) : 0f;
            public float Most { get; private set; }

            public void Add(float value, bool counts)
            {
                Now = _seen >= 2 ? (value - 2f * _last + _before) * 0.25f : 0f;
                (_before, _last, _seen) = (_last, value, _seen + 1);
                if (!counts || _seen < 3) return;
                _sum += (double)Now * Now;
                _count++;
                Most = Mathf.Max(Most, Mathf.Abs(Now));
            }
        }

        /// <summary>One thing changed against today, to see what the trembling hangs on.</summary>
        private static readonly (string Name, Action<TrailerSpec> Change)[] Suspects =
        {
            ("as it is", s => { }),
            ("tread a quarter as stiff", s => { s.Tyre.Stiffness *= 0.25f; s.Tyre.Damping *= 0.25f; }),
            ("no anti-roll bar", s => s.Suspension.AntiRoll = 0f),
            ("load 0.6 m lower", s => s.Load.Y -= 0.6f),
            ("no dampers", s => s.Suspension.BumpDamping = s.Suspension.ReboundDamping = 0f),
            ("half the dampers", s => { s.Suspension.BumpDamping *= 0.5f; s.Suspension.ReboundDamping *= 0.5f; }),
            ("wheels sink a tenth", s => s.SinkLoad *= 10f),
            ("wheels do not sink", s => s.SinkLoad *= 1e6f),
        };

        /// <summary>D33: down the sand with 3.2 t, every step written down, as it is and with one suspect changed at a time.</summary>
        private static IEnumerator Tremble()
        {
            TrailerSpec was = Trailer.spec;
            foreach ((string name, Action<TrailerSpec> change) in Suspects)
            {
                var spec = JsonUtility.FromJson<TrailerSpec>(JsonUtility.ToJson(was));
                change(spec);
                Trailer.spec = spec;
                yield return DownTheSand(name, name == Suspects[0].Name);
            }
            Trailer.spec = was;
            Trailer.SetLoad(0f);
        }

        private static IEnumerator DownTheSand(string name, bool write)
        {
            int number = Array.FindIndex(_land.Routes, r => r.Ground == Ground.Sand);
            Route road = _land.Routes[number];
            road.Sample(road.Stops[0].At, out float x, out _, out float z, out float dx, out float dz);
            Prepare(Ground.Sand);
            yield return Stand(x, z, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            Trailer.SetLoad(3200f);
            yield return Hold(2f);
            Rigidbody body = Trailer.Body;
            Transform r = Trailer.transform;
            TrailerSpec spec = Trailer.spec;
            int wheels = Trailer.WheelCount;
            JobPilot pilot = Pilot(_run.jobs.Stops.First(s => s.Route < 0), 1);
            Jump side = new Jump(), roll = new Jump(), press = new Jump(), tilt = new Jump(), lateral = new Jump(), tilting = new Jump(), hook = new Jump(), sink = new Jump(), truck = new Jump();
            var bySpeed = new Dictionary<int, (double Sum, int Count)>();
            Vector3 before = Vector3.zero;
            var rows = new StringBuilder("step,speed,noseup,sideways_g,roll,hook_x,hook_y,hook_z,truck_press");
            for (int i = 0; i < wheels; i++) rows.Append($",w{i}_down,w{i}_press,w{i}_spring,w{i}_damper,w{i}_bar,w{i}_side,w{i}_slip_deg,w{i}_sink,w{i}_ahead,w{i}_push");
            rows.Append('\n');
            var had = new float[wheels];
            var step = new WaitForFixedUpdate();
            float mass = spec.DesignMass / wheels, rate = SuspensionModel.SpringRate(spec.Suspension, mass);
            int n = 0, counted = 0;
            while (pilot.Clock < 200f && pilot.Stuck < 25f && Trailer.Locked && r.up.y > 0.5f && !OnField(r.position))
            {
                pilot.Steer();
                yield return step;
                n++;
                float speed = _truck.Speed;
                bool counts = speed > 1f && n > 100;
                if (counts) counted++;
                Vector3 now = body.GetPointVelocity(r.TransformPoint(0f, 1.3f, 0f)), pull = r.InverseTransformDirection(Trailer.CouplingForce);
                float sideways = Vector3.Dot((now - before) / Time.fixedDeltaTime - Physics.gravity, r.right) / 9.81f, rolling = r.InverseTransformDirection(body.angularVelocity).z;
                before = now;
                float all = 0f, turns = 0f, across = 0f, deep = 0f, six = 0f;
                for (int i = 0; i < wheels; i++)
                {
                    Wheel w = Trailer.Wheels[i];
                    all += w.Load;
                    turns += w.Load * (i % 2 == 0 ? -1f : 1f) * spec.TrackWidth * 0.5f;
                    across += w.ForceLat;
                    deep += w.Sink * (i % 2 == 0 ? -1f : 1f) * 0.5f;
                }
                for (int i = 0; i < _truck.WheelCount; i++) six += _truck.Wheels[i].Load;
                float height = body.centerOfMass.y - r.InverseTransformPoint(Trailer.Under(0)).y;
                side.Add(sideways, counts); roll.Add(rolling, counts); press.Add(all, counts); tilt.Add(turns, counts); lateral.Add(across, counts); tilting.Add(across * height, counts);
                hook.Add(pull.x, counts); sink.Add(deep, counts); truck.Add(six, counts);
                if (counts)
                {
                    bySpeed.TryGetValue(Mathf.FloorToInt(speed), out (double Sum, int Count) bin);
                    bySpeed[Mathf.FloorToInt(speed)] = (bin.Sum + (double)side.Now * side.Now, bin.Count + 1);
                }
                if (!write) continue;
                rows.Append(FormattableString.Invariant($"{n},{speed:0.000},{Trailer.NoseUp:0.0},{sideways:0.000},{rolling:0.0000},{pull.x:0},{pull.y:0},{pull.z:0},{six:0}"));
                for (int i = 0; i < wheels; i++)
                {
                    Wheel w = Trailer.Wheels[i];
                    float c = Trailer.Compression(i), bar = SuspensionModel.AntiRollForce(spec.Suspension, mass, Trailer.Compression(i / 2 * 2), Trailer.Compression(i / 2 * 2 + 1)) * (i % 2 == 0 ? 1f : -1f);
                    float whole = w.Grounded ? SuspensionModel.Force(spec.Suspension, mass, c, (c - had[i]) / Time.fixedDeltaTime) : 0f, still = w.Grounded ? SuspensionModel.Force(spec.Suspension, mass, c, 0f) : 0f;
                    had[i] = c;
                    rows.Append(FormattableString.Invariant($",{(w.Grounded ? 1 : 0)},{w.Load:0},{still:0},{whole - still:0},{bar:0},{w.ForceLat:0},{Mathf.Atan2(w.VelLat, Mathf.Abs(w.VelLong)) * Mathf.Rad2Deg:0.00},{w.Sink:0.00000},{w.RutAhead:0.0000},{w.PushBack:0}"));
                }
                rows.Append('\n');
            }
            if (write) File.WriteAllText(Path.Combine(CheckMode.Folder, "tremble.csv"), rows.ToString());
            float seat = spec.SinkLoad;
            Debug.Log($"DRIVECHECK tremble, {name}: to and fro with every step, usual and most: sideways 1.3 m up {side.Usual:0.000} {side.Most:0.00} g, rolling {roll.Usual:0.0000} {roll.Most:0.000} rad/s, wheels press {press.Usual / 1000f:0.0} {press.Most / 1000f:0.0} kN, "
                + $"their difference tilts {tilt.Usual / 1000f:0.0} {tilt.Most / 1000f:0.0} kNm, sideways tyre force {lateral.Usual / 1000f:0.0} {lateral.Most / 1000f:0.0} kN tilts {tilting.Usual / 1000f:0.0} {tilting.Most / 1000f:0.0} kNm, hook sideways {hook.Usual / 1000f:0.0} {hook.Most / 1000f:0.0} kN, "
                + $"sinking left against right {sink.Usual * 1000f:0.00} {sink.Most * 1000f:0.0} mm, wheels of the truck press {truck.Usual / 1000f:0.0} {truck.Most / 1000f:0.0} kN; {counted} steps");
            Debug.Log($"DRIVECHECK tremble, {name}: sideways by speed, g: {string.Join(", ", bySpeed.OrderBy(b => b.Key).Select(b => $"{b.Key} to {b.Key + 1} m/s {Math.Sqrt(b.Value.Sum / b.Value.Count):0.000} in {b.Value.Count} steps"))}; weight {body.mass:0} kg, middle {body.centerOfMass.y:0.00} m up, inertia {body.inertiaTensor}, axes {body.inertiaTensorRotation.eulerAngles}, air {spec.Tyre.Pressure:0.0} bar, spring {rate:0} N/m, sinks at {seat:0} N");
            _check.Report($"down the sand with 3.2 t, {name}", OnField(r.position) && Trailer.Locked, $"{pilot.Clock:0} s");
        }
    }
}
#endif
