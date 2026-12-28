using System;

namespace Offroad.Core
{
    /// <summary>How the ground behaves under a tyre.</summary>
    [Serializable]
    public struct Surface
    {
        /// <summary>Peak friction coefficient.</summary>
        public float Grip;
        /// <summary>Share of the peak grip left when the tyre is fully sliding (0..1).</summary>
        public float SlideRatio;
        /// <summary>Rolling resistance coefficient before any sinking.</summary>
        public float RollingResistance;
        /// <summary>How deep a normally loaded wheel sinks, in metres. 0 is hard ground.</summary>
        public float SinkDepth;

        public Surface(float grip, float slideRatio, float rollingResistance, float sinkDepth)
        {
            Grip = grip;
            SlideRatio = slideRatio;
            RollingResistance = rollingResistance;
            SinkDepth = sinkDepth;
        }

        // Grip and rolling resistance follow published tables; the README lists them. Soft ground adds the
        // resistance of the bank the wheel pushes, so its totals are higher than the third number here.
        public static Surface Asphalt => new Surface(0.85f, 0.88f, 0.008f, 0f);
        public static Surface WetAsphalt => new Surface(0.60f, 0.80f, 0.010f, 0f);
        public static Surface Gravel => new Surface(0.65f, 0.90f, 0.022f, 0f);
        public static Surface Earth => new Surface(0.68f, 0.95f, 0.045f, 0f);
        public static Surface WetEarth => new Surface(0.55f, 0.82f, 0.050f, 0.03f);
        public static Surface Grass => new Surface(0.50f, 0.80f, 0.055f, 0.03f);
        public static Surface Rock => new Surface(0.80f, 0.85f, 0.020f, 0f);
        public static Surface Sand => new Surface(0.55f, 0.90f, 0.090f, 0.13f);
        public static Surface Mud => new Surface(0.50f, 0.75f, 0.070f, 0.14f);
        public static Surface DeepMud => new Surface(0.42f, 0.70f, 0.100f, 0.30f);
        public static Surface Snow => new Surface(0.20f, 0.75f, 0.030f, 0.04f);
        public static Surface Ice => new Surface(0.10f, 0.70f, 0.010f, 0f);
    }
}
