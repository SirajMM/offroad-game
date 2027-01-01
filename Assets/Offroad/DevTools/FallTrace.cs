#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Reflection;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Counts the momentum of truck or trailer on tyres that give way, step by step while it falls: body and wheels together may only change by their weight and by the pull of the cable. Says in which step more or less came of it,
    /// what the wheels did then, and whether Unity moved the body by what it was given. GivingBodyTests counts the same without Unity.
    /// </summary>
    internal class FallTrace
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float Much = 1f; // N s in one step; without Unity at most 0.3 are lost to rounding

        /// <summary>After everybody has pushed in a step: what Unity was given.</summary>
        [DefaultExecutionOrder(32000)]
        private class LastInStep : MonoBehaviour
        {
            public Vector3 Force, Turn, Speed, Spin;
            private Rigidbody _body;
            private void Awake() => _body = GetComponent<Rigidbody>();
            private void FixedUpdate() => (Force, Turn, Speed, Spin) = (_body.GetAccumulatedForce(), _body.GetAccumulatedTorque(), _body.linearVelocity, _body.angularVelocity);
        }

        private readonly Rigidbody _body;
        private readonly Component _owner;
        private readonly GivingWeight _weight;
        private readonly LastInStep _given;
        private readonly GivingWheel[] _wheels;
        private readonly SolidAxle[] _beams;
        private readonly float[] _stop;
        private readonly MethodInfo _hub, _middle;
        private readonly List<string> _steps = new List<string>();
        private Vector3 _last;
        private int _step = -1;

        /// <summary>What came on top of weight and pull so far, N s; and of that what Unity made of itself.</summary>
        public Vector3 Left { get; private set; }
        public Vector3 Unity { get; private set; }

        public FallTrace(Component owner, GivingWeight weight)
        {
            (_owner, _weight, _body) = (owner, weight, owner.GetComponent<Rigidbody>());
            _given = owner.gameObject.AddComponent<LastInStep>();
            Type type = owner.GetType();
            _wheels = (GivingWheel[])type.GetField("_given", Hidden).GetValue(owner);
            _stop = (float[])type.GetField("_stop", Hidden).GetValue(owner);
            _hub = type.GetMethod("HubAt", Hidden);
            _beams = (SolidAxle[])type.GetField("_beams", Hidden)?.GetValue(owner);
            _middle = type.GetMethod("MiddleOf", Hidden);
        }

        public void End() => UnityEngine.Object.Destroy(_given);

        /// <summary>After each step of physics.</summary>
        /// <param name="pull">Of the cable in this step, N.</param>
        public void Step(Vector3 pull)
        {
            float dt = Time.fixedDeltaTime;
            Vector3 now = Momentum(dt, out string wheels);
            if (_step++ >= 0)
            {
                Vector3 left = now - _last - (Physics.gravity * _body.mass + pull) * dt, unity = (_body.linearVelocity - _given.Speed - (_given.Force / _body.mass + Physics.gravity) * dt) * _body.mass;
                Left += left;
                Unity += unity;
                if (left.magnitude > Much || unity.magnitude > Much)
                    _steps.Add($"step {_step}: {Say(left)} N s, by Unity itself {Say(unity)}, pull {Say(pull)}, given {Say(_given.Force)} and turning {Say(_given.Turn)}, turned {Say(In(_given.Spin), 1000f)} -> {Say(In(_body.angularVelocity), 1000f)} mrad/s, {wheels}");
            }
            _last = now;
        }

        /// <summary>The first steps in which more or less came of it, and how many there were.</summary>
        public IEnumerable<string> Told()
        {
            yield return $"{_steps.Count} steps with more than {Much:0} N s";
            for (int i = 0; i < _steps.Count && i < 12; i++) yield return _steps[i];
        }

        /// <summary>How it stands now: how it turns, mrad/s, how far its wheels are pushed up, mm, and how much more momentum it has than so long a fall from rest gives: what it began with.</summary>
        /// <param name="fallen">s.</param>
        public string Stands(float fallen)
        {
            Vector3 more = Began(fallen);
            Momentum(Time.fixedDeltaTime, out string wheels);
            return $"has {Say(more)} N s more than it fell, turns {Say(In(_body.angularVelocity), 1000f)} mrad/s, {wheels}";
        }

        /// <summary>How much more momentum it has than so long a fall from rest gives, N s.</summary>
        /// <param name="fallen">s.</param>
        public Vector3 Began(float fallen) => Momentum(Time.fixedDeltaTime, out _) - Physics.gravity * (_body.mass * fallen);

        private Vector3 In(Vector3 v) => Quaternion.Inverse(_body.rotation) * v;
        private static string Say(Vector3 v, float times = 1f) => $"{v.x * times:0.0} {v.y * times:0.0} {v.z * times:0.0}";

        private Vector3 Momentum(float dt, out string wheels)
        {
            Vector3 up = _body.rotation * Vector3.up;
            float pressing = 0f;
            var said = new List<string>();
            int count = _beams != null ? _beams.Length : _wheels.Length;
            for (int i = 0; i < count; i++)
            {
                float compression = _beams != null ? _beams[i].Compression : _wheels[i].Compression, speed = _beams != null ? _beams[i].Speed : _wheels[i].Speed;
                var middle = (Vector3)(_beams != null ? _middle.Invoke(_owner, new object[] { i }) : _hub.Invoke(_owner, new object[] { i, compression }));
                middle = _body.position + _body.rotation * _owner.transform.InverseTransformPoint(middle); // where Unity's body is, whatever is drawn
                // The wheel hears in the next step that it has turned meanwhile.
                float against = speed + WheelOnGround.Turned(_body, middle, up, dt) - Vector3.Dot(_body.GetPointVelocity(middle), up);
                pressing += against * (_beams != null ? 2f : 1f);
                float stop = _beams != null ? _beams[i].StopLeft + _beams[i].StopRight : _stop[i];
                said.Add($"{compression * 1000f:0.0} {against:0.000}{(stop != 0f ? $" stop {stop:0}" : "")}");
            }
            wheels = $"wheels mm and m/s {string.Join(", ", said)}";
            return (_body.linearVelocity + Vector3.Cross(_body.angularVelocity, _weight.Whole - _body.worldCenterOfMass)) * _body.mass + up * (pressing * TyreGive.WheelMass);
        }
    }
}
#endif
