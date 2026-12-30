using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The list of parts for the garage on trial, as an asset. It is only read; who wants it gets a copy, as with <see cref="CargoTypes"/>.</summary>
    [CreateAssetMenu(menuName = "Offroad/Parts")]
    public class TruckParts : ScriptableObject
    {
        [SerializeField] private PartList list;

        public PartList Copy() => list.Copy();

        /// <summary>What is wrong with the list and how to mend it, or null. The game starts without it: only the garage needs parts.</summary>
        public static string Problem(TruckParts parts)
        {
            if (parts == null) return "The scene has no list of parts (TestTrack.parts, normally Assets/Offroad/Content/Parts.asset). In Unity, choose Offroad > Create Test Scene, which sets it again.";
            List<string> problems = parts.list == null ? new List<string> { "everything" } : parts.list.Problems();
            return problems.Count == 0 ? null : $"{parts.name} (TruckParts) has values that cannot be: {string.Join("; ", problems)}. Change them in the Inspector.";
        }
    }
}
