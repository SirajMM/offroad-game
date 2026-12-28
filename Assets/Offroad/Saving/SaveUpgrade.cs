using System;
using Offroad.Core;

namespace Offroad.Saving
{
    /// <summary>Progress as the game kept it before there was a file: single values, best results by place in the list.</summary>
    public class OldProgress
    {
        /// <summary>The list of jobs as it was then. It never changes again, whatever happens to the jobs.</summary>
        public static readonly string[] Jobs =
        {
            "supplies-camp", "logs-depot", "fuel-drill", "stone-depot", "radio-ridge", "fuel-quarry", "samples-radio", "logs-radio",
        };

        public int Money, Done;
        public int[] Best = Array.Empty<int>();
        /// <summary>Null when the player never closed the setup panel.</summary>
        public SetupSave Setup;

        public bool Empty => Money == 0 && Done == 0 && Setup == null && Array.TrueForAll(Best, b => b == 0);

        public SaveData Convert(string vehicle, string type, string map)
        {
            var data = new SaveData();
            data.Player.Money = Money;
            data.Player.JobsDone = Done;
            for (int i = 0; i < Best.Length && i < Jobs.Length; i++)
                if (Best[i] > 0) data.Player.Best.Add(new BestSave { Job = Jobs[i], Pay = Best[i] });
            if (Setup == null) return data;
            data.Vehicles.Add(new VehicleSave { Id = vehicle, Type = type, Map = map, Setup = Setup });
            data.Driving = vehicle;
            return data;
        }
    }

    /// <summary>Brings older files to the newest layout, one version at a time.</summary>
    public static class SaveUpgrade
    {
        /// <summary>Good when the data can be used, Newer when it comes from a newer game and must not be touched.</summary>
        public static SaveState Judge(SaveData data)
            => data == null || data.Version < 1 ? SaveState.Damaged : data.Version > SaveData.Newest ? SaveState.Newer : SaveState.Good;

        public static void Run(SaveData data)
        {
            // Version 1 is the first. The next one adds here: if (data.Version == 1) { ...; data.Version = 2; }
            data.Version = SaveData.Newest;
        }
    }
}
