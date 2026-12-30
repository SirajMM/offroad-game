using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>A piece of still or flowing water with a level surface. There is none on the map yet: only the test "water" fills one.</summary>
    public class Waters : MonoBehaviour
    {
        public static readonly List<Waters> All = new List<Waters>();

        [Tooltip("Where it lies, x and z, metres.")]
        public Rect area;
        [Tooltip("Height of its surface, metres.")]
        public float level;
        [Tooltip("How the water flows, m/s.")]
        public Vector3 current;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public static Waters At(Vector3 place)
        {
            foreach (Waters w in All) if (w.area.Contains(new Vector2(place.x, place.z))) return w;
            return null;
        }
    }
}
