using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Where a wheel touches the ground, in the axes of the world.</summary>
    public struct WheelContact
    {
        public Vector3 Point, Normal, Forward, Right;
        /// <summary>Null on ground that does not give way.</summary>
        public MudField Mud;
        /// <summary>How deep the wheel was when it last pressed its rut, m.</summary>
        public float PressedSink;
        /// <summary>It is ground, and not a thing that lies on it.</summary>
        public bool IsGround;
        /// <summary>It is the hills, where ruts are kept in a store of their own.</summary>
        public bool OnLand;
        /// <summary>Where the wheel last pressed them, whether it has, and whether the whole hollow is there.</summary>
        public Vector2 Rolled;
        public bool HasRolled, Whole;
    }

    /// <summary>
    /// What wheel and ground have to do with each other, the same for the truck and for whatever it tows: finding the ground under a wheel,
    /// the bar between two wheels, and the rut they leave. It owns no wheel and pushes no body.
    /// </summary>
    public class WheelOnGround
    {
        private const int RaysPerWheel = 5;
        private const float RayArc = 55f; // degrees either side of straight down

        // How far before the hub and how far below it each ray meets the round edge, as a share of the radius: the same five for every wheel in every step.
        private static readonly float[] Before = new float[RaysPerWheel], Below = new float[RaysPerWheel];

        static WheelOnGround()
        {
            for (int r = 0; r < RaysPerWheel; r++)
            {
                float angle = Mathf.Lerp(-RayArc, RayArc, r / (RaysPerWheel - 1f)) * Mathf.Deg2Rad;
                Before[r] = Mathf.Sin(angle);
                Below[r] = Mathf.Cos(angle);
            }
        }

        /// <summary><see cref="TyreGive.Turned"/> for a wheel or an axle whose middle is here.</summary>
        public static float Turned(Rigidbody body, Vector3 middle, Vector3 up, float dt)
        {
            Vector3 speed = body.GetPointVelocity(middle), spin = body.angularVelocity;
            return TyreGive.Turned(new Point3(speed.x, speed.y, speed.z), new Point3(spin.x, spin.y, spin.z), new Point3(up.x, up.y, up.z), dt);
        }

        private readonly Dictionary<Collider, SurfaceZone> _zones = new Dictionary<Collider, SurfaceZone>();

        public SurfaceZone ZoneOf(Collider ground)
        {
            if (!_zones.TryGetValue(ground, out SurfaceZone zone))
            {
                zone = ground.GetComponentInParent<SurfaceZone>();
                _zones[ground] = zone;
            }
            return zone;
        }

        /// <summary>
        /// Casts a fan of rays under the wheel and finds how far it can drop before its round edge
        /// touches, so it climbs over rocks and logs instead of snapping onto them.
        /// </summary>
        /// <param name="mount">The hub with the spring pushed in fully, in the world.</param>
        /// <param name="heading">Where the wheel points.</param>
        /// <param name="usual">The surface of ground that does not say what it is.</param>
        /// <returns>How far the spring is pushed in, m. A little over full travel is allowed so the bump stop can push back.</returns>
        public float Find(Vector3 mount, Vector3 up, Vector3 heading, TyreConfig tyre, float springTravel, LayerMask mask, Surface usual, Wheel w, ref WheelContact contact)
        {
            float lift = tyre.Radius;
            float length = lift + springTravel + tyre.Radius;

            float drop = float.MaxValue;
            RaycastHit best = default;
            for (int r = 0; r < RaysPerWheel; r++)
            {
                Vector3 origin = mount + heading * (Before[r] * tyre.Radius) + up * lift;
                if (!Physics.Raycast(origin, -up, out RaycastHit hit, length, mask, QueryTriggerInteraction.Ignore))
                    continue;
                float d = hit.distance - lift - Below[r] * tyre.Radius;
                if (d >= drop) continue;
                drop = d;
                best = hit;
            }

            float allowed = drop == float.MaxValue ? springTravel : drop + w.Sink;
            w.Grounded = allowed < springTravel;
            float compression = Mathf.Clamp(springTravel - allowed, 0f, springTravel * 1.3f);
            if (!w.Grounded) return compression;

            Vector3 forward = Vector3.ProjectOnPlane(heading, best.normal).normalized;
            SurfaceZone zone = ZoneOf(best.collider);
            MudField mud = zone != null ? zone.mud : null;
            // Under the hub, not at the ray that touched, so the rut sits where the wheel is.
            Vector3 point = mud != null ? mount - up * (allowed + tyre.Radius) : best.point;
            contact = new WheelContact
            {
                Mud = mud,
                IsGround = zone != null,
                OnLand = zone != null && zone.land != null,
                Rolled = contact.Rolled,
                HasRolled = contact.HasRolled,
                Whole = contact.Whole,
                PressedSink = contact.PressedSink,
                Point = point + (mud != null ? up * w.Sink : Vector3.zero),
                Normal = best.normal,
                Forward = forward,
                Right = Vector3.Cross(best.normal, forward),
            };
            w.Surface = zone != null ? zone.At(best.point) : usual;
            w.RutAhead = 0f;
            if (mud == null) return compression;
            w.RutAhead = mud.DepthAt(point + forward * Ahead(w, tyre));
            return compression;
        }

        /// <summary>From under the hub to just past the wheel's own hollow, the way it is going: by travel, or by spin when it is stuck. Negative is backwards, m.</summary>
        public static float Ahead(Wheel w, TyreConfig tyre)
        {
            float travel = Mathf.Abs(w.VelLong) > 0.05f ? w.VelLong : w.AngularSpeed;
            float reach = tyre.Radius + 0.15f;
            return travel < 0f ? -reach : reach;
        }

        /// <summary>How the ground goes by under a wheel.</summary>
        /// <param name="against">How the wheel moves against the body, m/s, when it moves for itself.</param>
        public static void Feel(Rigidbody body, in WheelContact contact, Wheel w, Vector3 against = default)
        {
            Vector3 velocity = body.GetPointVelocity(contact.Point) + against;
            w.VelLong = Vector3.Dot(velocity, contact.Forward);
            w.VelLat = Vector3.Dot(velocity, contact.Right);
        }

        /// <summary>The bar that ties left and right of each axle together.</summary>
        public static void AntiRoll(SuspensionConfig suspension, float sprungMass, Wheel[] wheels, float[] compression, float[] spring)
        {
            for (int l = 0; l < wheels.Length; l += 2)
            {
                int r = l + 1;
                float force = SuspensionModel.AntiRollForce(suspension, sprungMass, compression[l], compression[r]);
                if (wheels[l].Grounded) spring[l] = Mathf.Max(0f, spring[l] + force);
                if (wheels[r].Grounded) spring[r] = Mathf.Max(0f, spring[r] - force);
            }
        }

        public static void LeaveRut(Wheel w, ref WheelContact contact, TyreConfig tyre)
        {
            if (!w.Grounded || contact.Mud == null) return;
            // A parked wheel has already made its mark.
            bool moving = Mathf.Abs(w.VelLong) > 0.02f || Mathf.Abs(w.VelLat) > 0.02f || w.SlipSpeed > 0.05f;
            if (!moving && Mathf.Abs(w.Sink - contact.PressedSink) < 0.002f) return;
            contact.Mud.Press(contact.Point, contact.Forward, w.Sink, tyre.Radius, tyre.Width);
            contact.PressedSink = w.Sink;
        }

        /// <summary>The rut the wheel is about to roll into, on the land. In mud it was found together with the ground.</summary>
        /// <param name="ruts">Null where the land keeps none.</param>
        public static void LookAhead(Wheel w, in WheelContact contact, TyreConfig tyre, RutStore ruts)
        {
            if (contact.Mud != null || ruts == null || !contact.OnLand || !(w.Surface.SinkDepth > 0f)) return;
            Vector3 ahead = contact.Point + contact.Forward * Ahead(w, tyre);
            w.RutAhead = ruts.Depth(ahead.x, ahead.z);
        }

        /// <param name="under">Straight below the hub, on the tread, in the world.</param>
        public static void PressLand(Wheel w, ref WheelContact contact, Vector3 under, TyreConfig tyre, RutStore ruts)
        {
            if (!w.Grounded || !contact.OnLand || contact.Mud != null || w.Surface.SinkDepth <= 0f) { contact.HasRolled = false; return; }
            var at = new Vector2(under.x, under.z);
            // Pressing changes nothing until the wheel has moved half a cell or sunk by what the cells can tell.
            bool stands = Mathf.Abs(w.VelLong) < 0.05f;
            if (contact.HasRolled && (contact.Whole || !stands) && (at - contact.Rolled).sqrMagnitude < 0.0006f && Mathf.Abs(w.Sink - contact.PressedSink) < 0.002f) return;
            Vector2 from = contact.HasRolled && (at - contact.Rolled).sqrMagnitude < 1f ? contact.Rolled : at, heading = new Vector2(contact.Forward.x, contact.Forward.z);
            float length = heading.magnitude;
            if (length < 0.1f) return;
            contact.Whole = stands || !contact.HasRolled;
            ruts.Roll(from.x, from.y, at.x, at.y, heading.x / length, heading.y / length, w.Sink, tyre.Radius, tyre.Width, contact.Whole);
            contact.Rolled = at;
            contact.HasRolled = true;
            contact.PressedSink = w.Sink;
        }
    }
}
