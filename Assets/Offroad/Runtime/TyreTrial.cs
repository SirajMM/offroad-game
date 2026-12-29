using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the owner drive with the tyres that give way, <see cref="TruckController.GivingTyres"/>, by a line in the settings of development builds.
    /// Goes when they are agreed or dropped.
    /// </summary>
    public class TyreTrial : MonoBehaviour
    {
        /// <summary>False when somebody else chooses the tyres, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;
        private bool _shown; // the trial of the truck model, in this test app only

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;
        private void Start() => Follow();

        private void Follow()
        {
            if (truck == null) return;
            truck.GivingTyres = Options.Is(Option.NewTyres);
            bool shown = Options.Is(Option.NewTruck);
            if (shown != _shown) Trial.TruckPrototype.Show(truck, shown);
            _shown = shown;
        }
    }
}
