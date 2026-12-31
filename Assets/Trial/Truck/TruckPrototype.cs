using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad.Trial
{
    /// <summary>
    /// One flag that shows the prototype in place of today's truck. It only hangs a picture on the truck: no collider, no body, no value
    /// of the simulation is touched.
    /// </summary>
    public static class TruckPrototype
    {
        public const string Setting = "Offroad.Trial.Truck";

        /// <summary>Set before the scene loads.</summary>
        public static bool On;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
#if UNITY_EDITOR
            On |= UnityEditor.EditorPrefs.GetBool(Setting, false);
#endif
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (!On) return;
            var truck = Object.FindFirstObjectByType<TruckController>();
            if (truck != null) Show(truck, true);
        }

        /// <summary>Changes between the two while the game runs.</summary>
        public static TruckRig Show(TruckController truck, bool prototype)
        {
            var rig = truck.GetComponentInChildren<TruckRig>(true);
            if (rig == null)
            {
                if (!prototype) return null;
                var made = TrialParts.Find<GameObject>("Truck prototype");
                if (made == null) { Debug.LogError("The truck prototype has not been built: menu Offroad > Trial."); return null; }
                rig = Object.Instantiate(made, truck.transform, false).GetComponent<TruckRig>();
                rig.Attach(truck);
            }
            rig.Swap(prototype);
            return rig;
        }
    }
}
