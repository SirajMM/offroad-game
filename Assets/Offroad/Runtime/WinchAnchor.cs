using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>Something the winch can hook to: a tree, a post or a big rock.</summary>
    public class WinchAnchor : MonoBehaviour
    {
        /// <summary>Every anchor that is switched on.</summary>
        public static readonly List<WinchAnchor> All = new List<WinchAnchor>();

        /// <summary>The same on things that move, on trial: they are found by the winch and by nobody else. docs/plans/winch-moving.md.</summary>
        public static readonly List<WinchAnchor> Moving = new List<WinchAnchor>();

        /// <summary>What it is fixed to and moves with, directly below it in the scene, or null for everything that stands still. The cable leaves to the front of the anchor.</summary>
        [NonSerialized] public Rigidbody carrier;

        /// <summary>The cable of a winch has it, see CableBetween.Holds. The winch says so, for one that moves.</summary>
        public bool Pulled { get; set; }
        /// <summary>What it is fixed to was set down somewhere else or is gone. The cable does not come along.</summary>
        public event Action Left;

        public Collider solid;
        [Tooltip("Where the cable goes round, metres above the ground.")]
        public float height = 0.9f;
        [Tooltip("Radius of the trunk or post there. 0 hooks onto the surface instead, for rocks.")]
        public float radius;

        private void OnEnable() => (carrier is null ? All : Moving).Add(this);
        private void OnDisable()
        {
            if (carrier is null) { All.Remove(this); return; } // asked like this it still knows while both are taken away
            Moving.Remove(this);
            LetGo();
        }

        /// <inheritdoc cref="Left"/>
        public void LetGo() => Left?.Invoke();

        /// <summary>A hook on something that moves, there from now on.</summary>
        public static WinchAnchor On(Rigidbody carrier, Vector3 place, Vector3 facing)
        {
            var o = new GameObject("Winch hook");
            o.SetActive(false); // it has to know what it is fixed to before it is listed
            o.layer = carrier.gameObject.layer;
            o.transform.SetParent(carrier.transform, false);
            o.transform.localPosition = place;
            o.transform.localRotation = Quaternion.LookRotation(facing);
            var anchor = o.AddComponent<WinchAnchor>();
            anchor.carrier = carrier;
            anchor.height = 0f;
            o.SetActive(true);
            return anchor;
        }

        public Vector3 Centre => transform.position + transform.up * height;

        public Vector3 HookPoint(Vector3 from)
        {
            if (carrier != null) return transform.position;
            if (radius <= 0f) return solid.ClosestPoint(new Vector3(from.x, Mathf.Max(from.y, transform.position.y + height), from.z));
            return Centre + Vector3.ProjectOnPlane(from - Centre, transform.up).normalized * radius;
        }
    }
}
