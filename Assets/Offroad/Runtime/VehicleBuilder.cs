using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Builds a truck from its description. The values are its own: nothing goes back to the asset they came from.</summary>
    public static class VehicleBuilder
    {
        /// <param name="ground">Counts for everything that does not say what it is made of.</param>
        public static TruckController Build(VehicleSpec v, TrackLook look, Surface ground, Vector3 at)
        {
            var root = new GameObject("Truck");
            root.SetActive(false); // set everything up before Awake runs
            root.transform.position = at;

            var body = root.AddComponent<Rigidbody>();
            body.mass = v.KerbMass;
            Transform t = root.transform;
            foreach (BoxSpec part in v.Boxes)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = Vector(part.Centre);
                box.size = Vector(part.Size);
            }
            TruckModel.BuildBody(t, look);
            var logs = new List<GameObject>();
            foreach (Vector4 log in TruckModel.CargoLogs)
                logs.Add(Scenery.Log(t, log, Quaternion.Euler(0f, 90f, 0f), log.w, 3.55f, (int)(log.x * 100f) + 500, look).gameObject);

            var winch = root.AddComponent<Winch>();
            winch.config = v.Winch.Motor;
            winch.fairlead = Vector(v.Winch.Fairlead);
            winch.drumTop = Vector(v.Winch.DrumTop);
            winch.maxAngle = v.Winch.MaxAngle;
            winch.drum = TruckModel.BuildDrum(t, look);
            winch.cableMaterial = look.cable;
            winch.hookMaterial = look.darkMetal;
            winch.strapMaterial = look.strap;

            var truck = root.AddComponent<TruckController>();
            truck.type = v.Id;
            truck.defaultSurface = ground;
            truck.tyre = v.Tyre;
            truck.powertrain = v.Powertrain;
            truck.centreOfMass = Vector(v.CentreOfMass);
            truck.designMass = v.DesignMass;
            truck.loadPosition = Vector(v.Bed.Load);
            truck.dragArea = v.DragArea;
            truck.rollAssist = v.RollAssist;
            truck.lowSpeedAngle = v.Steering.LowSpeedAngle;
            truck.highSpeedAngle = v.Steering.HighSpeedAngle;
            truck.highSpeed = v.Steering.HighSpeed;
            truck.steerRate = v.Steering.Rate;
            truck.axles = Array.ConvertAll(v.Axles, a => new AxleSetup
            {
                z = a.Z,
                mountHeight = a.MountHeight,
                trackWidth = a.TrackWidth,
                steer = a.Steer,
                drive = a.Drive,
                leftVisual = Wheel(t, v.Tyre, look, true),
                rightVisual = Wheel(t, v.Tyre, look, false),
            });

            var setup = root.AddComponent<TruckSetup>();
            setup.truck = truck;
            setup.logs = logs.ToArray();
            setup.logMass = v.Bed.LogMass;
            var bed = root.AddComponent<CargoBed>();
            bed.truck = truck;
            bed.setup = setup;
            bed.look = look;
            bed.empty = truck.loadPosition;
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

        private static Vector3 Vector(Point3 p) => new Vector3(p.X, p.Y, p.Z);

        /// <summary>Gives the truck its own copy of a material, so getting dirty does not change the saved one.</summary>
        private static Material Own(GameObject root, Material shared)
        {
            var copy = new Material(shared);
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>()) if (part.sharedMaterial == shared) part.sharedMaterial = copy;
            return copy;
        }

        /// <summary>The controller spins the outer object; the left wheel is turned round inside it to face outwards.</summary>
        private static Transform Wheel(Transform truck, TyreConfig tyre, TrackLook look, bool left)
        {
            Transform hub = new GameObject(left ? "Wheel L" : "Wheel R").transform;
            hub.SetParent(truck, false);
            Transform wheel = TruckModel.BuildWheel(hub, tyre, look, "Look");
            if (left) wheel.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return hub;
        }
    }
}
