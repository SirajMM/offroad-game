#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// How exact physics stays far from the middle of the map (A17): the same ground and the same drive at several distances, compared with
    /// the one in the middle. Places are kept in 32 bits, so the smallest step between two places grows with the distance.
    /// </summary>
    internal static class FarCheck
    {
        private static TruckController _truck;
        private static Rigidbody _body;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            (List<Vector3> drive, float still, float creep) middle = default;
            foreach (float far in new[] { 0f, 1024f, 2048f, 4096f, 8192f, 16384f, 65536f })
            {
                var results = new List<Vector3>();
                float shake = 0f, creep = 0f;
                yield return Drive(new Vector3(far, 400f, far), results, (s, c) => (shake, creep) = (s, c));
                float step = Mathf.Pow(2f, Mathf.Floor(Mathf.Log(Mathf.Max(far, 1f), 2f)) - 23f) * 1000f;
                if (far == 0f) { middle = (results, shake, creep); check.Report("in the middle it stands still", shake < 0.02f && creep < 0.002f, $"shakes with {shake * 1000f:0.00} mm/s, creeps {creep * 1000f:0.000} mm in 5 s"); continue; }
                float apart = 0f, up = 0f;
                for (int i = 0; i < Mathf.Min(results.Count, middle.drive.Count); i++)
                {
                    apart = Mathf.Max(apart, Vector3.Distance(results[i], middle.drive[i]));
                    up = Mathf.Max(up, Mathf.Abs(results[i].y - middle.drive[i].y));
                }
                float went = middle.drive[middle.drive.Count - 1].z;
                // Only what the trial of 2 by 2 km needs is a condition; the rest is there to know where it ends.
                bool needed = far <= 1024f, good = apart < went * 0.005f && up < 0.02f && shake < 0.03f && creep < 0.003f;
                check.Report($"{far / 1000f:0.0} km out, both ways, it drives {(good ? "the same" : "differently")}", good || !needed, $"places {step:0.000} mm apart; after {went:0} m over bumps at most {apart * 1000f:0.0} mm away, {up * 1000f:0.0} mm in height; standing it shakes with {shake * 1000f:0.00} mm/s, creeps {creep * 1000f:0.000} mm in 5 s");
            }
        }

        private static IEnumerator Drive(Vector3 at, List<Vector3> track, System.Action<float, float> stands)
        {
            // A plate with a row of beams, high above the map so that nothing else is near.
            var root = new GameObject("Plate").transform;
            root.position = at;
            root.gameObject.AddComponent<SurfaceZone>().surface = _truck.defaultSurface;
            void Box(Vector3 place, Vector3 size)
            {
                var box = new GameObject("Part").AddComponent<BoxCollider>();
                box.transform.SetParent(root, false);
                box.transform.localPosition = place;
                box.size = size;
            }
            Box(new Vector3(0f, -0.5f, 80f), new Vector3(80f, 1f, 240f));
            for (int i = 0; i < 12; i++) Box(new Vector3(i % 3 - 1f, 0.04f, 14f + i * 7f), new Vector3(3f, 0.14f, 0.5f));
            _truck.MoveTo(at + new Vector3(0f, 0.9f, 0f), 0f);
            var step = new WaitForFixedUpdate();
            for (int i = 0; i < 600; i++) { _truck.SteerInput = 0f; _truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            Vector3 stood = _body.position;
            float shake = 0f;
            for (int i = 0; i < 500; i++) { _truck.Input = new DriverInput { Handbrake = true }; yield return step; shake = Mathf.Max(shake, _body.linearVelocity.magnitude); }
            stands(shake, Vector3.Distance(stood, _body.position));
            for (int i = 0; i < 1500; i++)
            {
                _truck.SteerInput = Mathf.Sin(i * 0.008f) * 0.15f;
                _truck.Input = new DriverInput { Drive = i < 1100 ? 0.8f : -0.7f, AllWheelDrive = true };
                yield return step;
                track.Add(_body.position - at);
            }
            Object.Destroy(root.gameObject);
            yield return null;
        }
    }
}
#endif
