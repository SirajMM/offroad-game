using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The ground under one wheel, for <see cref="TyreContact"/>: asked once which colliders are near, then for many heights. Land and level boxes are worked
    /// out; everything else is asked by a ray of its own from above.
    /// </summary>
    public class WheelGround
    {
        private const int Most = 16;
        private const float Beside = 0.01f; // m, more than the bounds of a collider are ever rounded
        private const float Nothing = 10f; // m below the wheel, where there is no ground

        // A struct, so that meeting something new makes no garbage.
        private struct Thing
        {
            public Collider Collider;
            public BoxCollider Box;
            public LandPiece Land;
            public SurfaceZone Zone;
        }

        private struct Near
        {
            public Thing Thing;
            public bool Level;               // a box that lies flat: middle, half its size, its own direction
            public float X, Z, HalfX, HalfZ, Cos, Sin, Top, Bottom;
            public float Left, Right, Back, Front; // what lies beside these cannot be met by a ray from above
        }

        /// <summary>A struct round it, so that the contact is compiled for it and asks without detours.</summary>
        public readonly struct Heights : IGround
        {
            private readonly WheelGround _ground;
            public Heights(WheelGround ground) => _ground = ground;
            public float Height(float x, float z) => _ground.Height(x, z, out _);
        }

        private readonly Dictionary<Collider, Thing> _things = new Dictionary<Collider, Thing>();
        private readonly Collider[] _found = new Collider[Most];
        private readonly Near[] _near = new Near[Most];
        private int _count;
        private float _highest, _lowest;

        /// <summary>Looks what is near, and up to which height it counts: what is higher than the hub is a wall and no ground.</summary>
        public void Gather(Vector3 hub, float reach, float highest, LayerMask mask, Rigidbody self)
        {
            _count = 0;
            _highest = highest;
            _lowest = hub.y - Nothing;
            int found = Physics.OverlapSphereNonAlloc(hub, reach, _found, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < found; i++)
            {
                Collider collider = _found[i];
                if (collider.attachedRigidbody == self && self != null) continue;
                if (!_things.TryGetValue(collider, out Thing thing))
                {
                    thing = new Thing { Collider = collider, Box = collider as BoxCollider, Zone = collider.GetComponentInParent<SurfaceZone>() };
                    collider.TryGetComponent(out thing.Land);
                    _things[collider] = thing;
                }
                var near = new Near { Thing = thing };
                if (thing.Land == null)
                {
                    Bounds bounds = collider.bounds;
                    near.Top = bounds.max.y;
                    near.Bottom = bounds.min.y;
                    (near.Left, near.Right, near.Back, near.Front) = (bounds.min.x - Beside, bounds.max.x + Beside, bounds.min.z - Beside, bounds.max.z + Beside);
                    if (near.Bottom > highest) continue; // it hangs over the wheel
                    if (thing.Box != null) Flat(thing.Box, ref near);
                }
                _near[_count++] = near;
            }
        }

        private static void Flat(BoxCollider box, ref Near near)
        {
            Transform t = box.transform;
            Vector3 up = t.up;
            if (up.y < 0.999999f) return;
            Vector3 middle = t.TransformPoint(box.center), size = Vector3.Scale(box.size, t.lossyScale), right = t.right;
            near.Level = true;
            (near.X, near.Z, near.HalfX, near.HalfZ) = (middle.x, middle.z, Mathf.Abs(size.x) * 0.5f, Mathf.Abs(size.z) * 0.5f);
            (near.Cos, near.Sin) = (right.x, right.z);
        }

        /// <param name="thing">What lies on top there: an index for <see cref="ZoneOf"/>, -1 for nothing.</param>
        public float Height(float x, float z, out int thing)
        {
            float best = _lowest;
            thing = -1;
            for (int i = 0; i < _count; i++)
            {
                ref Near near = ref _near[i];
                float height;
                if (near.Thing.Land != null)
                {
                    if (!near.Thing.Land.Height(x, z, out height)) continue;
                }
                else if (near.Level)
                {
                    float dx = x - near.X, dz = z - near.Z;
                    if (Mathf.Abs(dx * near.Cos + dz * near.Sin) > near.HalfX || Mathf.Abs(dz * near.Cos - dx * near.Sin) > near.HalfZ) continue;
                    height = near.Top;
                }
                else
                {
                    if (x < near.Left || x > near.Right || z < near.Back || z > near.Front) continue;
                    if (near.Top <= best || !near.Thing.Collider.Raycast(new Ray(new Vector3(x, near.Top + 0.1f, z), Vector3.down), out RaycastHit hit, near.Top - near.Bottom + 0.2f)) continue;
                    height = hit.point.y;
                }
                if (height <= best) continue;
                best = height;
                thing = i;
            }
            return Mathf.Min(best, _highest);
        }

        public SurfaceZone ZoneOf(int thing) => _near[thing].Thing.Zone;
    }
}
