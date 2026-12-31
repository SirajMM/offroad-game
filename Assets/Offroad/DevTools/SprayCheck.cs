#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>What the wheels throw up on each kind of ground, <see cref="GroundSpray"/>: wheels spin on the spot, once as today and once by ground, with a picture of each.</summary>
    internal static class SprayCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            var effects = Object.FindFirstObjectByType<WheelEffects>();
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            check.Report("the spray is as it was: not by ground", effects.ByGround == null, "");
            var body = truck.GetComponent<Rigidbody>();
            Surface wet = land.Grounds.Of(Ground.WetEarth), sand = land.Grounds.Of(Ground.Sand), gravel = land.Grounds.Gravel, snow = land.Grounds.Snow;
            var kinds = new (string Name, Surface Ground, bool Dust, bool Clods)[] { ("gravel", gravel, true, true), ("wet earth", wet, false, true), ("sand", sand, true, true), ("snow", snow, true, true) };
            var spray = new GroundSpray(land.Grounds);
            foreach (var kind in kinds)
            {
                if (!Find(land, kind.Ground, out Vector3 place, out float yaw)) { check.Report($"there is {kind.Name} on a route", false, ""); continue; }
                var thrown = new (int Clods, int Puffs)[2];
                for (int way = 0; way < 2; way++)
                {
                    effects.ByGround = way == 1 ? spray : null;
                    truck.MoveTo(place + Vector3.up * 0.2f, yaw);
                    truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
                    yield return new WaitForSeconds(2.5f);
                    (int clods, int puffs) = (effects.Clods, effects.Puffs);
                    // Held in place, so that the wheels spin and nothing drives away.
                    body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
                    truck.Input = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
                    yield return new WaitForSeconds(3f);
                    thrown[way] = (effects.Clods - clods, effects.Puffs - puffs);
                    Look(folder, $"spray-{kind.Name.Replace(' ', '-')}-{way}", truck.transform);
                    body.constraints = RigidbodyConstraints.None;
                }
                check.Report($"spray on {kind.Name}", (thrown[1].Puffs > 0) == kind.Dust && (thrown[1].Clods > 0) == kind.Clods, $"clods {thrown[0].Clods} today, {thrown[1].Clods} by ground; dust {thrown[0].Puffs}, {thrown[1].Puffs}");
            }
            effects.ByGround = null;
            truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
        }

        private static bool Find(Land land, Surface ground, out Vector3 place, out float yaw)
        {
            foreach (Route route in land.Routes)
                for (float along = 20f; along < route.Length - 20f; along += 5f)
                {
                    route.Sample(along, out float x, out float y, out float z, out float dx, out float dz);
                    Surface here = land.SurfaceAt(x, z);
                    if (here.Grip != ground.Grip || here.SinkDepth != ground.SinkDepth || here.RollingResistance != ground.RollingResistance) continue;
                    place = new Vector3(x, y, z);
                    yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    if (Vector3.Distance(place, Vector3.zero) > 30f) return true;
                }
            (place, yaw) = (Vector3.zero, 0f);
            return false;
        }

        private static void Look(string folder, string name, Transform truck)
        {
            Camera game = Camera.main;
            if (game == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.CopyFrom(game);
            var target = new RenderTexture(1200, 540, 24);
            var copy = new Texture2D(1200, 540, TextureFormat.RGB24, false);
            eye.targetTexture = target;
            Vector3 at = truck.position - truck.forward * 8f + truck.right * 5f + Vector3.up * 2.4f;
            eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(truck.position - truck.forward * 2f + Vector3.up * 0.6f - at));
            eye.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, 1200, 540), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), copy.EncodeToPNG());
            Object.Destroy(eye.gameObject);
            Object.Destroy(copy);
            target.Release();
        }
    }
}
#endif
