using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The lists of places and jobs as an asset. It is only read; who wants it gets a copy, as with <see cref="Vehicle"/>.</summary>
    [CreateAssetMenu(menuName = "Offroad/Work")]
    public class Work : ScriptableObject
    {
        [SerializeField] private WorkList list;

        public WorkList Copy() => list.Copy();

        /// <summary>What is wrong with the lists and how to mend it, or null.</summary>
        /// <param name="cargo">Without problems of its own.</param>
        public static string Problem(Work work, Land land, CargoTypes cargo)
        {
            if (work == null) return "The scene has no list of places and jobs (TestTrack.work, normally Assets/Offroad/Content/Work.asset). In Unity, choose Offroad > Create Test Scene, which sets it again.";
            List<string> problems = work.list == null ? new List<string> { "everything" } : work.list.Problems(land, cargo.Copy());
            return problems.Count == 0 ? null : $"{work.name} (Work) has values that cannot be: {string.Join("; ", problems)}. Change them in the Inspector.";
        }
    }
}
