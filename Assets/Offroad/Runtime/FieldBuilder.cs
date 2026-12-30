using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Builds the flat test field in the middle of the land, with something on it for each part of driving off the road.</summary>
    public class FieldBuilder
    {
        private readonly Transform _place;
        private readonly Land _land;
        private readonly TrackLook _look;

        /// <param name="place">What belongs to it goes below this.</param>
        public FieldBuilder(Transform place, Land land, TrackLook look)
        {
            _place = place;
            _land = land;
            _look = look;
        }

        /// <summary>The solid ground with its mud, hills, logs, rocks and bumps.</summary>
        public void Build()
        {
            // Solid ground in pieces, with gaps where the mud is.
            Ground(-80f, -6f, -50f, 210f);
            Ground(6f, 80f, -50f, 210f);
            Ground(-6f, 6f, -50f, 5f);
            Ground(-6f, 6f, 45f, 50f);
            Ground(-6f, 6f, 90f, 210f);

            // Straight ahead: mud, then deep mud.
            MudField.Create("Mud", new Vector3(0f, 0f, 25f), 12f, 40f, _look.mud, _land.Grounds.Mud);
            MudField.Create("Deep mud", new Vector3(0f, 0f, 70f), 12f, 40f, _look.mud, _land.Grounds.DeepMud);

            // Right: hills of 15, 25 and 35 degrees.
            for (int i = 0; i < 3; i++) Hill(20f + i * 14f, 20f, 15f + i * 10f, 24f);
            WinchPost(new Vector3(52f, 13.77f, 40.3f)); // at the top of the steepest

            // Left: logs, then a rock garden, then bumps that lift one side at a time.
            for (int i = 0; i < 8; i++)
            {
                var at = new Vector3(-20f, 0.05f, 5f + i * 3.5f);
                Quaternion along = Quaternion.Euler(0f, i * 37 % 7 - 3f, 0f);
                Scenery.Log(_place, at, along, 0.25f, 10f, i, _look);
                var solid = new GameObject("Log collider");
                solid.transform.SetPositionAndRotation(at, along);
                var capsule = solid.AddComponent<CapsuleCollider>();
                capsule.direction = 0;
                capsule.radius = 0.25f;
                capsule.height = 10f;
                solid.AddComponent<SurfaceZone>().surface = _land.Grounds.Rock;
            }
            var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 90; i++)
            {
                float size = R(0.6f, 1.7f);
                Scenery.Rock(_place, new Vector3(R(-26f, -14f), -size * 0.10f, R(42f, 72f)), size, i, _look.rock, _land.Grounds.Rock);
            }
            for (int i = 0; i < 8; i++)
            {
                GameObject bump = Shape(PrimitiveType.Cylinder, "Bump", new Vector3(i % 2 == 0 ? -21.1f : -18.9f, -0.2f, 84f + i * 2.2f),
                    new Vector3(1.4f, 0.8f, 1.4f), Quaternion.Euler(0f, 0f, 90f), _look.ground);
                bump.AddComponent<SurfaceZone>().surface = _land.Grounds.Gravel;
            }
            // Boulders along the edges and loose stones; the stones are only for looks.
            for (int i = 0; i < 40; i++)
            {
                float size = R(1.2f, 4.5f);
                float x = (i % 2 == 0 ? -1f : 1f) * R(70f, 77f), z = R(-45f, 205f);
                if (_land.FromRoad(x, z) > size + 3f) Scenery.Rock(_place, new Vector3(x, -size * 0.12f, z), size, 200 + i, _look.rock, _land.Grounds.Rock);
            }
            for (int i = 0; i < 160; i++)
            {
                float size = R(0.10f, 0.32f), x = R(-40f, 40f), z = R(-40f, 110f);
                if (Mathf.Abs(x) < 7f || (x > 13f && z > 15f && z < 80f)) continue;
                Scenery.Rock(_place, new Vector3(x, 0f, z), size, 400 + i, _look.rock, _land.Grounds.Rock, false);
            }
        }

        /// <summary>Single trees beside the mud, for the winch.</summary>
        public void Trees()
        {
            Scenery.Forest(_place, _land, _look, new[]
            {
                new Vector2(9.5f, 12f), new Vector2(-10f, 22f), new Vector2(9.8f, 36f), new Vector2(-9.6f, 49f), new Vector2(9.6f, 60f),
                new Vector2(-10f, 70f), new Vector2(9.7f, 80f), new Vector2(-9.5f, 92f), new Vector2(5.5f, 101f), new Vector2(-4.5f, 108f),
            }, _land.IsLarge ? 0 : 850); // there the forest comes and goes with the land
        }

        private void Ground(float x0, float x1, float z0, float z1)
            => Block("Ground", new Vector3((x0 + x1) * 0.5f, -0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), Quaternion.identity, _look.ground, _land.Grounds.Gravel);

        /// <summary>A solid mound with a ramp up, a flat top and a ramp down.</summary>
        private void Hill(float x, float z, float degrees, float length)
        {
            float rise = Mathf.Sin(degrees * Mathf.Deg2Rad) * length, run = Mathf.Cos(degrees * Mathf.Deg2Rad) * length;
            Transform mound = new MeshBuilder().Side(new[]
            {
                new Vector2(0f, 0f), new Vector2(run, rise), new Vector2(run + 12f, rise), new Vector2(run * 2f + 12f, 0f),
            }, 13f, 9.6f, 0.02f).Show("Mound", _place, _look.ground);
            mound.localPosition = new Vector3(x, 0f, z);
            var solid = mound.gameObject.AddComponent<MeshCollider>();
            solid.convex = true;
            solid.sharedMesh = mound.GetComponent<MeshFilter>().sharedMesh;
            mound.gameObject.AddComponent<SurfaceZone>().surface = _land.Grounds.Gravel;
        }

        private void WinchPost(Vector3 at)
        {
            Quaternion upright = Quaternion.Euler(0f, 0f, 90f); // cylinders are made along x
            Transform post = new GameObject("Winch post").transform;
            post.SetParent(_place, false);
            post.localPosition = at;
            new MeshBuilder().Place(Vector3.up * 0.5f, upright).Cylinder(0.16f, 1.8f, 20, 0.02f).Show("Post", post, _look.darkMetal);
            new MeshBuilder().Place(Vector3.up * 1.2f, upright).Cylinder(0.166f, 0.14f, 20, 0.004f).Show("Band", post, _look.strap);
            var solid = post.gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.16f;
            solid.height = 1.8f;
            solid.center = Vector3.up * 0.5f;
            var anchor = post.gameObject.AddComponent<WinchAnchor>();
            anchor.solid = solid;
            anchor.height = 0.85f;
            anchor.radius = 0.16f;
        }

        private static void Block(string name, Vector3 at, Vector3 size, Quaternion rotation, Material material, Surface surface)
            => Shape(PrimitiveType.Cube, name, at, size, rotation, material).AddComponent<SurfaceZone>().surface = surface;

        private static GameObject Shape(PrimitiveType type, string name, Vector3 at, Vector3 size, Quaternion rotation, Material material, Transform parent = null)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = at;
            shape.transform.localRotation = rotation;
            shape.transform.localScale = size;
            if (material != null) shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }
    }
}
