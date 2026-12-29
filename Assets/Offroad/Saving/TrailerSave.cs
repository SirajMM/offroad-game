using System;

namespace Offroad.Saving
{
    /// <summary>
    /// The trailer of an earlier session, in a file of its own beside the progress while it is on trial. A coupled one is kept as it
    /// stands to its truck, not to the land: the two files are not written in the same moment, and it has to hang on the hook in any case.
    /// </summary>
    [Serializable]
    public class TrailerSave
    {
        public const int Newest = 1;

        public int Version = Newest;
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
        public static SaveState Judge(TrailerSave data)
        {
            if (data == null || data.Version < 1) return SaveState.Damaged;
            if (data.Version > Newest) return SaveState.Newer;
            float length = MathF.Sqrt(data.TurnX * data.TurnX + data.TurnY * data.TurnY + data.TurnZ * data.TurnZ + data.TurnW * data.TurnW);
            if (!(Real(data.X) && Real(data.Y) && Real(data.Z) && length > 0.9f && length < 1.1f)) return SaveState.Damaged;
            if (!Real(data.Load) || data.Load < 0f) data.Load = 0f;
            if (!(Real(data.PullX) && Real(data.PullY) && Real(data.PullZ))) data.PullX = data.PullY = data.PullZ = 0f;
            data.Sink = Clean(data.Sink, 0f, 2f);
            data.Stretch = Clean(data.Stretch, -1f, 1f);
            return SaveState.Good;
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
