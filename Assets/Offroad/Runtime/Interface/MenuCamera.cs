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
        private static readonly float[] Lenses = { 30f, 36f, 43f, 51f, 60f }; // degrees; a wide one stands closer, where trees leave no other place
        private static readonly float[] Rise = { 0f, 1.3f, 2.8f }; // m above the usual height
        private const float TruckSeen = 8.2f, Share = 0.56f, Middle = 0.665f; // m seen from the front corner, of the width of the screen, and where on it
        private const float Handover = 1.1f; // s
        private const float Nearest = 5.5f; // m from the truck; closer the camera would be in it
        private const float Reach = 26f;    // m; trees further from the truck do not come in between
        private const float Room = 0.45f;   // m round the camera that stay free
        private const int Sides = 36, Turns = 72; // directions looked at when choosing, and in the garage
        private const float Enough = 0.015f; // of the truck; hidden less than this counts as free

        /// <summary>From where the truck looks how good, degrees from its front, either side: best from before its corner, then from behind it, least straight from front and rear.</summary>
        private static readonly AnimationCurve Looks = new AnimationCurve(new Keyframe(0f, -1.6f), new Keyframe(22f, -0.35f), new Keyframe(34f, 0f), new Keyframe(48f, -0.25f), new Keyframe(65f, -0.8f),
            new Keyframe(90f, -1.45f), new Keyframe(125f, -1.25f), new Keyframe(145f, -0.95f), new Keyframe(162f, -1.2f), new Keyframe(180f, -2.1f));

        private Camera _view;
        private Transform _truck;
        private bool _on;
        private TruckCamera _follow;
        private float _angle, _since, _lens, _seen = Lenses[0], _rise, _near, _aspect, _left = -1f;
        private readonly List<Crown> _trees = new List<Crown>();
        private readonly float[] _lensAt = new float[Turns], _riseAt = new float[Turns], _nearAt = new float[Turns], _floorAt = new float[Turns]; // in the garage, for each direction
        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private readonly Collider[] _touched = new Collider[4];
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

        private float Usually => _follow != null ? _follow.Lens : _lens; // of the camera that takes over

        /// <summary>For the tests: nothing stands before the truck, wherever the camera swings to.</summary>
        public bool Clear { get; private set; }

        /// <summary>Trees should give way: the player turns the truck, or no side was found from which it is free.</summary>
        public bool GiveWay => _on && (_byHand || !Clear);

        /// <summary>While the player turns it, trees give way in the picture, so only ground and rocks are in the way. In the menu they count: it looks for a side without them first.</summary>
        public bool ThroughTrees { get; set; }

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
            if (!softly) _view.fieldOfView = Usually;
        }

        private void LateUpdate()
        {
            if (_on) { Stand(); return; }
            if (_left < 0f) return;
            _left -= Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(_left / Handover));
            // The other camera has put it where it wants it; go there from where the menu left it.
            transform.SetPositionAndRotation(Vector3.Lerp(_from, transform.position, t), Quaternion.Slerp(_fromTurn, transform.rotation, t));
            _view.fieldOfView = Mathf.Lerp(_seen, Usually, t);
            if (_left < 0f) _view.fieldOfView = Usually;
        }

        private void Stand()
        {
            if (Mathf.Abs(_view.aspect - _aspect) > 0.05f) Choose(); // a screen that was unfolded or turned is seen from another distance
            float floor = float.NaN, swing = _byHand ? _turned : Options.Is(Option.LessMovement) ? 0f : Swing * Mathf.Sin((Time.unscaledTime - _since) / Round * 2f * Mathf.PI);
            if (_byHand)
            {
                // Between two of the directions looked at.
                float on = Mathf.Repeat(_turned, 360f) * Turns / 360f, part = on - Mathf.Floor(on);
                int a = (int)on % Turns, b = (a + 1) % Turns;
                _seen = Mathf.Lerp(_lensAt[a], _lensAt[b], part);
                _rise = Mathf.Lerp(_riseAt[a], _riseAt[b], part);
                _near = Mathf.Lerp(_nearAt[a], _nearAt[b], part);
                floor = Mathf.Lerp(_floorAt[a], _floorAt[b], part);
                _view.fieldOfView = _seen;
            }
            Place(_angle + swing, out Vector3 at, out Quaternion turn, floor);
            if (_byHand) at = Vector3.LerpUnclamped(From, at, _near);
            transform.SetPositionAndRotation(at, turn);
        }

        private float Away => TruckSeen / (_share * 2f * Mathf.Tan(_seen * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, _view.aspect));

        /// <param name="floor">How high the camera stands there at least, when that is known already; otherwise the ground is asked.</param>
        private void Place(float angle, out Vector3 at, out Quaternion turn, float floor = float.NaN)
        {
            Vector3 middle = _truck.position + Vector3.up * 0.55f, front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            at = middle + Quaternion.AngleAxis(angle, Vector3.up) * front * Away;
            at.y = (float.IsNaN(floor) ? Mathf.Max(Ground(at) + 0.95f, middle.y + 0.1f) : floor) + _rise;
            Vector3 way = middle - at;
            // Turned a little to the left, so that the truck stands at the right.
            float half = Mathf.Tan(_seen * 0.5f * Mathf.Deg2Rad) * _view.aspect, aside = Mathf.Atan((_middle - 0.5f) * 2f * half) * Mathf.Rad2Deg;
            turn = Quaternion.LookRotation(way) * Quaternion.AngleAxis(-aside, Vector3.up);
            turn = Quaternion.LookRotation(turn * Vector3.forward, Vector3.up);
        }

        private Vector3 From => _truck.position + Vector3.up * 1.6f;

        /// <summary>How much of the way to the camera is free of walls and rocks: 1 all of it. It then stands before them, as the camera behind the truck does.</summary>
        private float Free(Vector3 at)
        {
            Vector3 way = at - From;
            float free = way.magnitude;
            int count = Physics.SphereCastNonAlloc(From, 0.4f, way / free, _hits, free, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!Trunk(_hits[i].collider)) free = Mathf.Min(free, Mathf.Max(_hits[i].distance, Nearest));
            return free / way.magnitude;
        }

        /// <summary>A trunk hides little and is passed in a moment; to draw near for each would be a jump.</summary>
        private static bool Trunk(Collider thing) => thing is CapsuleCollider;

        /// <summary>The ground there, not the top of a trunk above it.</summary>
        private float Ground(Vector3 at)
        {
            int count = Physics.RaycastNonAlloc(new Vector3(at.x, _truck.position.y + 40f, at.z), Vector3.down, _hits, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            float high = float.MinValue;
            for (int i = 0; i < count; i++) if (!Trunk(_hits[i].collider)) high = Mathf.Max(high, _hits[i].point.y);
            return high > float.MinValue ? high : _truck.position.y;
        }

        /// <summary>Where the truck is looked at, in its own frame, on the side of the camera: wheels, frame, bed and bonnet, cab. Its origin is 0.85 m above the ground.</summary>
        private static readonly Vector3[] Points =
        {
            new Vector3(1f, -0.60f, 2.6f), new Vector3(1f, -0.60f, -2.4f), new Vector3(1f, 1.10f, 3.2f), new Vector3(1f, 1.10f, -3.7f), new Vector3(0f, 2.10f, 1.2f), new Vector3(1f, 0.30f, 0f),
            new Vector3(1f, -0.60f, -1.0f), new Vector3(1f, 0.30f, 3.6f), new Vector3(1f, 0.30f, -3.7f), new Vector3(1f, 0.30f, 1.8f), new Vector3(1f, 0.30f, -1.9f), new Vector3(1f, 1.10f, 1.8f),
            new Vector3(1f, 1.10f, -0.1f), new Vector3(1f, 1.10f, -1.9f), new Vector3(-1f, -0.60f, 2.6f), new Vector3(-1f, 1.10f, 3.2f), new Vector3(-1f, 0.80f, -3.7f), new Vector3(1f, 1.70f, 0.7f)
        };

        /// <summary>How much of the truck is hidden from the camera when it stands there, 0 to 1, and more when it stands in something.</summary>
        /// <param name="most">More than this is not of interest: it stops counting there.</param>
        private float Hidden(Vector3 at, float most = float.MaxValue)
        {
            float hidden = 0f, room = float.MaxValue;
            for (int i = 0; i < _trees.Count; i++) room = Mathf.Min(room, _trees[i].Away(at));
            if (room < Room) hidden += 0.3f + Mathf.Min(1f, Room - room);
            if (hidden <= most && InSomething(at)) hidden += 1f;
            float side = _truck.InverseTransformPoint(at).x < 0f ? -1f : 1f;
            for (int n = 0; n < Points.Length && hidden <= most; n++)
            {
                Vector3 seen = _truck.TransformPoint(new Vector3(Points[n].x * side, Points[n].y, Points[n].z));
                float free = 1f;
                for (int i = 0; i < _trees.Count && free > 0f; i++) free *= 1f - _trees[i].Covers(at, seen);
                if (free > 0f && Physics.Linecast(at, seen, out RaycastHit hit, ~(1 << 2), QueryTriggerInteraction.Ignore) && !Trunk(hit.collider)) free = 0f;
                hidden += (1f - free) / Points.Length;
            }
            return hidden;
        }

        private bool InSomething(Vector3 at)
        {
            int count = Physics.OverlapSphereNonAlloc(at, 0.6f, _touched, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!(_byHand && ThroughTrees && Trunk(_touched[i]))) return true;
            return false;
        }

        /// <summary>Boughs close before the lens on the side of the menu make its words hard to read.</summary>
        private float Foreground(Vector3 at, Quaternion turn)
        {
            float half = Mathf.Tan(_seen * 0.5f * Mathf.Deg2Rad), covered = 0f;
            for (int i = 0; i < 6; i++)
            {
                Vector3 to = at + turn * new Vector3((i % 3 * 0.3f - 0.85f) * half * _view.aspect, (i / 3 - 0.5f) * half, 1f) * 7f;
                float free = 1f;
                for (int n = 0; n < _trees.Count && free > 0f; n++) free *= 1f - _trees[n].Covers(at, to);
                covered += (1f - free) / 6f;
            }
            return covered;
        }

        /// <summary>
        /// Finds from where the truck is seen free and lit, from as low and with as long a lens as possible. Trees are asked by their shape, because of them only the trunk is solid. Done once, when the page
        /// opens; the best looking places are tried first, and it ends when no other can be better.
        /// </summary>
        private void Choose()
        {
            _aspect = _view.aspect;
            Crowns.Near(_truck.position, Reach, _trees);
            if (_byHand && ThroughTrees) _trees.Clear();
            Vector3 light = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.4f, -0.7f, 0.5f), front = Vector3.ProjectOnPlane(_truck.forward, Vector3.up).normalized;
            light = -Vector3.ProjectOnPlane(light, Vector3.up).normalized;
            float best = float.MinValue, chosen = 34f, lens = Lenses[0], rise = 0f, least = 1f;
            for (int high = 0; high < Rise.Length; high++)
            for (int wide = 0; wide < Lenses.Length; wide++)
            {
                _seen = Lenses[wide];
                _rise = Rise[high];
                float same = -0.45f * wide - 0.5f * high;
                for (int i = 0; i < Sides; i++)
                {
                    float angle = (i + 0.4f) * 360f / Sides - 180f;
                    // The side with the sun on it shows its shape; from right behind the sun it is flat.
                    float sun = Vector3.Dot(Quaternion.AngleAxis(angle, Vector3.up) * front, light), score = same + Looks.Evaluate(Mathf.Abs(angle)) + (sun > 0.9f ? 0.5f : sun) + (angle > 0f ? 0.1f : 0f);
                    if (score <= best) continue;
                    float hidden = 0f;
                    for (int swing = -1; swing <= 1 && score > best; swing++)
                    {
                        Place(angle + swing * Swing, out Vector3 at, out Quaternion turn);
                        float now = Hidden(at, Mathf.Max(Enough, (score - best - 1.2f) / 8f)); // hidden more than that it cannot win
                        hidden = Mathf.Max(hidden, now);
                        score -= (now > Enough ? 1.2f + 8f * now : 0f) + 0.6f * Foreground(at, turn);
                        score -= Mathf.Abs(at.y - _rise - _truck.position.y - 0.7f) * 0.25f; // neither from a hill nor from a hole
                    }
                    if (score <= best) continue;
                    (best, chosen, lens, rise, least) = (score, angle, _seen, _rise, hidden);
                }
            }
            Clear = least <= Enough;
            _angle = chosen;
            _rise = rise;
            _view.fieldOfView = _seen = lens;
            if (_byHand) AllRound();
        }

        /// <summary>For the garage: from how near and how high the truck is seen best in each direction, so that turning it asks nothing any more. Neighbours differ little, or the picture would jump.</summary>
        private void AllRound()
        {
            const float step = 360f / Turns, lensStep = 2.2f, riseStep = 0.3f, nearStep = 0.03f, floorStep = 0.6f; // degrees, m, share of the way and m from one to the next
            for (int i = 0; i < Turns; i++)
            {
                float best = float.MaxValue;
                for (int high = 0; high < Rise.Length && best > 0f; high++)
                for (int wide = 0; wide < Lenses.Length && best > 0f; wide++)
                {
                    (_seen, _rise) = (Lenses[wide], Rise[high]);
                    Place(_angle + i * step, out Vector3 at, out _);
                    float hidden = Hidden(at, best);
                    float cost = hidden <= Enough ? 0f : hidden + 0.01f * wide + 0.02f * high;
                    if (cost >= best) continue;
                    (best, _lensAt[i], _riseAt[i], _nearAt[i]) = (cost, _seen, _rise, Free(at));
                }
            }
            // The nearest one counts: what is free from afar is so from nearer by too. Before a wall or a bank the camera begins to climb early.
            Even();
            // How high the ground is where the camera stands now.
            for (int i = 0; i < Turns; i++)
            {
                (_seen, _rise) = (_lensAt[i], 0f);
                Place(_angle + i * step, out Vector3 at, out _);
                _floorAt[i] = at.y;
            }
            Even();
            void Even()
            {
                for (int round = 0; round < 2; round++)
                {
                    for (int i = 0; i < Turns; i++) After(i, (i + Turns - 1) % Turns);
                    for (int i = Turns - 1; i >= 0; i--) After(i, (i + 1) % Turns);
                }
            }
            void After(int i, int other)
            {
                _lensAt[i] = Mathf.Max(_lensAt[i], _lensAt[other] - lensStep);
                _riseAt[i] = Mathf.Max(_riseAt[i], _riseAt[other] - riseStep);
                _nearAt[i] = Mathf.Min(_nearAt[i], _nearAt[other] + nearStep);
                _floorAt[i] = Mathf.Max(_floorAt[i], _floorAt[other] - floorStep);
            }
            (_seen, _rise, _near) = (_lensAt[0], _riseAt[0], _nearAt[0]);
        }
    }
}
