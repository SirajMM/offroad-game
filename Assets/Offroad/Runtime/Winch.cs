using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The front winch: finds things to hook to, pulls the truck and draws the cable.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Winch : MonoBehaviour
    {
        public WinchConfig config;
        [Tooltip("Where the cable leaves the bumper, local metres.")]
        public Vector3 fairlead;
        [Tooltip("Top of the drum, local metres.")]
        public Vector3 drumTop;
        [Tooltip("Furthest the cable may point away from straight ahead, degrees.")]
        public float maxAngle;
        public Transform drum;
        public Material cableMaterial, hookMaterial, strapMaterial;

        /// <summary>1 reels in, -1 lets out, 0 holds. Set every frame.</summary>
        public float Reel { get => _reel; set => _reel = Mathx.Command(value); }

        private const int CablePoints = 18;
        private readonly List<WinchAnchor> _inReach = new List<WinchAnchor>();
        private readonly Vector3[] _points = new Vector3[CablePoints + 1];
        private WinchModel _model;
        private Rigidbody _body;
        private LineRenderer _cable;
        private Transform _hook, _strap;
        private Vector3 _hookPoint;
        private float _nextSearch, _reel;

        public WinchAnchor Anchor { get; private set; }
        public bool Hooked => Anchor != null;
        public float Length => _model.Length;
        /// <summary>Pull on the truck, N.</summary>
        public float Tension => Hooked ? _model.Tension : 0f;
        public bool Stalled => Hooked && Reel > 0f && _model.Tension > config.MaxPull * 0.97f;
        public Vector3 HookPoint => _hookPoint;
        /// <summary>Where the cable pulls on the truck, in the world.</summary>
        public Vector3 PullPoint => transform.TransformPoint(fairlead);
        /// <summary>Pull on the truck with its direction, N.</summary>
        public Vector3 Pull => Hooked ? (_hookPoint - transform.TransformPoint(fairlead)).normalized * _model.Tension : Vector3.zero;
        /// <summary>What can be hooked from here, best first.</summary>
        public IReadOnlyList<WinchAnchor> InReach => _inReach;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _model = new WinchModel(config);
        }

        private void Start()
        {
            _cable = new GameObject("Winch cable").AddComponent<LineRenderer>();
            _cable.sharedMaterial = cableMaterial;
            _cable.widthMultiplier = 0.028f;
            _cable.numCornerVertices = 2;
            _cable.generateLightingData = true;
            _cable.positionCount = _points.Length;
            _cable.enabled = false;

            var hook = new MeshBuilder();
            hook.Tube(0.018f, new Vector3(0f, 0f, -0.16f), new Vector3(0f, 0f, -0.05f), new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.04f, 0.06f), new Vector3(0f, 0.02f, 0.06f));
            hook.Place(0f, 0f, -0.17f).Box(0.05f, 0.06f, 0.09f, 0.01f);
            _hook = hook.Show("Winch hook", null, hookMaterial);
            _strap = new MeshBuilder().Lathe(new[] { new Vector2(1f, -0.06f), new Vector2(1.06f, -0.05f), new Vector2(1.06f, 0.05f), new Vector2(1f, 0.06f) }, 24).Show("Winch strap", null, strapMaterial);
            _strap.gameObject.SetActive(false);
        }

        /// <summary>Lets the winch and the wheels work together. Call it on the driver's input.</summary>
        public DriverInput Assist(DriverInput input) => Hooked ? _model.Assist(input, Reel) : input;

        /// <summary>Looks for anchors in front that the cable can reach in a straight line.</summary>
        public void Search()
        {
            Vector3 from = transform.TransformPoint(fairlead);
            var scores = new List<KeyValuePair<float, WinchAnchor>>();
            foreach (WinchAnchor anchor in WinchAnchor.All)
            {
                Vector3 way = anchor.transform.position - from;
                float reach = config.MaxLength - 1f;
                if (way.sqrMagnitude > (reach + 3f) * (reach + 3f)) continue;
                Vector3 point = anchor.HookPoint(from);
                way = point - from;
                float distance = way.magnitude, angle = Vector3.Angle(transform.forward, way);
                if (distance < config.MinLength + 1f || distance > reach || angle > maxAngle) continue;
                if (Physics.Linecast(from, point, out RaycastHit hit, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.collider != anchor.solid) continue;
                scores.Add(new KeyValuePair<float, WinchAnchor>(angle / 45f + Mathf.Abs(distance - 25f) / 25f, anchor));
            }
            scores.Sort((a, b) => a.Key.CompareTo(b.Key));
            _inReach.Clear();
            for (int i = 0; i < scores.Count && i < 4; i++) _inReach.Add(scores[i].Value);
        }

        /// <summary>Hooks to the best anchor in reach. False when there is none.</summary>
        public bool HookBest()
        {
            Search();
            return _inReach.Count > 0 && Hook(_inReach[0]);
        }

        /// <returns>False when there is nothing to hook to or the cable is too short for it.</returns>
        public bool Hook(WinchAnchor anchor)
        {
            if (anchor == null) return false;
            Vector3 from = transform.TransformPoint(fairlead), point = anchor.HookPoint(from);
            float distance = Vector3.Distance(from, point);
            if (!(distance <= config.MaxLength)) return false;
            _hookPoint = point;
            _model.Hook(distance);
            Attach(anchor);
            return true;
        }

        /// <summary>
        /// Hooks to the same place as in an earlier session with the same length of cable, so a truck that hung on it still hangs.
        /// Call it when the truck stands where it stood.
        /// </summary>
        /// <returns>Null, or why it is not hooked.</returns>
        public string Restore(Vector3 foot, Vector3 hook, float length)
        {
            WinchAnchor anchor = null;
            float nearest = 0.5f;
            foreach (WinchAnchor other in WinchAnchor.All)
            {
                float away = Vector3.Distance(other.transform.position, foot);
                if (away >= nearest) continue;
                nearest = away;
                anchor = other;
            }
            if (anchor == null) return "what it was hooked to is not there any more";
            float off = anchor.radius > 0f ? Mathf.Abs(Vector3.Distance(hook, anchor.Centre) - anchor.radius) : Vector3.Distance(anchor.solid.ClosestPoint(hook), hook);
            if (off > 0.1f) return "the hook would hang beside what it was hooked to";
            float distance = Vector3.Distance(transform.TransformPoint(fairlead), hook);
            if (!_model.Restore(length, distance)) return $"{length:0.0} m of cable cannot hold over {distance:0.0} m";
            _hookPoint = hook;
            Attach(anchor);
            return null;
        }

        private void Attach(WinchAnchor anchor)
        {
            Anchor = anchor;
            _strap.gameObject.SetActive(anchor.radius > 0f);
            _strap.SetPositionAndRotation(anchor.Centre, anchor.transform.rotation * Quaternion.Euler(0f, 0f, 90f));
            _strap.localScale = new Vector3(1f, anchor.radius, anchor.radius);
            _inReach.Clear();
        }

        public void Unhook()
        {
            Anchor = null;
            Reel = 0f;
            _strap.gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            if (!Hooked) return;
            Vector3 from = _body.position + _body.rotation * fairlead, way = _hookPoint - from;
            float distance = way.magnitude;
            Vector3 along = way / Mathf.Max(distance, 0.01f);
            _model.Step(distance, -Vector3.Dot(_body.GetPointVelocity(from), along), Reel, Time.fixedDeltaTime);
            if (_model.RanOut) { Unhook(); return; }
            _body.AddForceAtPosition(along * _model.Tension, from);
        }

        private void Update()
        {
            if (Hooked)
            {
                if (drum != null) drum.Rotate(_model.LineRate / 0.085f * Mathf.Rad2Deg * Time.deltaTime, 0f, 0f, Space.Self);
                return;
            }
            if (Time.time < _nextSearch) return;
            _nextSearch = Time.time + 0.3f;
            if (_body.linearVelocity.sqrMagnitude < 1f) Search();
            else _inReach.Clear();
        }

        private void LateUpdate() => DrawCable();

        /// <summary>Puts the cable, hook and drum where the truck is now.</summary>
        public void DrawCable()
        {
            Vector3 from = transform.TransformPoint(fairlead);
            _cable.enabled = Hooked;
            if (!Hooked)
            {
                _hook.SetPositionAndRotation(from, transform.rotation); // stowed at the bumper
                return;
            }
            Vector3 way = _hookPoint - from, flat = way.normalized;
            float distance = way.magnitude, slack = Mathf.Max(0f, _model.Length - distance);
            // A loose cable hangs in a curve; a tight one is nearly straight.
            float sag = Mathf.Sqrt(3f * distance * slack / 8f) + 0.012f * distance * Mathf.Clamp01(1f - _model.Tension / 15000f);
            _points[0] = transform.TransformPoint(drumTop);
            Vector3 end = _hookPoint - flat * 0.18f;
            for (int i = 0; i < CablePoints; i++)
            {
                float t = i / (CablePoints - 1f);
                Vector3 p = Vector3.Lerp(from, end, t) + Vector3.down * (4f * sag * t * (1f - t));
                if (sag > 0.2f && Physics.Raycast(p + Vector3.up * (sag + 1f), Vector3.down, out RaycastHit hit, sag + 1f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    p.y = Mathf.Max(p.y, hit.point.y + 0.02f); // lies on the ground
                _points[i + 1] = p;
            }
            _cable.SetPositions(_points);
            _hook.SetPositionAndRotation(end, Quaternion.LookRotation(flat));
        }
    }
}
