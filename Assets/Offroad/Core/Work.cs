using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>What stands at a place. The number is kept in the asset, so new ones go to the end.</summary>
    public enum PlaceKind { Depot, LoggingCamp, Quarry, RadioStation, DrillSite }

    /// <summary>A place where cargo is loaded and unloaded: at the lay-by of a route, or on the flat field.</summary>
    [Serializable]
    public class PlaceSpec
    {
        /// <summary>Jobs name it. Small letters, digits and dashes.</summary>
        public string Id;
        /// <summary>Shown to the player. Changing it changes nothing else.</summary>
        public string Name;
        /// <summary>Its buildings.</summary>
        public PlaceKind Kind;
        /// <summary>The ID of the route it lies at. Empty on the field.</summary>
        public string Route;
        /// <summary>On the field, m. 0 at a route, whose lay-by says where.</summary>
        public float X, Z;

        public PlaceSpec Copy() => (PlaceSpec)MemberwiseClone();
    }

    /// <summary>One job. Distance, time and pay are worked out from the rest by <see cref="Jobs"/>.</summary>
    [Serializable]
    public class JobSpec
    {
        /// <summary>Written in saved games and never shown. Do not change it, or use it for another job.</summary>
        public string Id;
        /// <summary>Shown to the player.</summary>
        public string Name;
        /// <summary>IDs of the cargo and of both places.</summary>
        public string Cargo, From, To;

        public JobSpec Copy() => (JobSpec)MemberwiseClone();
    }

    /// <summary>Every place and every job of the game.</summary>
    [Serializable]
    public class WorkList
    {
        public PlaceSpec[] Places;
        public JobSpec[] Jobs;

        /// <summary>A copy that shares nothing with this one.</summary>
        public WorkList Copy() => new WorkList { Places = Array.ConvertAll(Places, p => p.Copy()), Jobs = Array.ConvertAll(Jobs, j => j.Copy()) };

        /// <summary>What cannot be, in words; empty when all is well. Conditions are written so that "not a number" fails them.</summary>
        /// <param name="cargo">A list without problems.</param>
        public List<string> Problems(Land land, CargoList cargo)
        {
            var found = new List<string>();
            if (!Ids.Check(Places, p => p.Id, "Places", found) | !Ids.Check(Jobs, j => j.Id, "Jobs", found)) return found;

            foreach (PlaceSpec p in Places)
            {
                void Need(bool ok, string what) { if (!ok) found.Add($"{p.Id}: {what}"); }
                Need(!string.IsNullOrWhiteSpace(p.Name), "Name");
                Need(Enum.IsDefined(typeof(PlaceKind), p.Kind), "Kind: there are no such buildings");
                if (string.IsNullOrEmpty(p.Route)) Need(p.X > land.FlatMinX && p.X < land.FlatMaxX && p.Z > land.FlatMinZ && p.Z < land.FlatMaxZ, "X, Z: not on the flat field");
                else
                {
                    Route route = Array.Find(land.Routes, r => r.Id == p.Route);
                    Need(p.X == 0f && p.Z == 0f, "X, Z: 0 at a route, whose lay-by says where");
                    Need(route != null, $"Route: there is no {p.Route}");
                    Need(route == null || route.Stops.Length > 0, $"Route: {p.Route} has no lay-by");
                }
            }
            if (found.Count > 0) return found;
            Stop[] stops = Array.ConvertAll(Places, p => new Stop(p, land));
            for (int i = 0; i < stops.Length; i++)
            for (int k = 0; k < i; k++)
                if (stops[k].Near(stops[i].X, stops[i].Z, 2f)) found.Add($"{stops[i].Id}: too close to {stops[k].Id}");

            foreach (JobSpec j in Jobs)
            {
                void Need(bool ok, string what) { if (!ok) found.Add($"{j.Id}: {what}"); }
                Need(!string.IsNullOrWhiteSpace(j.Name), "Name");
                Need(cargo.Find(j.Cargo) != null, $"Cargo: there is no {j.Cargo}");
                Need(Array.Exists(Places, p => p.Id == j.From), $"From: there is no {j.From}");
                Need(Array.Exists(Places, p => p.Id == j.To), $"To: there is no {j.To}");
                Need(j.From != j.To, "From and To are the same place");
            }
            return found;
        }
    }
}
