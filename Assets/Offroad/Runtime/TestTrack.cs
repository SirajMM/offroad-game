using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Builds the proving ground, its scenery and the 6x6 truck when the scene starts.</summary>
    public class TestTrack : MonoBehaviour
    {
        private static readonly Rect Flat = new Rect(-80f, -50f, 160f, 260f); // x and z

        public TrackLook look;
        private Land _land;

        private void Awake()
        {
            try
            {
                Time.fixedDeltaTime = 0.01f;
                Application.targetFrameRate = 60;
                QualitySettings.lodBias = Application.isMobilePlatform ? 1f : 2f;
                _land = Land.Create();
                string problem = TrackLook.Problem(look, _land.Routes.Length);
                if (problem == null) Build();
                else StartError.Show(problem, gameObject.scene);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                StartError.Show(error.GetType().Name + ": " + error.Message, gameObject.scene);
            }
        }

        /// <summary>Virtual so that a test can let it fail.</summary>
        protected virtual void Build()
        {
            BuildGround();
            LandMesh.Build(transform, _land, Flat, look.land);
            for (int i = 0; i < _land.Routes.Length; i++) DressRoute(i);
            var jobs = new Jobs(_land);
            foreach (Stop stop in jobs.Stops) BuildStop(stop);
            // Single trees beside the mud, for the winch.
            Scenery.Forest(transform, _land, look, new[]
            {
                new Vector2(9.5f, 12f), new Vector2(-10f, 22f), new Vector2(9.8f, 36f), new Vector2(-9.6f, 49f), new Vector2(9.6f, 60f),
                new Vector2(-10f, 70f), new Vector2(9.7f, 80f), new Vector2(-9.5f, 92f), new Vector2(5.5f, 101f), new Vector2(-4.5f, 108f),
            });
            LightFromSky();
            TruckController truck = BuildTruck(new Vector3(0f, 1.8f, -20f));

            var input = gameObject.AddComponent<TruckInput>();
            input.truck = truck;
            input.winch = truck.GetComponent<Winch>();
            input.setup = truck.GetComponent<TruckSetup>();
            input.map = gameObject.AddComponent<RouteMap>();
            input.map.truck = truck;
            input.map.winch = input.winch;
            input.map.land = _land;
            var run = gameObject.AddComponent<DeliveryRun>();
            run.truck = truck;
            run.bed = truck.GetComponent<CargoBed>();
            run.jobs = jobs;
            run.map = input.map;
            input.run = input.map.run = run;
            var save = gameObject.AddComponent<GameSave>();
            save.truck = truck;
            save.setup = input.setup;
            save.winch = input.winch;
            save.input = input;
            save.map = input.map;
            save.run = run;
            Camera view = Camera.main;
            if (view == null) view = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            var follow = view.gameObject.AddComponent<TruckCamera>();
            follow.target = truck.transform;
            follow.input = input;
            view.farClipPlane = 900f;
            view.allowHDR = true;
            var grading = new GameObject("Grading").AddComponent<UnityEngine.Rendering.Volume>();
            grading.isGlobal = true;
            grading.sharedProfile = look.grading;
            WarmUp.Begin(view, _land);
        }

        private void BuildGround()
        {
            // Solid ground in pieces, with gaps where the mud is.
            Ground(-80f, -6f, -50f, 210f);
            Ground(6f, 80f, -50f, 210f);
            Ground(-6f, 6f, -50f, 5f);
            Ground(-6f, 6f, 45f, 50f);
            Ground(-6f, 6f, 90f, 210f);

            // Straight ahead: mud, then deep mud.
            MudField.Create("Mud", new Vector3(0f, 0f, 25f), 12f, 40f, look.mud, Surface.Mud);
            MudField.Create("Deep mud", new Vector3(0f, 0f, 70f), 12f, 40f, look.mud, Surface.DeepMud);

            // Right: hills of 15, 25 and 35 degrees.
            for (int i = 0; i < 3; i++) Hill(20f + i * 14f, 20f, 15f + i * 10f, 24f);
            WinchPost(new Vector3(52f, 13.77f, 40.3f)); // at the top of the steepest

            // Left: logs, then a rock garden, then bumps that lift one side at a time.
            for (int i = 0; i < 8; i++)
            {
                var at = new Vector3(-20f, 0.05f, 5f + i * 3.5f);
                Quaternion along = Quaternion.Euler(0f, i * 37 % 7 - 3f, 0f);
                Scenery.Log(transform, at, along, 0.25f, 10f, i, look);
                var solid = new GameObject("Log collider");
                solid.transform.SetPositionAndRotation(at, along);
                var capsule = solid.AddComponent<CapsuleCollider>();
                capsule.direction = 0;
                capsule.radius = 0.25f;
                capsule.height = 10f;
                solid.AddComponent<SurfaceZone>().surface = Surface.Rock;
            }
            var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 90; i++)
            {
                float size = R(0.6f, 1.7f);
                Scenery.Rock(transform, new Vector3(R(-26f, -14f), -size * 0.10f, R(42f, 72f)), size, i, look.rock);
            }
            for (int i = 0; i < 8; i++)
            {
                GameObject bump = Shape(PrimitiveType.Cylinder, "Bump", new Vector3(i % 2 == 0 ? -21.1f : -18.9f, -0.2f, 84f + i * 2.2f),
                    new Vector3(1.4f, 0.8f, 1.4f), Quaternion.Euler(0f, 0f, 90f), look.ground);
                bump.AddComponent<SurfaceZone>().surface = Surface.Gravel;
            }
            // Boulders along the edges and loose stones; the stones are only for looks.
            for (int i = 0; i < 40; i++)
            {
                float size = R(1.2f, 4.5f);
                float x = (i % 2 == 0 ? -1f : 1f) * R(70f, 77f), z = R(-45f, 205f);
                if (_land.FromRoad(x, z) > size + 3f) Scenery.Rock(transform, new Vector3(x, -size * 0.12f, z), size, 200 + i, look.rock);
            }
            for (int i = 0; i < 160; i++)
            {
                float size = R(0.10f, 0.32f), x = R(-40f, 40f), z = R(-40f, 110f);
                if (Mathf.Abs(x) < 7f || (x > 13f && z > 15f && z < 80f)) continue;
                Scenery.Rock(transform, new Vector3(x, 0f, z), size, 400 + i, look.rock, false);
            }
        }

        private void BuildStop(Stop stop)
        {
            if (stop.Route < 0)
            {
                Props.Place(transform, stop, new Vector3(stop.X, 0f, stop.Z), Quaternion.Euler(0f, 90f, 0f), 4f, look.planks, look); // away from the road is south
                return;
            }
            Route route = _land.Routes[stop.Route];
            LayBy bay = route.Stops[0];
            route.Sample(stop.Along, out float x, out float y, out float z, out float dx, out float dz);
            var outward = new Vector3(dz, 0f, -dx) * bay.Side;
            Props.Place(transform, stop, new Vector3(x, y, z), Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up)), route.Width * 0.5f + 2.6f, look.signs[stop.Route], look);
        }

        /// <summary>Signs, mud holes and boulders of one route.</summary>
        private void DressRoute(int number)
        {
            Route route = _land.Routes[number];
            foreach (float at in new[] { 8f, route.Length - 8f })
            {
                route.Sample(at, out float x, out _, out float z, out float dx, out float dz);
                float side = at < 20f ? 1f : -1f; // on the right as you drive in
                var place = new Vector3(x + dz * side * (route.Width * 0.5f + 1.2f), 0f, z - dx * side * (route.Width * 0.5f + 1.2f));
                Transform sign = new GameObject(route.Name + " sign").transform;
                sign.SetParent(transform, false);
                sign.SetPositionAndRotation(place + Vector3.up * _land.Height(place.x, place.z), Quaternion.LookRotation(new Vector3(dx, 0f, dz) * side));
                new MeshBuilder().Place(0f, 0.9f, 0f).Box(0.10f, 2.2f, 0.10f, 0.01f).Show("Post", sign, look.planks);
                new MeshBuilder().Place(0f, 1.75f, -0.07f).Box(1.1f, 0.5f, 0.04f, 0.01f).Show("Board", sign, look.signs[number % look.signs.Length]);
            }
            foreach (MudHole hole in route.Mud)
            {
                route.Sample(hole.At, out float x, out float y, out float z, out _, out _);
                route.Sample(hole.At - hole.Length * 0.5f, out float ax, out _, out float az, out _, out _);
                route.Sample(hole.At + hole.Length * 0.5f, out float bx, out _, out float bz, out _, out _);
                float yaw = Mathf.Atan2(bx - ax, bz - az) * Mathf.Rad2Deg;
                MudField.Create(route.Name + " mud", new Vector3((ax + bx) * 0.25f + x * 0.5f, y, (az + bz) * 0.25f + z * 0.5f), route.Width + 0.8f, hole.Length, look.mud, hole.Deep ? Surface.DeepMud : Surface.Mud, yaw);
            }
            if (route.Ground != Offroad.Core.Ground.Rock) return;
            var random = new System.Random(21);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (float at = 26f; at < route.Length - 26f; at += R(2.2f, 5f))
            {
                // Low stones to climb over, and big ones along the walls.
                bool big = random.Next(3) == 0;
                if (Mathf.Abs(at - route.Stops[0].At) < 16f) continue;
                float size = big ? R(1.3f, 2.6f) : R(0.45f, 0.95f), offset = big ? (random.Next(2) * 2 - 1) * (route.Width * 0.5f + size * 0.55f + 0.2f) : R(-1.7f, 1.7f);
                route.Sample(at, out float x, out float road, out float z, out float dx, out float dz);
                x += dz * offset;
                z -= dx * offset;
                Scenery.Rock(transform, new Vector3(x, (big ? road : _land.Height(x, z)) - size * 0.10f, z), size, 700 + (int)at, look.rock);
            }
        }

        /// <summary>Reflections from the sky picture.</summary>
        private void LightFromSky()
        {
            var probe = new GameObject("Sky reflection").AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.cullingMask = 0; // the sky only
            probe.resolution = 128;
            probe.size = Vector3.one * 2000f;
            probe.RenderProbe();
        }

        private void Ground(float x0, float x1, float z0, float z1)
            => Block("Ground", new Vector3((x0 + x1) * 0.5f, -0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), Quaternion.identity, look.ground, Surface.Gravel);

        /// <summary>A solid mound with a ramp up, a flat top and a ramp down.</summary>
        private void Hill(float x, float z, float degrees, float length)
        {
            float rise = Mathf.Sin(degrees * Mathf.Deg2Rad) * length, run = Mathf.Cos(degrees * Mathf.Deg2Rad) * length;
            Transform mound = new MeshBuilder().Side(new[]
            {
                new Vector2(0f, 0f), new Vector2(run, rise), new Vector2(run + 12f, rise), new Vector2(run * 2f + 12f, 0f),
            }, 13f, 9.6f, 0.02f).Show("Mound", transform, look.ground);
            mound.localPosition = new Vector3(x, 0f, z);
            var solid = mound.gameObject.AddComponent<MeshCollider>();
            solid.convex = true;
            solid.sharedMesh = mound.GetComponent<MeshFilter>().sharedMesh;
            mound.gameObject.AddComponent<SurfaceZone>().surface = Surface.Gravel;
        }

        private void WinchPost(Vector3 at)
        {
            Quaternion upright = Quaternion.Euler(0f, 0f, 90f); // cylinders are made along x
            Transform post = new GameObject("Winch post").transform;
            post.SetParent(transform, false);
            post.localPosition = at;
            new MeshBuilder().Place(Vector3.up * 0.5f, upright).Cylinder(0.16f, 1.8f, 20, 0.02f).Show("Post", post, look.darkMetal);
            new MeshBuilder().Place(Vector3.up * 1.2f, upright).Cylinder(0.166f, 0.14f, 20, 0.004f).Show("Band", post, look.strap);
            var solid = post.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.16f;
            solid.height = 1.8f;
            solid.center = Vector3.up * 0.5f;
            var anchor = post.gameObject.AddComponent<WinchAnchor>();
            anchor.solid = solid;
            anchor.height = 0.85f;
            anchor.radius = 0.16f;
        }

        private static void Block(string name, Vector3 at, Vector3 size, Quaternion rotation, Material material, Surface surface)
            => Shape(PrimitiveType.Cube, name, at, size, rotation, material).AddComponent<SurfaceZone>().surface = surface;

        private static GameObject Shape(PrimitiveType type, string name, Vector3 at, Vector3 size, Quaternion rotation, Material material, Transform parent = null)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = at;
            shape.transform.localRotation = rotation;
            shape.transform.localScale = size;
            if (material != null) shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        private TruckController BuildTruck(Vector3 at)
        {
            var root = new GameObject("Truck");
            root.SetActive(false); // set everything up before Awake runs
            root.transform.position = at;

            var body = root.AddComponent<Rigidbody>();
            body.mass = 9500f;
            Transform t = root.transform;
            Solid(root, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.30f, 7.6f));
            Solid(root, new Vector3(0f, 0.95f, 2.8f), new Vector3(1.4f, 0.90f, 1.8f));
            Solid(root, new Vector3(0f, 0.38f, 3.9f), new Vector3(2.4f, 0.40f, 0.3f));
            Solid(root, new Vector3(0f, 1.45f, 1.17f), new Vector3(2.0f, 1.80f, 1.5f));
            Solid(root, new Vector3(0f, 1.15f, -1.95f), new Vector3(2.4f, 0.70f, 3.8f));
            TruckModel.BuildBody(t, look);
            var logs = new List<GameObject>();
            foreach (Vector4 log in TruckModel.CargoLogs)
                logs.Add(Scenery.Log(t, log, Quaternion.Euler(0f, 90f, 0f), log.w, 3.55f, (int)(log.x * 100f) + 500, look).gameObject);

            var winch = root.AddComponent<Winch>();
            winch.drum = TruckModel.BuildDrum(t, look);
            winch.cableMaterial = look.cable;
            winch.hookMaterial = look.darkMetal;
            winch.strapMaterial = look.strap;

            var truck = root.AddComponent<TruckController>();
            truck.axles = new[]
            {
                Axle(t, truck.tyre, 2.7f, 1f, false),
                Axle(t, truck.tyre, -1.3f, 0f, true),
                Axle(t, truck.tyre, -2.6f, 0f, true),
            };

            var setup = root.AddComponent<TruckSetup>();
            setup.truck = truck;
            setup.logs = logs.ToArray();
            var bed = root.AddComponent<CargoBed>();
            bed.truck = truck;
            bed.setup = setup;
            bed.look = look;
            bed.Build();

            foreach (AxleSetup axle in truck.axles)
            {
                var beam = TruckModel.BuildAxle(t, look).gameObject.AddComponent<AxleVisual>();
                beam.left = axle.leftVisual;
                beam.right = axle.rightVisual;
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            root.SetActive(true);

            var effects = root.AddComponent<WheelEffects>();
            effects.truck = truck;
            effects.clodMaterial = look.clods;
            effects.dustMaterial = look.dust;
            effects.body = new[] { Own(root, look.paint), Own(root, look.darkMetal), Own(root, look.brightMetal), Own(root, look.planks) };
            effects.wheels = new[] { Own(root, look.tyre), Own(root, look.rim) };
            return truck;
        }

        /// <summary>Gives the truck its own copy of a material, so getting dirty does not change the saved one.</summary>
        private static Material Own(GameObject root, Material shared)
        {
            var copy = new Material(shared);
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>()) if (part.sharedMaterial == shared) part.sharedMaterial = copy;
            return copy;
        }

        private static void Solid(GameObject root, Vector3 centre, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        private AxleSetup Axle(Transform truck, TyreConfig tyre, float z, float steer, bool alwaysDriven)
        {
            return new AxleSetup
            {
                z = z,
                steer = steer,
                mountHeight = 0.05f,
                drive = new AxleDrive { AlwaysDriven = alwaysDriven, Handbrake = alwaysDriven },
                leftVisual = Wheel(truck, tyre, true),
                rightVisual = Wheel(truck, tyre, false),
            };
        }

        /// <summary>The controller spins the outer object; the left wheel is turned round inside it to face outwards.</summary>
        private Transform Wheel(Transform truck, TyreConfig tyre, bool left)
        {
            Transform hub = new GameObject(left ? "Wheel L" : "Wheel R").transform;
            hub.SetParent(truck, false);
            Transform wheel = TruckModel.BuildWheel(hub, tyre, look, "Look");
            if (left) wheel.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return hub;
        }
    }
}
