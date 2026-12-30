using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Lets water lift a truck and hold it back, and stops an engine that breathes it. On trial: only the test "water" puts it on a truck.</summary>
    [DefaultExecutionOrder(10)] // after the truck's own step
    public class TruckInWater : MonoBehaviour
    {
        public WetPart[] parts;
        [Tooltip("Where the engine takes in its air, local metres.")]
        public Vector3 intake;

        public readonly DrownedEngine Engine = new DrownedEngine();
        /// <summary>N, in the last step: how much the water lifts, and what else it does to the truck.</summary>
        public float Lift { get; private set; }
        public Vector3 Drag { get; private set; }

        private TruckController _truck;
        private Rigidbody _body;

        private void Awake()
        {
            _truck = GetComponent<TruckController>();
            _body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            Lift = 0f;
            Drag = Vector3.zero;
            if (Waters.All.Count == 0) return;
            float dt = Time.fixedDeltaTime, share = _body.mass / parts.Length;
            Quaternion turn = transform.rotation;
            int first = parts.Length - _truck.WheelCount;
            for (int i = 0; i < parts.Length; i++)
            {
                WetPart part = parts[i];
                var local = new Vector3(part.Centre.X, part.Centre.Y, part.Centre.Z);
                if (i >= first) local.y -= _truck.suspension.Travel * (1f - Mathf.Min(1f, _truck.WheelState(i - first).Compression));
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
            Vector3 mouth = transform.TransformPoint(intake);
            Waters there = Waters.At(mouth);
            Engine.Step(there != null && mouth.y < there.level, dt);
            _truck.EngineDead = Engine.Dead;
        }
    }
}
