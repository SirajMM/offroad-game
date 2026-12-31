#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// The look of water, on trial: a truck drives through a brook. Whether what is seen is where the physics have it, and whether the drive is the same to
    /// the bit without the picture. No game uses it.
    /// </summary>
    internal static class FordCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var drives = new List<FordDriver>();
            for (int n = 0; n < 2; n++)
            {
                FordDriver driver = null;
                WaterPicture picture = null;
                Waters water = null;
                Land land = null;
                Brook brook = null;
                bool seen = n == 0;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    Time.timeScale = 1f;
                    var truck = Object.FindFirstObjectByType<TruckController>();
                    Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    var track = Object.FindFirstObjectByType<TestTrack>();
                    foreach (MonoBehaviour part in track.GetComponents<MonoBehaviour>()) if (part != track) part.enabled = false;
                    foreach (Transform child in track.transform) if (child != truck.transform && child.GetComponentInChildren<ReflectionProbe>() == null) child.gameObject.SetActive(false);
                    foreach (MudField mud in Object.FindObjectsByType<MudField>(FindObjectsSortMode.None)) mud.gameObject.SetActive(false); // they do not hang under the track
                    land = Land.CreateFord(track.grounds.Copy(), out brook);
                    var root = new GameObject("Ford").transform;
                    LandMesh.Build(root, land, new Rect(-9000f, -9000f, 1f, 1f), track.look.land);
                    Scenery.Forest(root, land, track.look, new Vector2[0]);
                    foreach (WinchAnchor tree in root.GetComponentsInChildren<WinchAnchor>()) if (tree.transform.position.y < brook.Level + 0.35f) tree.gameObject.SetActive(false); // none in the water
                    var wet = truck.gameObject.AddComponent<TruckInWater>();
                    wet.parts = Wading.Parts(track.vehicle.Copy());
                    wet.intake = new Vector3(0.6f, 0.7f, 2.6f);
                    water = new GameObject("Brook").AddComponent<Waters>();
                    water.area = new Rect(brook.X - 36f, land.MinZ, 72f, land.MaxZ - land.MinZ);
                    water.level = brook.Level;
                    water.current = new Vector3(0f, 0f, 0.8f);
                    if (seen) picture = WaterPicture.Show(water, wet, (x, z) => land.Height(x, z), Shader.Find("Offroad/Water"), track.look.dust);
                    driver = truck.gameObject.AddComponent<FordDriver>();
                    driver.Way = land.Routes[0];
                }
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                drives.Add(driver);
                if (!seen) { Time.timeScale = 5f; while (!driver.Done) yield return null; break; }

                // Where it is seen and where it is.
                float off = 0f, ground = 0f, deepest = 0f;
                int points = 0;
                Mesh surface = picture.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] at = surface.vertices;
                Color[] colors = surface.colors;
                yield return new WaitForFixedUpdate();
                for (int i = 0; i < at.Length; i += 7)
                {
                    off = Mathf.Max(off, Mathf.Abs(at[i].y - water.level));
                    if (!Physics.Raycast(at[i] + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 100f, ~(1 << 2), QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<SurfaceZone>()?.land != land) continue;
                    points++;
                    ground = Mathf.Max(ground, Mathf.Abs(hit.point.y + colors[i].r * 2f - water.level));
                }
                for (float a = 0f; a < land.Routes[0].Length; a += 0.5f) { land.Routes[0].Sample(a, out float x, out _, out float z, out _, out _); deepest = Mathf.Max(deepest, water.level - land.Height(x, z)); }
                check.Report("the water is seen at the height the physics use", off < 1e-4f && points > 200, $"{at.Length} points, {surface.triangles.Length / 3} triangles");
                check.Report("and as deep as the ground below it is", ground < 0.12f, $"at most {ground * 100f:0} cm off at {points} places; the ford is {deepest:0.00} m deep");

                float standing = 0f, moving = 0f;
                string cost = "";
                Transform t = driver.transform;
                int shot = 0;
                // What the waves cost since the last time this was asked.
                void Cost(string when)
                {
                    float us = 1e6f / System.Diagnostics.Stopwatch.Frequency;
                    cost += $"{when}: pushing {picture.Pushing * us / Mathf.Max(1, picture.Waved):0} us, waves {picture.Waving * us / Mathf.Max(1, picture.Waved):0} us in {picture.Waved} steps, picture {picture.Sending * us / Mathf.Max(1, picture.Sent):0} us, sent {picture.Sent} times; ";
                    (picture.Pushing, picture.Waving, picture.Sending, picture.Waved, picture.Sent) = (0, 0, 0, 0, 0);
                }
                bool left = false;
                Cost("");
                cost = "";
                while (!driver.Done)
                {
                    yield return null;
                    float high = 0f;
                    Ripples waves = picture.Ripples; // the square is centred on the truck; under it the water has to make room, so only what runs away from it counts
                    for (int i = 0; i < waves.Height.Length; i++)
                    {
                        float dx = (i % Ripples.Size - Ripples.Size / 2) * Ripples.Cell, dz = (i / Ripples.Size - Ripples.Size / 2) * Ripples.Cell;
                        if (dx * dx + dz * dz > 36f) high = Mathf.Max(high, Mathf.Abs(waves.Height[i]));
                    }
                    if (!left && driver.Step >= 300) { left = true; Cost("standing on the bank"); }
                    if (driver.Step < 300) standing = Mathf.Max(standing, high); else moving = Mathf.Max(moving, high);
                    float x = t.position.x - brook.X;
                    Vector3 p = t.position;
                    if (shot == 0 && x > -21f) { shot++; check.TakePicture("water-1-before", new Vector3(brook.X + 9f, water.level + 2.6f, -12f), new Vector3(brook.X - 10f, water.level, 2f)); }
                    if (shot == 1 && x > -8f) { shot++; check.TakePicture("water-2-in", p + new Vector3(8f, 2.4f, -7.5f), p + new Vector3(1.5f, 0f, 0f)); }
                    if (shot == 2 && x > 0f) { shot++; check.TakePicture("water-3-deep", p + new Vector3(-4f, 5.2f, -12f), p); check.TakePicture("water-4-low", p + new Vector3(9f, 1.6f, 5f), p); }
                    if (shot == 3 && x > 8f) { shot++; check.TakePicture("water-5-wake", p + new Vector3(3f, 8f, -13f), p + new Vector3(-6f, -1f, 2f)); }
                }
                Cost("driving through");
                Time.timeScale = 5f;
                for (float until = Time.time + 60f; Time.time < until;) yield return null;
                Cost("the minute after");
                for (float until = Time.time + 20f; Time.time < until;) yield return null;
                Cost("and then");
                Time.timeScale = 1f;
                check.Report("before the truck comes the water is calm, then it is not", standing < 0.001f && moving > 0.01f && moving < 0.2f, $"{standing * 1000f:0.0} mm, then up to {moving * 100f:0} cm, 6 m and more from the middle of the truck");
                check.Report("spray flies", picture.Thrown > 100, $"{picture.Thrown} drops");
                check.Report("what the waves cost is known, 25 steps a second", cost != "", cost + "on this computer");
            }
            FordDriver one = drives[0], other = drives[1];
            int same = 0;
            for (int i = 0; i < Mathf.Min(one.Track.Count, other.Track.Count) && one.Track[i].Equals(other.Track[i]); i++) same++;
            check.Report("the truck gets through the brook", one.Arrived && one.Lift > 3000f, $"{one.Track.Count / 100f:0} s, the water lifts up to {one.Lift / 9.81f:0} kg");
            check.Report("without the picture the drive is the same to the bit", same == one.Track.Count && one.Track.Count == other.Track.Count, $"{same} of {one.Track.Count} and {other.Track.Count} steps");
        }
    }

    /// <summary>Through the ford by the number of the physics step, never by time or pictures.</summary>
    [DefaultExecutionOrder(-200)]
    internal class FordDriver : MonoBehaviour
    {
        public Route Way;
        public readonly List<Vector3> Track = new List<Vector3>();
        public bool Done { get; private set; }
        public bool Arrived { get; private set; }
        public float Lift { get; private set; }
        public int Step { get; private set; }

        private TruckController _truck;
        private TruckInWater _wet;
        private Rigidbody _body;
        private float _along = 8f;

        private void FixedUpdate()
        {
            if (Done) return;
            if (Step++ == 0)
            {
                _truck = GetComponent<TruckController>();
                _wet = GetComponent<TruckInWater>();
                _body = GetComponent<Rigidbody>();
                Way.Sample(_along, out float x, out float y, out float z, out float dx, out float dz);
                _truck.MoveTo(new Vector3(x, y + 0.9f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                transform.position = new Vector3(x, y + 0.9f, z);
                Physics.SyncTransforms();
            }
            if (Step <= 300) { _truck.SteerInput = 0f; _truck.Input = new DriverInput { Handbrake = true }; return; }
            Track.Add(_body.position);
            Lift = Mathf.Max(Lift, _wet.Lift);
            Arrived = _along >= Way.Length - 14f;
            if (Arrived || Step > 6000) { Done = true; return; }
            Vector3 p = _body.position;
            Quaternion turn = _body.rotation;
            float nearest = float.MaxValue, best = _along;
            for (float a = _along - 3f; a < _along + 6f; a += 0.5f)
            {
                Way.Sample(a, out float x, out _, out float z, out _, out _);
                float d = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                if (d < nearest) { nearest = d; best = a; }
            }
            _along = Mathf.Max(_along, best);
            Way.Sample(Mathf.Min(_along + 8f, Way.Length), out float tx, out _, out float tz, out _, out _);
            Vector3 rear = p + turn * new Vector3(0f, 0f, -1.95f), aim = Quaternion.Inverse(turn) * new Vector3(tx - rear.x, 0f, tz - rear.z);
            float wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(Mathf.Atan2(aim.x, aim.z)) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            _truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
            _truck.Input = new DriverInput { Drive = Mathf.Clamp((4.5f - _truck.Speed) * 0.8f, -0.5f, 1f), AllWheelDrive = true };
        }
    }
}
#endif
