using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Turns the land into meshes and colliders: 1 m detail along the routes, 4 m elsewhere.</summary>
    public static class LandMesh
    {
        private const float Tile = 40f, Fine = 1f, Coarse = Land.Cell;

        /// <param name="solid">The flat ground that is already there (x and z ranges); the land goes under its edge.</param>
        public static void Build(Transform parent, Land land, Rect solid, Material material)
        {
            var root = new GameObject("Land").transform;
            root.SetParent(parent, false);
            var zone = root.gameObject.AddComponent<SurfaceZone>();
            zone.land = land;

            int nx = Mathf.CeilToInt((land.MaxX - land.MinX) / Tile), nz = Mathf.CeilToInt((land.MaxZ - land.MinZ) / Tile);
            bool[,] fine = NearRoutes(land, land.MinX, land.MinZ, Tile, nx, nz);

            bool Rough(int x, int z) => x < 0 || z < 0 || x >= nx || z >= nz || !fine[x, z];
            for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
                Piece(root, land, solid, material, x, z, fine[x, z], Rough(x - 1, z), Rough(x + 1, z), Rough(x, z - 1), Rough(x, z + 1));
        }

        /// <summary>Which tiles have a route in them or beside them and so need the fine grid.</summary>
        internal static bool[,] NearRoutes(Land land, float minX, float minZ, float tile, int nx, int nz)
        {
            var fine = new bool[nx, nz];
            foreach (Route route in land.Routes)
                for (int i = 0; i < route.Count; i++)
                    foreach (float dx in new[] { -14f, 0f, 14f })
                    foreach (float dz in new[] { -14f, 0f, 14f })
                        fine[Mathf.Clamp((int)((route.X[i] + dx - minX) / tile), 0, nx - 1), Mathf.Clamp((int)((route.Z[i] + dz - minZ) / tile), 0, nz - 1)] = true;
            return fine;
        }

        private static float Height(Land land, Rect solid, float x, float z, out Place place)
        {
            place = land.At(x, z);
            float h = place.Height;
            if (solid.Contains(new Vector2(x, z))) return Mathf.Min(h, 0f) - 0.04f;
            // Room for the mud, which has its own surface.
            if (place.Route >= 0 && Mathf.Abs(place.Offset) < 1.7f)
                foreach (MudHole hole in land.Routes[place.Route].Mud)
                    if (Mathf.Abs(place.Along - hole.At) < hole.Length * 0.5f - 1.2f) h -= 0.6f;
            return h;
        }

        /// <summary>The slope as a coarse piece sees it.</summary>
        private static Vector3 Slope(Land land, Rect solid, float x, float z) => new Vector3(
            Height(land, solid, x - Coarse, z, out _) - Height(land, solid, x + Coarse, z, out _), 2f * Coarse,
            Height(land, solid, x, z - Coarse, out _) - Height(land, solid, x, z + Coarse, out _)).normalized;

        /// <summary>The numbers of a piece of land. Made without touching anything of Unity's, so that any thread can do it.</summary>
        internal class Shape
        {
            /// <summary>Of a shape that is used again only the first <see cref="Count"/> count.</summary>
            public readonly Vector3[] Vertices, Normals;
            public readonly Color[] Colors;
            public readonly List<int> Triangles;
            public int Count;
            internal readonly float[] Heights; // with a rim of one more all round

            /// <param name="squares">Along one side, at most.</param>
            public Shape(int squares)
            {
                int points = (squares + 1) * (squares + 1);
                (Vertices, Normals, Colors) = (new Vector3[points], new Vector3[points], new Color[points]);
                Triangles = new List<int>(squares * squares * 6);
                Heights = new float[(squares + 3) * (squares + 3)];
            }

            /// <summary>How high its triangles lie at a place in it, m from its corner. As they are drawn, which on a coarse piece is not where the land is.</summary>
            public float Height(float x, float z, float step, int n)
            {
                int ix = Mathf.Clamp((int)(x / step), 0, n - 1), iz = Mathf.Clamp((int)(z / step), 0, n - 1), i = iz * (n + 1) + ix;
                float u = x / step - ix, v = z / step - iz, a = Vertices[i].y, b = Vertices[i + 1].y, c = Vertices[i + n + 1].y, d = Vertices[i + n + 2].y;
                if (Flatter(a, b, c, d)) return v > u ? a + (d - c) * u + (c - a) * v : a + (b - a) * u + (d - b) * v;
                return u + v < 1f ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1f - u) + (b - d) * (1f - v);
            }

            /// <summary>Which way a square is split: from its corner to the far one, or across.</summary>
            public static bool Flatter(float a, float b, float c, float d) => Mathf.Abs(a - d) < Mathf.Abs(b - c);
        }

        /// <param name="west">Of a fine piece: there is a coarser one on this side.</param>
        /// <param name="shape">One that nobody needs any more and that is large enough, or null for a new one of exactly this size.</param>
        internal static Shape Make(Land land, Rect solid, float x0, float z0, float tile, float step, bool west, bool east, bool south, bool north, Shape shape = null)
        {
            bool fine = step < Coarse;
            int n = Mathf.RoundToInt(tile / step), wide = n + 3, every = Mathf.RoundToInt(Coarse / step);
            shape ??= new Shape(n);
            shape.Count = (n + 1) * (n + 1);
            float[] heights = shape.Heights;
            Color[] colors = shape.Colors;
            for (int z = -1; z <= n + 1; z++)
            for (int x = -1; x <= n + 1; x++)
            {
                heights[(z + 1) * wide + x + 1] = Height(land, solid, x0 + x * step, z0 + z * step, out Place p);
                if (x < 0 || z < 0 || x > n || z > n) continue;
                float kind = p.Route < 0 ? 0f : (int)land.Routes[p.Route].Ground * 0.25f;
                colors[z * (n + 1) + x] = new Color(p.Road, Mathf.Clamp01(p.Offset / 8f + 0.5f), kind, 1f);
            }

            Vector3[] vertices = shape.Vertices, normals = shape.Normals;
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                int h = (z + 1) * wide + x + 1;
                float y = heights[h];
                normals[z * (n + 1) + x] = new Vector3(heights[h - 1] - heights[h + 1], 2f * step, heights[h - wide] - heights[h + wide]).normalized;
                // Beside a coarser piece, follow its straight edge so no gap shows.
                if (fine && ((x == 0 && west) || (x == n && east))) y = Mathf.Lerp(heights[h - z % every * wide], heights[h + (every - z % every) % every * wide], z % every / (float)every);
                else if (fine && ((z == 0 && south) || (z == n && north))) y = Mathf.Lerp(heights[h - x % every], heights[h + (every - x % every) % every], x % every / (float)every);
                vertices[z * (n + 1) + x] = new Vector3(x * step, y, z * step);
                // The same slope on both sides of the seam, or light and snow would change there in a hard line.
                if (fine && ((x == 0 && west) || (x == n && east)))
                    normals[z * (n + 1) + x] = Vector3.Lerp(Slope(land, solid, x0 + x, z0 + z - z % every), Slope(land, solid, x0 + x, z0 + z + (every - z % every) % every), z % every / (float)every).normalized;
                else if (fine && ((z == 0 && south) || (z == n && north)))
                    normals[z * (n + 1) + x] = Vector3.Lerp(Slope(land, solid, x0 + x - x % every, z0 + z), Slope(land, solid, x0 + x + (every - x % every) % every, z0 + z), x % every / (float)every).normalized;
            }

            List<int> triangles = shape.Triangles;
            triangles.Clear();
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float ax = x0 + x * step, az = z0 + z * step;
                if (ax > solid.xMin + 0.5f && ax + step < solid.xMax - 0.5f && az > solid.yMin + 0.5f && az + step < solid.yMax - 0.5f) continue;
                int i = z * (n + 1) + x;
                // Split along the flatter diagonal, which keeps ridges smooth.
                if (Shape.Flatter(vertices[i].y, vertices[i + 1].y, vertices[i + n + 1].y, vertices[i + n + 2].y))
                    Two(triangles, i, i + n + 1, i + n + 2, i, i + n + 2, i + 1);
                else
                    Two(triangles, i, i + n + 1, i + 1, i + 1, i + n + 1, i + n + 2);
            }
            return shape;
        }

        /// <summary>Two triangles, without an array for each pair: a square of the large land has a thousand of them.</summary>
        internal static void Two(List<int> triangles, int a, int b, int c, int d, int e, int f)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(d); triangles.Add(e); triangles.Add(f);
        }

        private static void Piece(Transform root, Land land, Rect solid, Material material, int tx, int tz, bool fine, bool west, bool east, bool south, bool north)
        {
            float x0 = land.MinX + tx * Tile, z0 = land.MinZ + tz * Tile;
            Shape shape = Make(land, solid, x0, z0, Tile, fine ? Fine : Coarse, west, east, south, north);
            if (shape.Triangles.Count == 0) return;

            int[] corners = shape.Triangles.ToArray();
            var mesh = new Mesh { name = "Land", vertices = shape.Vertices, normals = shape.Normals, colors = shape.Colors, triangles = corners };
            mesh.RecalculateBounds();
            var piece = new GameObject(fine ? "Land, fine" : "Land", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            piece.transform.SetParent(root, false);
            piece.transform.localPosition = new Vector3(x0, 0f, z0);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            piece.GetComponent<MeshCollider>().sharedMesh = mesh;
            piece.AddComponent<LandPiece>().Keep(shape.Vertices, corners, Mathf.RoundToInt(Tile / (fine ? Fine : Coarse)), fine ? Fine : Coarse);
        }
    }
}
