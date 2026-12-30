using System.Collections.Generic;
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
        private const float Swing = 6f, Round = 46f; // degrees to each side, s for one swing
        private static readonly float[] Lenses = { 30f, 42f }; // degrees; the wide one stands closer, where trees leave no other place
        private const float TruckSeen = 8.2f, Share = 0.56f, Middle = 0.665f; // m seen from the front corner, of the width of the screen, and where on it
        private const float Handover = 1.1f; // s
        private const float Nearest = 5.5f; // m from the truck; closer the camera would be in it
        private static readonly float[] Around = { 34f, -34f, 46f, -46f, 24f, -24f, 60f, -60f, 145f, -145f, 160f, -160f, 90f, -90f }; // from the front of the truck; the best looking first

        private Camera _view;
        private Transform _truck;
        private bool _on;
        private TruckCamera _follow;
        private float _angle, _since, _lens, _seen = Lenses[0], _aspect, _left = -1f;
        private readonly List<(Vector2 at, float crown)> _trees = new List<(Vector2, float)>();
        private float _middle = Middle, _share = Share, _turned;
        private bool _byHand;
        private Vector3 _from;
        private Quaternion _fromTurn;

        public static MenuCamera Add(Camera view, Transform truck)
        {
            var camera = view.gameObject.AddComponent<MenuCamera>();
            camera._view = view;
            camera._truck = truck;
            camera._lens = view.fieldOfView;
            camera._follow = view.GetComponent<TruckCamera>();
            return camera;
        }

        private float Lens => _follow != null ? _follow.Lens : _lens; // of the camera that takes over

        /// <summary>For the tests: nothing stands before the truck, wherever the camera swings to.</summary>
        public bool Clear { get; private set; }

        /// <summary>For a page that lets the player look at the truck: it stands in the free room between the lists, and turns only by hand.</summary>
        /// <param name="middle">Of the room, across the screen from 0 to 1.</param>
        /// <param name="share">Of the width of the screen the truck may take.</param>
        public void Between(float middle, float share)
        {
            if (_byHand && Mathf.Abs(_middle - middle) < 0.002f && Mathf.Abs(_share - share) < 0.002f) return;
            if (!_byHand) _turned = 0f;
            _byHand = true;
            _middle = middle;
            _share = share;
            Again();
        }

        /// <summary>As the menu has it.</summary>
        public void Usual()
        {
            if (!_byHand) return;
            _byHand = false;
            _middle = Middle;
            _share = Share;
            _turned = 0f;
            Again();
        }

        /// <summary>Round the truck, degrees.</summary>
        public void Turn(float degrees) => _turned = Mathf.Repeat(_turned + degrees, 360f);

        private void Again()
        {
            if (!_on) return;
            _since = Time.unscaledTime;
            Choose();
            Stand();
        }

        public void Begin()
        {
            _on = true;
            _left = -1f;
            _since = Time.unscaledTime;
            Choose();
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
            if (!softly) _view.fieldOfView = Lens;
        }

        private void LateUpdate()
        {
            if (_on) { Stand(); return; }
            if (_left < 0f) return;
            _left -= Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(_left / Handover));
            // The other camera has put it where it wants it; go there from where the menu left it.
            transform.SetPositionAndRotation(Vector3.Lerp(_from, transform.position, t), Quaternion.Slerp(_fromTurn, transform.rotation, t));
            _view.fieldOfView = Mathf.Lerp(_seen, Lens, t);
            if (_left < 0f) _view.fieldOfView = Lens;
        }

        private void Stand()
        {
            if (Mathf.Abs(_view.aspect - _aspect) > 0.05f) Choose(); // a screen that was unfolded or turned is seen from another distance
            float swing = _byHand ? _turned : Options.Is(Option.LessMovement) ? 0f : Swing * Mathf.Sin((Time.unscaledTime - _since) / Round * 2f * Mathf.PI);
            Place(_angle + swing, out Vector3 at, out Quaternion turn);
            if (_byHand) at = Before(at);
            transform.SetPositionAndRotation(at, turn);
        }

        private float Away => TruckSeen / (_share * 2f * Mathf.Tan(_seen * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, _view.aspect));

        private void Place(float angle, out Vector3 at, out Quaternion turn)
        {
            Vector3 middle = _truck.position + Vector3.up * 0.55f, front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            at = middle + Quaternion.AngleAxis(angle, Vector3.up) * front * Away;
            at.y = Mathf.Max(Ground(at) + 0.95f, middle.y + 0.1f);
            Vector3 way = middle - at;
            // Turned a little to the left, so that the truck stands at the right.
            float half = Mathf.Tan(_seen * 0.5f * Mathf.Deg2Rad) * _view.aspect, aside = Mathf.Atan((_middle - 0.5f) * 2f * half) * Mathf.Rad2Deg;
            turn = Quaternion.LookRotation(way) * Quaternion.AngleAxis(-aside, Vector3.up);
            turn = Quaternion.LookRotation(turn * Vector3.forward, Vector3.up);
        }

        /// <summary>Turned by hand, a wall or a trunk may be in the way. Then it stands before it, as the camera behind the truck does.</summary>
        private Vector3 Before(Vector3 at)
        {
            Vector3 from = _truck.position + Vector3.up * 1.6f, way = at - from;
            float free = Physics.SphereCast(from, 0.4f, way.normalized, out RaycastHit hit, way.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore) ? Mathf.Max(hit.distance, Nearest) : way.magnitude;
            return from + way.normalized * Mathf.Min(free, way.magnitude);
        }

        private float Ground(Vector3 at) => Physics.Raycast(new Vector3(at.x, _truck.position.y + 40f, at.z), Vector3.down, out RaycastHit hit, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point.y : _truck.position.y;

        /// <summary>What has branches near the truck, from above. Trees are solid only at the trunk, so no ray finds them.</summary>
        private void FindTrees()
        {
            _trees.Clear();
            Vector2 truck = new Vector2(_truck.position.x, _truck.position.z);
            foreach (WinchAnchor tree in WinchAnchor.All)
            {
                var at = new Vector2(tree.transform.position.x, tree.transform.position.z);
                if (tree.radius <= 0f || (at - truck).sqrMagnitude > 35f * 35f) continue;
                float crown = 0f;
                foreach (Renderer part in tree.GetComponentsInChildren<Renderer>()) crown = Mathf.Max(crown, part.bounds.extents.x, part.bounds.extents.z);
                _trees.Add((at, crown));
            }
        }

        /// <summary>How much of the view from the camera to the truck, from end to end, has branches in it. 0: none.</summary>
        private float Branches(Vector3 at)
        {
            const float half = 3.5f; // m, of the truck
            Vector2 from = new Vector2(at.x, at.z), way = new Vector2(_truck.position.x, _truck.position.z) - from;
            float found = 0f;
            foreach ((Vector2 tree, float crown) in _trees)
            {
                Vector2 to = tree - from;
                if (to.magnitude < crown + 0.4f) { found += 6f; continue; } // the lens is in it
                float along = Vector2.Dot(to, way) / way.sqrMagnitude, aside = (to - way * along).magnitude;
                if (along > 0f && along < 1f) found += 2f * Mathf.Clamp01((crown + half * along - aside) / crown);
            }
            return found;
        }

        /// <summary>Finds from where the truck is seen free and lit, from as low as possible.</summary>
        private void Choose()
        {
            _aspect = _view.aspect;
            FindTrees();
            Vector3 light = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.4f, -0.7f, 0.5f), front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            float best = float.MinValue, chosen = Around[0], lens = Lenses[0];
            for (int n = 0; n < Around.Length * Lenses.Length; n++)
            {
                int i = n % Around.Length;
                _seen = Lenses[n / Around.Length];
                float score = -0.12f * i - 1f * (n / Around.Length), hidden = 0f;
                foreach (float swing in new[] { -Swing, 0f, Swing })
                {
                    Place(Around[i] + swing, out Vector3 at, out _);
                    foreach (float along in new[] { -3f, 0f, 3f })
                    {
                        Vector3 seen = _truck.position + Vector3.up * 0.8f + front * along;
                        if (Physics.Linecast(seen, at, ~(1 << 2), QueryTriggerInteraction.Ignore)) hidden += 1.5f;
                    }
                    hidden += Branches(at);
                    if (Physics.CheckSphere(at, 0.6f, ~(1 << 2), QueryTriggerInteraction.Ignore)) hidden += 3f;
                    score -= Mathf.Abs(at.y - _truck.position.y - 0.7f) * 0.25f; // neither from a hill nor from a hole
                }
                // The side with the sun on it shows its shape; from right behind the sun it is flat.
                float sun = Vector3.Dot(Quaternion.AngleAxis(Around[i], Vector3.up) * front, -Vector3.ProjectOnPlane(light, Vector3.up).normalized);
                score += sun > 0.9f ? 0.5f : sun;
                score -= hidden * 2f; // a free view comes before a good looking one
                if (score <= best) continue;
                best = score;
                chosen = Around[i];
                lens = _seen;
                Clear = hidden <= 0f;
            }
            _angle = chosen;
            _view.fieldOfView = _seen = lens;
        }
    }
}
