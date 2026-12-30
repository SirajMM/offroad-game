using System;
using System.Collections.Generic;
using Offroad.Core;

namespace Offroad.Saving
{
    /// <summary>
    /// Everything that is kept between two sessions, as plain values. Things are named by IDs that never change, not by their
    /// place in a list or the name on screen. New fields need no new version: an old file leaves them at the value written here.
    /// See docs/save-system.md.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Raise it only when old data has to be converted, and add the step to <see cref="SaveUpgrade"/>.</summary>
        public const int Newest = 1;

        public int Version = Newest;
        public PlayerSave Player = new PlayerSave();
        public List<VehicleSave> Vehicles = new List<VehicleSave>();
        /// <summary>ID of the vehicle the player drives.</summary>
        public string Driving = "";
        public JobSave Job = new JobSave();
        public RouteSave Route = new RouteSave();
        /// <summary>In the same file as the truck: a coupled trailer and its truck have to be of one moment, also when saving is cut off.</summary>
        public TrailerSave Trailer = new TrailerSave();

        public VehicleSave Vehicle(string id) => Vehicles.Find(v => v.Id == id);
    }

    [Serializable]
    public class PlayerSave
    {
        public int Money, JobsDone;
        public List<BestSave> Best = new List<BestSave>();
    }

    [Serializable]
    public class BestSave
    {
        public string Job = "";
        public int Pay;
    }

    [Serializable]
    public class VehicleSave
    {
        public string Id = "", Type = "", Map = "";
        /// <summary>False when only the setup is known, as in progress from before there was a file.</summary>
        public bool Placed;
        public float X, Y, Z;                        // m, in the world
        public float TurnX, TurnY, TurnZ, TurnW = 1f; // quaternion
        /// <summary>
        /// How deep each wheel has sunk, m. This cannot be worked out again: it depends on how the truck got there. How far the
        /// springs are pushed in, the wheel loads and the balance can, so they are not here.
        /// </summary>
        public float[] Sink = Array.Empty<float>();
        /// <summary>
        /// How the tyres of a standing truck are stretched, three values for each wheel, m. Empty when it was moving. On rocks the wheels
        /// push against each other; without this the truck would shift by some centimetres.
        /// </summary>
        public float[] Stretch = Array.Empty<float>();
        /// <summary>
        /// Load on each wheel, N, and mass with cargo, kg, of a standing truck. Only to compare: when a rock carries part of the truck,
        /// they show that ground and springs are still the same.
        /// </summary>
        public float[] Load = Array.Empty<float>();
        public float Mass;
        public bool AllWheelDrive, DiffLock, Handbrake;
        public int Gears; // GearMode
        public WinchSave Winch = new WinchSave();
        public SetupSave Setup = new SetupSave();
        /// <summary>
        /// Parts fitted in the garage, by ID. Empty: as it came from the factory. Never changed by a game that does not use them, such as one with
        /// the garage switched off, so they are there again when it is switched on.
        /// </summary>
        public string[] Parts = Array.Empty<string>();
        /// <summary>Litres burned since the tank was full; 0 is a full one, as in every file from before there was a tank. Stays as it is while the tank is switched off.</summary>
        public float FuelUsed;
    }

    /// <summary>
    /// What the winch is hooked to. Trees, rocks and posts have no names, but they never move, so their place tells them apart.
    /// </summary>
    [Serializable]
    public class WinchSave
    {
        public bool Hooked;
        public float AnchorX, AnchorY, AnchorZ; // m, the foot of the tree, rock or post
        public float HookX, HookY, HookZ;       // m, where the hook holds it
        public float Length;                    // m of cable
        /// <summary>
        /// The trunks the cable lies against, from the hook on, four values each: x and z of its middle, m, the side it passes, and how far it
        /// goes round, radians. Empty for a straight cable, as in every file from before this.
        /// </summary>
        public float[] Around = Array.Empty<float>();
    }

    [Serializable]
    public class SetupSave
    {
        public int Preset;
        public float Travel, Frequency, Bump, Rebound, AntiRoll, Pressure;
        /// <summary>Practice logs on the bed, when there is no job.</summary>
        public int Logs;
    }

    /// <summary>The job being done. Without an ID there is none.</summary>
    [Serializable]
    public class JobSave
    {
        public string Id = "", Vehicle = "";
        /// <summary>The cargo is on the bed. Loading and unloading that were not finished start again.</summary>
        public bool Loaded;
        public float Condition = 1f, Clock;
        public int Tows;
        /// <summary>
        /// How far the cargo has slid on the bed, m, to the right and to the front, and what is left of the lashings. A file from before
        /// this has none of it: the cargo then lies lashed where it was loaded.
        /// </summary>
        public float SlidX, SlidZ, Lashing = 1f;
        /// <summary>The cargo lies on the trailer, not on the truck. False in every file from before that.</summary>
        public bool OnTrailer;
    }

    /// <summary>The route chosen on the map.</summary>
    [Serializable]
    public class RouteSave
    {
        public string Id = "";
        public float Driven; // m
        public bool Finished;
    }
}
