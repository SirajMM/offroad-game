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
            Time.timeScale = 5f;
            RouteRuts ruts = RouteRuts.Add(new GameObject("Ruts"), truck);
            var drive = new RutCheck.Trip();
            float usual = truck.tyre.Pressure;
            clock.Pieces = () => ruts == null || ruts.Store == null ? 0 : ruts.Store.Count;
            Route sand = Of("sand-pit"), forest = Of("forest-track");

            yield return RutCheck.Follow(truck, clock, sand, null, drive); // pays for the compiler
            yield return RutCheck.Follow(truck, clock, sand, null, drive);
            float before = drive.Far;
            foreach (Route route in new[] { sand, forest })
            {
                string told = "";
                var far = new float[2];
                var deep = new float[2];
                string fresh = "";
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
                    fresh = $"{clock.Made - clock.MadeLaying}, and {clock.MadeLaying} for {clock.Laid} pieces in {drive.Far:0} m";
                    yield return RutCheck.Follow(truck, clock, route, ruts.Store, drive);
                    told += $"{truck.tyre.Pressure:0.0} bar: {far[i]:0.00} m and then {drive.Far:0.00} in its own track, {deep[i] * 100f:0.0} and {drive.Deepest * 100f:0.0} cm at most; ";
                }
                Debug.Log($"DRIVECHECK soil, {route.Id}, 9 s at the same throttle: {told}step {drive.Mean * 1000f:0} µs");
                check.Report($"{route.Id}: with less air it sinks less", deep[1] < deep[0], $"{deep[0] * 100f:0.0} and {deep[1] * 100f:0.0} cm at most");
                // In its own track it gets further than the first time, onto ground that nobody has pressed, and there the store lays new pieces of ruts (RutStore.Make): the piece, its depths and its passes.
                // Asked of every step by itself: nothing may be made in one that lays no piece, and no more than these three for a piece.
                check.Report($"{route.Id}: no garbage, also in measured soil", clock.Made == clock.MadeLaying && clock.MadeLaying <= 3 * clock.Laid,
                    $"{clock.Made - clock.MadeLaying} objects in steps without a new piece of ruts, {clock.MadeLaying} in those that laid {clock.Laid}; on fresh ground before {fresh}");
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
