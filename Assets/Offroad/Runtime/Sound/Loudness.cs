using UnityEngine;

namespace Offroad
{
    /// <summary>How loud the player wants what, as a factor on what the voices make. Full is what they made before there was a choice, to the bit.</summary>
    public static class Loudness
    {
        /// <summary>Low is 8 dB less, a little more than half as loud for the ear. By judgement.</summary>
        private static readonly float[] Steps = { 0f, 0.4f, 1f };

        // Part of each voice and not Unity's volume for everything: that one belongs to the whole application, and a voice that is off need not be worked out.
        private static float Whole => Steps[Options.Get(Option.SoundWhole)];
        /// <summary>Engine, gears, tyres, winch and trailer.</summary>
        public static float Truck => Whole * Steps[Options.Get(Option.SoundTruck)];
        /// <summary>Wind, forest and rain.</summary>
        public static float Around => Whole * Steps[Options.Get(Option.SoundAround)];
        public static float Buttons => Whole * Steps[Options.Get(Option.SoundButtons)];
    }
}
