using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Says where something is in words a player knows: a place, a road, the field or the hills.</summary>
    public static class Whereabouts
    {
        public static string Of(Vector3 at, Land land, Jobs jobs)
        {
            foreach (Stop stop in jobs.Stops) if (stop.Near(at.x, at.z)) return string.Format(Texts.AtPlace, stop.Name);
            Place place = land.At(at.x, at.z);
            if (place.Route >= 0 && place.Road > 0f) return string.Format(Texts.OnRoad, land.Routes[place.Route].Name);
            return at.x > land.FlatMinX && at.x < land.FlatMaxX && at.z > land.FlatMinZ && at.z < land.FlatMaxZ ? Texts.OnField : Texts.InHills;
        }
    }
}
