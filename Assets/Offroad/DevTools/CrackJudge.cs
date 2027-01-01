#if UNITY_EDITOR || DEVELOPMENT_BUILD || !UNITY_5_3_OR_NEWER
using System;

namespace Offroad
{
    /// <summary>
    /// Whether switching something there and back cracks, told from the largest step to the sound card in windows of the same length: right after a switch, and while it then stays. An idling engine makes steps that differ by
    /// half by themselves, so single windows say nothing. Each direction is judged by itself and the worse one counts, by its middle window and by its second largest, each against the same of the louder state that stays.
    /// docs/results/2027-01-01-computer-echo-check.md.
    /// </summary>
    internal sealed class CrackJudge
    {
        private const int Times = 7;
        public const int Windows = 4 * Times;
        private const int Middle = Times / 2, Second = Times - 2;
        private readonly float[][] _seen = { new float[Times], new float[Times], new float[Times], new float[Times] }; // switched there, stays there, switched back, stays back

        /// <param name="window">0 to <see cref="Windows"/> - 1, in the order they came: every second one begins with a switch, the first too.</param>
        public void Add(int window, float largest) => _seen[window % 4][window / 4] = largest;

        private float Of(int kind, int place)
        {
            var sorted = (float[])_seen[kind].Clone();
            Array.Sort(sorted);
            return sorted[place];
        }

        private (float Switched, float Stays) At(int place) => (MathF.Max(Of(0, place), Of(2, place)), MathF.Max(Of(1, place), Of(3, place)));

        /// <summary>So many times the step while nothing is switched is a crack. One at four of seven switches in one direction shows in the middle, a hard one at two of seven in the second largest; a single one does not show.</summary>
        public bool Cracks(float times)
        {
            (float middle, float usual) = At(Middle);
            (float second, float often) = At(Second);
            return !(middle < usual * times && second < often * times); // also when it is not a number
        }

        public override string ToString()
        {
            (float middle, float usual) = At(Middle);
            (float second, float often) = At(Second);
            return $"largest step to the sound card, middle of {Times} changes in the worse direction {middle:0.0000}, {usual:0.0000} while it stays; second largest {second:0.0000} and {often:0.0000}; there {Of(0, Middle):0.0000}, back {Of(2, Middle):0.0000}";
        }
    }
}
#endif
