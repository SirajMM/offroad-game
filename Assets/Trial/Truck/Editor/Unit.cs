using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Unity's own "normalized" gives nothing back for vectors shorter than 0.01 mm. Cross products of small triangles and of small
    /// steps on a bent sheet are far shorter, and would lose their direction.
    /// </summary>
    public static class UnitLength
    {
        public static Vector3 Unit(this Vector3 v)
        {
            // Large first: squares of very small numbers would be lost.
            float most = Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));
            if (most < 1e-30f) return new Vector3(0f, 0f, 0f);
            v = v / most;
            return v / Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
        }

        public static Vector2 Unit(this Vector2 v)
        {
            float most = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
            if (most < 1e-30f) return new Vector2(0f, 0f);
            v = v / most;
            return v / Mathf.Sqrt(v.x * v.x + v.y * v.y);
        }
    }
}
