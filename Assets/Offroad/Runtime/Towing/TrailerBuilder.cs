using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Puts a trailer together. Its look is a stand-in made of plain shapes, not a finished model.</summary>
    public static class TrailerBuilder
    {
        /// <summary>The hook at the back of the heavy 6x6, in its own axes, m.</summary>
        public static readonly Vector3 Hitch = new Vector3(0f, 0.05f, -3.95f);

        /// <summary>Of its bed, above its origin, m.</summary>
        public const float Floor = 0.70f;

        public static TrailerController Build(TrailerSpec spec, TrackLook look, Surface ground)
        {
            var root = new GameObject("Trailer");
            root.SetActive(false); // set everything up before Awake runs
            root.AddComponent<Rigidbody>();
            var trailer = root.AddComponent<TrailerController>();
            trailer.spec = spec;
            trailer.defaultSurface = ground;
            Transform t = root.transform;
            Show(t, spec, look);
            trailer.visuals = new Transform[spec.Axles.Length * 2];
            for (int i = 0; i < trailer.visuals.Length; i++)
            {
                Transform hub = new GameObject("Wheel").transform;
                hub.SetParent(t, false);
                Transform wheel = TruckModel.BuildWheel(hub, spec.Tyre, look, "Look");
                if (i % 2 == 0) wheel.localRotation = Quaternion.Euler(0f, 180f, 0f);
                trailer.visuals[i] = hub;
            }
            for (int a = 0; a < spec.Axles.Length; a++)
            {
                var beam = TruckModel.BuildAxle(t, look).gameObject.AddComponent<AxleVisual>();
                beam.left = trailer.visuals[a * 2];
                beam.right = trailer.visuals[a * 2 + 1];
            }
            BoxSpec leg = spec.Leg;
            JockeyLook.Build(trailer, new Vector3(leg.Centre.X, leg.Centre.Y - 0.5f * leg.Size.Y, leg.Centre.Z), look);
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            root.SetActive(true);
            return trailer;
        }

        private static void Show(Transform t, TrailerSpec spec, TrackLook look)
        {
            const float half = 2.65f, floor = Floor, side = 1.17f;
            MeshBuilder metal = new MeshBuilder(), paint = new MeshBuilder(), wood = new MeshBuilder(), red = new MeshBuilder(), rubber = new MeshBuilder();
            foreach (float s in new[] { -1f, 1f })
            {
                metal.Place(s * 0.42f, 0.52f, 0f).Box(0.10f, 0.22f, 5.3f);
                // The two arms of the drawbar meet at the ring.
                Vector3 from = new Vector3(s * 0.42f, 0.45f, half - 0.1f), to = new Vector3(s * 0.05f, spec.Eye.Y, spec.Eye.Z - 0.25f);
                metal.Place((from + to) * 0.5f, Quaternion.LookRotation(to - from)).Box(0.10f, 0.16f, Vector3.Distance(from, to));
                paint.Place(s * side, floor + 0.32f, 0f).Box(0.05f, 0.60f, half * 2f, 0.01f);
                for (int i = 0; i < 6; i++) paint.Place(s * (side + 0.03f), floor + 0.30f, -half + 0.1f + i * 1.02f).Box(0.05f, 0.62f, 0.09f, 0.01f);
                paint.Place(0f, floor + 0.32f, s * half).Box(side * 2f, 0.60f, 0.05f, 0.01f);
                rubber.Place(s * 1.0f, 0.02f, -1.45f).Box(0.42f, 0.62f, 0.02f, 0.005f); // mud flaps
                red.Place(s * 1.0f, 0.50f, -half - 0.03f).Box(0.22f, 0.10f, 0.04f, 0.01f);
            }
            for (int i = 0; i < 6; i++) metal.Place(0f, 0.62f, -half + 0.2f + i * 0.98f).Box(2.3f, 0.09f, 0.08f);
            for (int i = 0; i < 9; i++) wood.Place(-1.04f + i * 0.26f, floor - 0.02f, 0f).Box(0.245f, 0.05f, half * 2f - 0.06f, 0.008f);
            metal.Place(0f, 0.50f, -half - 0.02f).Box(2.2f, 0.12f, 0.08f, 0.02f);
            metal.Place(0f, spec.Eye.Y, spec.Eye.Z - 0.2f).Box(0.12f, 0.12f, 0.22f, 0.02f);
            var ring = new Vector3[17];
            for (int i = 0; i <= 16; i++) ring[i] = new Vector3(Mathf.Sin(i * Mathf.PI / 8f), 0f, Mathf.Cos(i * Mathf.PI / 8f)) * 0.07f;
            metal.Place(spec.Eye.X, spec.Eye.Y, spec.Eye.Z).Tube(0.022f, ring);
            metal.Show("Frame", t, look.darkMetal);
            paint.Show("Sides", t, look.paint);
            wood.Show("Planks", t, look.planks);
            red.Show("Lights", t, look.tailLight);
            rubber.Show("Flaps", t, look.rubber);
        }
    }
}
