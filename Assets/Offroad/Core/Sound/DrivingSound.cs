using System;

namespace Offroad.Core
{
    /// <summary>How a ground sounds. The simulation knows grip and depth only, so it is told from those, see <see cref="GroundLevels.Kind"/>.</summary>
    public enum GroundKind { Gravel, Earth, Mud, Sand, Snow, Hard }

    /// <summary>One loudness for each kind of ground, 0 to about 1.5: the wheels may stand on different ones.</summary>
    public struct GroundLevels
    {
        public float Gravel, Earth, Mud, Sand, Snow, Hard;

        /// <summary>By what sets the grounds of the list apart. A test holds it against that list, so a new ground cannot slip through unheard.</summary>
        public static GroundKind Kind(in Surface s)
        {
            if (s.SinkDepth >= 0.1f) return s.SlideRatio > 0.85f ? GroundKind.Sand : GroundKind.Mud; // mud smears, sand does not
            if (s.SinkDepth > 0f) return s.Grip < 0.3f ? GroundKind.Snow : GroundKind.Earth;
            if (s.RollingResistance >= 0.035f) return GroundKind.Earth;
            return s.RollingResistance > 0.02f ? GroundKind.Gravel : GroundKind.Hard;
        }

        public void Add(GroundKind kind, float value)
        {
            switch (kind)
            {
                case GroundKind.Gravel: Gravel += value; break;
                case GroundKind.Earth: Earth += value; break;
                case GroundKind.Mud: Mud += value; break;
                case GroundKind.Sand: Sand += value; break;
                case GroundKind.Snow: Snow += value; break;
                default: Hard += value; break;
            }
        }

        /// <summary>From sums of squares to loudness: noises of several wheels add up like that. What is not a number is silent.</summary>
        internal GroundLevels Root() => new GroundLevels { Gravel = Root(Gravel), Earth = Root(Earth), Mud = Root(Mud), Sand = Root(Sand), Snow = Root(Snow), Hard = Root(Hard) };
        private static float Root(float v) => v > 0f ? MathF.Min(1.5f, MathF.Sqrt(v)) : 0f;

        internal void Follow(in GroundLevels goal, float t)
        {
            Gravel += (goal.Gravel - Gravel) * t;
            Earth += (goal.Earth - Earth) * t;
            Mud += (goal.Mud - Mud) * t;
            Sand += (goal.Sand - Sand) * t;
            Snow += (goal.Snow - Snow) * t;
            Hard += (goal.Hard - Hard) * t;
        }

        internal readonly float Sum => Gravel + Earth + Mud + Sand + Snow + Hard;
    }

    /// <summary>
    /// Something that struck once. The sound thread does not see every step, so a blow is counted, not switched on and off: whoever sees
    /// another number than before has one to play.
    /// </summary>
    public struct Blow
    {
        public int Count;
        /// <summary>0 to 1.</summary>
        public float Strength;

        public void Strike(float strength)
        {
            if (!(strength > 0f)) return;
            Strength = MathF.Min(1f, strength);
            Count++;
        }
    }

    /// <summary>What is heard of the drive besides the engine. Made by <see cref="TruckEar"/>.</summary>
    public struct DrivingSound
    {
        /// <summary>Teeth that meet in a second: first pair of the gearbox, pair of the gear that is in, transfer case, axles.</summary>
        public float InputTeeth, PairTeeth, TransferTeeth, AxleTeeth;
        /// <summary>What the teeth of the gearbox and those behind it carry, 0 to 1. More than 1 for the straight teeth of the reverse gear.</summary>
        public float GearboxLoad, AxleLoad;
        /// <summary>How fast the treads run, m/s, on average.</summary>
        public float Tread;
        /// <summary>Loudness of the wheels that roll and of those that slide.</summary>
        public GroundLevels Roll, Slide;
        /// <summary>How much the motor of the winch is switched on, 0 to 1, and how fast the pull of the cable changes, share of the most a second.</summary>
        public float WinchReel, CableWork;
        /// <summary>The play in the drivetrain when the load changes direction; a gear going out and in; a spring at its upper and its lower end; cargo that shifts.</summary>
        public Blow Clunk, GearOut, GearIn, Stop, Droop, Cargo;
        /// <summary>Only of an engine that can stall: it comes to rest and falls back in its mounts; the starter puts its wheel into the flywheel, and takes it out.</summary>
        public Blow Halt, Starter;
        /// <summary>Only with the sounds of the place, on trial: how much the wheels stir water, and how much mud they fling against the mudguards, 0 to 1.</summary>
        public float Water, Clods;
        /// <summary>Cable, logs, play and springs, on trial, see <see cref="TruckEar.Haul"/>. Else all 0.</summary>
        public HaulSound Haul;
    }
}
