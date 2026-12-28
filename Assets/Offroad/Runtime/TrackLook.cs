using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad
{
    /// <summary>Every material the test track uses. Made by the Offroad menu, so builds include them.</summary>
    public class TrackLook : ScriptableObject
    {
        public Material ground, land, mud, rock, bark, cutWood, trunk, bough;
        public Material paint, darkMetal, brightMetal, glass, planks, rubber, tyre, rim, headlight, tailLight, indicator;
        public Material clods, dust, cable, strap;
        [Tooltip("One colour per route, the same as on the map.")]
        public Material[] signs;
        public VolumeProfile grading;
    }
}
