using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>Something the winch can hook to: a tree, a post or a big rock.</summary>
    public class WinchAnchor : MonoBehaviour
    {
        /// <summary>Every anchor that is switched on.</summary>
        public static readonly List<WinchAnchor> All = new List<WinchAnchor>();

        public Collider solid;
        [Tooltip("Where the cable goes round, metres above the ground.")]
        public float height = 0.9f;
        [Tooltip("Radius of the trunk or post there. 0 hooks onto the surface instead, for rocks.")]
        public float radius;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public Vector3 Centre => transform.position + transform.up * height;

        public Vector3 HookPoint(Vector3 from)
        {
            if (radius <= 0f) return solid.ClosestPoint(new Vector3(from.x, Mathf.Max(from.y, transform.position.y + height), from.z));
            return Centre + Vector3.ProjectOnPlane(from - Centre, transform.up).normalized * radius;
        }
    }
}
