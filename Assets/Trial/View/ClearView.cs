using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: trees do not hide the truck. What stands between the camera behind the truck and the truck, or the trailer with it, gives way in the picture, just there. Every tree keeps its
    /// place, its body, its shadow and what the winch holds on to; nothing here is read by the simulation. Off, no material and no number of the picture is different.
    /// </summary>
    [DefaultExecutionOrder(210)] // when the camera has moved, that of the menu too
    public class ClearView : MonoBehaviour
    {
        private static readonly int AxisId = Shader.PropertyToID("_ClearAxis"), FromId = Shader.PropertyToID("_ClearFrom"), LongId = Shader.PropertyToID("_ClearLong"), EndsId = Shader.PropertyToID("_ClearEnds");
        private const float Radius = 3.4f; // round the middle line of the truck, m; the outer half of it is the soft edge
        private const float Ahead = 2f;    // of the ground before the truck, m
        private const float Widest = 5f;   // no bough of a fir reaches further, m

        private struct Tree { public Vector3 Foot; public Renderer[] Parts; public bool Worn; }

        private TruckCamera _follow;
        private TrackLook _look;
        private Material _bough, _trunk;
        private Tree[] _trees;
        private WorldForest _large; // of the large map: it draws its trees together, so all of them wear it or none
        private bool _worn;
        private float _much;

        public bool On { get; private set; }
        /// <summary>The garage turns the truck where it stands, in the middle of a forest too, and the menu may find no side from which it is free: there trees give way whatever the player chose for driving.</summary>
        public MenuCamera Menu;
        /// <summary>Trees that can give way now.</summary>
        public int Worn { get; private set; }

        public static ClearView Begin(TruckCamera follow, TrackLook look)
        {
            var view = follow.gameObject.AddComponent<ClearView>();
            (view._follow, view._look) = (follow, look);
            var shader = TrialParts.Find<Shader>("TrialClear");
            if (shader == null || !shader.isSupported) Debug.LogError("Trial: shader TrialClear is missing or does not work here");
            view._bough = Like(look.bough, shader);
            view._trunk = Like(look.trunk, shader);
            var trees = new List<Tree>();
            foreach (LODGroup fir in FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                if (fir.name == "Fir") trees.Add(new Tree { Foot = fir.transform.position, Parts = fir.GetComponentsInChildren<Renderer>(true) });
            view._trees = trees.ToArray();
            view._large = FindFirstObjectByType<WorldForest>();
            return view;
        }

        private static Material Like(Material from, Shader shader)
        {
            int queue = from.renderQueue;
            return new Material(from) { name = from.name + ", clear", shader = shader, renderQueue = queue };
        }

        /// <summary>Off puts every material back at once. To be switched off before anybody else changes what the firs wear.</summary>
        public void Show(bool on)
        {
            On = on;
            _follow.ThroughTrees = on;
            if (!on) Back();
        }

        private void Back()
        {
            _much = 0f;
            Shader.SetGlobalVector(AxisId, Vector4.zero);
            for (int i = 0; i < _trees.Length; i++) if (_trees[i].Worn) Wear(ref _trees[i], false);
            Large(false);
        }

        private void Large(bool on)
        {
            if (_large == null || on == _worn) return;
            _worn = on;
            _large.Wear(on ? _bough : null, on ? _trunk : null);
        }

        private void OnDestroy()
        {
            Large(false);
            Shader.SetGlobalVector(AxisId, Vector4.zero);
            Destroy(_bough);
            Destroy(_trunk);
        }

        private void Wear(ref Tree tree, bool on)
        {
            (Material bough, Material trunk) = on ? (_look.bough, _look.trunk) : (_bough, _trunk);
            foreach (Renderer r in tree.Parts)
                if (r == null) continue;
                else if (r.sharedMaterial == bough) r.sharedMaterial = on ? _bough : _look.bough;
                else if (r.sharedMaterial == trunk) r.sharedMaterial = on ? _trunk : _look.trunk;
            tree.Worn = on;
            Worn += on ? 1 : -1;
        }

        private void LateUpdate()
        {
            bool menu = Menu != null && Menu.GiveWay;
            if (!On && !menu)
            {
                if (_much > 0f) Back();
                return;
            }
            // Behind the truck and in garage and menu: at the wheel and in the cab nothing stands between.
            bool wanted = _follow.isActiveAndEnabled && _follow.Now == View.Behind;
            _much = menu ? 1f : wanted ? Mathf.MoveTowards(_much, 1f, Time.unscaledDeltaTime * 4f) : 0f;
            Set(_much);
        }

        /// <param name="much">0 to 1.</param>
        public void Set(float much)
        {
            Vector3 eye = transform.position, ahead = transform.forward;
            (Vector3 front, Vector3 rear) = _follow.Ends();
            front += (front - rear).normalized * Ahead;
            float a = Vector3.Dot(front - eye, ahead), b = Vector3.Dot(rear - eye, ahead), middle = (a + b) * 0.5f;
            if (much <= 0f || a < 1f || b < 1f)
            {
                Shader.SetGlobalVector(AxisId, Vector4.zero);
                much = 0f;
            }
            else
            {
                Vector3 from = (front - eye) * (middle / a), along = (rear - eye) * (middle / b) - from, axis = ahead / middle;
                Shader.SetGlobalVector(AxisId, new Vector4(axis.x, axis.y, axis.z, much));
                Shader.SetGlobalVector(FromId, new Vector4(from.x, from.y, from.z, 1f / Radius));
                Shader.SetGlobalVector(LongId, new Vector4(along.x, along.y, along.z, 1f / Mathf.Max(along.sqrMagnitude, 0.01f)));
                Shader.SetGlobalVector(EndsId, new Vector4(a / middle, b / middle));
            }
            Large(much > 0f);
            // Seen from above, a tree matters that reaches into the triangle of eye, front and rear.
            Vector2 e = Flat(eye), f = Flat(front), r = Flat(rear);
            for (int i = 0; i < _trees.Length; i++)
            {
                Vector2 at = Flat(_trees[i].Foot);
                bool near = much > 0f && (at - e).sqrMagnitude < 60f * 60f && Between(at, e, f, r) < Widest + Radius;
                if (near != _trees[i].Worn) Wear(ref _trees[i], near);
            }
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>How far a place lies outside a triangle; 0 inside.</summary>
        private static float Between(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float u = Side(p, a, b), v = Side(p, b, c), w = Side(p, c, a);
            if (u >= 0f && v >= 0f && w >= 0f || u <= 0f && v <= 0f && w <= 0f) return 0f;
            return Mathf.Min(Off(p, a, b), Mathf.Min(Off(p, b, c), Off(p, c, a)));
        }

        private static float Side(Vector2 p, Vector2 a, Vector2 b) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        private static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            return (p - a - way * Mathf.Clamp01(Vector2.Dot(p - a, way) / Mathf.Max(way.sqrMagnitude, 0.0001f))).magnitude;
        }
    }
}
