using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Which parts the truck was built with, and what it takes to change them. On trial: switched on by a line in the settings of development
    /// builds. Another part is fitted by saving the game with it and building the scene again, the same way as after a restart; so cargo, trailer
    /// and job come back the way that is tested anyway, and there is no second one. docs/plans/truck-parts.md.
    /// </summary>
    public class Garage
    {
        private const float Slow = 0.3f; // m/s, as for the trailer
        private const float Upright = 0.7f; // of the truck's up, as for the trailer

        public TruckController truck;
        public Winch winch;
        public GameSave save;

        private readonly Workshop _built; // never changed: what stands in the scene

        public readonly PartList Parts;
        /// <summary>The truck without any part.</summary>
        public readonly VehicleSpec Factory;
        /// <summary>The description the truck in the scene was built from.</summary>
        public readonly VehicleSpec Truck;

        private static bool Wanted => Options.Is(Option.FitParts);

        private Garage(PartList parts, VehicleSpec factory, IEnumerable<string> fitted)
        {
            Parts = parts;
            Factory = factory;
            _built = new Workshop(parts, factory, true);
            List<string> lost = _built.Restore(null, fitted);
            if (lost.Count > 0) Debug.LogWarning("Garage: these saved parts do not exist or fit any more, so the truck is without them: " + string.Join(", ", lost));
            Truck = _built.Build();
        }

        /// <summary>Before the truck is built. With the trial off the truck is the factory's, and the saved parts stay in the file for later.</summary>
        /// <returns>Null where there is no garage: in releases, or when the list of parts cannot be used.</returns>
        public static Garage Begin(VehicleSpec factory, TruckParts parts, Land land)
        {
            if (!NewInterface.CanChange) return null;
            string problem = TruckParts.Problem(parts);
            if (problem == null) return new Garage(parts.Copy(), factory, Wanted ? GameSave.ReadParts(factory.Id, land) : Array.Empty<string>());
            Debug.LogWarning("No garage: " + problem);
            return null;
        }

        /// <summary>The part in this place of the truck in the scene, or null for the factory's own.</summary>
        public string In(PartSlot slot) => _built.In(slot);

        /// <summary>A copy to try parts on. Nothing happens to the truck.</summary>
        public Workshop Try() => _built.Copy();

        /// <summary>The truck in the scene is not the one it should be: the trial was switched on or off since it was built.</summary>
        public bool Stale
        {
            get
            {
                var should = new Workshop(Parts, Factory, true);
                if (Wanted) should.Restore(null, save.Parts);
                return !should.Fitted.SequenceEqual(_built.Fitted);
            }
        }

        /// <summary>Why nobody can work on the truck now, or null.</summary>
        public string Blocked()
        {
            if (!save.Saving) return Texts.GarageUnsaved;
            if (Mathf.Abs(truck.State.Speed) > Slow) return Texts.GarageMoving;
            if (truck.transform.up.y < Upright) return Texts.GarageLies;
            return winch.Hooked ? Texts.GarageHooked : null; // the cable only fits a truck that stands exactly where it stood
        }

        /// <summary>Saves the game with these parts on the truck. When it worked, the scene has to be built again at once.</summary>
        /// <param name="wish">From <see cref="Try"/>, changed.</param>
        /// <returns>Null, or why not; then everything is as it was.</returns>
        public string Fit(Workshop wish)
        {
            string why = Blocked() ?? (Stale ? Texts.GarageOld : null);
            if (why != null) return why;
            why = save.Fit(wish.Fitted.ToArray());
            if (why == null) return null;
            Debug.LogWarning("Garage: " + why);
            return Texts.GarageUnsaved;
        }

        /// <summary>For a truck that is <see cref="Stale"/>: saves everything else, so that the scene can be built again.</summary>
        /// <returns>Null when it is on the disk. Else why not, for the player; building again would then lose what was not saved.</returns>
        public string Renew()
        {
            string why = Blocked();
            if (why != null) return why;
            why = save.Leave();
            if (why == null) return null;
            Debug.LogWarning("Garage: the truck stays as it is: " + why);
            return Texts.GarageStays;
        }
    }
}
