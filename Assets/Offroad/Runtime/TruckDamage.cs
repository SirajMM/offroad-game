using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial: feels what the body of the truck hits, and tells the player when something breaks. Only there while the trial is on.</summary>
    [DefaultExecutionOrder(-10)] // before the truck's own step, with the blows of the last one
    public class TruckDamage : MonoBehaviour
    {
        private const float Close = 1.2f; // m from the middle of a wheel; judgement
        private const float Told = 0.25f; // more broken by this much is worth a word

        private TruckController _truck;
        private Rigidbody _body;
        private Vector3 _push, _at, _normal; // of all blows in the last step, in the axes of the truck; N s, and places and directions times N s
        private float _sum;
        private float _known;

        /// <summary>The trial on or off for this truck. Off makes it whole again.</summary>
        public static void Use(TruckController truck, bool on)
        {
            if (on == (truck.Damage != null)) return;
            truck.LetBreak(on);
            if (on) truck.gameObject.AddComponent<TruckDamage>();
            else if (truck.TryGetComponent(out TruckDamage old)) Destroy(old);
        }

        private void Awake()
        {
            _truck = GetComponent<TruckController>();
            _body = GetComponent<Rigidbody>();
        }

        private void OnCollisionEnter(Collision hit) => Feel(hit);
        private void OnCollisionStay(Collision hit) => Feel(hit);

        private void Feel(Collision hit)
        {
            float push = hit.impulse.magnitude;
            if (push <= 0f || hit.contactCount == 0) return;
            ContactPoint first = hit.GetContact(0);
            _sum += push;
            _push += hit.impulse;
            _at += transform.InverseTransformPoint(first.point) * push;
            _normal += transform.InverseTransformDirection(first.normal) * push;
        }

        private void FixedUpdate()
        {
            if (_truck.Damage == null) return;
            if (_sum > 0f)
            {
                Vector3 at = _at / _sum, normal = _normal / _sum;
                KnockPlace place = at.z > _truck.axles[0].z && Mathf.Abs(normal.z) > 0.5f ? KnockPlace.Front : normal.y > 0.5f && at.y < 0.4f ? KnockPlace.Below : KnockPlace.Elsewhere;
                int near = -1;
                float least = Close;
                for (int i = 0; i < _truck.WheelCount; i++)
                {
                    float away = Vector3.Distance(at, transform.InverseTransformPoint(_truck.WheelMiddle(i)));
                    if (away < least) (near, least) = (i, away);
                }
                _truck.Damage.Knock(_push.magnitude / _body.mass, place, near);
                _push = _at = _normal = Vector3.zero;
                _sum = 0f;
            }
            Tell();
        }

        private void Tell()
        {
            DamageModel d = _truck.Damage;
            float sum = d.Engine + d.Gearbox, worst = Mathf.Max(d.Engine, d.Gearbox);
            string part = d.Engine >= d.Gearbox ? Texts.HarmedEngine : Texts.HarmedGears;
            for (int i = 0; i < _truck.WheelCount; i++)
            {
                sum += d.Spring(i) + d.Tyre(i);
                if (d.Spring(i) > worst) (worst, part) = (d.Spring(i), Texts.HarmedSprings);
                if (d.Tyre(i) > worst) (worst, part) = (d.Tyre(i), Texts.HarmedTyre);
            }
            if (sum < _known) _known = sum; // repaired
            if (sum < _known + Told) return;
            _known = sum;
            Notice.Show(string.Format(Texts.Harmed, part, (worst * 100f).ToString("0")));
        }
    }
}
