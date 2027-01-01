using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Moves the parts of the prototype after the simulation: wheels, axles, steering, arms, springs, dampers, shafts, winch, dials. It reads
    /// the places of the wheels and a few public values each frame and never writes any.
    /// </summary>
    public class TruckRig : MonoBehaviour
    {
        /// <summary>A part between two others that turns to follow both.</summary>
        [Serializable]
        public struct Link
        {
            public int bone, from, to;
            public Vector3 a, b;
            [Tooltip("Turns round its own length with the wheels.")] public bool turns;
        }

        [Header("Moving parts, in the frame of the truck")]
        public Transform[] bones;
        public Vector3[] rest;
        public Link[] links;
        [Tooltip("Left and right for each axle.")] public Transform[] wheels;
        public int axleBone, knuckleBone, drumBone;
        [Tooltip("The arm on the steering box; its end and the place on the left swivel that the rod joins, when the truck stands.")] public int dropBone;
        public Vector3 dropEnd, steerArm;
        public Vector3 kingPin;

        [Header("Cab")]
        public Transform steeringWheel;
        public Transform engineNeedle, speedNeedle;
        public Quaternion steeringTilt, panelTilt;
        public float sweep, engineScale, speedScale;
        [Tooltip("Small dials: share of the brakes used, pull of the winch.")] public Transform brakeNeedle, pullNeedle;
        [Tooltip("Pull of the winch at the end of its scale, N.")] public float pullScale;
        public CabDisplay display;

        [Header("Looks")]
        public GameObject hook;
        public Renderer[] body, wheelLooks;

        // Turns of the shafts for one turn of the wheels: axle and hub gears together.
        private const float ShaftTurns = 6.2f, SteeringTurns = 15f;
        // What today's truck shows and the prototype replaces. Load, straps, cable and flying mud stay.
        private static readonly HashSet<string> Old = new HashSet<string> { "Paint", "Chassis", "Glass", "Planks", "Bright metal", "Headlights", "Tail lights", "Indicators", "Rubber", "Winch drum", "Axle" };
        private static readonly int Dirt = Shader.PropertyToID("_Dirt"), MudLine = Shader.PropertyToID("_MudLine"), Caked = Shader.PropertyToID("_Caked");

        private TruckController _truck;
        private Winch _winch;
        private WheelEffects _effects;
        private DriveTrials _trials; // whether there is a tank
        private float _asked;
        private readonly List<Renderer> _old = new List<Renderer>();
        private readonly List<Material> _bodyLooks = new List<Material>(), _wheelMaterials = new List<Material>();
        private float _turn, _lastSpin, _caked = -10f, _mud = -1000f;

        /// <summary>Frames in which a prototype was shown and moved; tells a test that it really ran with it.</summary>
        public static int Followed { get; private set; }

        /// <summary>Mud that has stuck to the truck up to this height above its frame; read by the test.</summary>
        public float CakedTo => _caked;

        private const float ModelRadius = 0.55f, ModelWidth = 0.40f; // m, as in Editor/Plan.cs

        public void Attach(TruckController truck)
        {
            _truck = truck;
            _winch = truck.GetComponent<Winch>();
            _effects = truck.GetComponentInChildren<WheelEffects>();
            foreach (MeshRenderer look in truck.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (look.transform.IsChildOf(transform)) continue;
                bool wheel = false;
                foreach (AxleSetup axle in truck.axles) wheel |= look.transform.IsChildOf(axle.leftVisual) || look.transform.IsChildOf(axle.rightVisual);
                if (wheel || Old.Contains(look.name) || (_winch != null && _winch.drum != null && look.transform.IsChildOf(_winch.drum))) _old.Add(look);
            }
            // Own copies: the materials in the project keep their values.
            Own(body, _bodyLooks);
            Own(wheelLooks, _wheelMaterials);
            // Other tyres from the garage are drawn as large as they are. The rim grows along; a model of its own for each size comes with the parts that stay.
            var size = new Vector3(truck.tyre.Width / ModelWidth, truck.tyre.Radius / ModelRadius, truck.tyre.Radius / ModelRadius);
            foreach (Transform wheel in wheels) wheel.localScale = size;
        }

        private static void Own(Renderer[] looks, List<Material> made)
        {
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer look in looks)
            {
                Material shared = look.sharedMaterial;
                if (!copies.TryGetValue(shared, out Material copy)) { copies[shared] = copy = new Material(shared); made.Add(copy); }
                look.sharedMaterial = copy;
            }
        }

        private void OnDestroy()
        {
            foreach (Material m in _bodyLooks) Destroy(m);
            foreach (Material m in _wheelMaterials) Destroy(m);
        }

        private void OnDisable()
        {
            CabLight.Off();
            MirrorView.Off();
        }

        public void Swap(bool prototype)
        {
            foreach (Renderer look in _old) if (look != null) look.enabled = !prototype;
            gameObject.SetActive(prototype);
            if (prototype) Follow();
        }

        private void LateUpdate()
        {
            if (_truck == null) return;
            Follow();
            Followed++;
        }

        /// <summary>Puts every part where the simulation has it now.</summary>
        public void Follow()
        {
            float steer = 0f, spin = 0f;
            for (int a = 0; a < _truck.axles.Length && a * 2 + 1 < wheels.Length; a++)
            {
                Transform left = _truck.axles[a].leftVisual, right = _truck.axles[a].rightVisual;
                Vector3 l = left.localPosition, r = right.localPosition;
                var roll = Quaternion.FromToRotation(Vector3.right, (r - l).normalized);
                Transform axle = bones[axleBone + a];
                axle.localPosition = (l + r) * 0.5f;
                axle.localRotation = roll;
                // The hub stays exactly where the simulation has it; the wheel leans with its axle.
                wheels[a * 2].localPosition = l;
                wheels[a * 2].localRotation = roll * left.localRotation * Quaternion.Euler(0f, 180f, 0f);
                wheels[a * 2 + 1].localPosition = r;
                wheels[a * 2 + 1].localRotation = roll * right.localRotation;
                if (a > 0) continue;
                float half = (r - l).magnitude * 0.5f - kingPin.x;
                for (int side = 0; side < 2; side++)
                {
                    Transform hub = side == 0 ? right : left, knuckle = bones[knuckleBone + side];
                    Vector3 across = hub.localRotation * Vector3.right;
                    float turn = Mathf.Atan2(-across.z, across.x) * Mathf.Rad2Deg;
                    knuckle.localPosition = hub.localPosition - roll * new Vector3(side == 0 ? half : -half, 0f, 0f);
                    knuckle.localRotation = roll * Quaternion.Euler(0f, turn, 0f);
                    steer += turn * 0.5f;
                    if (side == 1 && dropBone > 0) bones[dropBone].localRotation = Quaternion.Euler(DropAngle(knuckle.localPosition + knuckle.localRotation * (steerArm - rest[knuckleBone + 1]) - rest[dropBone]), 0f, 0f);
                }
            }
            Transform driven = _truck.axles[_truck.axles.Length - 1].rightVisual;
            Vector3 ahead = driven.localRotation * Vector3.forward;
            spin = Mathf.Atan2(-ahead.y, ahead.z) * Mathf.Rad2Deg;
            _turn = Mathf.Repeat(_turn + Mathf.DeltaAngle(_lastSpin, spin) * ShaftTurns, 360f);
            _lastSpin = spin;

            foreach (Link link in links)
            {
                Transform from = bones[link.from], to = bones[link.to];
                Vector3 a = from.localPosition + from.localRotation * (link.a - rest[link.from]), b = to.localPosition + to.localRotation * (link.b - rest[link.to]);
                Vector3 now = (b - a).normalized, was = (link.b - link.a).normalized;
                Quaternion turn = Quaternion.FromToRotation(was, now);
                if (link.turns) turn = Quaternion.AngleAxis(link.b.z > link.a.z ? -_turn : _turn, now) * turn;
                bones[link.bone].localPosition = a;
                bones[link.bone].localRotation = turn;
            }

            if (_winch != null)
            {
                if (_winch.drum != null) bones[drumBone].localRotation = _winch.drum.localRotation;
                if (hook != null && hook.activeSelf == _winch.Hooked) hook.SetActive(!_winch.Hooked);
            }
            if (steeringWheel != null)
            {
                steeringWheel.localRotation = steeringTilt * Quaternion.Euler(0f, 0f, -steer * SteeringTurns);
                float engine = _truck.Powertrain != null ? _truck.Powertrain.Rpm / engineScale : 0f, speed = Mathf.Abs(_truck.Speed) * 3.6f / speedScale;
                engineNeedle.localRotation = panelTilt * Quaternion.Euler(0f, 0f, sweep * (Mathf.Clamp01(engine) - 0.5f));
                speedNeedle.localRotation = panelTilt * Quaternion.Euler(0f, 0f, sweep * (Mathf.Clamp01(speed) - 0.5f));
                float brake = _truck.Powertrain != null ? _truck.Powertrain.Brake : 0f, pull = _winch != null ? _winch.Tension / pullScale : 0f;
                brakeNeedle.localRotation = panelTilt * Quaternion.Euler(0f, 0f, sweep * (Mathf.Clamp01(brake) - 0.5f));
                pullNeedle.localRotation = panelTilt * Quaternion.Euler(0f, 0f, sweep * (Mathf.Clamp01(pull) - 0.5f));
                // Nobody can read it from outside.
                Camera eye = Camera.main;
                bool near = eye != null && (eye.transform.position - display.transform.TransformPoint(display.screen)).sqrMagnitude < 9f;
                if (display.gameObject.activeSelf != near) display.gameObject.SetActive(near);
                if (near)
                {
                    if (_trials == null && Time.unscaledTime >= _asked) { _asked = Time.unscaledTime + 2f; _trials = FindFirstObjectByType<DriveTrials>(); }
                    display.Read(_truck, _winch, _trials != null ? _trials.Tank : null);
                }
                MirrorView.Follow(transform, near);
                // From 80 m on there is no cab behind the panes.
                CabLight.Follow(transform, eye != null && (eye.transform.position - transform.position).sqrMagnitude < 85f * 85f);
            }
            Soil();
        }

        /// <summary>
        /// Turn of the arm on the steering box at which the rod to the swivel keeps its length, for the swivel's joint seen from the box.
        /// The arm hangs down and swings fore and aft; of the two answers the one nearer to hanging is right.
        /// </summary>
        private float DropAngle(Vector3 joint)
        {
            float arm = (dropEnd - rest[dropBone]).magnitude, rod = (steerArm - dropEnd).magnitude;
            float across = Mathf.Sqrt(joint.y * joint.y + joint.z * joint.z);
            float open = Mathf.Acos(Mathf.Clamp((rod * rod - arm * arm - joint.sqrMagnitude) / (2f * arm * across), -1f, 1f)) * Mathf.Rad2Deg;
            float way = Mathf.Atan2(joint.z, joint.y) * Mathf.Rad2Deg, a = Mathf.DeltaAngle(0f, way - open), b = Mathf.DeltaAngle(0f, way + open);
            return Mathf.Abs(a) < Mathf.Abs(b) ? a : b;
        }

        private void Soil()
        {
            float line = -1000f;
            for (int i = 0; i < _truck.Wheels.Count; i++)
                if (_truck.TryGetContact(i, out Vector3 point, out Vector3 _, out bool mud) && mud)
                {
                    line = Mathf.Max(line, point.y);
                    // What was under the surface stays brown, with a little that the wheels threw higher.
                    _caked = Mathf.Max(_caked, _truck.transform.InverseTransformPoint(new Vector3(_truck.transform.position.x, point.y, _truck.transform.position.z)).y + 0.04f);
                }
            _mud = line;
            float bodyDirt = 0.3f, wheelDirt = 0.2f;
            if (_effects != null)
            {
                if (_effects.body.Length > 0) bodyDirt = _effects.body[0].GetFloat(Dirt);
                if (_effects.wheels.Length > 0) wheelDirt = _effects.wheels[0].GetFloat(Dirt);
            }
            foreach (Material m in _bodyLooks) { m.SetFloat(Dirt, bodyDirt); m.SetFloat(MudLine, _mud); m.SetFloat(Caked, _caked); }
            foreach (Material m in _wheelMaterials) { m.SetFloat(Dirt, wheelDirt); m.SetFloat(MudLine, _mud); }
        }
    }
}
