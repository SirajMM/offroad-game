using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, for the large map: what stands round its places and beside its long way, made from the parts and materials of the test track. The huts, fences and
    /// stacks are stand-ins until somebody models them. docs/plans/large-map-play.md.
    /// </summary>
    public class Roadside
    {
        private readonly Transform _place;
        private readonly Land _land;
        private readonly TrackLook _look;

        /// <param name="place">What belongs to it goes below this.</param>
        public Roadside(Transform place, Land land, TrackLook look)
        {
            _place = place;
            _land = land;
            _look = look;
        }

        /// <summary>Behind the hut of the depot: a fence, a store, a mast that can be seen from the roads, and sawn wood.</summary>
        public void Yard(Stop depot)
        {
            Transform yard = Under("Yard");
            yard.position = new Vector3(depot.X, 0f, depot.Z);
            Fence(yard, new Vector3(-17f, 0f, -11.3f), new Vector3(10.5f, 0f, -11.3f));
            Props.Hut(yard, new Vector3(-15.2f, 0f, -8.8f), 90f, new Vector3(2.6f, 2.4f, 3.8f), _look, _land.Grounds.Rock);
            Props.Tower(yard, new Vector3(-0.6f, 0f, -9.4f), 13f, 1.6f, 0.5f, _look.signs[1], _look, _land.Grounds.Rock, true);
            Planks(yard, new Vector3(-4.6f, 0f, -9.6f), 4);
            Planks(yard, new Vector3(-9.2f, 0f, -9.6f), 6);
        }

        /// <summary>Round a camp at a road: a fence behind it, sawn wood, and the stumps of the trees that stood there.</summary>
        public void Clearing(Stop camp)
        {
            Route route = _land.Routes[camp.Route];
            route.Sample(camp.Along, out float x, out _, out float z, out float dx, out float dz);
            var middle = new Vector3(x, 0f, z);
            Vector3 along = new Vector3(dx, 0f, dz).normalized, away = new Vector3(dz, 0f, -dx).normalized * route.Stops[0].Side;
            Transform place = Under("Clearing");
            Vector3 On(float side, float on) { Vector3 p = middle + away * side + along * on; p.y = _land.Height(p.x, p.z); return p; }
            Fence(place, On(12f, -11f), On(12f, 12f));
            Transform stack = Under("Sawn wood");
            stack.SetPositionAndRotation(On(8.4f, -10.8f), Quaternion.LookRotation(away));
            Planks(stack, Vector3.zero, 5);
            var random = new System.Random(31);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0, tries = 0; i < 14 && tries < 200; tries++)
            {
                Vector3 p = On(R(-17f, 17f), R(-17f, 17f));
                if (_land.FromRoad(p.x, p.z) < 2.5f || Vector3.Dot(p - middle, away) > 1f && Vector3.Dot(p - middle, away) < 13f) continue;
                Scenery.Log(place, p + Vector3.up * 0.08f, Quaternion.Euler(0f, R(0f, 360f), 88f), R(0.16f, 0.24f), R(0.7f, 1.0f), 950 + i++, _look);
            }
        }

        /// <summary>Posts with a bright band on the outer side of the bends, so that a driver sees where the road goes. As the signs, they do not stop a truck.</summary>
        public void Posts(Route route)
        {
            const float piece = 200f, step = 14f, bend = 170f; // m
            for (float from = 0f; from < route.Length; from += piece)
            {
                var wood = new MeshBuilder();
                var bands = new MeshBuilder();
                int count = 0;
                for (float at = Mathf.Max(from, 24f); at < Mathf.Min(from + piece, route.Length - 24f); at += step)
                {
                    route.Sample(at - 12f, out _, out _, out _, out float ax, out float az);
                    route.Sample(at + 12f, out _, out _, out _, out float bx, out float bz);
                    float left = Vector2.SignedAngle(new Vector2(ax, az), new Vector2(bx, bz)) * Mathf.Deg2Rad;
                    if (Mathf.Abs(left) < 24f / bend || route.Stops.Length > 0 && Mathf.Abs(at - route.Stops[0].At) < 24f) continue;
                    route.Sample(at, out float x, out _, out float z, out float dx, out float dz);
                    float side = Mathf.Sign(left) * (route.Width * 0.5f + 0.7f);
                    var foot = new Vector3(x + dz * side, 0f, z - dx * side);
                    foot.y = _land.Height(foot.x, foot.z);
                    Quaternion turn = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
                    wood.Place(foot + 0.35f * Vector3.up, turn).Box(0.11f, 1.3f, 0.11f, 0.012f);
                    bands.Place(foot + 0.82f * Vector3.up, turn).Box(0.125f, 0.14f, 0.125f, 0.004f);
                    count++;
                }
                if (count == 0) continue;
                Transform posts = Under("Marker posts");
                wood.Show("Wood", posts, _look.planks);
                bands.Show("Bands", posts, _look.brightMetal);
            }
        }

        private Transform Under(string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(_place, false);
            return t;
        }

        /// <summary>Posts and two rails that follow the ground.</summary>
        private void Fence(Transform parent, Vector3 from, Vector3 to)
        {
            Transform fence = Under("Fence");
            var wood = new MeshBuilder();
            int gaps = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 2.4f));
            Vector3 before = Vector3.zero;
            for (int i = 0; i <= gaps; i++)
            {
                Vector3 p = parent.position + Vector3.Lerp(from, to, i / (float)gaps);
                p.y = _land.Height(p.x, p.z);
                Quaternion turn = Quaternion.LookRotation(Vector3.Scale(to - from, new Vector3(1f, 0f, 1f)));
                wood.Place(p + 0.4f * Vector3.up, turn).Box(0.12f, 1.5f, 0.12f, 0.012f);
                if (i > 0)
                    foreach (float high in new[] { 0.55f, 0.95f })
                    {
                        Vector3 a = before + high * Vector3.up, b = p + high * Vector3.up;
                        wood.Place((a + b) * 0.5f, Quaternion.LookRotation(b - a)).Box(0.04f, 0.14f, (b - a).magnitude + 0.1f, 0.006f);
                    }
                before = p;
            }
            wood.Show("Wood", fence, _look.planks);
        }

        /// <summary>A stack of sawn boards on two beams, 3 m long.</summary>
        private void Planks(Transform parent, Vector3 at, int layers)
        {
            Transform stack = new GameObject("Stack").transform;
            stack.SetParent(parent, false);
            stack.localPosition = at;
            var beams = new MeshBuilder();
            foreach (float x in new[] { -1f, 1f }) beams.Place(x, 0.06f, 0f).Box(0.14f, 0.12f, 1.3f, 0.01f);
            var boards = new MeshBuilder();
            for (int layer = 0; layer < layers; layer++)
            for (int i = 0; i < 5; i++)
                boards.Place((layer * 7 + i * 3) % 5 * 0.03f - 0.06f, 0.16f + layer * 0.10f, (i - 2) * 0.23f).Box(3f, 0.08f, 0.21f, 0.006f);
            beams.Show("Beams", stack, _look.planks);
            boards.Show("Boards", stack, _look.cutWood);
            Props.Solid(stack, _land.Grounds.Rock, Vector3.up * (0.06f + layers * 0.05f), new Vector3(3f, 0.12f + layers * 0.10f, 1.3f));
        }
    }
}
