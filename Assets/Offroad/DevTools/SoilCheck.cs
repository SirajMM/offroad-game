#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Measured soils, <see cref="TruckController.SoilGrounds"/>, in the real game: less air sinks less and gets further, later wheels find an easier way, and off nothing is left of them. How a truck drives
    /// with them is tested by all other parts with "soil-" before their name.
    /// </summary>
    internal static class SoilCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            check.Report("measured soils are switched off", truck.SoilGrounds == null, "");
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            Route Of(string id) => System.Array.Find(land.Routes, r => r.Id == id);
            var clock = truck.gameObject.AddComponent<StepStart>();
            truck.gameObject.AddComponent<StepEnd>().start = clock;
            int counted = clock.Counts(1000);
            check.Report("the count of garbage sees what a step makes, and not what other threads make", counted == 2, $"{counted} objects, 2 made in two steps and 1000 beside each");
            Time.timeScale = 5f;
            RouteRuts ruts = RouteRuts.Add(new GameObject("Ruts"), truck);
            var drive = new RutCheck.Trip();
            float usual = truck.tyre.Pressure;
            Route sand = Of("sand-pit"), forest = Of("forest-track");

            yield return RutCheck.Follow(truck, clock, sand, null, drive); // pays for the compiler
            yield return RutCheck.Follow(truck, clock, sand, null, drive);
            float before = drive.Far;
            foreach (Route route in new[] { sand, forest })
            {
                string told = "";
                var far = new float[2];
                var deep = new float[2];
                int made = 0, laid = 0;
                for (int i = 0; i < 2; i++)
                {
                    truck.tyre.Pressure = i == 0 ? TyreConfig.RoadPressure : TyreConfig.LowestPressure;
                    ruts.Use(false);
                    Object.DestroyImmediate(ruts.gameObject);
                    ruts = RouteRuts.Add(new GameObject("Ruts"), truck); // whole ground again
                    ruts.Use(true);
                    ruts.UseSoil(true);
                    yield return RutCheck.Follow(truck, clock, route, ruts.Store, drive);
                    (far[i], deep[i]) = (drive.Far, drive.Deepest);
                    made += clock.Made;
                    yield return RutCheck.Follow(truck, clock, route, ruts.Store, drive);
                    made += clock.Made;
                    laid += ruts.Store.Count;
                    told += $"{truck.tyre.Pressure:0.0} bar: {far[i]:0.00} m and then {drive.Far:0.00} in its own track, {deep[i] * 100f:0.0} and {drive.Deepest * 100f:0.0} cm at most; ";
                }
                Debug.Log($"DRIVECHECK soil, {route.Id}, 9 s at the same throttle: {told}step {drive.Mean * 1000f:0} µs");
                check.Report($"{route.Id}: with less air it sinks less", deep[1] < deep[0], $"{deep[0] * 100f:0.0} and {deep[1] * 100f:0.0} cm at most");
                // On fresh ground and further along it lays new pieces of ruts. The room for them was made when the ruts were switched on.
                check.Report($"{route.Id}: no garbage, also in measured soil and where new ruts are pressed", made == 0 && laid > 40, $"{made} objects in four drives, {laid} new pieces of ruts");
                if (route == sand) check.Report("sand-pit: with less air it gets further", far[1] > far[0], $"{far[0]:0.00} and {far[1]:0.00} m");
            }
            truck.tyre.Pressure = usual;
            ruts.UseSoil(false);
            ruts.Use(false);
            yield return RutCheck.Follow(truck, clock, sand, null, drive);
            check.Report("switched off, the same drive is as before", Mathf.Abs(drive.Far - before) < 0.02f, $"{drive.Far:0.000} and {before:0.000} m");
        }
    }
}
#endif
