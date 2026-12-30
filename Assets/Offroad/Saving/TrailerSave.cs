using System;

namespace Offroad.Saving
{
    /// <summary>
    /// The trailer. A coupled one is kept as it stands to its truck, not to the land, so that it hangs on the hook wherever the truck is put.
    /// </summary>
    [Serializable]
    public class TrailerSave
    {
        /// <summary>False in every file from before there was a trailer.</summary>
        public bool Placed;
        public bool Coupled;
        /// <summary>Place and turn: in the axes of the truck while it is coupled, otherwise on the land.</summary>
        public float X, Y, Z, TurnX, TurnY, TurnZ, TurnW = 1f;
        /// <summary>kg.</summary>
        public float Load;
        public float[] Sink = Array.Empty<float>();
        /// <summary>Three values for each wheel, m.</summary>
        public float[] Stretch = Array.Empty<float>();
        /// <summary>What it does to the hook of the truck, N, in the axes of the truck.</summary>
        public float PullX, PullY, PullZ;

        /// <summary>Whether it can be used. What is out of its limits but does not matter much is put right.</summary>
        public static bool Usable(TrailerSave data)
        {
            if (data == null || !data.Placed) return false;
            float length = MathF.Sqrt(data.TurnX * data.TurnX + data.TurnY * data.TurnY + data.TurnZ * data.TurnZ + data.TurnW * data.TurnW);
            if (!(Real(data.X) && Real(data.Y) && Real(data.Z) && length > 0.9f && length < 1.1f)) return false;
            if (!Real(data.Load) || data.Load < 0f) data.Load = 0f;
            if (!(Real(data.PullX) && Real(data.PullY) && Real(data.PullZ))) data.PullX = data.PullY = data.PullZ = 0f;
            data.Sink = Clean(data.Sink, 0f, 2f);
            data.Stretch = Clean(data.Stretch, -1f, 1f);
            return true;
        }

        private static float[] Clean(float[] values, float least, float most)
        {
            if (values == null) return Array.Empty<float>();
            foreach (float v in values) if (!(v >= least && v <= most)) return Array.Empty<float>(); // also when it is not a number
            return values;
        }

        private static bool Real(float v) => MathF.Abs(v) < 1e6f; // false for what is not a number
    }
}
