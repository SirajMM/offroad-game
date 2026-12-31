using UnityEngine;

namespace Offroad
{
    /// <summary>The truck somebody sits in. There can be more trucks in the world, and Unity gives any of them to whoever asks for the first one it finds.</summary>
    public static class PlayersTruck
    {
        /// <summary>Null when there is no truck. Where nothing says whose it is, as in a scene with a truck for a picture only, it is the one that is there.</summary>
        public static TruckController Find()
        {
            var guide = Object.FindFirstObjectByType<RouteGuide>();
            return guide != null && guide.truck != null ? guide.truck : Object.FindFirstObjectByType<TruckController>();
        }
    }
}
