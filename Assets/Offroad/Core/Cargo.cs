using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>What a cargo looks like on the bed. The number is kept in the asset, so new ones go to the end.</summary>
    public enum CargoKind { Logs, Crates, Barrels, Stone, RadioParts }

    /// <summary>Something to carry. There are no standard values, so that a forgotten one is found by <see cref="CargoList.Problems"/>.</summary>
    [Serializable]
    public class Cargo
    {
        /// <summary>Jobs name it. Small letters, digits and dashes.</summary>
        public string Id;
        /// <summary>Shown to the player.</summary>
        public string Name;
        /// <summary>Only the look. Different cargos may share it.</summary>
        public CargoKind Kind;
        /// <summary>kg.</summary>
        public float Mass;
        /// <summary>m, its middle above the truck's origin.</summary>
        public float Height;
        /// <summary>How fast it breaks once it shifts; 1 is a normal crate.</summary>
        public float Fragility;

        public Cargo Copy() => (Cargo)MemberwiseClone();
    }

    /// <summary>Every cargo of the game. The values are set by judgement; the limits of the lashing are in <see cref="CargoState"/>.</summary>
    [Serializable]
    public class CargoList
    {
        public Cargo[] All;

        /// <summary>Null when there is none with this ID.</summary>
        public Cargo Find(string id) => Array.Find(All, c => c.Id == id);

        /// <summary>A copy that shares nothing with this one.</summary>
        public CargoList Copy() => new CargoList { All = Array.ConvertAll(All, c => c.Copy()) };

        /// <summary>What cannot be, in words; empty when all is well. Conditions are written so that "not a number" fails them.</summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            if (!Ids.Check(All, c => c.Id, "Cargo", found)) return found;
            foreach (Cargo c in All)
            {
                void Need(bool ok, string what) { if (!ok) found.Add($"{c.Id}: {what}"); }
                Need(!string.IsNullOrWhiteSpace(c.Name), "Name");
                Need(Enum.IsDefined(typeof(CargoKind), c.Kind), "Kind: there is no such look");
                Need(c.Mass >= 1f && c.Mass <= 100000f, "Mass");
                Need(c.Height > 0f && c.Height < 5f, "Height");
                Need(c.Fragility >= 0f && c.Fragility <= 100f, "Fragility");
            }
            return found;
        }
    }

    /// <summary>The names by which descriptions and saved games refer to each other.</summary>
    internal static class Ids
    {
        public const string Rule = "small letters, digits and dashes";

        public static bool Valid(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return false;
            return true;
        }

        /// <summary>Finds an empty list, empty places in it, and IDs that are wrong or used twice. False when the list cannot be used.</summary>
        public static bool Check<T>(T[] all, Func<T, string> id, string name, List<string> found) where T : class
        {
            if (all == null || all.Length == 0) { found.Add(name + ": the list is empty"); return false; }
            int before = found.Count;
            var seen = new HashSet<string>();
            for (int i = 0; i < all.Length; i++)
            {
                string its = all[i] == null ? null : id(all[i]);
                if (!Valid(its)) found.Add($"{name} {i + 1} of {all.Length}, Id: {Rule}");
                else if (!seen.Add(its)) found.Add($"{name}: the Id {its} is there twice");
            }
            return found.Count == before;
        }
    }
}
