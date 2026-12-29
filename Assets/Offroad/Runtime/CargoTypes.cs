using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The list of cargos as an asset. It is only read; who wants it gets a copy, as with <see cref="Vehicle"/>.</summary>
    [CreateAssetMenu(menuName = "Offroad/Cargo")]
    public class CargoTypes : ScriptableObject
    {
        [SerializeField] private CargoList list;

        public CargoList Copy() => list.Copy();

        /// <summary>What is wrong with the list and how to mend it, or null.</summary>
        public static string Problem(CargoTypes cargo)
        {
            if (cargo == null) return "The scene has no list of cargos (TestTrack.cargo, normally Assets/Offroad/Content/Cargo.asset). In Unity, choose Offroad > Create Test Scene, which sets it again.";
            List<string> problems = cargo.list == null ? new List<string> { "everything" } : cargo.list.Problems();
            return problems.Count == 0 ? null : $"{cargo.name} (CargoTypes) has values that cannot be: {string.Join("; ", problems)}. Change them in the Inspector.";
        }
    }
}
