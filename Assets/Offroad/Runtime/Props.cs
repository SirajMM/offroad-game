using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Crates, drums, huts and masts for the places where cargo is loaded.</summary>
    public static class Props
    {
        public static Transform Crate(Transform parent, Vector3 at, Vector3 size, TrackLook look)
        {
            var box = new MeshBuilder();
            Vector3 h = size * 0.5f;
            box.Box(size.x - 0.05f, size.y - 0.05f, size.z - 0.05f, 0.005f);
            var frame = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            foreach (float u in new[] { -1f, 1f })
            {
                frame.Place(s * (h.x - 0.035f), 0f, u * (h.z - 0.035f)).Box(0.08f, size.y, 0.08f, 0.008f);
                frame.Place(0f, s * (h.y - 0.045f), u * (h.z - 0.012f)).Box(size.x, 0.09f, 0.025f, 0.006f);
                frame.Place(u * (h.x - 0.012f), s * (h.y - 0.045f), 0f).Box(0.025f, 0.09f, size.z, 0.006f);
            }
            Transform crate = box.Show("Crate", parent, look.cutWood);
            crate.localPosition = at;
            frame.Show("Frame", crate, look.planks);
            return crate;
        }

        public static Transform Barrel(Transform parent, Vector3 at, Material paint, TrackLook look)
        {
            const float r = 0.29f, h = 0.44f;
            var drum = new MeshBuilder();
            drum.Place(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Lathe(new[]
            {
                new Vector2(0f, -h + 0.015f), new Vector2(r - 0.02f, -h + 0.015f), new Vector2(r - 0.015f, -h), new Vector2(r, -h), new Vector2(r, -h + 0.02f), new Vector2(r - 0.01f, -h + 0.03f),
                new Vector2(r - 0.01f, -0.16f), new Vector2(r + 0.004f, -0.145f), new Vector2(r - 0.01f, -0.13f), new Vector2(r - 0.01f, 0.13f), new Vector2(r + 0.004f, 0.145f), new Vector2(r - 0.01f, 0.16f),
                new Vector2(r - 0.01f, h - 0.03f), new Vector2(r, h - 0.02f), new Vector2(r, h), new Vector2(r - 0.015f, h), new Vector2(r - 0.02f, h - 0.015f), new Vector2(0f, h - 0.015f),
            }, 24);
            Transform barrel = drum.Show("Drum", parent, paint);
            barrel.localPosition = at;
            new MeshBuilder().Place(new Vector3(0.17f, h - 0.005f, 0f), Quaternion.Euler(0f, 0f, 90f)).Cylinder(0.035f, 0.03f, 12, 0.005f).Show("Cap", barrel, look.brightMetal);
            return barrel;
        }

        public static Transform Block(Transform parent, Vector3 at, TrackLook look)
        {
            Transform block = new MeshBuilder().Box(0.95f, 0.50f, 0.75f, 0.035f).Show("Stone block", parent, look.rock);
            block.localPosition = at;
            return block;
        }

        public static Transform Case(Transform parent, Vector3 at, Vector3 size, TrackLook look)
        {
            Transform box = new MeshBuilder().Box(size.x, size.y, size.z, 0.03f).Show("Case", parent, look.rim);
            box.localPosition = at;
            var edge = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                edge.Place(s * size.x * 0.32f, 0f, 0f).Box(0.06f, size.y + 0.02f, size.z + 0.02f, 0.01f);
                edge.Place(0f, 0.12f, s * (size.z * 0.5f + 0.02f)).Box(0.16f, 0.04f, 0.05f, 0.01f);
            }
            edge.Show("Edges", box, look.brightMetal);
            return box;
        }

        /// <summary>A plank cabin with a door towards -x, windows and a sheet-metal roof.</summary>
        public static void Hut(Transform parent, Vector3 at, float yaw, Vector3 size, TrackLook look, Surface hard)
        {
            Transform hut = new GameObject("Hut").transform;
            hut.SetParent(parent, false);
            hut.localPosition = at;
            hut.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var wall = new MeshBuilder();
            int boards = Mathf.CeilToInt(size.y / 0.2f);
            for (int i = 0; i < boards; i++) wall.Place(0f, 0.25f + (i + 0.5f) * size.y / boards, 0f).Box(size.x, size.y / boards - 0.012f, size.z, 0.012f);
            var sheet = new MeshBuilder();
            float half = size.x * 0.5f + 0.30f, rise = half * 0.5f, slope = Mathf.Sqrt(half * half + rise * rise), lean = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, eave = 0.25f + size.y - 0.12f;
            foreach (float s in new[] { -1f, 1f })
            {
                sheet.Place(s * half * 0.5f, eave + rise * 0.5f, 0f, 0f, 0f, -s * lean).Box(slope + 0.04f, 0.05f, size.z + 0.6f, 0.01f);
                for (int i = 0; i <= 8; i++) sheet.Place(s * half * 0.5f, eave + rise * 0.5f + 0.03f, (i / 8f - 0.5f) * (size.z + 0.5f), 0f, 0f, -s * lean).Box(slope, 0.03f, 0.04f, 0.008f);
                // Gable ends, in steps behind the roof edge.
                for (int i = 0; i < 5; i++) wall.Place(0f, eave + (i + 0.5f) * rise / 5f, s * (size.z * 0.5f - 0.05f)).Box((half - 0.18f) * 2f * (1f - (i + 0.9f) / 5f) + 0.05f, rise / 5f, 0.08f, 0.005f);
            }
            var trim = new MeshBuilder();
            trim.Place(-size.x * 0.5f - 0.01f, 0.25f + 1.0f, -size.z * 0.2f).Box(0.05f, 2.0f, 0.9f, 0.01f);
            var glass = new MeshBuilder();
            glass.Place(-size.x * 0.5f - 0.01f, 0.25f + 1.35f, size.z * 0.22f).Box(0.03f, 0.7f, 0.9f, 0.01f);
            var stone = new MeshBuilder();
            stone.Place(0f, 0.0f, 0f).Box(size.x + 0.1f, 0.5f, size.z + 0.1f, 0.03f);
            wall.Show("Walls", hut, look.planks);
            sheet.Show("Roof", hut, look.rim);
            trim.Show("Door", hut, look.cutWood);
            glass.Show("Window", hut, look.glass);
            stone.Show("Base", hut, look.rock);
            Solid(hut, hard, new Vector3(0f, 0.25f + size.y * 0.5f, 0f), size + Vector3.up * 0.5f);
        }

        /// <summary>A lattice tower on four legs.</summary>
        public static void Tower(Transform parent, Vector3 at, float height, float foot, float head, Material material, TrackLook look, Surface hard, bool aerial)
        {
            Transform tower = new GameObject(aerial ? "Radio mast" : "Derrick").transform;
            tower.SetParent(parent, false);
            tower.localPosition = at;
            var bars = new MeshBuilder();
            bars.Place(0f, 0f, 0f);
            int floors = Mathf.RoundToInt(height / 1.6f);
            Vector3 Corner(int c, int f)
            {
                float t = f / (float)floors, w = Mathf.Lerp(foot, head, t) * 0.5f;
                return new Vector3(c == 0 || c == 3 ? -w : w, t * height, c < 2 ? -w : w);
            }
            for (int c = 0; c < 4; c++)
            {
                bars.Tube(0.045f, Corner(c, 0) - Vector3.up * 0.4f, Corner(c, floors));
                for (int f = 0; f < floors; f++)
                {
                    int next = (c + 1) % 4;
                    bars.Tube(0.022f, Corner(c, f), Corner(f % 2 == 0 ? next : c, f + 1) + (f % 2 == 0 ? Vector3.zero : Vector3.up * 0.001f));
                    bars.Tube(0.022f, f % 2 == 0 ? Corner(c, f + 1) : Corner(c, f), f % 2 == 0 ? Corner(next, f + 1) : Corner(next, f + 1));
                }
            }
            if (aerial)
            {
                bars.Tube(0.03f, new Vector3(0f, height, 0f), new Vector3(0f, height + 2.6f, 0f));
                for (int i = 0; i < 4; i++) bars.Tube(0.012f, new Vector3(-0.6f + i * 0.06f, height + 0.5f + i * 0.55f, 0f), new Vector3(0.6f - i * 0.06f, height + 0.5f + i * 0.55f, 0f));
                Transform dish = new MeshBuilder().Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.3f, 0.04f), new Vector2(0.6f, 0.17f), new Vector2(0.62f, 0.17f), new Vector2(0.3f, 0.0f), new Vector2(0f, -0.05f) }, 28).Show("Dish", tower, look.brightMetal);
                dish.localPosition = new Vector3(-head * 0.5f - 0.1f, height * 0.78f, 0f);
                dish.localRotation = Quaternion.Euler(0f, 160f, 0f);
            }
            else bars.Tube(0.03f, new Vector3(0f, height, 0f), new Vector3(0f, -0.3f, 0f)); // the drill string
            bars.Show("Lattice", tower, material);
            Solid(tower, hard, Vector3.up * height * 0.5f, new Vector3(foot, height, foot));
        }

        public static void Solid(Transform part, Surface surface, Vector3 centre, Vector3 size)
        {
            var box = part.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            part.gameObject.AddComponent<SurfaceZone>().surface = surface;
        }

        /// <summary>
        /// One place with its buildings. Local x points away from the road, z along it, and the middle of the road
        /// is at 0. Everything stands beyond <paramref name="clear"/> metres from there.
        /// </summary>
        public static void Place(Transform parent, Stop stop, Vector3 at, Quaternion facing, float clear, Material sign, TrackLook look, Surface hard)
        {
            Transform root = new GameObject(stop.Name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(at, facing);
            float back = clear + 1.6f;

            void Drums(float x, float z, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    Transform drum = Barrel(root, new Vector3(x + i / 3 * 0.62f, 0.44f, z + i % 3 * 0.62f), look.signs[(i * 7 + 1) % 3 == 0 ? 1 : 0], look);
                    Solid(drum, hard, Vector3.zero, new Vector3(0.55f, 0.88f, 0.55f));
                }
            }
            void Crates(float x, float z, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    Transform crate = Crate(root, new Vector3(x + (i == 2 ? 0.1f : 0f), i < 2 ? 0.44f : 1.32f, z + (i == 2 ? 0.45f : i * 1.0f)), new Vector3(0.95f, 0.88f, 0.9f), look);
                    crate.localRotation = Quaternion.Euler(0f, i * 13f - 8f, 0f);
                    Solid(crate, hard, Vector3.zero, new Vector3(0.95f, 0.88f, 0.9f));
                }
            }
            void LogPile(float x, float z)
            {
                int n = 0;
                for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4 - row; i++)
                    Scenery.Log(root, new Vector3(x + (i + row * 0.5f) * 0.48f, 0.22f + row * 0.41f, z), Quaternion.Euler(0f, 90f + (n * 37 % 5 - 2f) * 0.4f, 0f), 0.23f, 4.2f, 900 + n++, look);
                Transform pile = new GameObject("Log pile").transform;
                pile.SetParent(root, false);
                pile.localPosition = new Vector3(x + 0.72f, 0f, z);
                Solid(pile, hard, Vector3.up * 0.6f, new Vector3(1.9f, 1.2f, 4.2f));
            }

            switch (stop.Kind)
            {
                case PlaceKind.LoggingCamp:
                    Hut(root, new Vector3(back, 0f, 5.2f), 0f, new Vector3(2.4f, 2.3f, 3.4f), look, hard);
                    LogPile(clear + 0.3f, -4.2f);
                    Crates(clear + 0.7f, 1.2f, 3);
                    break;
                case PlaceKind.Quarry:
                    Hut(root, new Vector3(back, 0f, 6.0f), 0f, new Vector3(2.2f, 2.2f, 2.8f), look, hard);
                    for (int i = 0; i < 7; i++)
                    {
                        Transform block = Block(root, new Vector3(clear + 0.7f + i % 2 * 1.02f, 0.25f + (i > 4 ? 0.5f : 0f), -5.6f + (i > 4 ? i - 5 : i / 2) * 0.85f), look);
                        Solid(block, hard, Vector3.zero, new Vector3(0.95f, 0.5f, 0.75f));
                    }
                    Drums(clear + 0.5f, 0.4f, 5);
                    break;
                case PlaceKind.RadioStation:
                    Hut(root, new Vector3(back, 0f, 4.6f), 0f, new Vector3(2.4f, 2.3f, 3.6f), look, hard);
                    Tower(root, new Vector3(back, 0f, -3.2f), 13f, 1.6f, 0.5f, look.signs[1], look, hard, true);
                    Crates(clear + 0.7f, 0.2f, 2);
                    break;
                case PlaceKind.DrillSite:
                    Tower(root, new Vector3(back, 0f, 0.5f), 9f, 2.4f, 0.8f, look.signs[3], look, hard, false);
                    Drums(clear + 0.4f, 4.2f, 6);
                    Crates(clear + 0.7f, -4.6f, 3);
                    break;
                default:
                    Hut(root, new Vector3(clear + 3.0f, 0f, 5.5f), 0f, new Vector3(5.0f, 3.0f, 9.0f), look, hard);
                    LogPile(clear + 1.2f, -4.0f);
                    Drums(clear + 0.8f, -9.2f, 6);
                    Crates(clear + 0.8f, -13.0f, 3);
                    break;
            }
            // A pair of boards marks both ends of the loading place.
            foreach (float z in new[] { -Stop.Reach + 0.5f, Stop.Reach - 0.5f })
            {
                new MeshBuilder().Place(clear - 0.4f, 0.6f, z).Box(0.09f, 1.5f, 0.09f, 0.01f).Show("Post", root, look.planks);
                new MeshBuilder().Place(clear - 0.4f, 1.2f, z).Box(0.05f, 0.42f, 0.9f, 0.01f).Show("Board", root, sign);
            }
        }
    }
}
