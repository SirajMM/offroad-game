using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: huts, trunks, drums, crates and boards of the loading places in a design of our own instead of the plain ones. It finds what <see cref="Props"/> has built by its name, hides it and shows
    /// new shapes at the same places. The bodies that wheels, winch and cargo find stay the old ones, untouched. Each place is one mesh with one material, in three steps of detail.
    /// </summary>
    public class PlaceLook
    {
        private class One { public GameObject Made; public Renderer[] Today, New; public Renderer Pool; public Vector4 Lamp; }

        private static readonly int LampId = Shader.PropertyToID("_PlaceLamp");
        private readonly List<One> _places = new List<One>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly List<Object> _made = new List<Object>();
        private readonly LogEnds _ends;
        private float _lit = -1f;
        private bool _shown;

        /// <summary>What it is made of, for the tests.</summary>
        public string Told { get; private set; }

        /// <param name="parent">What is made goes below this.</param>
        /// <param name="make">Gives a material with this shader.</param>
        public PlaceLook(Transform parent, TrackLook look, Func<string, Material> make)
        {
            float start = Time.realtimeSinceStartup;
            Material material = make("TrialPlace"), pool = make("TrialPool");
            Texture2DArray pictures = PlacePictures.Draw();
            _made.AddRange(new Object[] { material, pool, pictures });
            material.SetTexture("_Fine", pictures);
            material.SetTexture("_Bark", look.bark.GetTexture("_BaseMap"));
            material.SetTexture("_BarkBump", look.bark.GetTexture("_BumpMap"));
            _ends = new LogEnds(material);
            float drawn = Time.realtimeSinceStartup;
            var bodies = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.InstanceID).Where(b => b.name is "Hut" or "Drum" or "Crate" or "Log pile" && b.GetComponent<SurfaceZone>() != null);
            var told = new List<string>();
            foreach (IGrouping<Transform, BoxCollider> place in bodies.GroupBy(b => b.transform.parent)) if (place.Key != null) told.Add(Place(parent, place.Key, place.ToList(), material, pool));
            Told = $"{_places.Count} places in {(Time.realtimeSinceStartup - start) * 1000f:0} ms, pictures {(drawn - start) * 1000f:0}: {string.Join("; ", told)}";
        }

        private string Place(Transform parent, Transform root, List<BoxCollider> bodies, Material material, Material pool)
        {
            var one = new One();
            var today = new List<Renderer>();
            bool logs = bodies.Any(b => b.name == "Log pile"), board = false;
            foreach (Transform child in root)
            {
                bool post = child.name is "Post" or "Board";
                board |= post;
                if (post || child.name == "Log" && logs || bodies.Any(b => b.transform == child)) today.AddRange(child.GetComponentsInChildren<Renderer>());
            }
            one.Today = today.ToArray();
            one.Made = new GameObject("Trial: " + root.name);
            one.Made.transform.SetParent(parent, false);
            one.Made.transform.SetPositionAndRotation(root.position, root.rotation);
            int seed = Mathf.RoundToInt(root.position.x * 13f) ^ Mathf.RoundToInt(root.position.z * 101f);
            var steps = new LOD[3];
            var counts = new int[3];
            var shown = new List<Renderer>();
            float[] until = { 0.45f, 0.19f, 0.004f }; // share of the height of the picture that the place takes: about 45 m, 110 m and never, for the largest place on a phone
            for (int step = 0; step < 3; step++)
            {
                var m = new PlaceMesh(seed);
                foreach (BoxCollider body in bodies)
                {
                    Matrix4x4 at = root.worldToLocalMatrix * body.transform.localToWorldMatrix;
                    m.Here = at;
                    m.Wear = 0f;
                    switch (body.name)
                    {
                        case "Hut":
                            PlaceShapes.Hut(m, body.size - Vector3.up * 0.5f, step, out Vector3 bulb);
                            Vector3 world = body.transform.TransformPoint(bulb);
                            one.Lamp = new Vector4(world.x, world.y, world.z, 1f);
                            break;
                        case "Drum": PlaceShapes.Drum(m, Paint(body.transform), step); break;
                        case "Crate": PlaceShapes.Crate(m, body.size, step); break;
                        default: m.Here = at * Matrix4x4.Translate(new Vector3(0f, 0f, 0f)); PlaceShapes.Logs(m, step); break;
                    }
                }
                if (board)
                    foreach (Transform child in root)
                        if (child.name == "Board") // its mesh stands at its place already, the transform does not say where
                        {
                            Bounds b = child.GetComponent<MeshFilter>().sharedMesh.bounds;
                            m.Here = Matrix4x4.Translate(new Vector3(b.center.x, 0f, b.center.z));
                            PlaceShapes.Board(m, Paint(child), step);
                        }
                counts[step] = m.Triangles;
                var part = new GameObject("Step " + step, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(one.Made.transform, false);
                Mesh mesh = m.Build(root.name + " " + step);
                _made.Add(mesh);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = part.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                shown.Add(r);
                steps[step] = new LOD(until[step], new Renderer[] { r });
            }
            var group = one.Made.AddComponent<LODGroup>();
            group.SetLODs(steps);
            group.RecalculateBounds();
            one.New = shown.ToArray();
            if (one.Lamp.w > 0f) one.Pool = Pool(one, pool);
            one.Made.SetActive(false);
            _places.Add(one);
            return $"{root.name} {counts[0]}, {counts[1]}, {counts[2]} triangles for {one.Today.Sum(r => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)) / 3} in {one.Today.Length} parts";
        }

        private static Color Paint(Transform part) => part.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor");

        /// <summary>A round piece of the ground below the lamp, laid on the shape that wheels touch.</summary>
        private Renderer Pool(One one, Material material)
        {
            const int rings = 7, sides = 28;
            const float reach = 4.6f;
            var points = new List<Vector3>();
            var colours = new List<Color32>();
            var triangles = new List<int>();
            var lamp = (Vector3)one.Lamp;
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, far = r / (float)rings * reach;
                    Vector3 at = lamp + new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far);
                    float ground = lamp.y - 2.2f;
                    if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.rigidbody == null && hit.normal.y > 0.8f && hit.point.y < lamp.y - 1.2f) ground = hit.point.y;
                    points.Add(new Vector3(at.x, ground + 0.015f, at.z));
                    colours.Add(new Color(1f, 1f, 1f, Mathf.Clamp01((1f - r / (float)rings) * 2.2f)));
                    if (r == rings) continue;
                    int i = r * sides + s, n = r * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { i, n, i + sides, n, n + sides, i + sides });
                }
            var mesh = new Mesh { name = "Light on the ground" };
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            _made.Add(mesh);
            var pool = new GameObject("Light on the ground", typeof(MeshFilter), typeof(MeshRenderer));
            pool.transform.SetParent(one.Made.transform, false);
            pool.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            pool.GetComponent<MeshFilter>().sharedMesh = mesh;
            var shown = pool.GetComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            return shown;
        }

        public void Show(bool on)
        {
            if (on == _shown) return;
            _shown = on;
            _lit = -1f;
            _ends.Show(on);
            foreach (One one in _places)
            {
                foreach (Renderer r in one.Today) if (r != null) r.forceRenderingOff = on; // only not drawn; their bodies stay
                one.Made.SetActive(on);
            }
        }

        /// <summary>The lamps burn when the sun is low or gone, or little light comes through the clouds.</summary>
        public void Light()
        {
            if (!_shown) return;
            float dark = Mathf.InverseLerp(0.30f, 0.12f, RenderSettings.ambientEquatorColor.linear.g), low = Mathf.InverseLerp(0.30f, 0.18f, -RenderSettings.sun.transform.forward.y), lit = Mathf.Max(dark, low * 0.6f);
            if (lit == _lit) return;
            _lit = lit;
            foreach (One one in _places)
            {
                _block.SetVector(LampId, new Vector4(one.Lamp.x, one.Lamp.y, one.Lamp.z, one.Lamp.w * lit));
                foreach (Renderer r in one.New) r.SetPropertyBlock(_block);
                if (one.Pool == null) continue;
                one.Pool.SetPropertyBlock(_block);
                one.Pool.enabled = lit > 0f;
            }
        }

        public void Dispose()
        {
            _ends.Dispose();
            foreach (Object o in _made) Object.Destroy(o);
        }
    }
}
