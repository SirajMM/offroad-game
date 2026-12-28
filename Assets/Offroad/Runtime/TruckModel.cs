using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The look of the 6x6: a bonneted heavy truck with a wooden cargo bed. Front is +z, metres.</summary>
    public static class TruckModel
    {
        public static void BuildBody(Transform truck, TrackLook look)
        {
            CargoLogs.Clear();
            var paint = new MeshBuilder();
            var metal = new MeshBuilder();
            var glass = new MeshBuilder();
            var wood = new MeshBuilder();
            var chrome = new MeshBuilder();
            var lamps = new MeshBuilder();
            var red = new MeshBuilder();
            var amber = new MeshBuilder();
            var rubber = new MeshBuilder();

            Frame(metal, chrome);
            Bonnet(paint, metal, chrome, lamps, amber);
            Cab(paint, metal, glass, chrome, lamps, amber, rubber);
            Bed(paint, metal, wood, red, rubber);

            paint.Show("Paint", truck, look.paint);
            metal.Show("Chassis", truck, look.darkMetal);
            glass.Show("Glass", truck, look.glass);
            wood.Show("Planks", truck, look.planks);
            chrome.Show("Bright metal", truck, look.brightMetal);
            lamps.Show("Headlights", truck, look.headlight);
            red.Show("Tail lights", truck, look.tailLight);
            amber.Show("Indicators", truck, look.indicator);
            rubber.Show("Rubber", truck, look.rubber);
        }

        private static void Frame(MeshBuilder metal, MeshBuilder chrome)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                // Channel rails, with flanges.
                metal.Place(s * 0.44f, 0.22f, -0.05f).Box(0.03f, 0.26f, 7.5f, 0.006f);
                metal.Place(s * 0.40f, 0.34f, -0.05f).Box(0.11f, 0.02f, 7.5f, 0.004f);
                metal.Place(s * 0.40f, 0.10f, -0.05f).Box(0.11f, 0.02f, 7.5f, 0.004f);
                // Leaf springs over the axles.
                for (int leaf = 0; leaf < 4; leaf++)
                {
                    metal.Place(s * 0.60f, 0.02f - leaf * 0.028f, 2.7f).Box(0.09f, 0.022f, 1.35f - leaf * 0.26f, 0.004f);
                    metal.Place(s * 0.60f, 0.02f - leaf * 0.028f, -1.95f).Box(0.10f, 0.024f, 1.7f - leaf * 0.3f, 0.004f);
                }
                metal.Place(s * 0.52f, 0.06f, 2.05f).Box(0.16f, 0.14f, 0.10f);
                metal.Place(s * 0.52f, 0.06f, 3.35f).Box(0.16f, 0.14f, 0.10f);
                metal.Place(s * 0.52f, 0.02f, -1.95f).Box(0.20f, 0.24f, 0.26f, 0.03f);
            }
            foreach (float z in new[] { -3.65f, -2.6f, -1.3f, -0.1f, 1.0f, 2.0f, 3.5f }) metal.Place(0f, 0.22f, z).Box(0.88f, 0.16f, 0.10f);

            // Engine sump, gearbox, transfer case and drive shaft.
            metal.Place(0f, 0.10f, 2.6f).Box(0.42f, 0.45f, 0.95f, 0.06f);
            metal.Place(0f, 0.16f, 1.6f).Box(0.36f, 0.36f, 0.75f, 0.08f);
            metal.Place(0f, 0.04f, 0.35f).Box(0.46f, 0.36f, 0.40f, 0.07f);
            metal.Place(0f, 0f, 0f).Tube(0.045f, new Vector3(0f, 0.05f, 0.2f), new Vector3(0f, -0.08f, -1.1f));

            // Fuel tank with straps on the right, air tanks and toolbox on the left.
            chrome.Place(0.86f, 0.10f, -0.05f, 0f, 90f, 0f).Cylinder(0.27f, 0.95f, 28, 0.03f);
            foreach (float z in new[] { -0.33f, 0.23f }) metal.Place(0.86f, 0.10f, z, 0f, 90f, 0f).Cylinder(0.278f, 0.05f, 28, 0.004f);
            metal.Place(-0.84f, 0.20f, 0.05f).Box(0.46f, 0.42f, 0.55f, 0.02f);
            chrome.Place(-1.075f, 0.24f, 0.05f).Box(0.012f, 0.05f, 0.12f, 0.005f);
            metal.Place(-0.80f, 0.14f, -0.42f, 0f, 90f, 0f).Cylinder(0.13f, 0.34f, 18, 0.03f);
        }

        private static void Bonnet(MeshBuilder paint, MeshBuilder metal, MeshBuilder chrome, MeshBuilder lamps, MeshBuilder amber)
        {
            paint.Place(0f, 0f, 0f).Side(new[]
            {
                new Vector2(1.90f, 0.62f), new Vector2(3.62f, 0.62f), new Vector2(3.66f, 1.22f),
                new Vector2(3.58f, 1.30f), new Vector2(1.90f, 1.50f),
            }, 1.34f, 1.18f, 0.05f);
            paint.Place(0f, 1.43f, 2.72f, 6.8f, 0f, 0f).Box(0.42f, 0.06f, 1.55f, 0.03f);            // raised centre
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 6; i++) metal.Place(s * 0.655f, 1.05f, 2.15f + i * 0.13f, 0f, 0f, s * 6f).Box(0.02f, 0.26f, 0.045f, 0.006f); // cooling slots
                chrome.Place(s * 0.60f, 1.30f, 3.05f, 0f, 0f, s * 6f).Box(0.03f, 0.05f, 0.12f, 0.01f);
                // Mudguard, inner wall, step.
                paint.Place(s * 1.00f, 0.02f, 2.7f).Arch(0.80f, 0.035f, 0.62f, 12f, 168f, 16);
                paint.Place(s * 1.305f, 0.02f, 2.7f).Arch(0.76f, 0.05f, 0.03f, 10f, 170f, 16);      // rolled lip
                metal.Place(s * 0.68f, 0.52f, 2.7f).Box(0.03f, 0.55f, 1.35f, 0.01f);
                // Round headlights in the guards.
                metal.Place(s * 0.98f, 0.78f, 3.52f, 0f, 90f, 0f).Cylinder(0.155f, 0.20f, 28, 0.02f);
                chrome.Place(s * 0.98f, 0.78f, 3.625f, 0f, -90f, 0f).Lathe(new[] { new Vector2(0.155f, 0f), new Vector2(0.155f, 0.02f), new Vector2(0.125f, 0.025f), new Vector2(0.12f, 0.005f) }, 28);
                lamps.Place(s * 0.98f, 0.78f, 3.62f, 0f, -90f, 0f).Lathe(new[] { new Vector2(0.122f, 0f), new Vector2(0.09f, 0.022f), new Vector2(0.045f, 0.032f), new Vector2(0f, 0.035f) }, 24);
                amber.Place(s * 1.20f, 0.78f, 3.45f).Box(0.10f, 0.08f, 0.06f, 0.02f);
            }

            // Grille.
            metal.Place(0f, 0.92f, 3.655f).Box(1.06f, 0.56f, 0.03f, 0.01f);
            for (int i = 0; i < 11; i++) paint.Place(-0.45f + i * 0.09f, 0.92f, 3.68f).Box(0.032f, 0.50f, 0.035f, 0.01f);
            chrome.Place(0f, 1.215f, 3.675f).Box(1.10f, 0.03f, 0.04f, 0.01f);

            // Bumper, winch, hooks and bull bar.
            metal.Place(0f, 0.32f, 3.90f).Box(2.46f, 0.30f, 0.20f, 0.03f);
            foreach (float s in new[] { -1f, 1f }) metal.Place(s * 1.20f, 0.32f, 3.80f, 0f, s * 28f, 0f).Box(0.22f, 0.30f, 0.24f, 0.03f);
            metal.Place(0f, 0.52f, 3.86f).Box(0.80f, 0.10f, 0.26f, 0.02f);
            // Fairlead: four rollers in a frame, where the cable leaves.
            foreach (float s in new[] { -1f, 1f })
            {
                metal.Place(s * 0.20f, 0.60f, 4.02f, 0f, 0f, 90f).Cylinder(0.024f, 0.16f, 14, 0.004f);
                metal.Place(0f, 0.60f + s * 0.085f, 4.02f).Cylinder(0.020f, 0.40f, 14, 0.004f);
                metal.Place(s * 0.24f, 0.60f, 4.00f).Box(0.03f, 0.22f, 0.07f, 0.006f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                metal.Place(s * 0.27f, 0.60f, 3.86f).Cylinder(0.12f, 0.03f, 20, 0.004f);
                metal.Place(0f, 0f, 0f).Tube(0.022f, new Vector3(s * 0.62f, 0.26f, 3.99f), new Vector3(s * 0.62f, 0.26f, 4.10f), new Vector3(s * 0.62f, 0.36f, 4.10f), new Vector3(s * 0.62f, 0.36f, 3.99f));
                metal.Place(0f, 0f, 0f).Tube(0.032f, new Vector3(s * 0.56f, 0.44f, 3.96f), new Vector3(s * 0.56f, 1.12f, 3.93f), new Vector3(s * 0.48f, 1.24f, 3.90f), new Vector3(0f, 1.26f, 3.90f));
            }
            metal.Place(0f, 0.92f, 3.94f).Cylinder(0.026f, 1.12f, 12, 0.004f);
        }

        private static void Cab(MeshBuilder paint, MeshBuilder metal, MeshBuilder glass, MeshBuilder chrome, MeshBuilder lamps, MeshBuilder amber, MeshBuilder rubber)
        {
            const float low = 2.10f, high = 1.86f, floor = 0.52f, roof = 2.36f;
            paint.Place(0f, 0f, 0f).Side(new[]
            {
                new Vector2(0.42f, floor), new Vector2(0.42f, 2.24f), new Vector2(0.54f, roof), new Vector2(1.44f, roof),
                new Vector2(1.60f, 2.27f), new Vector2(1.92f, 1.50f), new Vector2(1.92f, floor),
            }, low, high, 0.05f);
            float Half(float y) => Mathf.Lerp(low, high, (y - floor) / (roof - floor)) * 0.5f;
            float lean = Mathf.Atan2((low - high) * 0.5f, roof - floor) * Mathf.Rad2Deg;

            // Split windscreen with rubber seal, on the sloping front.
            float slope = Mathf.Atan2(0.32f, 0.77f) * Mathf.Rad2Deg;
            var screen = new Vector3(0f, 1.885f, 1.762f);
            Quaternion tilt = Quaternion.Euler(-slope, 0f, 0f);
            rubber.Place(screen, tilt).Box(1.72f, 0.68f, 0.03f, 0.012f);
            foreach (float s in new[] { -1f, 1f })
            {
                glass.Place(screen + tilt * new Vector3(s * 0.42f, 0f, 0.008f), tilt).Box(0.78f, 0.60f, 0.03f, 0.01f);
                metal.Place(0f, 0f, 0f).Tube(0.009f, screen + tilt * new Vector3(s * 0.20f, -0.34f, 0.04f), screen + tilt * new Vector3(s * 0.50f, 0.10f, 0.035f)); // wiper
            }
            paint.Place(0f, 2.33f, 1.66f, 14f, 0f, 0f).Box(1.82f, 0.035f, 0.30f, 0.012f); // sun visor

            foreach (float s in new[] { -1f, 1f })
            {
                // Door: a dark gap round it, then window, handle, hinges and steps.
                float x = s * (Half(1.2f) + 0.002f);
                Quaternion side = Quaternion.Euler(0f, 0f, s * lean);
                foreach (float z in new[] { 0.60f, 1.52f }) metal.Place(new Vector3(x, 1.38f, z), side).Box(0.008f, 1.58f, 0.012f, 0.002f);
                metal.Place(new Vector3(s * (Half(0.60f) + 0.002f), 0.60f, 1.06f), side).Box(0.008f, 0.012f, 0.92f, 0.002f);
                metal.Place(new Vector3(s * (Half(2.17f) + 0.002f), 2.17f, 1.06f), side).Box(0.008f, 0.012f, 0.92f, 0.002f);
                rubber.Place(new Vector3(s * Half(1.82f), 1.82f, 1.06f), side).Box(0.022f, 0.64f, 0.80f, 0.008f);
                glass.Place(new Vector3(s * (Half(1.82f) + 0.004f), 1.82f, 1.06f), side).Box(0.022f, 0.56f, 0.72f, 0.008f);
                chrome.Place(new Vector3(s * (Half(1.34f) + 0.02f), 1.34f, 0.72f), side).Box(0.03f, 0.035f, 0.16f, 0.01f);
                foreach (float y in new[] { 0.85f, 1.45f }) metal.Place(new Vector3(s * (Half(y) + 0.01f), y, 1.55f), side).Box(0.03f, 0.12f, 0.05f, 0.01f);
                metal.Place(s * 1.03f, 0.34f, 1.10f).Box(0.26f, 0.04f, 0.78f, 0.01f);
                metal.Place(s * 1.03f, 0.05f, 1.10f).Box(0.26f, 0.04f, 0.60f, 0.01f);
                foreach (float z in new[] { 0.84f, 1.36f }) metal.Place(s * 1.03f, 0.22f, z).Box(0.05f, 0.40f, 0.03f, 0.008f);

                // Mirrors on tube arms.
                metal.Place(0f, 0f, 0f).Tube(0.014f, new Vector3(s * 1.00f, 2.10f, 1.60f), new Vector3(s * 1.26f, 2.12f, 1.72f), new Vector3(s * 1.26f, 1.56f, 1.74f), new Vector3(s * 1.04f, 1.50f, 1.70f));
                metal.Place(s * 1.27f, 1.84f, 1.72f, 0f, s * 12f, 0f).Box(0.20f, 0.40f, 0.06f, 0.025f);
                glass.Place(s * 1.27f, 1.84f, 1.685f, 0f, s * 12f, 0f).Box(0.17f, 0.36f, 0.02f, 0.006f);
            }
            // Rear window and roof lamps.
            rubber.Place(0f, 1.85f, 0.415f).Box(1.10f, 0.46f, 0.02f, 0.008f);
            glass.Place(0f, 1.85f, 0.408f).Box(1.02f, 0.38f, 0.02f, 0.008f);
            metal.Place(0f, 2.47f, 1.38f).Box(1.50f, 0.035f, 0.05f, 0.01f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.60f + i * 0.40f;
                metal.Place(x, 2.56f, 1.38f, 0f, 90f, 0f).Cylinder(0.095f, 0.09f, 22, 0.02f);
                lamps.Place(x, 2.56f, 1.427f, 0f, -90f, 0f).Lathe(new[] { new Vector2(0.082f, 0f), new Vector2(0.05f, 0.012f), new Vector2(0f, 0.016f) }, 20);
            }
            foreach (float s in new[] { -1f, 1f }) amber.Place(s * 0.80f, 2.39f, 1.20f).Box(0.10f, 0.05f, 0.06f, 0.015f);

            // Air intake up the right pillar, exhaust stack behind the cab.
            metal.Place(0f, 0f, 0f).Tube(0.055f, new Vector3(0.66f, 1.22f, 2.35f), new Vector3(0.90f, 1.28f, 2.12f), new Vector3(1.02f, 1.55f, 1.98f), new Vector3(0.98f, 2.42f, 1.68f));
            metal.Place(0.98f, 2.50f, 1.69f).Box(0.17f, 0.18f, 0.20f, 0.04f);
            chrome.Place(-0.86f, 1.22f, 0.24f, 0f, 0f, 90f).Cylinder(0.105f, 1.10f, 22, 0.02f);
            chrome.Place(0f, 0f, 0f).Tube(0.055f, new Vector3(-0.86f, 1.7f, 0.24f), new Vector3(-0.86f, 2.55f, 0.24f), new Vector3(-0.86f, 2.70f, 0.14f));
            metal.Place(0f, 0f, 0f).Tube(0.05f, new Vector3(-0.86f, 0.70f, 0.24f), new Vector3(-0.80f, 0.35f, 0.40f), new Vector3(-0.42f, 0.20f, 0.9f));
        }

        private static void Bed(MeshBuilder paint, MeshBuilder metal, MeshBuilder wood, MeshBuilder red, MeshBuilder rubber)
        {
            const float front = -0.05f, back = -3.85f, floor = 0.84f, half = 1.20f;
            float length = front - back, middle = (front + back) * 0.5f;
            for (int i = 0; i < 6; i++) metal.Place(0f, 0.74f, front - 0.2f - i * 0.68f).Box(half * 2f, 0.10f, 0.08f, 0.01f);
            foreach (float s in new[] { -1f, 1f }) metal.Place(s * 0.44f, 0.60f, middle).Box(0.09f, 0.18f, length, 0.01f);
            for (int i = 0; i < 12; i++) wood.Place(-1.10f + i * 0.20f, floor - 0.02f, middle).Box(0.19f, 0.045f, length, 0.006f);

            // Slatted sides on steel stakes, headboard and tailgate.
            foreach (float s in new[] { -1f, 1f })
            {
                paint.Place(s * half, floor - 0.02f, middle).Box(0.06f, 0.14f, length + 0.06f, 0.015f);
                for (int row = 0; row < 4; row++) wood.Place(s * (half - 0.01f), floor + 0.15f + row * 0.165f, middle).Box(0.032f, 0.14f, length - 0.04f, 0.006f);
                for (int i = 0; i < 6; i++) paint.Place(s * (half + 0.025f), floor + 0.34f, front - 0.06f - i * (length - 0.12f) / 5f).Box(0.045f, 0.78f, 0.07f, 0.01f);
                // Rear mudguards, flaps, lamps.
                metal.Place(s * 1.05f, -0.02f, -1.30f).Arch(0.70f, 0.02f, 0.46f, 40f, 150f, 10);
                metal.Place(s * 1.05f, -0.02f, -2.60f).Arch(0.70f, 0.02f, 0.46f, 30f, 140f, 10);
                rubber.Place(s * 1.05f, 0.12f, -3.32f).Box(0.46f, 0.62f, 0.015f, 0.004f);
                rubber.Place(s * 1.02f, 0.02f, 1.86f).Box(0.42f, 0.42f, 0.015f, 0.004f);
                metal.Place(s * 0.92f, 0.62f, back + 0.02f).Box(0.42f, 0.15f, 0.06f, 0.015f);
                red.Place(s * 1.00f, 0.62f, back - 0.015f).Box(0.20f, 0.11f, 0.02f, 0.008f);
            }
            for (int row = 0; row < 6; row++) wood.Place(0f, floor + 0.15f + row * 0.165f, front).Box(half * 2f - 0.05f, 0.14f, 0.035f, 0.006f);
            for (int row = 0; row < 4; row++) wood.Place(0f, floor + 0.15f + row * 0.165f, back).Box(half * 2f - 0.05f, 0.14f, 0.032f, 0.006f);
            foreach (float x in new[] { -1.12f, -0.4f, 0.4f, 1.12f })
            {
                paint.Place(x, floor + 0.50f, front + 0.035f).Box(0.07f, 1.10f, 0.045f, 0.01f);
                paint.Place(x, floor + 0.32f, back - 0.03f).Box(0.07f, 0.74f, 0.045f, 0.01f);
            }
            metal.Place(0f, 0.30f, back + 0.06f).Box(1.9f, 0.14f, 0.10f, 0.02f);

            // Cargo: logs held by the sides.
            var random = new System.Random(3);
            float[,] load = { { -0.80f, 0.24f }, { -0.30f, 0.25f }, { 0.22f, 0.26f }, { 0.74f, 0.24f }, { -0.54f, 0.67f }, { -0.03f, 0.70f }, { 0.48f, 0.68f } };
            for (int i = 0; i < load.GetLength(0); i++)
            {
                float r = 0.215f + (float)random.NextDouble() * 0.03f;
                CargoLogs.Add(new Vector4(load[i, 0], floor + load[i, 1], middle + ((float)random.NextDouble() - 0.5f) * 0.2f, r));
            }
        }

        /// <summary>The winch drum with its layers of cable. It turns round its x axis.</summary>
        public static Transform BuildDrum(Transform truck, TrackLook look)
        {
            const int turns = 15;
            var outline = new Vector2[turns * 2 + 1];
            for (int i = 0; i < outline.Length; i++) outline[i] = new Vector2(i % 2 == 0 ? 0.066f : 0.080f, (i / (outline.Length - 1f) - 0.5f) * 0.46f);
            var coil = new MeshBuilder();
            coil.Lathe(outline, 20);
            coil.Tube(0.012f, new Vector3(0.12f, 0.076f, -0.02f), new Vector3(0.15f, 0.086f, 0f), new Vector3(0.18f, 0.076f, 0.02f)); // shows that it turns
            Transform drum = coil.Show("Winch drum", truck, look.cable);
            drum.localPosition = new Vector3(0f, 0.60f, 3.86f);
            return drum;
        }

        /// <summary>Logs on the bed as x, y, z, radius, filled by <see cref="BuildBody"/>.</summary>
        public static readonly System.Collections.Generic.List<Vector4> CargoLogs = new System.Collections.Generic.List<Vector4>();

        /// <summary>One wheel, axis along x, outside towards +x.</summary>
        public static Transform BuildWheel(Transform parent, TyreConfig tyre, TrackLook look, string name)
        {
            float r = tyre.Radius, h = tyre.Width * 0.5f, rim = r * 0.56f, crown = r - 0.030f;
            var hub = new GameObject(name).transform;
            hub.SetParent(parent, false);

            var rubber = new MeshBuilder();
            rubber.Lathe(new[]
            {
                new Vector2(rim, -h * 0.72f), new Vector2(rim + 0.03f, -h * 0.86f), new Vector2(r * 0.76f, -h), new Vector2(r * 0.90f, -h * 0.97f),
                new Vector2(crown - 0.012f, -h * 0.82f), new Vector2(crown, -h * 0.4f), new Vector2(crown, h * 0.4f), new Vector2(crown - 0.012f, h * 0.82f),
                new Vector2(r * 0.90f, h * 0.97f), new Vector2(r * 0.76f, h), new Vector2(rim + 0.03f, h * 0.86f), new Vector2(rim, h * 0.72f),
            }, 40);
            // Deep off-road lugs in a V, running down the shoulders.
            const int lugs = 18;
            for (int i = 0; i < lugs; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                float angle = (i + (s > 0f ? 0.5f : 0f)) * 360f / lugs;
                Quaternion turn = Quaternion.Euler(angle, 0f, 0f);
                rubber.Place(turn * new Vector3(s * h * 0.46f, crown + 0.006f, 0f), turn * Quaternion.Euler(0f, s * 24f, 0f)).Box(h * 0.92f, 0.050f, 0.075f, 0.010f);
                rubber.Place(turn * new Vector3(s * h * 0.95f, r * 0.915f, -0.02f), turn * Quaternion.Euler(0f, 0f, s * -68f)).Box(0.10f, 0.030f, 0.070f, 0.008f);
            }
            rubber.Show("Tyre", hub, look.tyre);

            var steel = new MeshBuilder();
            steel.Lathe(new[]
            {
                new Vector2(rim + 0.012f, h * 0.70f), new Vector2(rim + 0.012f, h * 0.80f), new Vector2(rim - 0.012f, h * 0.80f), new Vector2(rim - 0.035f, h * 0.55f),
                new Vector2(rim - 0.05f, h * 0.05f), new Vector2(r * 0.34f, h * 0.18f), new Vector2(r * 0.30f, h * 0.42f), new Vector2(r * 0.20f, h * 0.46f),
                new Vector2(r * 0.18f, h * 0.86f), new Vector2(r * 0.13f, h * 0.95f), new Vector2(0f, h * 0.96f),
            }, 32);
            steel.Lathe(new[] { new Vector2(0f, -h * 0.35f), new Vector2(r * 0.30f, -h * 0.35f), new Vector2(rim - 0.05f, -h * 0.30f), new Vector2(rim - 0.02f, -h * 0.75f), new Vector2(rim + 0.012f, -h * 0.75f) }, 32);
            steel.Show("Rim", hub, look.rim);

            var bolts = new MeshBuilder();
            for (int i = 0; i < 10; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 36f, 0f, 0f);
                bolts.Place(turn * new Vector3(h * 0.46f, r * 0.25f, 0f), turn).Cylinder(0.016f, 0.05f, 6, 0.003f);
            }
            for (int i = 0; i < 6; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 60f + 15f, 0f, 0f);
                bolts.Place(turn * new Vector3(h * 0.14f, r * 0.44f, 0f), turn).Cylinder(0.040f, 0.012f, 14, 0.002f); // holes in the disc
            }
            bolts.Show("Bolts", hub, look.darkMetal);
            return hub;
        }

        /// <summary>An axle beam with its differential, 1 m long; <see cref="AxleVisual"/> stretches it between two wheels.</summary>
        public static Transform BuildAxle(Transform parent, TrackLook look)
        {
            var beam = new MeshBuilder();
            beam.Lathe(new[]
            {
                new Vector2(0f, -0.5f), new Vector2(0.085f, -0.5f), new Vector2(0.075f, -0.20f), new Vector2(0.10f, -0.13f), new Vector2(0.19f, -0.07f), new Vector2(0.215f, 0f),
                new Vector2(0.19f, 0.07f), new Vector2(0.10f, 0.13f), new Vector2(0.075f, 0.20f), new Vector2(0.085f, 0.5f), new Vector2(0f, 0.5f),
            }, 18);
            beam.Place(0f, 0f, 0.20f, 0f, 90f, 0f).Cylinder(0.085f, 0.20f, 14);
            return beam.Show("Axle", parent, look.darkMetal);
        }
    }

    /// <summary>Keeps an axle beam between its two wheels as the suspension moves.</summary>
    public class AxleVisual : MonoBehaviour
    {
        public Transform left, right;

        private void LateUpdate()
        {
            Vector3 a = left.localPosition, b = right.localPosition;
            transform.localPosition = (a + b) * 0.5f;
            transform.localRotation = Quaternion.FromToRotation(Vector3.right, b - a);
            transform.localScale = new Vector3((b - a).magnitude - 0.12f, 1f, 1f);
        }
    }
}
