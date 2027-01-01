#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "moving-save": what becomes of a save that was made while the truck drove, as when a phone rings. It has no stretch of the tyres, and the springs were not in balance. How many of those are set down
    /// anew, and how far that moves the truck. Puts the truck back as GameSave does, without its files.
    /// </summary>
    internal static class MovingSaveCheck
    {
        private const float StartStill = 0.05f; // g, as in GameSave
        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        private struct MadeSave
        {
            public Vector3 At;
            public Quaternion Turn;
            public float[] Sink, Stretch, Load;
            public float Speed;
        }

        public static IEnumerator Run(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            var body = truck.GetComponent<Rigidbody>();
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            truck.GetComponent<TruckSetup>().SetLogs(0);
            Time.timeScale = 8f;
            foreach (int way in new[] { 0, 1, 3 })
            {
                truck.PairedAxles = way == 3;
                truck.SolidAxles = way == 3;
                truck.GivingTyres = way > 0;
                string name = way == 0 ? "today's wheels" : way == 1 ? "giving tyres" : "rear pair";
                foreach (Route route in land.Routes)
                {
                    var saves = new List<MadeSave>();
                    yield return Drive(truck, body, land, route, saves);
                    // Then it stops where it is, and is saved once more.
                    for (int i = 0; i < 600; i++) { truck.Input = new DriverInput { Drive = -1f * Mathf.Clamp01(truck.Speed), Handbrake = true }; yield return Next; }
                    bool stopped = body.linearVelocity.magnitude < 0.05f;
                    MadeSave last = Keep(truck, body, stopped);
                    truck.Restore(last.At, last.Turn, last.Sink);
                    string stands = truck.Hold(Vector3.zero, Vector3.zero, last.Stretch, last.Load, body.mass, StartStill);
                    check.Report($"{route.Name}, {name}: saved while it stands, it stands as it did", stopped && stands == null, stands ?? "");

                    int anew = 0, away = 0, tries = 0, worse = 0;
                    float apart = 0f, most = 0f, turned = 0f, hardest = 0f;
                    string why = "";
                    foreach (MadeSave s in saves)
                    {
                        truck.Restore(s.At, s.Turn, s.Sink);
                        string problem = truck.Hold(Vector3.zero, Vector3.zero, s.Stretch, s.Load, body.mass, StartStill);
                        if (problem == null) continue;
                        anew++;
                        int g = problem.IndexOf(" g", StringComparison.Ordinal);
                        if (problem.StartsWith("it would start with ") && g > 0) hardest = Mathf.Max(hardest, float.Parse(problem.Substring(20, g - 20), System.Globalization.CultureInfo.InvariantCulture));
                        Vector3 slowly = default;
                        string before = null;
                        if (way > 0)
                        {
                            truck.SettlesAsBefore = true;
                            before = truck.SetDown(s.At, s.Turn);
                            slowly = body.position;
                            truck.SettlesAsBefore = false;
                            truck.Restore(s.At, s.Turn, s.Sink);
                        }
                        problem = truck.SetDown(s.At, s.Turn);
                        tries = Mathf.Max(tries, truck.Tries);
                        if (way > 0 && problem != null && before == null) worse++;
                        if (way > 0 && problem == null && before == null) apart = Mathf.Max(apart, (body.position - slowly).magnitude);
                        if (problem != null) { away++; why = problem; continue; }
                        most = Mathf.Max(most, (body.position - s.At).magnitude);
                        turned = Mathf.Max(turned, Quaternion.Angle(body.rotation, s.Turn));
                    }
                    // A car's length is where a player would see it: GameSave then tries 4 m further.
                    check.Report($"{route.Name}, {name}: saved while it drives, it is found close to where it was", saves.Count > 5 && away == 0 && most < 0.5f,
                        $"{saves.Count} saves, {anew} set down anew, unrest at most {hardest:0.00} g, moved at most {most * 100f:0.0} cm and {turned:0.0} degrees; {away} could not stand there{(why != "" ? ", " + why : "")}");
                    // Both limits are judgement: 25 tries and 0.44 mm were seen.
                    if (way > 0) check.Report($"{route.Name}, {name}: it is set down in few tries, where small steps set it down", anew > 0 && worse == 0 && tries <= 40 && apart < 0.005f,
                        $"at most {tries} tries, {apart * 1000f:0.00} mm apart, {worse} refused only now");
                }
            }
            truck.PairedAxles = truck.SolidAxles = truck.GivingTyres = false;
            Time.timeScale = 1f;
        }

        private static MadeSave Keep(TruckController truck, Rigidbody body, bool stands)
        {
            int n = truck.Wheels.Count;
            var s = new MadeSave { At = body.position, Turn = body.rotation, Sink = new float[n], Stretch = new float[stands ? n * 3 : 0], Load = new float[stands ? n : 0], Speed = truck.Speed };
            for (int i = 0; i < n; i++)
            {
                s.Sink[i] = truck.Wheels[i].Sink;
                if (!stands) continue;
                (s.Stretch[i * 3], s.Stretch[i * 3 + 1], s.Stretch[i * 3 + 2]) = truck.Wheels[i].Stretch;
                s.Load[i] = truck.Wheels[i].Load;
            }
            return s;
        }

        private static IEnumerator Drive(TruckController truck, Rigidbody body, Land land, Route route, List<MadeSave> saves)
        {
            Vector3 At(float a) { route.Sample(a, out float x, out _, out float z, out _, out _); return new Vector3(x, land.Height(x, z), z); }
            Vector3 start = At(8f), on = At(10f);
            truck.MoveTo(start, Mathf.Atan2(on.x - start.x, on.z - start.z) * Mathf.Rad2Deg);
            for (int i = 0; i < 300; i++) { truck.Input = new DriverInput { Handbrake = true }; yield return Next; }
            float along = 8f;
            for (int step = 0; step < 9000 && along < route.Length - 14f; step++)
            {
                float nearest = float.MaxValue, best = along;
                for (float a = along - 2f; a < along + 6f; a += 0.5f)
                {
                    float d = Vector3.ProjectOnPlane(At(a) - body.position, Vector3.up).sqrMagnitude;
                    if (d < nearest) (nearest, best) = (d, a);
                }
                along = Mathf.Max(along, best);
                Vector3 to = truck.transform.InverseTransformPoint(At(along + 6f + truck.Speed * 0.7f));
                float wanted = Mathf.Atan(2f * 4.65f * to.x / (to.x * to.x + (to.z + 1.95f) * (to.z + 1.95f))) * Mathf.Rad2Deg, gap = Mathf.Lerp(4f, 2f, Mathf.Abs(wanted) / 25f) - truck.Speed;
                truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
                truck.Input = new DriverInput { Drive = Mathf.Clamp(gap * 0.9f, -0.6f, 1f), AllWheelDrive = true, DiffLock = gap > 1.5f, Mode = gap > 1.5f ? GearMode.Low : GearMode.Auto };
                yield return Next;
                if (step % 200 == 199 && truck.Speed > 0.3f) saves.Add(Keep(truck, body, false));
            }
            truck.SteerInput = 0f;
        }
    }
}
#endif
