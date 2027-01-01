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

        /// <summary>On trial, off in the game: the cable lies against trunks and posts and pulls towards them. Chosen by a test, otherwise by the setting. docs/plans/winch-path.md.</summary>
        [NonSerialized] public bool? bends;

        /// <summary>1 reels in, -1 lets out, 0 holds. Set every frame.</summary>
        public float Reel { get => _reel; set => _reel = Mathx.Command(value); }

        private const int CablePoints = 18;
        private const float Thick = 0.028f;     // m
        private const float Thinnest = 1f / 540f;   // of the height of the picture: two of 1080 lines. By judgement
        private readonly List<WinchAnchor> _inReach = new List<WinchAnchor>();
        private readonly Vector3[] _points = new Vector3[CablePoints + 1];
        private WinchModel _model, _toStill;
        private CableBetween _toMoving; // docs/plans/winch-moving.md
        private Rigidbody _body;
        private TruckController _truck, _otherTruck; // on tyres that give way the pull has to be made up along their springs
        private TrailerController _otherTrailer;
        private LineRenderer _cable;
        private Transform _hook, _strap;
        private Vector3 _hookPoint;
        private float _nextSearch, _reel;
        private readonly CablePath _path = new CablePath();
        private readonly List<Post> _posts = new List<Post>();
        private readonly List<(float X, float Z)> _corners = new List<(float X, float Z)>();
        private bool _bent;
        private readonly CableReading _reading = new CableReading();
        private Camera _view;

        public WinchAnchor Anchor { get; private set; }
        public bool Hooked => Anchor != null;
        /// <summary>It hangs on something that moves, and pulls that as hard as the truck.</summary>
        public bool Moves => Hooked && Anchor.carrier != null;
        public float Length => _model.Length;
        /// <summary>Pull on the truck, N.</summary>
        public float Tension => Hooked ? _model.Tension : 0f;
        public bool Stalled => Hooked && _reading.State == CableState.Stalled;
        /// <summary>Pull on the truck, evened out for whoever shows it, N. <see cref="Tension"/> is that of one step.</summary>
        public float ShownPull => Hooked ? _reading.Pull : 0f;
        /// <summary>What to say about the cable.</summary>
        public CableState Cable => _reading.State;
        public Vector3 HookPoint => _hookPoint;
        /// <summary>Where the cable pulls on the truck, in the world.</summary>
        public Vector3 PullPoint => transform.TransformPoint(fairlead);
        /// <summary>Pull on the truck with its direction, N.</summary>
        public Vector3 Pull => Hooked ? (_bent ? Way(transform.TransformPoint(fairlead)) : _hookPoint - transform.TransformPoint(fairlead)).normalized * _model.Tension : Vector3.zero;
        /// <summary>Trunks and posts the cable lies against.</summary>
        public int Corners => _bent ? _path.Count : 0;
        /// <summary>Which ones, for a saved game. Empty for a straight cable.</summary>
        public float[] Around => Corners > 0 ? _path.Keep() : Array.Empty<float>();
        /// <summary>What can be hooked from here, best first.</summary>
        public IReadOnlyList<WinchAnchor> InReach => _inReach;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _truck = GetComponent<TruckController>();
            _model = _toStill = new WinchModel(config);
            _toMoving = new CableBetween(config);
        }

        private void Start()
        {
            _cable = new GameObject("Winch cable").AddComponent<LineRenderer>();
            _cable.sharedMaterial = cableMaterial;
            _cable.startWidth = _cable.endWidth = Thick;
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
        public DriverInput Assist(DriverInput input) => !Hooked ? input : Moves ? _toMoving.Assist(input, Reel) : _model.Assist(input, Reel);

        /// <summary>Looks for anchors in front that the cable can reach in a straight line.</summary>
        public void Search()
        {
            Vector3 from = transform.TransformPoint(fairlead);
            var scores = new List<KeyValuePair<float, WinchAnchor>>();
            foreach (WinchAnchor anchor in WinchAnchor.All) Judge(anchor, from, scores);
            foreach (WinchAnchor anchor in WinchAnchor.Moving) // not from behind, through what it is fixed to
                if (anchor.carrier != _body && Vector3.Dot(anchor.transform.forward, from - anchor.transform.position) > 0f) Judge(anchor, from, scores);
            scores.Sort((a, b) => a.Key.CompareTo(b.Key));
            _inReach.Clear();
            for (int i = 0; i < scores.Count && i < 4; i++) _inReach.Add(scores[i].Value);
        }

        private void Judge(WinchAnchor anchor, Vector3 from, List<KeyValuePair<float, WinchAnchor>> scores)
        {
            Vector3 way = anchor.transform.position - from;
            float reach = config.MaxLength - 1f;
            if (way.sqrMagnitude > (reach + 3f) * (reach + 3f)) return;
            Vector3 point = anchor.HookPoint(from);
            way = point - from;
            float distance = way.magnitude, angle = Vector3.Angle(transform.forward, way);
            if (distance < config.MinLength + 1f || distance > reach || angle > maxAngle) return;
            if (Physics.Linecast(from, point, out RaycastHit hit, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.collider != anchor.solid) return;
            scores.Add(new KeyValuePair<float, WinchAnchor>(angle / 45f + Mathf.Abs(distance - 25f) / 25f, anchor));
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
            if (Moves) Unhook();
            _hookPoint = point;
            _model = anchor.carrier != null ? _toMoving.Model : _toStill;
            if (anchor.carrier != null) _toMoving.Hook(distance);
            else _model.Hook(distance);
            Attach(anchor);
            return true;
        }

        /// <summary>
        /// Hooks to the same place as in an earlier session with the same length of cable, so a truck that hung on it still hangs.
        /// Call it when the truck stands where it stood.
        /// </summary>
        /// <param name="around">The trunks it lay against, from <see cref="Around"/>. It lies there again also when the trial has been switched off since.</param>
        /// <param name="moving">Hooks that move and stand where they stood. One of them was saved with its foot in the hook itself, which no tree, post or rock has, so neither is ever taken for
        /// the other.</param>
        /// <returns>Null, or why it is not hooked.</returns>
        public string Restore(Vector3 foot, Vector3 hook, float length, float[] around, IReadOnlyList<WinchAnchor> moving = null)
        {
            WinchAnchor anchor = null;
            float nearest = 0.5f;
            bool moves = foot == hook;
            foreach (WinchAnchor other in moves ? moving ?? Array.Empty<WinchAnchor>() : WinchAnchor.All)
            {
                float away = Vector3.Distance(other.transform.position, foot);
                if (away >= nearest) continue;
                nearest = away;
                anchor = other;
            }
            if (anchor == null) return "what it was hooked to is not there any more";
            if (moves) return RestoreMoving(anchor, hook, length);
            float off = anchor.radius > 0f ? Mathf.Abs(Vector3.Distance(hook, anchor.Centre) - anchor.radius) : Vector3.Distance(anchor.solid.ClosestPoint(hook), hook);
            if (off > 0.1f) return "the hook would hang beside what it was hooked to";
            _hookPoint = hook;
            _model = _toStill;
            Vector3 from = transform.TransformPoint(fairlead), way = hook - from;
            if (around.Length > 0)
            {
                LieOnPosts(anchor);
                if (!_path.Lay(around, _posts)) return "a trunk it lay against is not there any more";
                way = Way(from);
            }
            float distance = way.magnitude;
            if (!_model.Restore(length, distance)) return $"{length:0.0} m of cable cannot hold over {distance:0.0} m";
            Attach(anchor);
            if (around.Length == 0) return null;
            LieOnPosts(anchor);
            _path.Lay(around, _posts);
            return null;
        }

        private string RestoreMoving(WinchAnchor anchor, Vector3 hook, float length)
        {
            Vector3 way = hook - transform.TransformPoint(fairlead), along = way.normalized;
            FindOther(anchor.carrier);
            if (Vector3.Distance(hook, anchor.transform.position) > 0.1f) return "the hook would hang beside what it was hooked to";
            if (!_toMoving.Restore(length, way.magnitude, Gives(_body, hook - way, along, Own) + Gives(anchor.carrier, hook, along, Other), Time.fixedDeltaTime)) return $"{length:0.0} m of cable cannot hold over {way.magnitude:0.0} m";
            _hookPoint = hook;
            _model = _toMoving.Model;
            Attach(anchor);
            anchor.Pulled = _toMoving.Holds; // before the first step, in which its brakes ask for it
            return null;
        }

        private void Attach(WinchAnchor anchor)
        {
            Anchor = anchor;
            FindOther(anchor.carrier);
            _strap.gameObject.SetActive(anchor.radius > 0f);
            _strap.SetPositionAndRotation(anchor.Centre, anchor.transform.rotation * Quaternion.Euler(0f, 0f, 90f));
            _strap.localScale = new Vector3(1f, anchor.radius, anchor.radius);
            _inReach.Clear();
            _reading.Begin(_model.Tension);
            _bent = bends ?? Options.Is(Option.BentCable);
            _model.Even = _bent;
            if (_bent) LieOnPosts(anchor);
            if (anchor.carrier == null) return;
            _bent = false; // the way round posts begins at a hook that stands still
            _model.Even = true;
            anchor.Left += Unhook;
        }

        private void LieOnPosts(WinchAnchor anchor)
        {
            _bent = _model.Even = true;
            _posts.Clear();
            foreach (WinchAnchor other in WinchAnchor.All) // trees stand still, so once is enough
                if (other != anchor && other.radius > 0f && other.transform.up.y > 0.9f && (other.transform.position - transform.position).sqrMagnitude < 4f * config.MaxLength * config.MaxLength)
                    _posts.Add(new Post(other.Centre.x, other.Centre.z, other.radius));
            Vector3 from = transform.TransformPoint(fairlead);
            _path.Hook(_hookPoint.x, _hookPoint.z, from.x, from.z);
        }

        /// <summary>From the truck along the cable, as long as the whole cable is, when it lies against something.</summary>
        private Vector3 Way(Vector3 from) => new Vector3(_path.TowardsX * _path.Length, _hookPoint.y - from.y, _path.TowardsZ * _path.Length);

        public void Unhook()
        {
            if (Moves)
            {
                Anchor.Left -= Unhook;
                Anchor.Pulled = false;
            }
            Anchor = null;
            Reel = 0f;
            if (_strap != null) _strap.gameObject.SetActive(false); // when the scene ends, a trailer that goes last says so to a winch that has lost its parts
        }

        private void FixedUpdate()
        {
            if (!Hooked) return;
            if (Moves) { PullBoth(Anchor.carrier); return; }
            Vector3 from = _body.position + _body.rotation * fairlead, way = _hookPoint - from;
            if (_bent)
            {
                _path.Move(from.x, from.z, _posts);
                way = Way(from);
            }
            float distance = way.magnitude;
            Vector3 along = way / Mathf.Max(distance, 0.01f);
            _model.Step(distance, -Vector3.Dot(_body.GetPointVelocity(from), along), Reel, Time.fixedDeltaTime);
            if (_model.RanOut) { Unhook(); return; }
            PullAt(_body, along * _model.Tension, from, Own);
            _reading.Step(_model.Tension, _model.Length - distance, Reel, config.MaxPull, Time.fixedDeltaTime);
        }

        private float Own => _truck != null ? _truck.Heavier : 1f;
        private float Other => _otherTruck != null ? _otherTruck.Heavier : _otherTrailer != null ? _otherTrailer.Heavier : 1f;

        private void FindOther(Rigidbody carrier)
        {
            _otherTruck = carrier != null ? carrier.GetComponent<TruckController>() : null;
            _otherTrailer = carrier != null ? carrier.GetComponent<TrailerController>() : null;
        }

        /// <summary>The cable pulls here. On tyres that give way Unity's body is heavier along its springs than what they carry, so what is missing there comes on top: <see cref="GivingHook.Missing"/>.</summary>
        private static void PullAt(Rigidbody body, Vector3 pull, Vector3 at, float heavier)
        {
            body.AddForceAtPosition(pull, at);
            if (heavier == 1f) return;
            Vector3 up = body.rotation * Vector3.up;
            body.AddForceAtPosition(up * GivingHook.Missing(Vector3.Dot(pull, up), heavier), at);
        }

        /// <summary>The same pull on both ends, each at its hook. Neither gets anything else.</summary>
        private void PullBoth(Rigidbody other)
        {
            Vector3 from = _body.position + _body.rotation * fairlead, hook = other.position + other.rotation * Anchor.transform.localPosition, way = hook - from;
            float distance = way.magnitude;
            Vector3 along = way / Mathf.Max(distance, 0.01f);
            float apart = Vector3.Dot(other.GetPointVelocity(hook) - _body.GetPointVelocity(from), along);
            _toMoving.Step(distance, apart, Reel, Gives(_body, from, along, Own) + Gives(other, hook, along, Other), Time.fixedDeltaTime);
            _hookPoint = hook;
            Anchor.Pulled = _toMoving.Holds;
            if (_model.RanOut) { Unhook(); return; }
            Vector3 pull = along * _model.Tension;
            PullAt(_body, pull, from, Own);
            PullAt(other, -pull, hook, Other);
            _reading.Step(_model.Tension, _model.Length - distance, Reel, config.MaxPull, Time.fixedDeltaTime);
        }

        /// <summary>Speed that a body gets there in this direction for each N s in it, 1/kg: by its mass, and by turning.</summary>
        public static float Gives(Rigidbody body, Vector3 at, Vector3 along)
        {
            Vector3 turn = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * Vector3.Cross(at - body.worldCenterOfMass, along), inertia = body.inertiaTensor;
            return 1f / body.mass + turn.x * turn.x / inertia.x + turn.y * turn.y / inertia.y + turn.z * turn.z / inertia.z;
        }

        /// <param name="heavier">As in <see cref="PullAt"/>: along its springs it gives way more easily.</param>
        private static float Gives(Rigidbody body, Vector3 at, Vector3 along, float heavier)
        {
            float gives = Gives(body, at, along);
            if (heavier == 1f) return gives;
            Vector3 up = body.rotation * Vector3.up;
            Quaternion back = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation);
            Vector3 arm = at - body.worldCenterOfMass, turn = back * Vector3.Cross(arm, along), lift = back * Vector3.Cross(arm, up), inertia = body.inertiaTensor;
            float part = Vector3.Dot(along, up);
            return GivingHook.Gives(gives, part, part / body.mass + turn.x * lift.x / inertia.x + turn.y * lift.y / inertia.y + turn.z * lift.z / inertia.z, heavier);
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
            if (Moves) _hookPoint = Anchor.transform.position; // where the picture has it
            Thicken(from);
            if (_bent && _path.Count > 0) { DrawBent(from); return; }
            if (_cable.positionCount != _points.Length) _cable.positionCount = _points.Length;
            Vector3 way = _hookPoint - from, flat = way.normalized;
            float distance = way.magnitude, slack = Mathf.Max(0f, _model.Length - distance);
            // A loose cable hangs in a curve; a tight one is nearly straight.
            float sag = Mathf.Sqrt(3f * distance * slack / 8f) + 0.012f * distance * Mathf.Clamp01(1f - _reading.Pull / 15000f); // evened out, or it would tremble from picture to picture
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

        /// <summary>With the calm display, on trial, the far end is drawn no thinner than can be seen; 25 m away the real cable is less than one line of the picture. Else as thick as it is.</summary>
        private void Thicken(Vector3 from)
        {
            float near = Thick, far = Thick;
            if (Options.Is(Option.CalmDisplay))
            {
                if (_view == null) _view = Camera.main;
                if (_view != null)
                {
                    float share = 2f * Mathf.Tan(_view.fieldOfView * 0.5f * Mathf.Deg2Rad) * Thinnest;
                    Vector3 eye = _view.transform.position;
                    (near, far) = (Mathf.Max(Thick, Vector3.Distance(eye, from) * share), Mathf.Max(Thick, Vector3.Distance(eye, _hookPoint) * share));
                }
            }
            if (_cable.startWidth != near) _cable.startWidth = near;
            if (_cable.endWidth != far) _cable.endWidth = far;
        }

        /// <summary>Tight round the trunks; its height goes evenly from the bumper to the hook.</summary>
        private void DrawBent(Vector3 from)
        {
            _path.Points(_corners);
            _cable.positionCount = _corners.Count + 1;
            _cable.SetPosition(0, transform.TransformPoint(drumTop));
            float gone = 0f, whole = Mathf.Max(_path.Length, 0.01f);
            Vector3 last = from;
            for (int i = 0; i < _corners.Count; i++)
            {
                var p = new Vector3(_corners[i].X, 0f, _corners[i].Z);
                if (i == 0) (p.x, p.z) = (from.x, from.z); // between two steps the picture is a little ahead
                gone += i == 0 ? 0f : new Vector2(p.x - last.x, p.z - last.z).magnitude;
                p.y = Mathf.Lerp(from.y, _hookPoint.y, gone / whole);
                _cable.SetPosition(i + 1, p);
                if (i == _corners.Count - 1) _hook.SetPositionAndRotation(p, Quaternion.LookRotation(p - last));
                last = p;
            }
        }
    }
}
