using System;

namespace Offroad.Core
{
    /// <summary>On trial: a bed of water cut into a land, winding along z, with a level surface. docs/plans/water.md.</summary>
    public class Brook
    {
        /// <summary>Its middle, m; how far it winds to both sides, and over what length.</summary>
        public float X, Winds = 5f, Over = 90f;
        /// <summary>Height of the water, half its width and its greatest depth, m.</summary>
        public float Level, Half = 9f, Depth = 0.9f;

        public float Middle(float z) => X + Winds * MathF.Sin(z * (2f * MathF.PI / Over));

        /// <summary>The land with the bed in it: a hollow in the shape of a dish, and banks that are never below the water.</summary>
        public float Cut(float height, float x, float z)
        {
            float beyond = MathF.Abs(x - Middle(z)) - Half;
            if (beyond < 0f) { float across = 1f + beyond / Half; return Level - Depth * (1f - across * across); }
            return Mathx.Clamp(height, Level + MathF.Min(beyond * 0.16f, 1.2f), Level + beyond * 0.55f);
        }
    }
}
