using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>The trees that are shown near a place, whichever forest that is: the streamed one of the large map, the new one on trial or the usual one.</summary>
    public static class Crowns
    {
        /// <summary>Those of the forest that is drawn at the moment, whichever that is, no further away than this. To be asked once in a while: it looks through all trees.</summary>
        public static void Near(Vector3 place, float reach, List<Crown> into)
        {
            into.Clear();
            var stream = Object.FindFirstObjectByType<WorldForest>();
            if (stream != null) { stream.Near(place, reach, into); return; }
            var trial = Object.FindFirstObjectByType<Trial.GroundLook>();
            if (trial != null && trial.Near(place, reach, into)) return;
            foreach (WinchAnchor tree in WinchAnchor.All)
            {
                if (tree.radius <= 0f || !tree.TryGetComponent(out LODGroup _)) continue;
                Transform t = tree.transform;
                if (Crown.Close(t.position, place, reach)) into.Add(Crown.Fir(t.position, t.localScale.x, 1f));
            }
        }
    }
}
