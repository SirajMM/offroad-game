using System;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// A truck without a driver somewhere in the world, for tests only so far: docs/plans/driverless-truck.md. Far from the player and at rest it sleeps. It wakes when somebody comes near, or
    /// when anything touches or pulls it: then Unity wakes the body, which counts here too.
    /// </summary>
    [DefaultExecutionOrder(-20)] // before the truck's own step, so that it has its springs in the first one
    public class LoneTruck : MonoBehaviour
    {
        /// <summary>m from the player at which it wakes, and beyond which it may sleep. Further than the winch reaches, 40 m; and apart, so that it does not change its mind at one place. Judgement.</summary>
        public const float Wakes = 60f, Sleeps = 80f;
        private const float Still = 0.02f, For = 2f; // m/s and rad/s; s

        /// <summary>The two hooks at the front, as TruckModel draws them; and the coupling at the back, where a trailer hangs.</summary>
        private static readonly Vector3 Left = new Vector3(-0.62f, 0.31f, 4.10f), Right = new Vector3(0.62f, 0.31f, 4.10f);

        private TruckController _truck;
        private Rigidbody _body;
        private Transform _player;
        private Behaviour[] _others = Array.Empty<Behaviour>();
        private float _rests;
        private bool _parks;
        private WinchAnchor[] _hooks;

        public bool Asleep { get; private set; }

        /// <summary>From now on nobody sits in this truck.</summary>
        /// <param name="player">Whoever may come near.</param>
        /// <param name="parks">Its parking brake is on whenever no cable has it, as with the trailer: what somebody beside it would do. Without it, it rolls wherever the ground lets it.</param>
        public static LoneTruck Leave(TruckController truck, Transform player, bool parks = false)
        {
            var alone = truck.gameObject.AddComponent<LoneTruck>();
            alone._truck = truck;
            alone._player = player;
            alone._body = truck.GetComponent<Rigidbody>();
            truck.Driverless = true;
            if (truck.TryGetComponent(out Winch winch)) winch.enabled = false; // it looks for trees all the time otherwise
            alone._others = truck.TryGetComponent(out WheelEffects effects) ? new Behaviour[] { effects } : Array.Empty<Behaviour>();
            alone._hooks = new[] { WinchAnchor.On(alone._body, Left, Vector3.forward), WinchAnchor.On(alone._body, Right, Vector3.forward), WinchAnchor.On(alone._body, TrailerBuilder.Hitch, Vector3.back) };
            alone._parks = truck.Parked = parks;
            if (!truck.enabled) alone.Rouse(); // another one let it sleep; without its springs it would drop as soon as it is moved
            return alone;
        }

        /// <summary>Taken away while it slept, and put back: Unity's body is awake then, so its springs have to be too, from the first step on.</summary>
        private void OnEnable()
        {
            if (Asleep) Rouse();
        }

        private void FixedUpdate()
        {
            float away = _player == null ? float.MaxValue : (_player.position - _body.position).sqrMagnitude; // nobody there is far away
            if (Asleep)
            {
                if (away < Wakes * Wakes || !_body.IsSleeping()) Rouse();
                return;
            }
            bool rests = _body.linearVelocity.sqrMagnitude < Still * Still && _body.angularVelocity.sqrMagnitude < Still * Still;
            _truck.Parked = _parks && !OnCable();
            _rests = rests ? _rests + Time.fixedDeltaTime : 0f;
            if (_rests < For || away < Sleeps * Sleeps) return; // at once when the player leaves: on the large map the ground goes soon after
            Asleep = true;
            _truck.FallAsleep();
            foreach (Behaviour other in _others) other.enabled = false;
        }

        private bool OnCable()
        {
            foreach (WinchAnchor hook in _hooks) if (hook.Pulled) return true;
            return false;
        }

        /// <summary>Told right after the step in which something ran into it, so that its springs miss no step after that.</summary>
        private void OnCollisionEnter(Collision hit)
        {
            if (Asleep) Rouse();
        }

        /// <summary>Springs, tyres and wheels go on from where they stopped, so nothing jumps.</summary>
        private void Rouse()
        {
            Asleep = false;
            _rests = 0f;
            _truck.WakeUp();
            foreach (Behaviour other in _others) other.enabled = true;
        }
    }
}
