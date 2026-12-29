using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// One kind of truck as an asset: Create > Offroad > Vehicle. It is only read. Whoever wants the values gets a copy, because Unity
    /// would keep changes made while playing in the editor.
    /// </summary>
    [CreateAssetMenu(menuName = "Offroad/Vehicle")]
    public class Vehicle : ScriptableObject
    {
        [SerializeField] private VehicleSpec spec;

        public VehicleSpec Copy() => spec.Copy();

        /// <summary>What is wrong with a vehicle and how to mend it, or null when a truck can be built from it.</summary>
        public static string Problem(Vehicle vehicle)
        {
            if (vehicle == null) return "The scene has no Vehicle, the description of the truck (TestTrack.vehicle, normally Assets/Offroad/Vehicles/Heavy6x6.asset). In Unity, choose Offroad > Create Test Scene, which sets it again.";
            List<string> problems = vehicle.spec == null ? new List<string> { "everything" } : vehicle.spec.Problems();
            return problems.Count == 0 ? null : $"{vehicle.name} (Vehicle) has values no truck can be built from: {string.Join("; ", problems)}. Change them in the Inspector.";
        }
    }
}
