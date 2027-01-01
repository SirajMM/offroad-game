using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The small wheel that holds up the drawbar while the trailer is not coupled. It turns to wherever it is pushed, so it resists the same in every direction, with a share of what
    /// presses on it: that is what friction does under a ball, so the solver does the rest. It has no brake. What keeps a parked trailer is the brakes on its own wheels.
    /// </summary>
    public class JockeyWheel
    {
        /// <summary>Judged: about what is common for heavy trailers.</summary>
        public const float Radius = 0.2f;

        /// <summary>
        /// The most it takes, as a share of what presses on it: where rolling would take more it slides, like a leg that drags. Judged: it is the friction Unity gives ground without a material of its own, which has held
        /// this wheel back since it is there. It counts for what the trailer feels, so it has to be applied before <see cref="Heavier"/>.
        /// </summary>
        public const float Drags = 0.6f;

        private readonly SphereCollider _ball;
        private readonly PhysicsMaterial _rolls = new PhysicsMaterial("Jockey wheel") { frictionCombine = PhysicsMaterialCombine.Minimum }; // never worse than a leg that drags

        /// <param name="leg">Where it stands and how far down it reaches.</param>
        public JockeyWheel(GameObject trailer, BoxSpec leg)
        {
            Foot = new Vector3(leg.Centre.X, leg.Centre.Y - 0.5f * leg.Size.Y, leg.Centre.Z);
            _ball = trailer.AddComponent<SphereCollider>();
            _ball.radius = Radius;
            _ball.center = Foot + Vector3.up * Radius;
            _ball.sharedMaterial = _rolls;
        }

        /// <summary>Its lowest point, in the axes of the trailer.</summary>
        public Vector3 Foot { get; }

        /// <summary>It stands on the ground. Else it is cranked up and touches nothing.</summary>
        public bool Down { get => _ball.enabled; set => _ball.enabled = value; }

        /// <summary>The share of what presses on it that it takes to move it on, rolling or sliding.</summary>
        public float Resistance => _rolls.dynamicFriction * Heavier;

        /// <summary>How many times too much presses on it, because Unity's body is heavier along its springs than what they carry: <see cref="TrailerController.GivingTyres"/>. Else 1.</summary>
        public float Heavier { get; set; } = 1f;

        /// <summary>
        /// On hard ground rolling gets harder with the root of how much smaller a wheel is (Dupuit); in soft ground the depth it sinks to, over how high it is, comes on top (both
        /// <see href="https://en.wikipedia.org/wiki/Rolling_resistance">here</see>). That it sinks as deep as the wheels of the truck is judged, and so is the use of either for this wheel.
        /// </summary>
        public static float Resists(Surface ground, float usual) => ground.RollingResistance * Mathf.Sqrt(usual / Radius) + ground.SinkDepth / (2f * Radius);

        /// <param name="usual">Radius of the tyre that the list of grounds is for, m.</param>
        public void Roll(Transform trailer, WheelOnGround grounds, LayerMask mask, Surface other, float usual)
        {
            if (!Down || !Physics.Raycast(trailer.TransformPoint(_ball.center), Vector3.down, out RaycastHit hit, 2f * Radius, mask, QueryTriggerInteraction.Ignore)) return;
            SurfaceZone zone = grounds.ZoneOf(hit.collider);
            float now = Mathf.Min(Drags, Resists(zone != null ? zone.At(hit.point) : other, usual)) / Heavier;
            if (now != _rolls.dynamicFriction) _rolls.dynamicFriction = _rolls.staticFriction = now;
        }

        public void Destroy() => Object.Destroy(_rolls);
    }
}
