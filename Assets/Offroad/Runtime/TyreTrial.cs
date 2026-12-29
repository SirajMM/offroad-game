using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the owner drive with the tyres that give way, <see cref="TruckController.GivingTyres"/>, and with <see cref="TruckController.SolidAxles"/>, by a line in the settings of development
    /// builds.
    /// Goes when they are agreed or dropped.
    /// </summary>
    public class TyreTrial : MonoBehaviour
    {
        /// <summary>False when somebody else chooses the tyres, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;

        /// <summary>
        /// The tyres are chosen here and not in Start: behind the loading page the saved game can be given back before this part starts, and a truck that
        /// was saved on one kind of tyre does not stand on the other.
        /// </summary>
        public static TyreTrial Add(GameObject game, TruckController truck)
        {
            var trial = game.AddComponent<TyreTrial>();
            trial.truck = truck;
            trial.Follow();
            return trial;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (truck == null) return;
            truck.SolidAxles = Options.Get(Option.NewTyres) == 2;
            truck.GivingTyres = Options.Is(Option.NewTyres);
        }
    }
}
