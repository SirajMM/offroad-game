using UnityEngine;

namespace Offroad
{
    /// <summary>From where the player sees the truck. The cab only counts where a truck has one that can be looked at from inside.</summary>
    public enum View { Behind, Wheel, Cab }

    /// <summary>
    /// The camera while driving. Behind: orbits the truck; drag with the right mouse button or a free finger, scroll to zoom. At the front wheel: low beside it, to see what it stands on.
    /// In the cab: from the driver's eyes. Two quick taps on the free picture, or V, take the next one. It reads the truck and never touches it.
    /// </summary>
    public class TruckCamera : MonoBehaviour
    {
        public Transform target;
        public TruckInput input;
        public TruckController truck;
        public float distance = 12f;
        public float height = 1.5f;
        public float sensitivity = 0.2f;

        /// <summary>The driver's eyes in the frame of the truck; none for a truck without a cab inside.</summary>
        public Vector3? Eyes
        {
            get => _eyes;
            set { _eyes = value; Follow(); }
        }

        private const float WheelLens = 58f, CabLens = 66f, Near = 0.06f;
        private float _yaw = 25f, _pitch = 18f, _targetYaw, _more;
        private float _asideYaw, _asidePitch; // where the head turns to, at the wheel and in the cab
        private Camera _view;
        private float _lens, _near;
        private Quaternion _head;
        private View _now;
        private Vector3? _eyes;
        private Vector3 _focus, _aside;
        private bool _started;
        private readonly RaycastHit[] _hits = new RaycastHit[32];

        /// <summary>Trunks give way in the picture, so the camera need not come closer for them; rocks and ground still stop it.</summary>
        public bool ThroughTrees { get; set; }

        /// <summary>Front and rear of what the picture is about: the truck, with the trailer when it counts. Half way up.</summary>
        public (Vector3 Front, Vector3 Rear) Ends()
        {
            Vector3 up = Vector3.up * 1.2f, front = target.position + target.forward * 3f + up, rear = target.position - target.forward * 3f + up;
            TrailerUse use = input != null ? input.trailer : null;
            if (use != null && use.Now != TrailerUse.Offer.None) rear = use.Trailer.transform.position - use.Trailer.transform.forward * 2.5f + up;
            return (front, rear);
        }

        /// <summary>What is shown now.</summary>
        public View Now => _now;
        /// <summary>Its angle from top to bottom, degrees, for whoever hands the picture over to it.</summary>
        public float Lens => _now == View.Wheel ? WheelLens : _now == View.Cab ? CabLens : _lens;

        private void Awake()
        {
            _view = GetComponent<Camera>();
            (_lens, _near) = (_view.fieldOfView, _view.nearClipPlane);
        }

        // It sleeps while a page is open, and the settings are one: what was chosen there counts when it wakes.
        private void OnEnable()
        {
            Options.Changed += Follow;
            Follow();
        }

        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (_view == null) return;
            View wanted = NewInterface.CanChange ? (View)Options.Get(Option.View) : View.Behind;
            if (wanted == View.Cab && Eyes == null) wanted = View.Behind;
            if (wanted == _now) return;
            _now = wanted;
            _asideYaw = _asidePitch = 0f;
            if (target != null) _head = target.rotation;
            _view.fieldOfView = Lens;
            _view.nearClipPlane = wanted == View.Behind ? _near : Near;
        }

        /// <summary>The next one this truck has.</summary>
        public void Next()
        {
            int next = (Options.Get(Option.View) + 1) % Options.Choices(Option.View);
            if ((View)next == View.Cab && Eyes == null) next = 0;
            Options.Set(Option.View, next);
        }

        /// <summary>Low beside the right front wheel, looking along it. Moves with the truck, not with the wheel, so that one sees the wheel work.</summary>
        private void AtWheel()
        {
            AxleSetup front = truck.axles[0];
            var hub = new Vector3(front.trackWidth * 0.5f, front.mountHeight, front.z);
            Quaternion turn = _head * Quaternion.Euler(_asidePitch, _asideYaw, 0f);
            Vector3 look = target.TransformPoint(hub + new Vector3(0.1f, -0.75f, 0.1f)), at = look + turn * new Vector3(1.55f, 0.55f, -2.6f);
            // Banks beside a road stand close: nearer then, and never in the ground.
            Vector3 way = at - look;
            if (Physics.SphereCast(look, 0.12f, way.normalized, out RaycastHit hit, way.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.rigidbody == null) at = look + way.normalized * Mathf.Max(1.0f, hit.distance);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(look + _head * new Vector3(0f, 0.1f, 0.5f) - at, _head * Vector3.up));
        }

        /// <summary>The eyes are fixed to the seat; the head follows the turning of the cab a little later, as a neck does.</summary>
        private void InCab() => transform.SetPositionAndRotation(target.TransformPoint(Eyes.Value), _head * Quaternion.Euler(12f + _asidePitch, _asideYaw, 0f));

        private void LateUpdate()
        {
            if (target == null) return;
            if (!_started)
            {
                _focus = target.position;
                _targetYaw = target.eulerAngles.y;
                _started = true;
            }
            ReadDrag();
            _head = Quaternion.Slerp(_head, target.rotation, 1f - Mathf.Exp((Options.Is(Option.LessMovement) ? -5f : -12f) * Time.deltaTime));

            float follow = 1f - Mathf.Exp(-3f * Time.deltaTime);
            _targetYaw = Mathf.LerpAngle(_targetYaw, target.eulerAngles.y, follow);
            _focus = Vector3.Lerp(_focus, target.position, 1f - Mathf.Exp(-12f * Time.deltaTime));

            if (_now == View.Wheel) { AtWheel(); return; }
            if (_now == View.Cab) { InCab(); return; }

            Quaternion rotation = Quaternion.Euler(_pitch, _targetYaw + _yaw, 0f);
            Along();
            Vector3 look = _focus + _aside + Vector3.up * height;
            Vector3 back = rotation * Vector3.back;
            float reach = Length;
            // Layer 2 (Ignore Raycast) holds the truck itself.
            if (Physics.SphereCast(look, 0.3f, back, out RaycastHit hit, Length, ~(1 << 2), QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(2f, Fast(hit) ? hit.distance : PastLoose(look, back));
            transform.SetPositionAndRotation(look + back * reach, rotation);
        }

        private float Length => distance + _more;

        /// <summary>With a trailer on the hook, or while backing up to one, the picture is about both: it looks between them, from further away.</summary>
        private void Along()
        {
            TrailerUse use = input != null ? input.trailer : null;
            Vector3 aside = Vector3.zero;
            float more = 0f;
            if (use != null && use.Now != TrailerUse.Offer.None)
            {
                aside = (use.Trailer.transform.position - target.position) * 0.5f;
                more = aside.magnitude * 0.95f;
            }
            float glide = 1f - Mathf.Exp(-2f * Time.deltaTime);
            _aside = Vector3.Lerp(_aside, aside, glide);
            _more = Mathf.Lerp(_more, more, glide);
        }

        private bool Fast(RaycastHit hit) => hit.rigidbody == null && !(ThroughTrees && hit.collider.TryGetComponent(out WinchAnchor tree) && tree.radius > 0f);

        /// <summary>How far it is to the first thing that stands fast. Lost cargo lies in the way for a moment; the camera does not flinch from it.</summary>
        private float PastLoose(Vector3 look, Vector3 back)
        {
            float free = Length;
            int count = Physics.SphereCastNonAlloc(look, 0.3f, back, _hits, Length, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Fast(_hits[i]) && _hits[i].distance > 0f) free = Mathf.Min(free, _hits[i].distance); // 0: it was inside from the start, which counts for a single ray neither
            return free;
        }

        private void ReadDrag()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Vector2 drag = Vector2.zero;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (input != null && input.OwnsScreenPoint(touch.position)) continue;
                    drag = touch.deltaPosition * (1080f / Screen.height);
                    if (touch.phase == TouchPhase.Ended && touch.tapCount == 2 && NewInterface.On) Next();
                    break;
                }
            }
            else if (Input.GetMouseButton(1))
            {
                drag = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 15f;
            }
            if (input != null && input.map != null && input.map.Open) return;
            if (Input.GetKeyDown(KeyCode.V) && NewInterface.On) Next();
            if (_now != View.Behind)
            {
                float wide = _now == View.Cab ? 120f : 70f;
                _asideYaw = Mathf.Clamp(_asideYaw + drag.x * sensitivity, -wide, wide);
                _asidePitch = Mathf.Clamp(_asidePitch - drag.y * sensitivity, _now == View.Cab ? -35f : -15f, 40f);
                return;
            }
            _yaw += drag.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - drag.y * sensitivity, -5f, 75f);
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y, 5f, 25f);
#endif
        }
    }
}
