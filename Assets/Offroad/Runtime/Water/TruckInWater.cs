using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The truck in water, and an engine that stops when it breathes some.</summary>
    [DefaultExecutionOrder(10)] // after the truck's own step
    public class TruckInWater : InWater
    {
        [Tooltip("Where the engine takes in its air, local metres.")]
        public Vector3 intake = new Vector3(Wading.UsualIntake.X, Wading.UsualIntake.Y, Wading.UsualIntake.Z);

        public readonly DrownedEngine Engine = new DrownedEngine();
        /// <summary>Ticks of the clock of the processor that the water took, for tests to set to 0 and read.</summary>
        public long Spent;
        private TruckController _truck;

        protected override void Awake()
        {
            base.Awake();
            _truck = GetComponent<TruckController>();
        }

        protected override int WheelCount => _truck.WheelCount;
        protected override float Hangs(int wheel) => _truck.suspension.Travel * (1f - Mathf.Min(1f, _truck.WheelState(wheel).Compression));

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            Push(dt);
            Spent += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            if (Waters.All.Count == 0) return;
            Vector3 mouth = transform.TransformPoint(intake);
            Waters there = Waters.At(mouth);
            bool dead = Engine.Dead;
            Engine.Step(there != null && mouth.y < there.level, dt);
            if (Engine.Dead && !dead) _truck.Swallow();
            _truck.EngineDead = Engine.Dead;
        }
    }
}
