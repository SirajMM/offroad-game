using System;

namespace Offroad.Core
{
    /// <summary>What stands around the truck and throws its sound back. All 0: open country, nothing comes back.</summary>
    public struct Surroundings
    {
        /// <summary>How far the nearest wall on two opposite sides is, m, and how well it answers, 0 to 1.</summary>
        public float Near, NearAnswers, Far, FarAnswers;
        /// <summary>How much forest there is, 0 to 1. It answers from everywhere, dull and never clearly.</summary>
        public float Forest;

        public bool Any => NearAnswers > 0f || FarAnswers > 0f || Forest > 0f;

        /// <summary>As it is heard through the walls of the cab: the truck itself is loud there, what comes back from outside is not.</summary>
        public Surroundings From(bool inside)
        {
            Surroundings s = this;
            if (inside) { s.NearAnswers *= 0.4f; s.FarAnswers *= 0.4f; s.Forest *= 0.4f; }
            return s;
        }

        internal Surroundings Checked()
        {
            Surroundings s = this;
            Keep(ref s.Near, ref s.NearAnswers);
            Keep(ref s.Far, ref s.FarAnswers);
            s.Forest = Forest > 0f ? MathF.Min(1f, Forest) : 0f;
            return s;
        }

        private static void Keep(ref float away, ref float answers)
        {
            bool good = away > 0f && away < 1000f && answers > 0f;
            answers = good ? MathF.Min(1f, answers) : 0f;
            away = good ? away : 0f;
        }
    }

    /// <summary>
    /// Finds the walls round the truck in the shape of the land: a look in one of eight directions at a time, so that it costs a few heights every tenth of a second. Boulders and houses are not in the
    /// land and give no echo. It reads and changes nothing.
    /// </summary>
    public class PlaceEar
    {
        public const int Directions = 8;
        public const float Farthest = 45f; // m; an echo from there comes 0.26 s later and is weak
        private const float Ear = 1.5f, Lowest = 2.5f, Steep = 0.8f, Sheer = 1.8f; // m over the ground; m a wall is higher than that; slopes from where it answers and answers fully; judgement
        private static readonly float[] Steps = { 4f, 6f, 9f, 13f, 18f, 25f, 34f, Farthest };
        private readonly Land _land;
        private readonly float[] _away = new float[Directions], _answers = new float[Directions];
        private int _next;

        public PlaceEar(Land land) => _land = land;

        /// <summary>Looks in the next direction from here.</summary>
        public void Look(float x, float z)
        {
            int i = _next;
            _next = (_next + 1) % Directions;
            float angle = i * (2f * MathF.PI / Directions), dx = MathF.Sin(angle), dz = MathF.Cos(angle);
            float here = _land.Height(x, z), from = here, at = 0f;
            _away[i] = _answers[i] = 0f;
            foreach (float d in Steps)
            {
                float height = _land.Height(x + dx * d, z + dz * d), slope = (height - from) / (d - at), over = height - here - Ear;
                if (over > Lowest && slope > Steep)
                {
                    // Snow swallows sound.
                    float bare = 1f - 0.85f * Land.Snow(x + dx * d, height, z + dz * d);
                    _away[i] = 0.5f * (d + at);
                    _answers[i] = bare * Mathx.Clamp01((slope - Steep) / (Sheer - Steep) * 0.7f + 0.3f) * Mathx.Clamp01(over / 6f);
                    return;
                }
                (from, at) = (height, d);
            }
        }

        /// <param name="forest">From whoever knows the trees.</param>
        public Surroundings Now(float forest)
        {
            var s = new Surroundings { Forest = forest };
            int best = -1;
            for (int i = 0; i < Directions; i++) if (_answers[i] > 0f && (best < 0 || Loud(i) > Loud(best))) best = i;
            if (best < 0) return s;
            (s.Near, s.NearAnswers) = (_away[best], _answers[best]);
            int other = -1; // between two walls it goes to and fro
            for (int k = Directions / 2 - 1; k <= Directions / 2 + 1; k++)
            {
                int i = (best + k) % Directions;
                if (_answers[i] > 0f && (other < 0 || Loud(i) > Loud(other))) other = i;
            }
            if (other >= 0) (s.Far, s.FarAnswers) = (_away[other], _answers[other]);
            return s;
        }

        private float Loud(int i) => _answers[i] / (4.5f + _away[i]);
    }
}
