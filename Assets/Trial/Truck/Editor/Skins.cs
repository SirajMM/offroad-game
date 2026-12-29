using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>What a surface is made of. The values follow docs/visual-direction/ground-and-materials.md.</summary>
    public enum Skin
    {
        Paint, Inner, Black, Iron, Steel, Zinc, Chrome, Alloy, Rubber, Tyre, Wood, Plastic, Cloth, Canvas, Cable, Mesh, Tread,
        Red, Amber, White, Bulb, Hook, Damper, Dial, Mark, Needle, Slit, Leaf, Shut, Lining, Grey, Hide, Pane, Lens,
    }

    /// <summary>The numbers of a surface, kept in the corners of the mesh, so that one material serves the whole truck.</summary>
    public readonly struct SkinValues
    {
        /// <summary>Amounts of light thrown back, linear.</summary>
        public readonly float R, G, B;
        public readonly float Metal, Smooth, Glow;
        /// <summary>Layer of the picture with the fine structure.</summary>
        public readonly int Layer;
        /// <summary>0 nothing wears off, 1 paint wears off to steel, 2 the paint has the colour of the truck as well.</summary>
        public readonly int Kind;

        private SkinValues(float r, float g, float b, float metal, float smooth, int layer, int kind = 0, float glow = 0f)
        { R = r; G = g; B = b; Metal = metal; Smooth = smooth; Layer = layer; Kind = kind; Glow = glow; }

        public const int Sheet = 0, Cast = 1, Brushed = 2, Grain = 3, Planks = 4, Weave = 5, Studs = 6, Leather = 7;

        public static SkinValues Of(Skin skin)
        {
            switch (skin)
            {
                case Skin.Paint: return new SkinValues(0.086f, 0.099f, 0.057f, 0f, 0.42f, Sheet, 2);
                case Skin.Inner: return new SkinValues(0.150f, 0.160f, 0.115f, 0f, 0.36f, Sheet, 1);
                case Skin.Black: return new SkinValues(0.036f, 0.036f, 0.036f, 0f, 0.42f, Sheet, 1);
                case Skin.Iron: return new SkinValues(0.055f, 0.050f, 0.045f, 0.25f, 0.34f, Cast, 1);
                case Skin.Steel: return new SkinValues(0.21f, 0.20f, 0.185f, 1f, 0.44f, Brushed);
                case Skin.Zinc: return new SkinValues(0.16f, 0.15f, 0.135f, 1f, 0.38f, Cast);
                case Skin.Chrome: return new SkinValues(0.80f, 0.80f, 0.78f, 1f, 0.93f, Sheet);
                case Skin.Alloy: return new SkinValues(0.185f, 0.183f, 0.175f, 0.9f, 0.36f, Brushed);
                case Skin.Rubber: return new SkinValues(0.032f, 0.032f, 0.031f, 0f, 0.30f, Grain);
                case Skin.Tyre: return new SkinValues(0.042f, 0.041f, 0.039f, 0f, 0.22f, Grain);
                case Skin.Wood: return new SkinValues(0.230f, 0.165f, 0.105f, 0f, 0.22f, Planks);
                case Skin.Plastic: return new SkinValues(0.040f, 0.040f, 0.041f, 0f, 0.36f, Leather);
                case Skin.Cloth: return new SkinValues(0.085f, 0.075f, 0.058f, 0f, 0.10f, Weave);
                case Skin.Canvas: return new SkinValues(0.170f, 0.150f, 0.095f, 0f, 0.12f, Weave);
                case Skin.Cable: return new SkinValues(0.27f, 0.26f, 0.25f, 0.8f, 0.45f, Weave);
                case Skin.Mesh: return new SkinValues(0.030f, 0.030f, 0.030f, 0.3f, 0.35f, Weave);
                case Skin.Tread: return new SkinValues(0.30f, 0.29f, 0.28f, 1f, 0.45f, Studs);
                case Skin.Red: return new SkinValues(0.38f, 0.012f, 0.010f, 0f, 0.82f, Leather, 0, 0.10f);
                case Skin.Amber: return new SkinValues(0.60f, 0.19f, 0.010f, 0f, 0.82f, Leather, 0, 0.10f);
                case Skin.White: return new SkinValues(0.62f, 0.62f, 0.58f, 0f, 0.80f, Leather);
                case Skin.Bulb: return new SkinValues(0.85f, 0.80f, 0.65f, 0f, 0.80f, Sheet, 0, 1f);
                case Skin.Hook: return new SkinValues(0.42f, 0.050f, 0.018f, 0f, 0.45f, Cast, 1);
                case Skin.Damper: return new SkinValues(0.36f, 0.215f, 0.045f, 0f, 0.48f, Sheet, 1);
                case Skin.Dial: return new SkinValues(0.012f, 0.012f, 0.013f, 0f, 0.40f, Sheet);
                case Skin.Mark: return new SkinValues(0.72f, 0.70f, 0.62f, 0f, 0.20f, Sheet, 0, 0.12f);
                case Skin.Needle: return new SkinValues(0.85f, 0.16f, 0.020f, 0f, 0.30f, Sheet, 0, 0.25f);
                case Skin.Leaf: return new SkinValues(0.082f, 0.070f, 0.060f, 0.35f, 0.38f, Cast, 1);
                case Skin.Lining: return new SkinValues(0.255f, 0.235f, 0.190f, 0f, 0.12f, Weave);
                case Skin.Grey: return new SkinValues(0.105f, 0.104f, 0.098f, 0f, 0.34f, Leather);
                case Skin.Hide: return new SkinValues(0.066f, 0.051f, 0.039f, 0f, 0.38f, Leather);
                case Skin.Shut: return new SkinValues(0.018f, 0.020f, 0.021f, 0f, 0.88f, Sheet);
                case Skin.Slit: return new SkinValues(0.010f, 0.010f, 0.010f, 0f, 0.10f, Grain);
                case Skin.Pane: return new SkinValues(0.020f, 0.024f, 0.022f, 0f, 0.96f, 0);
                case Skin.Lens: return new SkinValues(0.10f, 0.10f, 0.10f, 0f, 0.95f, 1);
            }
            return default;
        }

        public static bool SeeThrough(Skin skin) => skin == Skin.Pane || skin == Skin.Lens;
    }
}
