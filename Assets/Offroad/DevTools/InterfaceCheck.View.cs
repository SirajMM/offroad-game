#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What can be seen: the truck behind the main menu, and letters on their ground.</summary>
    internal partial class InterfaceCheck
    {
        private const float MostHidden = 0.08f, LeastFree = 0.5f; // of the truck; m around the lens

        /// <summary>
        /// The main menu shows the whole truck wherever it was left, on every shape of screen. Looked at with rays against the branches
        /// themselves, not with what the camera reckons.
        /// </summary>
        private IEnumerator Views()
        {
            Contrast();
            var places = new List<(string name, Route route, float along, float way)>();
            foreach (Route route in _screens.run.land.Routes)
                foreach (float share in new[] { 0.2f, 0.5f, 0.8f }) places.Add(($"{route.Name} {share * 100f:0} %", route, route.Length * share, 1f));
            Job job = _screens.run.jobs.All[1];
            places.Add(("before the " + job.From.Name, _screens.run.land.Routes[job.From.Route], job.From.Along - 30f, -1f));
            bool faces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            foreach ((int w, int h, int edge) in new[] { (2048, 1536, 0), (1920, 1080, 0), (2400, 1080, 100) })
            {
                yield return Use(w, h, edge);
                int bad = 0;
                string worst = "";
                float most = 0f, nearest = 9f, behind = 0f;
                foreach ((string name, Route route, float along, float way) in places)
                {
                    Put(route, along, way);
                    yield return Drive(1.5f, 4f);
                    yield return Tap("Pause");
                    yield return Tap(Texts.Leave);
                    float hidden = Hidden(Camera.main.transform.position, out float free);
                    if (hidden > MostHidden || free < LeastFree)
                    {
                        bad++;
                        Debug.Log($"DRIVECHECK view {w}x{h}, {name}: {hidden * 100f:0} % of the truck hidden, nearest branch {free:0.0} m, the camera says {(_screens.Camera.Clear ? "free" : "not free")}");
                    }
                    nearest = Mathf.Min(nearest, free);
                    if (behind <= 0f && Behind(out Vector3 eye)) behind = Hidden(eye, out _);
                    if (hidden >= most) { most = hidden; worst = $"{name} {hidden * 100f:0} %"; }
                    yield return Tap(Texts.Continue);
                }
                Report($"the menu shows the truck free of branches at {w}x{h}", bad == 0, $"{places.Count} places, most hidden: {worst}, nearest branch {nearest:0.0} m");
                Report("the same look from behind a tree does find branches", behind > MostHidden, $"{behind * 100f:0} % hidden");
            }
            Physics.queriesHitBackfaces = faces;
            yield return Use(_width, _height, _edge);
        }

        /// <summary>A place from where the nearest tree stands before the truck, to see that the look finds what it should.</summary>
        private bool Behind(out Vector3 eye)
        {
            Vector3 truck = _screens.truck.transform.position;
            WinchAnchor tree = WinchAnchor.All.Where(a => a.GetComponentsInChildren<MeshFilter>().Length >= 2).OrderBy(a => (a.transform.position - truck).sqrMagnitude).First();
            Vector3 way = Vector3.ProjectOnPlane(tree.transform.position - truck, Vector3.up);
            eye = tree.transform.position + way.normalized * 5f + Vector3.up * 3.5f;
            return way.magnitude < 30f;
        }

        /// <summary>Share of the truck that branches cover, and how close the next one is to the lens.</summary>
        private float Hidden(Vector3 eye, out float free)
        {
            Transform truck = _screens.truck.transform;
            free = 9f;
            var branches = new List<MeshCollider>();
            foreach (WinchAnchor tree in WinchAnchor.All)
            {
                if ((tree.transform.position - truck.position).sqrMagnitude > 40f * 40f) continue;
                MeshFilter[] parts = tree.GetComponentsInChildren<MeshFilter>();
                if (parts.Length < 2) continue; // trunk and boughs; not a rock or a post
                foreach (MeshFilter part in parts.Take(2)) branches.Add(part.gameObject.AddComponent<MeshCollider>());
            }
            Physics.SyncTransforms();
            int hidden = 0, all = 0;
            for (float x = -1.1f; x <= 1.11f; x += 0.55f)
                for (float y = 0.4f; y <= 2.41f; y += 0.5f)
                    for (float z = -3.6f; z <= 3.61f; z += 0.6f)
                    {
                        Vector3 way = truck.TransformPoint(new Vector3(x, y, z)) - eye;
                        all++;
                        if (branches.Any(b => b.Raycast(new Ray(eye, way), out _, way.magnitude))) hidden++;
                    }
            for (int i = 0; i < 200; i++)
            {
                var ray = new Ray(eye, Random.onUnitSphere);
                foreach (MeshCollider branch in branches) if (branch.Raycast(ray, out RaycastHit hit, free)) free = hit.distance;
            }
            foreach (MeshCollider branch in branches) Object.DestroyImmediate(branch);
            return hidden / (float)all;
        }

        /// <summary>Letters on the grounds they stand on, before a sky as bright as ours gets.</summary>
        private void Contrast()
        {
            var sky = new Color(0.5f, 0.5f, 0.5f); // light, not a number from a picture
            Color panel = Over(Look.Panel, sky), page = Over(Look.Shut, sky);
            var pairs = new (string name, Color letters, Color ground)[]
            {
                ("text", Look.Text, panel), ("quiet text", Look.Quiet, panel), ("amber", Look.Signal, panel), ("green", Look.Good, panel), ("red", Look.Danger, panel),
                ("settings", Look.Text, page), ("settings, quiet", Look.Quiet, page), ("chosen tab", Look.Signal, Over(Look.Panel, page)),
                ("on amber", Look.OnSignal, Look.Signal.linear), ("held button", Look.Text, Look.DeepDanger.linear),
            };
            var list = pairs.Select(p => (p.name, ratio: Ratio(p.letters.linear, p.ground))).ToList();
            Report("letters stand out from their ground, 4.5 to 1 or more", list.All(p => p.ratio >= 4.5f), string.Join(", ", list.Select(p => $"{p.name} {p.ratio:0.0}")));
        }

        private static Color Over(Color plate, Color ground) => Color.Lerp(ground, new Color(plate.linear.r, plate.linear.g, plate.linear.b), plate.a);
        private static float Light(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private static float Ratio(Color a, Color b)
        {
            float x = Light(a) + 0.05f, y = Light(b) + 0.05f;
            return x > y ? x / y : y / x;
        }
    }
}
#endif
