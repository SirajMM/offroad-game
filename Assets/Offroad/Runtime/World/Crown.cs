using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// What a tree covers when one looks past it: a cone of boughs, thin at its edge, and the trunk below. For whoever needs to know what hides something and cannot ask the
    /// colliders, because only trunks are solid, or the picture, because looking at it takes too long. docs/plans/menu-camera.md.
    /// </summary>
    public struct Crown
    {
        public Vector3 Foot;
        /// <summary>Of the widest boughs, m. The lowest hang <see cref="Low"/> m above the foot, the tip is at <see cref="High"/>.</summary>
        public float Radius, Low, High;

        private const float Trunk = 0.28f; // m, a little more than the thickest

        /// <summary>How much of the line between two places the tree covers: 0 nothing, 1 all.</summary>
        public float Covers(Vector3 from, Vector3 to)
        {
            float x = to.x - from.x, z = to.z - from.z, long2 = x * x + z * z, fx = Foot.x - from.x, fz = Foot.z - from.z;
            float at = long2 > 0.0001f ? (fx * x + fz * z) / long2 : 0f, near = Mathf.Clamp01(at), ox = fx - x * near, oz = fz - z * near;
            if (ox * ox + oz * oz >= Radius * Radius) return 0f;
            // The line can go in below the middle and out above it, so it is asked at three places.
            float half = Radius * 0.6f / Mathf.Sqrt(Mathf.Max(long2, 0.01f)), deep = 0f;
            for (int i = -1; i <= 1; i++)
            {
                float t = Mathf.Clamp01(near + i * half), dx = fx - x * t, dz = fz - z * t, y = from.y + (to.y - from.y) * t - Foot.y, away = Mathf.Sqrt(dx * dx + dz * dz);
                if (y < 0f || y > High) continue;
                if (away < Trunk) return 1f;
                if (y >= Low) deep = Mathf.Max(deep, Radius * (High - y) / (High - Low) - away);
            }
            return Mathf.Clamp01(deep / (0.3f * Radius));
        }

        /// <summary>How far a place is from the boughs, m; less than 0 inside.</summary>
        public float Away(Vector3 place)
        {
            float dx = place.x - Foot.x, dz = place.z - Foot.z, y = place.y - Foot.y, away = Mathf.Sqrt(dx * dx + dz * dz);
            if (y > High + 1f) return y - High;
            if (y < Low) return Mathf.Max(away - Radius, Mathf.Min(Low - y, away - Trunk)); // below them it is free but for the trunk
            return away - Radius * Mathf.Clamp01((High - y) / (High - Low));
        }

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
                if (Close(t.position, place, reach)) into.Add(Fir(t.position, t.localScale.x, 1f));
            }
        }

        internal static bool Close(Vector3 a, Vector3 b, float reach) => (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z) < reach * reach;

        /// <summary>One of the firs that <see cref="Scenery"/> makes.</summary>
        internal static Crown Fir(Vector3 foot, float size, float wide) => new Crown { Foot = foot, Radius = 3.4f * size * wide, Low = 0.9f * size, High = 10.4f * size };
    }
}
