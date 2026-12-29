using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the wheels leave ruts wherever the land is soft, not only in the patches of <see cref="MudField"/>, and roll in them. Switched on by a line in the settings
    /// of development builds. The ruts are not in the saved game yet: docs/plans/route-ruts.md.
    /// </summary>
    public class RouteRuts : MonoBehaviour
    {
        /// <summary>Which form of the land they belong to. Raise it when the routes move.</summary>
        private const int LandForm = 1;
        /// <summary>False when a test chooses, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;
        public RutStore Store { get; private set; }

        /// <summary>Chosen here and not in Start: behind the loading page the saved game can be given back before this part starts.</summary>
        public static RouteRuts Add(GameObject game, TruckController truck)
        {
            var ruts = game.AddComponent<RouteRuts>();
            ruts.truck = truck;
            ruts.Follow();
            return ruts;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (truck != null && Wanted) Use(Options.Is(Option.RouteRuts));
        }

        /// <summary>Off, the truck knows nothing of them and drives as before. The ruts stay for when they are on again.</summary>
        public void Use(bool on)
        {
            if (on && Store == null) Store = new RutStore(LandForm);
            truck.Ruts = on ? Store : null;
            var picture = GetComponent<RutPicture>();
            if (on && picture == null) picture = gameObject.AddComponent<RutPicture>();
            if (picture == null) return;
            picture.truck = truck;
            picture.ruts = Store;
            picture.enabled = on;
        }
    }
}
