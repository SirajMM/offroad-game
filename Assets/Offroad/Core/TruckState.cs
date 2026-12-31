namespace Offroad.Core
{
    /// <summary>One wheel as the last physics step left it.</summary>
    public struct WheelState
    {
        public bool Grounded;
        /// <summary>On ground that keeps its rut.</summary>
        public bool InMud;
        /// <summary>What it stands on. Only means something while it touches the ground.</summary>
        public Surface Ground;
        /// <summary>N, square to the ground.</summary>
        public float Load;
        /// <summary>rad/s, positive rolls forward.</summary>
        public float TurnSpeed;
        /// <summary>How fast the tread runs, m/s, and how fast the hub goes over the ground along the wheel and to its right.</summary>
        public float TreadSpeed, GroundSpeed, SideSpeed;
        /// <summary>How fast the tread slides over the ground, whichever way, m/s.</summary>
        public float SlipSpeed;
        /// <summary>What the ground does to the truck, N, along the wheel and to its right.</summary>
        public float ForceLong, ForceLat;
        /// <summary>How deep it is in the ground, m.</summary>
        public float Sink;
        /// <summary>How far it is pushed up, 0 hanging to 1 at the stop.</summary>
        public float Compression;
        /// <summary>Degrees, positive to the right.</summary>
        public float SteerAngle;

        public static WheelState Of(Wheel w, TyreConfig tyre, float compression, float steerAngle, bool inMud) => new WheelState
        {
            Grounded = w.Grounded,
            InMud = inMud,
            Ground = w.Surface,
            Load = w.Load,
            TurnSpeed = w.AngularSpeed,
            TreadSpeed = w.AngularSpeed * tyre.Radius,
            GroundSpeed = w.VelLong,
            SideSpeed = w.VelLat,
            SlipSpeed = w.SlipSpeed,
            ForceLong = w.ForceLong,
            ForceLat = w.ForceLat,
            Sink = w.Sink,
            Compression = compression,
            SteerAngle = steerAngle,
        };
    }

    /// <summary>
    /// What everybody outside of the simulation may know about the truck: display, sound, effects, jobs. A copy made at the end of
    /// each physics step, so whoever reads it cannot change how the truck drives. The wheels are asked for one by one.
    /// </summary>
    public struct TruckState
    {
        /// <summary>m/s, forward is positive.</summary>
        public float Speed;
        /// <summary>Turns a minute, and the most the engine allows itself.</summary>
        public float EngineRpm, EngineMaxRpm;
        /// <summary>How much of what it could give now the engine gives, 0 to 1. Above the pedal while it holds its idle speed.</summary>
        public float EngineLoad;
        /// <summary>Diesel the engine burns now, litres an hour. A reading: nothing gets lighter and nothing stops.</summary>
        public float FuelRate;
        /// <summary>Pedals after the gearbox has read them, 0 to 1.</summary>
        public float Throttle, Brake;
        /// <summary>How much faster the engine turns than the gearbox, turns a minute. 0 in neutral.</summary>
        public float ClutchSlip;
        /// <summary>N m through the clutch.</summary>
        public float ClutchTorque;
        /// <summary>The engine was dragged down until it stopped. Only on trial, <see cref="Powertrain.CanStall"/>.</summary>
        public bool Stalled;
        /// <summary>The starter turns the stalled engine. Its speed is that of the starter then.</summary>
        public bool Starting;
        public GearMode Mode;
        /// <summary>1 is the lowest forward gear.</summary>
        public int Gear;
        public bool Reversing, Shifting;
        public bool AllWheelDrive, DiffLock, Handbrake;
        /// <summary>kg on the bed.</summary>
        public float Load;

        /// <summary>The gear as a driver reads it.</summary>
        public readonly string GearLabel => Label(Mode, Reversing, Gear);

        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "16" };

        /// <summary>Without garbage, because displays ask in every frame.</summary>
        internal static string Label(GearMode mode, bool reversing, int gear)
        {
            if (mode == GearMode.Neutral) return "N";
            if (reversing) return mode == GearMode.Low ? "RL" : "R";
            if (mode == GearMode.Low) return "L";
            if (mode == GearMode.High) return "H";
            return gear < Digits.Length ? Digits[gear] : gear.ToString();
        }
    }
}
