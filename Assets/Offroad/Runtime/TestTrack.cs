using System;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Starts the game: checks the assets of the scene, then lets the land, what stands on it, the truck and the parts be built, in that order.</summary>
    public class TestTrack : MonoBehaviour
    {
        private static readonly Rect Flat = new Rect(-80f, -50f, 160f, 260f); // x and z

        public TrackLook look;
        [Tooltip("The truck to drive.")]
        public Vehicle vehicle;
        [Tooltip("What there is to carry.")]
        public CargoTypes cargo;
        [Tooltip("Where cargo is loaded and unloaded, and the jobs.")]
        public Work work;
        [Tooltip("What the ground does under a tyre.")]
        public GroundTypes grounds;
        private Land _land;

        private void Awake()
        {
            try
            {
                Time.fixedDeltaTime = 0.01f;
                Application.targetFrameRate = 60;
                QualitySettings.lodBias = Application.isMobilePlatform ? 1f : 2f;
                string problem = Problem(out _land);
                if (problem == null) Build();
                else StartError.Show(problem, gameObject.scene);
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                StartError.Show(error.GetType().Name + ": " + error.Message, gameObject.scene);
            }
        }

        /// <summary>What is missing or wrong in the assets this scene needs, or null.</summary>
        /// <param name="land">Null when its grounds are wrong.</param>
        public string Problem(out Land land)
        {
            land = null;
            string problem = GroundTypes.Problem(grounds);
            if (problem != null) return problem;
            land = Land.Create(grounds.Copy());
            return TrackLook.Problem(look, land.Routes.Length) ?? Vehicle.Problem(vehicle) ?? CargoTypes.Problem(cargo) ?? Work.Problem(work, land, cargo);
        }

        /// <summary>Virtual so that a test can let it fail.</summary>
        protected virtual void Build()
        {
            var field = new FieldBuilder(transform, _land, look);
            var routes = new RouteBuilder(transform, _land, look);
            field.Build();
            LandMesh.Build(transform, _land, Flat, look.land);
            for (int i = 0; i < _land.Routes.Length; i++) routes.Dress(i);
            var jobs = new Jobs(_land, cargo.Copy(), work.Copy());
            foreach (Stop stop in jobs.Stops) routes.Place(stop);
            field.Trees();
            LightFromSky();
            TruckController truck = VehicleBuilder.Build(vehicle.Copy(), look, _land.Grounds.Gravel, new Vector3(0f, 1.8f, -20f));
            GameParts.Build(gameObject, truck, _land, jobs, look);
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
