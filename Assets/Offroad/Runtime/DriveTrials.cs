using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lines in the settings of development builds, all off until somebody asks: tyres that grip a little less for each kilo under a heavy load (A8), an engine
    /// that stalls in a gear the driver holds, a fuel tank that counts, and with the next choice weighs and runs empty (both A10), and wheels that press evenly on soft ground (D35). See docs/plans/tyres.md, engine-stall.md and steady-sinking.md there.
    /// Goes when they are agreed or dropped.
    /// </summary>
    public class DriveTrials : MonoBehaviour
    {
        /// <summary>False when a test chooses how the wheels sink, whatever the player set.</summary>
        public static bool SinkingWanted = true;

        public TruckController truck;
        private TrailerUse _trailer;
        private bool _stalled;

        /// <summary>Null while the trial is off. Then nothing is counted, and what was counted before stays in the saved game.</summary>
        public FuelTank Tank { get; private set; }
        /// <summary>Litres gone, from the saved game. Known also while the trial is off, for when it is switched on.</summary>
        public float Burned
        {
            set
            {
                _tank.Used = value;
                truck.FeelFuel(); // before the truck is set down where it stood, with the weight it had
            }
        }
        private readonly FuelTank _tank = new FuelTank();

        /// <summary>Chooses at once, before a saved game is given back: a truck stands by the grip of its tyres.</summary>
        public static DriveTrials Add(GameObject game, TruckController truck)
        {
            var trials = game.AddComponent<DriveTrials>();
            trials.truck = truck;
            trials._trailer = game.GetComponent<TrailerUse>();
            trials.Follow();
            return trials;
        }

        private static bool Is(Option option, int choice = 1) => NewInterface.CanChange && Options.Get(option) == choice;

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (truck == null) return;
            GripByLoad.Choose(truck.tyre);
            if (_trailer != null && _trailer.Trailer != null) GripByLoad.Choose(_trailer.Trailer.spec.Tyre);
            if (SinkingWanted) truck.SteadySinking = Is(Option.SteadySinking);
            truck.CanStall = Is(Option.GearsByHand, 2);
            truck.Differentials = NewInterface.CanChange ? DrivelineSpec.OnTrial(Options.Get(Option.Differentials), truck.axles.Length) : null; // docs/plans/differentials.md
            TruckDamage.Use(truck, Is(Option.Damage)); // docs/plans/damage.md
            Tank = Is(Option.FuelTank) || Is(Option.FuelTank, 2) ? _tank : null;
            truck.Fuel = Is(Option.FuelTank, 2) ? _tank : null;
        }

        private void FixedUpdate()
        {
            Tank?.Step(truck.State.FuelRate, Time.fixedDeltaTime);
            if (truck.State.Stalled == _stalled) return;
            _stalled = truck.State.Stalled;
            if (_stalled) Notice.Show(truck.Fuel != null && truck.Fuel.Empty ? Texts.TankEmpty : Texts.EngineStalled);
        }
    }
}
