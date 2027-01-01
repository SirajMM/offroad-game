using System;

namespace Offroad.Core
{
    /// <summary>
    /// Gets three things that depend on each other to nothing at once, when for each of them a rough step is known that would do it alone. Going by those steps only, each try leaves the same share over
    /// and the last millimetres take most of the tries. This looks at what its last steps did to all three and leaves out what they already tell (Anderson's way, a secant in three directions).
    /// It makes no garbage, and where it ends is up to who asks: it only says where to try next.
    /// </summary>
    public class Closing
    {
        private const int Most = 3;
        private const double Same = 1e-3; // a step that did nearly what the ones before it did says nothing new, as a share of its length

        private readonly double[,] _went = new double[Most, 3], _did = new double[Most, 3], _u = new double[Most, 3], _way = new double[Most, 3];
        private readonly double[] _last = new double[3], _left = new double[3], _step = new double[3];
        private int _count, _next;
        private bool _begun;

        /// <summary>What it learned no longer holds: it goes on from the rough steps.</summary>
        public void Forget()
        {
            _count = _next = 0;
            _begun = false;
        }

        /// <param name="rough">The step that would take each of the three to nothing if it were alone; all in the same unit.</param>
        /// <param name="share">How much of a rough step is taken where nothing is known yet.</param>
        /// <returns>The step to take. Say with <see cref="Went"/> which one was taken.</returns>
        public (float, float, float) Next((float A, float B, float C) rough, float share)
        {
            double[] now = _left;
            (now[0], now[1], now[2]) = (rough.A, rough.B, rough.C);
            if (_begun)
            {
                for (int k = 0; k < 3; k++) (_went[_next, k], _did[_next, k]) = (_step[k], now[k] - _last[k]);
                _next = (_next + 1) % Most;
                _count = Math.Min(Most, _count + 1);
            }
            for (int k = 0; k < 3; k++) (_last[k], _step[k]) = (now[k], 0.0);
            // From the newest step back: what it changed, without what the newer ones changed already, and how far one would go for that.
            int used = 0;
            for (int n = 1; n <= _count; n++)
            {
                int i = (_next - n + Most) % Most;
                double whole = 0.0, rest = 0.0;
                for (int k = 0; k < 3; k++) (_u[used, k], _way[used, k]) = (_did[i, k], _went[i, k]);
                for (int k = 0; k < 3; k++) whole += _u[used, k] * _u[used, k];
                for (int j = 0; j < used; j++)
                {
                    double along = 0.0;
                    for (int k = 0; k < 3; k++) along += _u[used, k] * _u[j, k];
                    for (int k = 0; k < 3; k++) { _u[used, k] -= along * _u[j, k]; _way[used, k] -= along * _way[j, k]; }
                }
                for (int k = 0; k < 3; k++) rest += _u[used, k] * _u[used, k];
                if (!(rest > Same * Same * whole)) continue;
                double size = 1.0 / Math.Sqrt(rest), still = 0.0;
                for (int k = 0; k < 3; k++) { _u[used, k] *= size; _way[used, k] *= size; still += _u[used, k] * now[k]; }
                for (int k = 0; k < 3; k++) { now[k] -= still * _u[used, k]; _step[k] -= still * _way[used, k]; }
                used++;
            }
            for (int k = 0; k < 3; k++) _step[k] += share * now[k];
            return ((float)_step[0], (float)_step[1], (float)_step[2]);
        }

        /// <summary>The step that was really taken, such as a shorter one.</summary>
        public void Went((float A, float B, float C) step)
        {
            (_step[0], _step[1], _step[2]) = (step.A, step.B, step.C);
            _begun = true;
        }
    }
}
