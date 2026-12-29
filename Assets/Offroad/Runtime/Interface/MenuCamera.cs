using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The camera of the main menu: low beside the player's own truck, where it really stands, with room for the menu at the left. It
    /// swings slowly, or stands still with less movement, and hands over softly to the camera that follows the truck.
    /// </summary>
    [DefaultExecutionOrder(200)] // after the camera that follows the truck
    public class MenuCamera : MonoBehaviour
    {
        private const float Lens = 30f, Swing = 6f, Round = 46f; // degrees, degrees to each side, s for one swing
        private const float TruckSeen = 8.2f, Share = 0.56f, Middle = 0.665f; // m seen from the front corner, of the width of the screen, and where on it
        private const float Handover = 1.1f; // s
        private static readonly float[] Around = { 34f, -34f, 46f, -46f, 24f, -24f, 60f, -60f, 145f, -145f, 160f, -160f, 90f, -90f }; // from the front of the truck; the best looking first

        private Camera _view;
        private Transform _truck;
        private bool _on;
        private float _angle, _since, _lens, _left = -1f;
        private Vector3 _from;
        private Quaternion _fromTurn;

        public static MenuCamera Add(Camera view, Transform truck)
        {
            var camera = view.gameObject.AddComponent<MenuCamera>();
            camera._view = view;
            camera._truck = truck;
            camera._lens = view.fieldOfView;
            return camera;
        }

        /// <summary>Degrees away from straight in front of the truck, for the tests.</summary>
        public float Angle => _angle;

        public void Begin()
        {
            _on = true;
            _left = -1f;
            _since = Time.unscaledTime;
            _angle = Choose();
            _view.fieldOfView = Lens;
            Stand();
        }

        /// <param name="softly">Glides to where the other camera is; otherwise it is there at once.</param>
        public void End(bool softly)
        {
            if (!_on) return;
            _on = false;
            _from = transform.position;
            _fromTurn = transform.rotation;
            _left = softly ? Handover : -1f;
            if (!softly) _view.fieldOfView = _lens;
        }

        private void LateUpdate()
        {
            if (_on) { Stand(); return; }
            if (_left < 0f) return;
            _left -= Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(_left / Handover));
            // The other camera has put it where it wants it; go there from where the menu left it.
            transform.SetPositionAndRotation(Vector3.Lerp(_from, transform.position, t), Quaternion.Slerp(_fromTurn, transform.rotation, t));
            _view.fieldOfView = Mathf.Lerp(Lens, _lens, t);
            if (_left < 0f) _view.fieldOfView = _lens;
        }

        private void Stand()
        {
            float swing = Options.Is(Option.LessMovement) ? 0f : Swing * Mathf.Sin((Time.unscaledTime - _since) / Round * 2f * Mathf.PI);
            Place(_angle + swing, out Vector3 at, out Quaternion turn);
            transform.SetPositionAndRotation(at, turn);
        }

        private float Away => TruckSeen / (Share * 2f * Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, _view.aspect));

        private void Place(float angle, out Vector3 at, out Quaternion turn)
        {
            Vector3 middle = _truck.position + Vector3.up * 0.55f, front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            at = middle + Quaternion.AngleAxis(angle, Vector3.up) * front * Away;
            at.y = Mathf.Max(Ground(at) + 0.95f, middle.y + 0.1f);
            Vector3 way = middle - at;
            // Turned a little to the left, so that the truck stands at the right.
            float half = Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad) * _view.aspect, aside = Mathf.Atan((Middle - 0.5f) * 2f * half) * Mathf.Rad2Deg;
            turn = Quaternion.LookRotation(way) * Quaternion.AngleAxis(-aside, Vector3.up);
            turn = Quaternion.LookRotation(turn * Vector3.forward, Vector3.up);
        }

        private float Ground(Vector3 at) => Physics.Raycast(new Vector3(at.x, _truck.position.y + 40f, at.z), Vector3.down, out RaycastHit hit, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point.y : _truck.position.y;

        /// <summary>Trees are solid only at the trunk. How many have branches between the camera and the truck.</summary>
        private float Branches(Vector3 at)
        {
            const float crown = 3.4f; // m
            Vector2 from = new Vector2(at.x, at.z), way = new Vector2(_truck.position.x, _truck.position.z) - from;
            float found = 0f;
            foreach (WinchAnchor tree in WinchAnchor.All)
            {
                if (tree.radius <= 0f) continue;
                Vector2 to = new Vector2(tree.transform.position.x, tree.transform.position.z) - from;
                float along = Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude), aside = (to - way * along).magnitude;
                if (aside < crown) found += along < 0.35f ? 2.5f : 1f; // close to the lens they cover everything
            }
            return found;
        }

        /// <summary>Where the truck is seen free and lit, from as low as possible.</summary>
        private float Choose()
        {
            Vector3 light = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.4f, -0.7f, 0.5f), front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            float best = float.MinValue, chosen = Around[0];
            for (int i = 0; i < Around.Length; i++)
            {
                float score = -0.12f * i;
                foreach (float swing in new[] { -Swing, 0f, Swing })
                {
                    Place(Around[i] + swing, out Vector3 at, out _);
                    foreach (float along in new[] { -3f, 0f, 3f })
                    {
                        Vector3 seen = _truck.position + Vector3.up * 0.8f + front * along;
                        if (Physics.Linecast(seen, at, ~(1 << 2), QueryTriggerInteraction.Ignore)) score -= 1.5f;
                    }
                    score -= Branches(at);
                    if (Physics.CheckSphere(at, 0.6f, ~(1 << 2), QueryTriggerInteraction.Ignore)) score -= 3f;
                    score -= Mathf.Abs(at.y - _truck.position.y - 0.7f) * 0.25f; // neither from a hill nor from a hole
                }
                // The side with the sun on it shows its shape; from right behind the sun it is flat.
                float sun = Vector3.Dot(Quaternion.AngleAxis(Around[i], Vector3.up) * front, -Vector3.ProjectOnPlane(light, Vector3.up).normalized);
                score += sun > 0.9f ? 0.5f : sun;
                if (score <= best) continue;
                best = score;
                chosen = Around[i];
            }
            return chosen;
        }
    }
}
