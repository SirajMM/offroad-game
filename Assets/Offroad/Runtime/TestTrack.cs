using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Starts the game: checks the assets of the scene, then lets the land, what stands on it, the truck and the parts be built, in that order.</summary>
    public class TestTrack : MonoBehaviour
    {
        private static readonly Rect Flat = new Rect(-80f, -50f, 160f, 260f); // x and z
        private const float ForestReach = 160f; // m from the roads of the large map, as in the tests of its trees

        public TrackLook look;
        [Tooltip("The truck to drive.")]
        public Vehicle vehicle;
        [Tooltip("What there is to carry.")]
        public CargoTypes cargo;
        [Tooltip("Where cargo is loaded and unloaded, and the jobs.")]
        public Work work;
        [Tooltip("The same for the large map, on trial. It begins at its first place, on the field.")]
        public Work largeWork;
        [Tooltip("What the ground does under a tyre.")]
        public GroundTypes grounds;
        [Tooltip("Other parts for the truck, for the garage on trial. The game starts without them.")]
        public TruckParts parts;
        private Land _land;
        private LoadingPage _loading;

        private void Awake()
        {
            try
            {
                Time.fixedDeltaTime = 0.01f;
                Application.targetFrameRate = 60;
                QualitySettings.lodBias = Application.isMobilePlatform ? 1f : 2f;
                if (NewInterface.On && NewInterface.OpensItself)
                {
                    Time.timeScale = 0f; // nothing moves in a place that is half there
                    _loading = LoadingPage.Show(StepByStep(), StepCount, Fail);
                    return;
                }
                string problem = Problem(out _land);
                if (problem == null) Build();
                else StartError.Show(problem, gameObject.scene);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void Fail(Exception error)
        {
            Time.timeScale = 1f;
            Debug.LogException(error, this);
            StartError.Show(error.GetType().Name + ": " + error.Message, gameObject.scene);
        }

        /// <summary>What is missing or wrong in the assets this scene needs, or null.</summary>
        /// <param name="land">Null when its grounds are wrong.</param>
        public string Problem(out Land land)
        {
            land = null;
            string problem = GroundTypes.Problem(grounds);
            if (problem != null) return problem;
            bool large = Options.WantsLargeMap;
            land = large ? Land.CreateWide(grounds.Copy(), LargeMap()) : Land.Create(grounds.Copy());
            int signs = large ? land.Routes.Length - 1 : land.Routes.Length; // the long way's are painted by RouteBuilder
            return TrackLook.Problem(look, signs) ?? Vehicle.Problem(vehicle) ?? CargoTypes.Problem(cargo) ?? Work.Problem(large ? largeWork : work, land, cargo);
        }

        /// <summary>Its heights, worked out before by Offroad > Write the heights of the large map. Without them it only takes longer to load.</summary>
        public static byte[] LargeMap()
        {
            var made = Trial.TrialParts.Find<TextAsset>("Large map");
            return made != null ? made.bytes : null;
        }

        /// <summary>Virtual so that a test can let it fail.</summary>
        protected virtual void Build()
        {
            foreach (string _ in Steps()) { }
        }

        // The land, the six steps below, and after them drawing everything once and setting the truck down.
        private const int StepCount = 9;

        /// <summary>The same with a picture after each step, so that the player sees what is going on.</summary>
        private IEnumerator<string> StepByStep()
        {
            yield return Texts.LoadLand;
            string problem = Problem(out _land);
            if (problem != null)
            {
                Time.timeScale = 1f;
                StartError.Show(problem, gameObject.scene);
                yield break;
            }
            foreach (string step in Steps()) yield return step;
        }

        /// <summary>All there is to build, in this order. Says the name of each step before doing it.</summary>
        private IEnumerable<string> Steps()
        {
            var field = new FieldBuilder(transform, _land, look);
            var routes = new RouteBuilder(transform, _land, look);
            yield return Texts.LoadField;
            field.Build();
            yield return Texts.LoadHills;
            if (!_land.IsLarge) LandMesh.Build(transform, _land, Flat, look.land); // the large one comes and goes round the truck
            yield return Texts.LoadRoutes;
            for (int i = 0; i < _land.Routes.Length; i++) routes.Dress(i);
            yield return Texts.LoadPlaces;
            var jobs = new Jobs(_land, cargo.Copy(), (_land.IsLarge ? largeWork : work).Copy());
            foreach (Stop stop in jobs.Stops) routes.Place(stop);
            if (_land.IsLarge)
            {
                var side = new Roadside(transform, _land, look);
                foreach (Stop stop in jobs.Stops) if (stop.Route < 0) side.Yard(stop); else side.Clearing(stop);
                side.Posts(_land.Routes[_land.Routes.Length - 1]);
            }
            yield return Texts.LoadTrees;
            field.Trees();
            LightFromSky();
            yield return Texts.LoadTruck;
            Garage garage = Garage.Begin(vehicle.Copy(), parts, _land); // on trial; null in releases
            TruckController truck = VehicleBuilder.Build(garage != null ? garage.Truck : vehicle.Copy(), look, _land.Grounds.Gravel, new Vector3(0f, 1.8f, -20f));
            WorldStream stream = null;
            if (_land.IsLarge)
            {
                // Near enough to load, facing the side on which the long way leaves the field, and so far back that the roof of the hut is not in front of the camera.
                float ahead = _land.Routes[_land.Routes.Length - 1].X[0] < jobs.Stops[0].X ? -1f : 1f;
                truck.transform.SetPositionAndRotation(new Vector3(jobs.Stops[0].X - 7f * ahead, 1.8f, jobs.Stops[0].Z + 3f), Quaternion.Euler(0f, 90f * ahead, 0f));
                stream = WorldStream.Begin(_land, Flat, look.land, truck.transform, WorldForest.Begin(new Planting(_land, ForestReach), look, _land.Grounds.Rock, truck.GetComponent<Winch>(), null));
                stream.transform.SetParent(transform, false);
                stream.forest.transform.SetParent(transform, false);
                stream.forest.follow = truck.transform;
            }
            // Together with the truck, so that all of them start in the same picture, in their order.
            GameParts.Build(gameObject, truck, _land, jobs, look, _loading, stream);
            if (garage != null) GameParts.Add(garage, gameObject, truck);
            if (NewInterface.CanChange) GameParts.Add(StuckTruck.Add(gameObject, truck, vehicle, look, _land, stream), gameObject);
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
    }
}
