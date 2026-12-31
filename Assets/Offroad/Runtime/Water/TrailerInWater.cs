using UnityEngine;

namespace Offroad
{
    /// <summary>The trailer in water. It floats up sooner than the truck: it is lighter for its size.</summary>
    [DefaultExecutionOrder(10)] // after the trailer's own step
    public class TrailerInWater : InWater
    {
        private TrailerController _trailer;

        protected override void Awake()
        {
            base.Awake();
            _trailer = GetComponent<TrailerController>();
        }

        protected override int WheelCount => _trailer.WheelCount;
        protected override float Hangs(int wheel) => _trailer.spec.Suspension.Travel - _trailer.Compression(wheel);

        private void FixedUpdate() => Push(Time.fixedDeltaTime);
    }
}
