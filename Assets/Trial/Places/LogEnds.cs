using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: the logs that a truck or trailer carries get the sawn ends of the log pile, with year rings instead of flat brown. Only the picture of the ends is changed for another; bark, bodies,
    /// weight and the way a log falls stay as they are. A log that is copied, for a trailer or when it falls, takes along what the first one shows at that moment.
    /// </summary>
    public class LogEnds
    {
        private readonly Material _sawn;
        private readonly Dictionary<Mesh, Mesh> _fresh = new Dictionary<Mesh, Mesh>(), _today = new Dictionary<Mesh, Mesh>();
        private Material _plain;

        public LogEnds(Material sawn) { _sawn = sawn; }

        /// <summary>The ends of all logs that are or were carried, seen or not. Those of the piles lie on no body that can move; <see cref="PlaceLook"/> has others for them.</summary>
        public static IEnumerable<MeshRenderer> All() => Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)
            .Where(r => r.name == "Ends" && r.transform.parent != null && r.transform.parent.name.StartsWith("Log") && r.GetComponentInParent<Rigidbody>(true) != null);

        public void Show(bool on)
        {
            foreach (MeshRenderer ends in All())
            {
                var shape = ends.GetComponent<MeshFilter>();
                if (on == (ends.sharedMaterial == _sawn) || shape.sharedMesh == null) continue;
                if (on)
                {
                    _plain = ends.sharedMaterial;
                    if (!_fresh.TryGetValue(shape.sharedMesh, out Mesh made))
                    {
                        _fresh[shape.sharedMesh] = made = Make(shape.sharedMesh, _fresh.Count);
                        _today[made] = shape.sharedMesh;
                    }
                    shape.sharedMesh = made;
                    ends.sharedMaterial = _sawn;
                }
                else if (_today.TryGetValue(shape.sharedMesh, out Mesh today))
                {
                    shape.sharedMesh = today;
                    ends.sharedMaterial = _plain;
                }
            }
        }

        /// <summary>On the very rim of the flat end that was there, so that no gap opens to the bark.</summary>
        private static Mesh Make(Mesh today, int number)
        {
            Vector3[] at = today.vertices, facing = today.normals;
            var made = new PlaceMesh(700 + number);
            float worst = made.R(0f, 1f);
            Color wood = Color.Lerp(PlaceShapes.Cut, PlaceShapes.Grey, worst < 0.34f ? made.R(0.5f, 0.9f) : made.R(0f, 0.25f)); // one in three was felled long ago, as in the pile
            foreach (float side in new[] { -1f, 1f })
            {
                var rim = at.Where((p, i) => facing[i].x * side > 0.5f && new Vector2(p.y, p.z).sqrMagnitude > 1e-6f).Distinct().OrderBy(p => Mathf.Atan2(p.z, p.y)).ToList();
                made.SawnEnd(rim, Vector3.right * side, wood);
            }
            return made.Build("Log ends");
        }

        public void Dispose()
        {
            Show(false);
            foreach (Mesh mesh in _fresh.Values) Object.Destroy(mesh);
        }
    }
}
