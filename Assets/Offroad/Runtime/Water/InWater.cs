using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Lets water lift a body on wheels and hold it back, the same for the truck and for what it tows. On trial: only tests put it on something.</summary>
    public abstract class InWater : MonoBehaviour
    {
        /// <summary>From <see cref="Wading"/>, the wheels last.</summary>
        public WetPart[] parts;

        /// <summary>N, in the last step: how much the water lifts, and what else it does: holds back, and is set moving.</summary>
        public float Lift { get; private set; }
        public Vector3 Drag { get; private set; }
        /// <summary>The part of <see cref="Drag"/> that sets water moving, or is given back by it.</summary>
        public Vector3 Carried { get; private set; }

        private Rigidbody _body;
        private Vector3[] _speeds, _at; // of each part a step ago, m/s; its place now, local m
        private float[] _wet; // how much of it is under water

        protected virtual void Awake() => _body = GetComponent<Rigidbody>();

        protected abstract int WheelCount { get; }
        /// <summary>How far a wheel hangs below its place in the parts now, m.</summary>
        protected abstract float Hangs(int wheel);

        protected void Push(float dt)
        {
            Lift = 0f;
            Drag = Carried = Vector3.zero;
            if (_speeds == null || _speeds.Length != parts.Length) { _speeds = new Vector3[parts.Length]; _wet = new float[parts.Length]; _at = new Vector3[parts.Length]; }
            if (Waters.All.Count == 0) { System.Array.Clear(_wet, 0, _wet.Length); return; }
            float share = _body.mass / parts.Length;
            Quaternion turn = transform.rotation;
            int first = parts.Length - WheelCount;
            for (int i = 0; i < parts.Length; i++)
            {
                WetPart part = parts[i];
                _at[i] = new Vector3(part.Centre.X, part.Centre.Y, part.Centre.Z);
                if (i >= first) _at[i].y -= Hangs(i - first);
            }
            for (int i = 0; i < parts.Length; i++)
            {
                WetPart part = parts[i];
                Vector3 at = transform.TransformPoint(_at[i]);
                Waters water = Waters.At(at);
                float half = Wading.HalfHeight(part.Size, transform.right.y, transform.up.y, transform.forward.y), under = water == null ? 0f : Wading.Under(water.level - at.y, half);
                Wading.Fill(part, under, dt);
                float before = _wet[i];
                _wet[i] = under;
                if (under <= 0f && part.Filled <= 0f) continue;
                at.y -= (1f - under) * half; // the middle of what is under water
                float lift = Wading.Lift(part, under);
                Vector3 own = _body.GetPointVelocity(at), drag = Vector3.zero;
                if (under > 0f)
                {
                    Vector3 speed = Quaternion.Inverse(turn) * (own - water.current);
                    Point3 back = Wading.Drag(part, under, new Point3(speed.x, speed.y, speed.z), share, dt);
                    if (i >= first)
                    {
                        back.Z *= Sheltered(i, first, speed.z, speed.x, true);
                        back.X *= Sheltered(i, first, speed.x, speed.z, false);
                    }
                    drag = turn * new Vector3(back.X, back.Y, back.Z);
                    // The water that goes along with it: what the part gained or lost since the last step, that water did too.
                    Vector3 gained = own - _speeds[i];
                    if (before > 0f && gained.sqrMagnitude < Wading.Jump * Wading.Jump)
                    {
                        Vector3 carried = gained * (-Wading.CarriedMass(part, under) / dt);
                        drag += carried;
                        Carried += carried;
                    }
                }
                _speeds[i] = own;
                _body.AddForceAtPosition(Vector3.up * lift + drag, at);
                Lift += lift;
                Drag += drag;
            }
        }

        /// <summary>What is left of the drag of a wheel behind the nearest one that the water meets first.</summary>
        /// <param name="along">Its speed in the direction asked for, m/s; <paramref name="across"/> is the other one.</param>
        private float Sheltered(int wheel, int first, float along, float across, bool forward)
        {
            float left = 1f;
            if (Mathf.Abs(along) < 0.01f) return left;
            WetPart part = parts[wheel];
            float drift = across / along, width = forward ? part.Size.X : part.Size.Z;
            for (int i = first; i < parts.Length; i++)
            {
                if (i == wheel || _wet[i] <= 0f) continue;
                Vector3 from = _at[i] - _at[wheel];
                float ahead = (forward ? from.z : from.x) * Mathf.Sign(along), beside = forward ? from.x : from.z;
                left = Mathf.Min(left, Wading.InWake(ahead, beside - drift * ahead * Mathf.Sign(along), width));
            }
            return left;
        }
    }
}
