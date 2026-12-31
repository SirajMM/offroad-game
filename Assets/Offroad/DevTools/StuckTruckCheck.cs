#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Offroad
{
    /// <summary>
    /// Step R3 of the plan for recovery, on trial: the truck to pull out. docs/plans/stuck-truck.md. It stands where it was put, is told of and shown on the map, comes out with the winch of the
    /// game, and on the large map keeps its ground while nobody is near.
    /// </summary>
    internal static class StuckTruckCheck
    {
        private static DriveCheck _check;
        private static TruckController _truck;
        private static Winch _winch;
        private static Rigidbody _body;
        private static StuckTruck _stuck;
        private static RouteGuide _guide;
        private static readonly List<string> Said = new List<string>();
        private static float _speed;

        private static Rigidbody Other => _stuck.Truck.GetComponent<Rigidbody>();

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            _check = check;
            Object.DontDestroyOnLoad(check.gameObject);
            _speed = 5f;
            Time.timeScale = _speed;
            Find();
            _check.Report("with the trial off there is none", !_stuck.There && _stuck.Truck == null && WinchAnchor.Moving.Count == 0 && Object.FindObjectsByType<TruckController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1, "");
            yield return Usual(folder);
            yield return OnAndOff();
            Options.Set(Option.LargeMap, 1);
            yield return Again();
            yield return Large(folder);
            Options.Set(Option.Rescue, 0);
            Options.Set(Option.LargeMap, 0);
            yield return Again();
            Time.timeScale = 1f;
        }

        private static void Find()
        {
            _guide = Object.FindFirstObjectByType<RouteGuide>();
            _truck = _guide.truck; // not the first one that is found: there can be two
            _winch = _truck.GetComponent<Winch>();
            _body = _truck.GetComponent<Rigidbody>();
            _stuck = Object.FindFirstObjectByType<StuckTruck>();
            Said.Clear();
            _stuck.Tell += word => Said.Add(word);
        }

        private static IEnumerator Again()
        {
            Time.timeScale = 0f;
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            while (!WarmUp.Done) yield return null;
            Find();
            Time.timeScale = _speed;
        }

        private static IEnumerator Usual(string folder)
        {
            Truck(_guide.land, 60f, 0f);
            yield return Drive(0f, 2f);
            long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            var clock = Stopwatch.StartNew();
            Options.Set(Option.Rescue, 1);
            double took = clock.Elapsed.TotalMilliseconds;
            memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - memory;
            yield return null;
            yield return Stands("on the usual map");
            Debug.Log($"DRIVECHECK stuck truck: put there in {took:0} ms, {memory / 1048576f:0.0} MB more");

            // The player comes along the road and is told.
            _check.Report("nobody is told of it from far away", Said.Count == 0, string.Join(" / ", Said));
            Truck(_guide.land, 182f, 0f);
            yield return Drive(0f, 4f);
            var map = Object.FindFirstObjectByType<RouteMap>();
            _check.Report("who comes near is told of it, once", map.stuck == _stuck && Said.Count == 1 && Said[0] == Texts.StuckFound, string.Join(" / ", Said));
            Seen(folder, "stuck-1-found", 40f);

            // Out with the winch as the player has it.
            _winch.Search();
            WinchAnchor hook = null;
            foreach (WinchAnchor a in _winch.InReach) if (a.carrier == Other) { hook = a; break; }
            bool hooked = hook != null && _winch.Hook(hook);
            Vector3 stood = _body.position, was = Other.position;
            float most = 0f, length = _winch.Length;
            float fastest = 0f; // it comes down a slope: twice as fast as the empty drum turns would be running away
            for (int i = 0; i < 4000 && !_stuck.Free && _winch.Hooked && Vector3.Distance(_winch.PullPoint, _winch.HookPoint) > 2.5f; i++)
            {
                yield return Drive(1f, 0.01f);
                most = Mathf.Max(most, _winch.Tension);
                fastest = Mathf.Max(fastest, Other.linearVelocity.magnitude);
            }
            _winch.DrawCable();
            Seen(folder, "stuck-2-pulled", 40f);
            bool early = _stuck.Free;
            _winch.Unhook();
            was = Other.position - was;
            Vector3 left = Other.position;
            yield return Drive(0f, 5f);
            Place p = _guide.land.At(Other.position.x, Other.position.z);
            _check.Report("the winch of the game pulls it onto the road, where it stands with its brake on", hooked && was.magnitude > 5f && fastest < 2.4f && most < 60000f /* against the hut it was 74 kN */ && Vector3.Distance(left, Other.position) < 0.05f && Vector3.Distance(stood, _body.position) < 0.3f && Upright,
                $"{length:0.0} m of cable, up to {most / 1000f:0} kN; it came {was.magnitude:0.0} m with at most {fastest:0.0} m/s, stands {p.Offset:0.0} m from the middle of road {p.Route}, let go it moved {Vector3.Distance(left, Other.position) * 100f:0.0} cm; the own truck {Vector3.Distance(stood, _body.position) * 100f:0.0} cm");
            _check.Report("then it counts as free, not before, and the player is told", !early && _stuck.Free && Said.Count == 2 && Said[1] == Texts.StuckFree, string.Join(" / ", Said));
            Seen(folder, "stuck-3-free", 40f);
        }

        private static IEnumerator OnAndOff()
        {
            Options.Set(Option.Rescue, 0);
            yield return null;
            bool gone = !_stuck.There && WinchAnchor.Moving.Count == 0;
            Truck(_guide.land, 208f, 5.5f);
            yield return Drive(0f, 2f);
            Options.Set(Option.Rescue, 1);
            yield return Drive(0f, 3f);
            bool waits = !_stuck.There;
            Truck(_guide.land, 60f, 0f);
            yield return Drive(0f, 4f);
            (Vector3 at, _) = StuckTruck.Place(_guide.land);
            float off = _stuck.There ? Flat(Other.position - at) : -1f;
            _check.Report("switched off it is gone; on again it is back in its place, and waits while somebody stands there", gone && waits && _stuck.There && off < 0.5f && !_stuck.Free && WinchAnchor.Moving.Count == 3, $"gone {gone}, waits {waits}, {off:0.00} m from its place");

            // Off and on again while it sleeps, and then at once while it is awake: its springs carry it from the first step on, both times.
            var slept = new bool[2];
            var first = new float[2];
            var most = new float[2];
            for (int k = 0; k < 2; k++)
            {
                slept[k] = _stuck.Alone.Asleep;
                Options.Set(Option.Rescue, 0);
                yield return Drive(0f, 0.1f);
                Options.Set(Option.Rescue, 1);
                for (int i = 0; i < 100; i++)
                {
                    yield return Drive(0f, 0.01f);
                    float now = Mathf.Abs(Other.linearVelocity.y);
                    if (i == 0) first[k] = now;
                    most[k] = Mathf.Max(most[k], now);
                }
            }
            _check.Report("switched off and on while it sleeps, it comes down on its springs as when it was awake", slept[0] && !slept[1] && _stuck.There && first[0] < 0.03f /* a step without springs gives 0.098 */ && Mathf.Abs(first[0] - first[1]) < 0.002f && Mathf.Abs(most[0] - most[1]) < 0.002f,
                $"slept {slept[0]}, then {slept[1]}; after the first step {first[0]:0.0000} and {first[1]:0.0000} m/s up or down, at most {most[0]:0.0000} and {most[1]:0.0000}");
        }

        private static IEnumerator Large(string folder)
        {
            WorldStream stream = _guide.stream;
            for (int i = 0; i < 600 && !stream.Whole; i++) yield return null;
            yield return Stands("on the large map");
            _check.Report("ground is kept for it there", stream.Holds == 1, $"{stream.Holds} held, {stream.Pieces} squares");
            Truck(_guide.land, 182f, 0f);
            yield return Drive(0f, 3f);
            Seen(folder, "stuck-4-large", 40f);

            // Rolling when the player goes a kilometre away at once: it neither falls nor is lost.
            Vector3 was = Other.position;
            Other.linearVelocity = _stuck.Truck.transform.forward * -6f;
            yield return Drive(0f, 0.05f);
            Route road = _guide.land.Routes[_guide.land.Routes.Length - 1];
            road.Sample(road.Length * 0.5f, out float x, out _, out float z, out float dx, out float dz);
            _guide.Ground(new Vector3(x, 0f, z));
            _truck.SetDown(new Vector3(x, _guide.land.Height(x, z), z), Quaternion.LookRotation(new Vector3(dx, 0f, dz)));
            float lowest = float.MaxValue;
            for (int i = 0; i < 30; i++)
            {
                yield return Drive(0f, 1f);
                lowest = Mathf.Min(lowest, Above);
            }
            float away = Vector3.Distance(_body.position, Other.position);
            Vector3 rests = Other.position;
            yield return Drive(0f, 10f);
            _check.Report("left rolling, with the player gone at once, it stays on the ground and sleeps", away > 500f && lowest > 0.5f && Upright && _stuck.Alone.Asleep && Vector3.Distance(rests, Other.position) < 0.001f,
                $"player {away:0} m away; it rolled {Vector3.Distance(was, Other.position):0.0} m, at least {lowest:0.00} m above the land, asleep {_stuck.Alone.Asleep}");
            Truck(_guide.land, 182f, 0f);
            yield return Drive(0f, 3f);
            _check.Report("and is awake where it was when the player is back", !_stuck.Alone.Asleep && Flat(Other.position - rests) < 0.02f && Upright, $"{Flat(Other.position - rests) * 1000f:0.0} mm");
        }

        /// <summary>In its place for a minute, and nothing in its way.</summary>
        private static IEnumerator Stands(string where)
        {
            (Vector3 at, _) = StuckTruck.Place(_guide.land);
            yield return Drive(0f, 2f);
            Vector3 first = Other.position;
            Quaternion turn = Other.rotation;
            string touches = "";
            foreach (BoxCollider box in _stuck.Truck.GetComponents<BoxCollider>())
            foreach (Collider other in Physics.OverlapBox(box.transform.TransformPoint(box.center), box.size * 0.5f, box.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (other.attachedRigidbody != Other) touches += $" {other.name}";
            float near = float.MaxValue;
            foreach (WinchAnchor tree in WinchAnchor.All) near = Mathf.Min(near, Flat(tree.transform.position - first));
            yield return Drive(0f, 60f);
            _check.Report($"it stands in its place, {where}, and touches nothing", Flat(first - at) < 0.5f && Vector3.Distance(first, Other.position) < 0.02f && Quaternion.Angle(turn, Other.rotation) < 0.2f && touches == "" && Upright && !_stuck.Free,
                $"{first:0.0}, {Flat(first - at):0.00} m from its place, {Vector3.Distance(first, Other.position) * 1000f:0.0} mm in a minute, leans {Vector3.Angle(Vector3.up, _stuck.Truck.transform.up):0.0} degrees, touches{(touches == "" ? " nothing" : touches)}, next tree, rock or post {near:0.0} m from its middle");
        }

        private static bool Upright => _stuck.Truck.transform.up.y > 0.9f;
        private static float Above => Other.position.y - _guide.land.Height(Other.position.x, Other.position.z);
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>The player's truck onto the Forest Track, looking the way it goes.</summary>
        private static void Truck(Land land, float along, float beside)
        {
            Route road = System.Array.Find(land.Routes, r => r.Id == "forest-track");
            road.Sample(along, out float x, out _, out float z, out float dx, out float dz);
            (x, z) = (x + dz * beside, z - dx * beside);
            var at = new Vector3(x, land.Height(x, z), z);
            _winch.Unhook();
            _guide.Ground(at);
            Quaternion heading = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
            _truck.Restore(at + Vector3.up * 1.5f, heading, new float[0]);
            string problem = _truck.SetDown(at, heading);
            if (problem != null) Debug.Log("DRIVECHECK stuck truck: the own truck does not stand well: " + problem);
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        private static IEnumerator Drive(float reel, float seconds)
        {
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = _winch.Assist(new DriverInput { Handbrake = !_winch.Hooked });
                yield return Next;
            }
        }

        private static void Seen(string folder, string name, float yaw)
        {
            Transform eye = Camera.main.transform;
            Vector3 what = Vector3.Lerp(Other.position, _body.position, 0.35f);
            eye.position = what + Quaternion.Euler(0f, _truck.transform.eulerAngles.y + yaw, 0f) * Vector3.forward * -18f + Vector3.up * 7f;
            eye.LookAt(what + Vector3.up * 0.8f);
            QualityCheck.Look(folder, name);
        }
    }
}
#endif
