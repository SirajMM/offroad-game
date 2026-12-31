using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The colour of each route, on the map and for the places along it.</summary>
    public static class RouteColors
    {
        public static readonly Color[] All = { new Color(0.25f, 0.65f, 1f), new Color(1f, 0.33f, 0.25f), new Color(0.95f, 0.40f, 0.85f), new Color(1f, 0.68f, 0.15f), new Color(0.45f, 0.90f, 0.45f) }; // the last only on the large map

        public static Color Of(int route) => All[route % All.Length];

        /// <summary>Of the route a place is on; places in the field have none and are white.</summary>
        public static Color Of(Stop stop) => stop.Route < 0 ? new Color(0.92f, 0.92f, 0.90f) : Of(stop.Route);
    }
}
