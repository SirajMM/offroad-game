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

        private float _yaw = 25f, _pitch = 18f, _targetYaw;
        private Vector3 _focus;
        private bool _started;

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
            Vector3 look = _focus + Vector3.up * height;
            Vector3 back = rotation * Vector3.back;
            float reach = distance;
            // Layer 2 (Ignore Raycast) holds the truck itself.
            if (Physics.SphereCast(look, 0.3f, back, out RaycastHit hit, distance, ~(1 << 2), QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(2f, hit.distance);
            transform.SetPositionAndRotation(look + back * reach, rotation);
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
