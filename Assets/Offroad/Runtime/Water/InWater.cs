using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Lets water lift a body on wheels and hold it back, the same for the truck and for what it tows. On trial: only tests put it on something.</summary>
    public abstract class InWater : MonoBehaviour
    {
        /// <summary>From <see cref="Wading"/>, the wheels last.</summary>
        public WetPart[] parts;

        /// <summary>N, in the last step: how much the water lifts, and what else it does.</summary>
        public float Lift { get; private set; }
        public Vector3 Drag { get; private set; }

        private Rigidbody _body;

        protected virtual void Awake() => _body = GetComponent<Rigidbody>();

        protected abstract int WheelCount { get; }
        /// <summary>How far a wheel hangs below its place in the parts now, m.</summary>
        protected abstract float Hangs(int wheel);

        protected void Push(float dt)
        {
            Lift = 0f;
            Drag = Vector3.zero;
            if (Waters.All.Count == 0) return;
            float share = _body.mass / parts.Length;
            Quaternion turn = transform.rotation;
            int first = parts.Length - WheelCount;
            for (int i = 0; i < parts.Length; i++)
            {
                WetPart part = parts[i];
                var local = new Vector3(part.Centre.X, part.Centre.Y, part.Centre.Z);
                if (i >= first) local.y -= Hangs(i - first);
                Vector3 at = transform.TransformPoint(local);
                Waters water = Waters.At(at);
                if (water == null) continue;
                float half = Wading.HalfHeight(part.Size, transform.right.y, transform.up.y, transform.forward.y), under = Wading.Under(water.level - at.y, half);
                if (under <= 0f) continue;
                at.y -= (1f - under) * half; // the middle of what is under water
                Vector3 speed = Quaternion.Inverse(turn) * (_body.GetPointVelocity(at) - water.current);
                Point3 back = Wading.Drag(part, under, new Point3(speed.x, speed.y, speed.z), share, dt);
                Vector3 drag = turn * new Vector3(back.X, back.Y, back.Z);
                float lift = Wading.Lift(part, under);
                _body.AddForceAtPosition(Vector3.up * lift + drag, at);
                Lift += lift;
                Drag += drag;
            }
        }
    }
}
