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
    }
}
