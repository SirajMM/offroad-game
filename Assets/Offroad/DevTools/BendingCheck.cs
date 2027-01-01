#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "tyres-bend": <see cref="TruckController.BendingTyres"/> in the real game, beside the same tyres that do not: the setting, the same drive to the bit once they are off again, standing across a slope, being given back
    /// by a saved game, and a bend. Tipping is "bending-axles-weights". docs/plans/bending-tyres.md.
    /// </summary>
    internal static class BendingCheck
    {
        private static readonly Vector3 High = new Vector3(0f, 200f, 0f);
        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();
        private const float Logs = 2905f;

        private static DriveCheck _check;
        private static TruckController _truck;
        private static Rigidbody _body;
        private static GameObject _block;
        private static uint _bits;

        public static IEnumerator Run(DriveCheck check)
        {
            _check = check;
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            bool off = !_truck.BendingTyres && !_truck.GivingTyres;
            // As a player would choose it, in a made-up store, so that nobody's settings change.
            string keys = Options.Keys;
            Options.Keys = "BendingTest.";
            Options.Forget();
            bool usual = Options.Get(Option.BendingTyres) == 0;
            Options.Set(Option.BendingTyres, 1);
            TyreTrial trial = TyreTrial.Add(_truck.gameObject, _truck, Object.FindFirstObjectByType<TestTrack>().look);
            yield return null;
            yield return null;
            bool waits = !_truck.GivingTyres;
            Options.Set(Option.NewTyres, 1);
            bool both = _truck.BendingTyres && _truck.GivingTyres;
            Options.Set(Option.BendingTyres, 0);
            bool alone = !_truck.BendingTyres && _truck.GivingTyres;
            Options.Set(Option.NewTyres, 0);
            Object.DestroyImmediate(trial);
            Options.Forget();
            Options.Keys = keys;
            check.Report("the setting makes the tyres bend, only together with the new ones, and is off until somebody asks", off && usual && waits && both && alone && !_truck.BendingTyres && !_truck.GivingTyres, $"{off}, {usual}, {waits}, {both}, {alone}");

            Time.timeScale = 5f;
            _truck.SetLoad(Logs);
            foreach (bool solid in new[] { false, true })
            {
                string kind = solid ? "on solid axles" : "without axles";
                Choose(true, solid, false);
                yield return Winds();
                uint before = _bits;
                Choose(true, solid, true);
                yield return Winds();
                uint bent = _bits;
                Choose(true, solid, false);
                yield return Winds();
                check.Report($"{kind}: off again, the same drive gives the same bits as before; on, others", _bits == before && bent != before, $"{before:x8}, bending {bent:x8}, {_bits:x8}");
                yield return Across(solid, kind);
                yield return Bend(solid, kind);
            }
            // Today's wheels ask nobody whether tyres bend.
            Choose(false, false, false);
            yield return Winds();
            uint today = _bits;
            Choose(false, false, true);
            yield return Winds();
            check.Report("today's wheels do not bend, whatever is set", _bits == today, $"{today:x8}, {_bits:x8}");
            Choose(false, false, false);
            _truck.SetLoad(0f);
            Time.timeScale = 1f;
        }

        private static void Choose(bool giving, bool solid, bool bending)
        {
            _truck.BendingTyres = bending;
            _truck.SolidAxles = solid;
            _truck.GivingTyres = giving;
        }

        private static void Plate(Quaternion turned)
        {
            if (_block != null) { _block.SetActive(false); Object.Destroy(_block); }
            _block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _block.transform.SetPositionAndRotation(High, turned);
            _block.transform.localScale = new Vector3(120f, 1f, 120f);
            _block.AddComponent<SurfaceZone>().surface = new Surface(0.9f, 0.8f, 0.008f, 0f);
            Physics.SyncTransforms();
        }

        /// <summary>Eight seconds of curves over the gravel of the field, from the same place, and a checksum over every step.</summary>
        private static IEnumerator Winds()
        {
            _truck.MoveTo(new Vector3(-45f, 0.1f, -20f), 0f);
            _bits = 2166136261;
            void Mix(float value) { foreach (byte b in BitConverter.GetBytes(value)) _bits = (_bits ^ b) * 16777619; }
            for (int i = 0; i < 1000; i++)
            {
                _truck.SteerInput = i < 200 ? 0f : Mathf.Sin(i * 0.02f);
                _truck.Input = i < 200 ? new DriverInput { Handbrake = true } : new DriverInput { Drive = 0.8f };
                yield return Next;
                Mix(_body.position.x); Mix(_body.position.y); Mix(_body.position.z); Mix(_body.rotation.x); Mix(_body.rotation.z);
            }
        }

        private static IEnumerator Stand(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                _truck.SteerInput = 0f;
                _truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
                yield return Next;
            }
        }

        /// <summary>Across a slope of 20 degrees: how much further it leans, whether it stays there, and whether it does when a saved game gives it back.</summary>
        private static IEnumerator Across(bool solid, string kind)
        {
            const float slope = 20f;
            string line = "";
            var upper = new float[2];
            var lean = new float[2];
            float creeps = 0f, jumps = 0f;
            bool stands = true;
            for (int way = 0; way < 2; way++)
            {
                Choose(true, solid, way == 1);
                Quaternion turned = Quaternion.Euler(0f, 0f, -slope);
                Plate(turned);
                Vector3 at = High + turned * new Vector3(0f, 0.5f, 0f);
                _truck.Recover();
                _truck.Restore(at + Vector3.up * 1.5f, turned, Array.Empty<float>());
                string problem = _truck.SetDown(at, turned);
                Vector3 first = _body.position;
                yield return Stand(1f);
                float settled = (_body.position - first).magnitude;
                Vector3 then = _body.position;
                yield return Stand(5f);
                float crept = (_body.position - then).magnitude;
                for (int i = 0; i < 6; i += 2) upper[way] += _truck.WheelState(i).Load;
                lean[way] = Mathf.Asin(Mathf.Clamp(-_truck.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg - slope;
                // Given back as the saved game does it, in the middle of standing.
                float[] stretch = _truck.Wheels.SelectMany(w => new[] { w.Stretch.Long, w.Stretch.Lat, w.Stretch.Ground }).ToArray(), load = _truck.Wheels.Select(w => w.Load).ToArray();
                Vector3 place = _body.position;
                _truck.Restore(place, _body.rotation, _truck.Wheels.Select(w => w.Sink).ToArray());
                string refused = _truck.Hold(Vector3.zero, Vector3.zero, stretch, load, _body.mass, 0.05f);
                yield return Stand(1f);
                float back = (_body.position - place).magnitude;
                stands &= problem == null && refused == null;
                if (way == 1) (creeps, jumps) = (crept, Mathf.Max(settled, back));
                line += $"{(way == 0 ? "stiff" : "bending")}: {problem ?? "set down"}, leans {lean[way]:0.00} degrees more than the ground, upper wheels carry {upper[way] / 1000f:0.0} kN, moved {settled * 1000f:0.0} mm in the first second and {crept * 1000f:0.0} in five more, given back {refused ?? "it stays"}, {back * 1000f:0.0} mm; ";
            }
            _check.Report($"{kind}: across a slope of 20 degrees it stands on bending tyres, with less on the wheels above", stands && creeps < 0.005f && jumps < 0.02f && upper[1] < upper[0] && lean[1] > lean[0], line);
            Object.Destroy(_block);
            _block = null;
            yield return Next;
        }

        /// <summary>Round and round on a plate, 25 m from the middle.</summary>
        private static IEnumerator Bend(bool solid, string kind)
        {
            const float radius = 25f, speed = 7.5f;
            string line = "";
            var lean = new float[2];
            var steer = new float[2];
            for (int way = 0; way < 2; way++)
            {
                Choose(true, solid, way == 1);
                Plate(Quaternion.identity);
                _truck.MoveTo(High + new Vector3(-radius, 0.6f, 0f), 0f);
                yield return Stand(3f);
                float count = 0f, g = 0f, inner = 0f;
                for (int i = 0; i < 3500; i++)
                {
                    Vector3 p = _truck.transform.position - High;
                    float r = new Vector2(p.x, p.z).magnitude;
                    Vector3 round = new Vector3(p.z, 0f, -p.x) / r;
                    float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(_truck.transform.forward, Vector3.up), round, Vector3.up) * Mathf.Deg2Rad;
                    _truck.SteerInput = Mathf.Clamp(0.35f + off * 1.5f + (r - radius) * 0.15f, -1f, 1f);
                    _truck.Input = new DriverInput { Drive = Mathf.Clamp((speed - _truck.Speed) * 0.6f, -0.2f, 1f), Mode = GearMode.Auto };
                    yield return Next;
                    if (i < 2500) continue;
                    count++;
                    g += _truck.Speed * _truck.Speed / r / Mathx.Gravity;
                    lean[way] += Mathf.Asin(Mathf.Clamp(-_truck.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;
                    steer[way] += 0.5f * (_truck.WheelState(0).SteerAngle + _truck.WheelState(1).SteerAngle);
                    for (int a = 0; a < 6; a += 2) inner += _truck.WheelState(a + 1).Load;
                }
                (lean[way], steer[way]) = (lean[way] / count, steer[way] / count);
                line += $"{(way == 0 ? "stiff" : "bending")}: {g / count:0.00} g, leans {lean[way]:0.00} degrees, wheels turned {steer[way]:0.0}, inner wheels carry {inner / count / 1000f:0.0} kN; ";
            }
            _check.Report($"{kind}: round a bend at 27 km/h it is steered as before, and leans a little further", Mathf.Abs(steer[1] - steer[0]) < 1f && Mathf.Abs(lean[1]) > Mathf.Abs(lean[0]) && Mathf.Abs(lean[1] - lean[0]) < 1.5f, line);
            Object.Destroy(_block);
            _block = null;
            yield return Next;
        }
    }
}
#endif
