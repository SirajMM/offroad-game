using UnityEngine;

namespace Offroad
{
    /// <summary>Orbits the truck. Drag with the right mouse button or a free finger; scroll to zoom.</summary>
    public class TruckCamera : MonoBehaviour
    {
        public Transform target;
        public TruckInput input;
        public float distance = 12f;
        public float height = 1.5f;
        public float sensitivity = 0.2f;

        private float _yaw = 25f, _pitch = 18f, _targetYaw, _more;
        private Vector3 _focus, _aside;
        private bool _started;
        private readonly RaycastHit[] _hits = new RaycastHit[32];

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

            float follow = 1f - Mathf.Exp(-3f * Time.deltaTime);
            _targetYaw = Mathf.LerpAngle(_targetYaw, target.eulerAngles.y, follow);
            _focus = Vector3.Lerp(_focus, target.position, 1f - Mathf.Exp(-12f * Time.deltaTime));

            Quaternion rotation = Quaternion.Euler(_pitch, _targetYaw + _yaw, 0f);
            Along();
            Vector3 look = _focus + _aside + Vector3.up * height;
            Vector3 back = rotation * Vector3.back;
            float reach = Length;
            // Layer 2 (Ignore Raycast) holds the truck itself.
            if (Physics.SphereCast(look, 0.3f, back, out RaycastHit hit, Length, ~(1 << 2), QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(2f, hit.rigidbody == null ? hit.distance : PastLoose(look, back));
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

        /// <summary>How far it is to the first thing that stands fast. Lost cargo lies in the way for a moment; the camera does not flinch from it.</summary>
        private float PastLoose(Vector3 look, Vector3 back)
        {
            float free = Length;
            int count = Physics.SphereCastNonAlloc(look, 0.3f, back, _hits, Length, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_hits[i].rigidbody == null && _hits[i].distance > 0f) free = Mathf.Min(free, _hits[i].distance); // 0: it was inside from the start, which counts for a single ray neither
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
                    break;
                }
            }
            else if (Input.GetMouseButton(1))
            {
                drag = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 15f;
            }
            if (input != null && input.map != null && input.map.Open) return;
            _yaw += drag.x * sensitivity;
            _pitch = Mathf.Clamp(_pitch - drag.y * sensitivity, -5f, 75f);
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y, 5f, 25f);
#endif
        }
    }
}
