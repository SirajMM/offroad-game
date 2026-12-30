using System;
using System.Collections.Generic;
using System.Linq;

namespace Offroad.Core
{
    /// <summary>Where a part goes. A truck has one of each. The number is kept in saved games and assets, so new ones go to the end.</summary>
    public enum PartSlot { Engine, Gears, Tyres, Winch }

    /// <summary>What a part can change. New ones go to the end, and into <see cref="Workshop"/>.</summary>
    public enum PartValue { Torque, Clutch, FinalDrive, LowRange, TyreRadius, TyreWidth, TyreInertia, TyreStiffness, WinchPull, WinchSpeed }

    [Serializable]
    public class PartChange
    {
        public PartValue Value;
        /// <summary>Times what the truck has from the factory.</summary>
        public float Factor;
        /// <summary>Address of the page the value was read on, or empty: set by judgement, for the test.</summary>
        public string Source = "";

        public PartChange Copy() => (PartChange)MemberwiseClone();
    }

    /// <summary>Something to fit to a truck that changes how it drives. What it does to the simulation is all it does; there is no other rating.</summary>
    [Serializable]
    public class TruckPart
    {
        /// <summary>A price of 0 would be a gift. This says that nobody has decided yet, and it cannot be bought.</summary>
        public const int NoPrice = -1;

        /// <summary>Saved games name it. Small letters, digits and dashes.</summary>
        public string Id;
        public string Name;
        public PartSlot Slot;
        public int Price = NoPrice;
        /// <summary>What the truck gets heavier, kg; negative when it gets lighter.</summary>
        public float Weight;
        /// <summary>As with <see cref="PartChange.Source"/>.</summary>
        public string WeightSource = "";
        /// <summary>The trucks it fits, by ID. Empty: all.</summary>
        public string[] Fits = Array.Empty<string>();
        /// <summary>A part that has to be fitted too, by ID, or empty.</summary>
        public string Needs = "";
        public PartChange[] Changes = Array.Empty<PartChange>();

        /// <summary>At least one of its values has no source. Such a part is a trial part, and the player is told.</summary>
        public bool Judged => (Weight != 0f && string.IsNullOrEmpty(WeightSource)) || Changes.Any(c => string.IsNullOrEmpty(c.Source));

        public TruckPart Copy()
        {
            var copy = (TruckPart)MemberwiseClone();
            copy.Fits = (string[])Fits.Clone();
            copy.Changes = Array.ConvertAll(Changes, c => c.Copy());
            return copy;
        }
    }

    [Serializable]
    public class PartList
    {
        public TruckPart[] All = Array.Empty<TruckPart>();

        public PartList Copy() => new PartList { All = Array.ConvertAll(All, p => p.Copy()) };

        public TruckPart Find(string id) => Array.Find(All, p => p.Id == id);

        /// <summary>What cannot be, in words. Whether a truck can be built with a part is asked of <see cref="Workshop.Build"/>.</summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            if (!Ids.Check(All, p => p.Id, "Parts", found)) return found;
            foreach (TruckPart p in All)
            {
                void Need(bool ok, string what) { if (!ok) found.Add($"{p.Id}: {what}"); }
                Need(!string.IsNullOrWhiteSpace(p.Name), "Name");
                Need(Enum.IsDefined(typeof(PartSlot), p.Slot), "Slot");
                Need(p.Price >= 0 || p.Price == TruckPart.NoPrice, "Price");
                Need(p.Weight > -5000f && p.Weight < 5000f, "Weight");
                Need(p.Fits != null && p.Fits.All(Ids.Valid), "Fits: " + Ids.Rule);
                TruckPart needed = string.IsNullOrEmpty(p.Needs) ? null : Find(p.Needs);
                Need(string.IsNullOrEmpty(p.Needs) || (needed != null && needed.Slot != p.Slot), "Needs: another part, for another place");
                Need(p.Changes != null && p.Changes.All(c => c != null && Enum.IsDefined(typeof(PartValue), c.Value) && c.Factor > 0.1f && c.Factor < 10f), "Changes");
                Need(Page(p.WeightSource) && (p.Changes == null || p.Changes.All(c => c == null || Page(c.Source))), "Source: the address of a page, or empty");
                Need(p.Changes != null && (p.Changes.Length > 0 || p.Weight != 0f), "Changes: it does nothing");
                Need(p.Changes == null || p.Changes.Where(c => c != null).Select(c => c.Value).Distinct().Count() == p.Changes.Length, "Changes: the same value twice");
            }
            return found;
        }

        private static bool Page(string source) => string.IsNullOrEmpty(source) || source.StartsWith("https://", StringComparison.Ordinal);
    }

    /// <summary>What a player owns and has on one truck, and what may be done with it. Every refusal says why.</summary>
    public class Workshop
    {
        private readonly PartList _list;
        private readonly VehicleSpec _factory;
        private readonly bool _lent;
        private readonly HashSet<string> _owned = new HashSet<string>();
        private readonly SortedDictionary<PartSlot, string> _fitted = new SortedDictionary<PartSlot, string>(); // always in the same order

        /// <param name="lent">For the garage on trial: every part may be fitted without owning it, because nobody has decided yet what parts cost.</param>
        public Workshop(PartList list, VehicleSpec factory, bool lent = false)
        {
            _list = list;
            _factory = factory;
            _lent = lent;
        }

        /// <summary>For trying what would happen. What is done to the copy does not touch this one.</summary>
        public Workshop Copy()
        {
            var copy = new Workshop(_list, _factory, _lent);
            copy._owned.UnionWith(_owned);
            foreach (KeyValuePair<PartSlot, string> f in _fitted) copy._fitted[f.Key] = f.Value;
            return copy;
        }

        public IEnumerable<string> Owned => _owned.OrderBy(id => id, StringComparer.Ordinal);
        public IEnumerable<string> Fitted => _fitted.Values;
        public bool Owns(string id) => _owned.Contains(id);
        private bool Has(string id) => _lent || _owned.Contains(id);
        public string In(PartSlot slot) => _fitted.TryGetValue(slot, out string id) ? id : null;

        /// <returns>Null when it was bought, or why not; then the money is untouched.</returns>
        public string Buy(string id, ref int money)
        {
            TruckPart part = _list.Find(id);
            if (part == null) return "there is no such part";
            if (_owned.Contains(id)) return "you have it already";
            if (part.Price == TruckPart.NoPrice) return "it has no price yet";
            if (part.Price > money) return $"${part.Price - money} short";
            money -= part.Price;
            _owned.Add(id);
            return null;
        }

        /// <returns>Null when it is fitted now, or why not; then the truck is as it was.</returns>
        public string Fit(string id)
        {
            TruckPart part = _list.Find(id);
            if (part == null || !Has(id)) return "you do not have it";
            if (part.Fits.Length > 0 && !part.Fits.Contains(_factory.Id)) return "it does not fit this truck";
            if (!string.IsNullOrEmpty(part.Needs) && !_fitted.ContainsValue(part.Needs)) return $"it needs the {_list.Find(part.Needs).Name}";
            string before = In(part.Slot);
            string needing = Needing(before);
            if (before != id && needing != null) return $"the {needing} needs what is there now";
            _fitted[part.Slot] = id;
            List<string> problems = Build().Problems();
            if (problems.Count == 0) return null;
            if (before == null) _fitted.Remove(part.Slot); else _fitted[part.Slot] = before;
            return "the truck cannot be built with it: " + problems[0];
        }

        /// <returns>Null when the truck has what it had from the factory there, or why not.</returns>
        public string TakeOff(PartSlot slot)
        {
            string id = In(slot), needing = Needing(id);
            if (needing != null) return $"the {needing} needs it";
            _fitted.Remove(slot);
            List<string> problems = Build().Problems();
            if (problems.Count == 0) return null;
            _fitted[slot] = id;
            return "the truck cannot be built without it: " + problems[0];
        }

        private string Needing(string id) => id == null ? null : _fitted.Values.Select(_list.Find).FirstOrDefault(p => p.Needs == id)?.Name;

        /// <summary>For a saved game. What there is no more, or cannot be fitted, is left out and named; the player keeps what can be kept.</summary>
        public List<string> Restore(IEnumerable<string> owned, IEnumerable<string> fitted)
        {
            var lost = new List<string>();
            _owned.Clear();
            _fitted.Clear();
            foreach (string id in owned ?? Array.Empty<string>()) if (_list.Find(id) != null) _owned.Add(id); else lost.Add(id ?? "");
            var left = (fitted ?? Array.Empty<string>()).Where(id => id != null).Distinct().ToList();
            for (bool more = true; more;) // one that needs another may come first
            {
                more = false;
                foreach (string id in left.ToArray())
                    if (_list.Find(id) != null && Has(id) && In(_list.Find(id).Slot) == null && Fit(id) == null) { left.Remove(id); more = true; }
            }
            foreach (string id in left) if (!lost.Contains(id)) lost.Add(id);
            return lost;
        }

        /// <summary>The truck with its parts, always worked out anew from the factory's description, so that nothing adds up over time.</summary>
        public VehicleSpec Build()
        {
            VehicleSpec v = _factory.Copy();
            foreach (string id in _fitted.Values)
            {
                TruckPart part = _list.Find(id);
                v.KerbMass += part.Weight;
                v.DesignMass += part.Weight;
                foreach (PartChange c in part.Changes) Change(v, c.Value, c.Factor);
            }
            return v;
        }

        private static void Change(VehicleSpec v, PartValue value, float by)
        {
            switch (value)
            {
                case PartValue.Torque: for (int i = 0; i < v.Powertrain.TorqueCurve.Length; i++) v.Powertrain.TorqueCurve[i] *= by; break;
                case PartValue.Clutch: v.Powertrain.ClutchTorque *= by; break;
                case PartValue.FinalDrive: v.Powertrain.FinalDrive *= by; break;
                case PartValue.LowRange: v.Powertrain.LowRange *= by; break;
                case PartValue.TyreRadius: v.Tyre.Radius *= by; break;
                case PartValue.TyreWidth: v.Tyre.Width *= by; break;
                case PartValue.TyreInertia: v.Tyre.Inertia *= by; break;
                case PartValue.TyreStiffness: v.Tyre.Stiffness *= by; break;
                case PartValue.WinchPull: v.Winch.Motor.MaxPull *= by; v.Winch.Motor.MaxHold *= by; break;
                case PartValue.WinchSpeed: v.Winch.Motor.LineSpeed *= by; v.Winch.Motor.SlackSpeed *= by; v.Winch.Motor.LetOutSpeed *= by; break;
                default: throw new ArgumentOutOfRangeException(nameof(value), value, "a part changes something the workshop does not know");
            }
        }
    }
}
