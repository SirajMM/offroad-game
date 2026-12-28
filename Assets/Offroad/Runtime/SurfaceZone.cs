using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Put this on a collider to say what the ground is made of.</summary>
    public class SurfaceZone : MonoBehaviour
    {
        public Surface surface = Surface.Gravel;
        [Tooltip("Set when wheels leave ruts here.")]
        public MudField mud;
        /// <summary>Set on the hills, where the ground changes from place to place.</summary>
        public Land land;

        public Surface At(Vector3 point) => land != null ? land.SurfaceAt(point.x, point.z) : surface;
    }
}
