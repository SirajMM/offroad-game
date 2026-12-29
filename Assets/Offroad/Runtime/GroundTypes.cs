using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The list of grounds as an asset. It is only read; who wants it gets a copy, as with <see cref="Vehicle"/>.</summary>
    [CreateAssetMenu(menuName = "Offroad/Grounds")]
    public class GroundTypes : ScriptableObject
    {
        [SerializeField] private GroundList list;

        public GroundList Copy() => list.Copy();

        /// <summary>What is wrong with the list and how to mend it, or null.</summary>
        public static string Problem(GroundTypes grounds)
        {
            if (grounds == null) return "The scene has no list of grounds (TestTrack.grounds, normally Assets/Offroad/Content/Grounds.asset). In Unity, choose Offroad > Create Test Scene, which sets it again.";
            List<string> problems = grounds.list == null ? new List<string> { "everything" } : grounds.list.Problems();
            return problems.Count == 0 ? null : $"{grounds.name} (GroundTypes) has values that cannot be: {string.Join("; ", problems)}. Change them in the Inspector.";
        }
    }
}
