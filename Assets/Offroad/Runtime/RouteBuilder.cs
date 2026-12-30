using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Puts along the routes what stands there: signs, mud, rocks and the places of the jobs.</summary>
    public class RouteBuilder
    {
        private readonly Transform _place;
        private readonly Land _land;
        private readonly TrackLook _look;
        private Material _further;

        /// <param name="place">What belongs to it goes below this.</param>
        public RouteBuilder(Transform place, Land land, TrackLook look)
        {
            _place = place;
            _land = land;
            _look = look;
        }

        /// <summary>Signs, mud holes and boulders of one route.</summary>
        public void Dress(int number)
        {
            Route route = _land.Routes[number];
            foreach (float at in new[] { 8f, route.Length - 8f })
            {
                route.Sample(at, out float x, out _, out float z, out float dx, out float dz);
                float side = at < 20f ? 1f : -1f; // on the right as you drive in
                var place = new Vector3(x + dz * side * (route.Width * 0.5f + 1.2f), 0f, z - dx * side * (route.Width * 0.5f + 1.2f));
                Transform sign = new GameObject(route.Name + " sign").transform;
                sign.SetParent(_place, false);
                sign.SetPositionAndRotation(place + Vector3.up * _land.Height(place.x, place.z), Quaternion.LookRotation(new Vector3(dx, 0f, dz) * side));
                new MeshBuilder().Place(0f, 0.9f, 0f).Box(0.10f, 2.2f, 0.10f, 0.01f).Show("Post", sign, _look.planks);
                new MeshBuilder().Place(0f, 1.75f, -0.07f).Box(1.1f, 0.5f, 0.04f, 0.01f).Show("Board", sign, Paint(number));
            }
            foreach (MudHole hole in route.Mud)
            {
                route.Sample(hole.At, out float x, out float y, out float z, out _, out _);
                route.Sample(hole.At - hole.Length * 0.5f, out float ax, out _, out float az, out _, out _);
                route.Sample(hole.At + hole.Length * 0.5f, out float bx, out _, out float bz, out _, out _);
                float yaw = Mathf.Atan2(bx - ax, bz - az) * Mathf.Rad2Deg;
                MudField.Create(route.Name + " mud", new Vector3((ax + bx) * 0.25f + x * 0.5f, y, (az + bz) * 0.25f + z * 0.5f), route.Width + 0.8f, hole.Length, _look.mud, hole.Deep ? _land.Grounds.DeepMud : _land.Grounds.Mud, yaw);
            }
            if (route.Ground != Offroad.Core.Ground.Rock) return;
            var random = new System.Random(21);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (float at = 26f; at < route.Length - 26f; at += R(2.2f, 5f))
            {
                // Low stones to climb over, and big ones along the walls.
                bool big = random.Next(3) == 0;
                if (Mathf.Abs(at - route.Stops[0].At) < 16f) continue;
                float size = big ? R(1.3f, 2.6f) : R(0.45f, 0.95f), offset = big ? (random.Next(2) * 2 - 1) * (route.Width * 0.5f + size * 0.55f + 0.2f) : R(-1.7f, 1.7f);
                route.Sample(at, out float x, out float road, out float z, out float dx, out float dz);
                x += dz * offset;
                z -= dx * offset;
                Scenery.Rock(_place, new Vector3(x, (big ? road : _land.Height(x, z)) - size * 0.10f, z), size, 700 + (int)at, _look.rock, _land.Grounds.Rock);
            }
        }

        /// <summary>The colour of a route on its signs. The materials are made for the four of the usual land; a further one is painted here.</summary>
        private Material Paint(int route)
        {
            if (route < _look.signs.Length) return _look.signs[route];
            if (_further != null) return _further;
            _further = new Material(_look.signs[0]) { name = "Sign, further route" };
            Color paint = RouteColors.Of(route) * 0.6f; // darker than on the map, as the others are
            paint.a = 1f;
            _further.SetColor("_BaseColor", paint);
            return _further;
        }

        /// <summary>A place where cargo is loaded and unloaded.</summary>
        public void Place(Stop stop)
        {
            if (stop.Route < 0)
            {
                Props.Place(_place, stop, new Vector3(stop.X, 0f, stop.Z), Quaternion.Euler(0f, 90f, 0f), 4f, _look.planks, _look, _land.Grounds.Rock); // away from the road is south
                return;
            }
            Route route = _land.Routes[stop.Route];
            LayBy bay = route.Stops[0];
            route.Sample(stop.Along, out float x, out float y, out float z, out float dx, out float dz);
            var outward = new Vector3(dz, 0f, -dx) * bay.Side;
            Props.Place(_place, stop, new Vector3(x, y, z), Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up)), route.Width * 0.5f + 2.6f, Paint(stop.Route), _look, _land.Grounds.Rock);
        }
    }
}
