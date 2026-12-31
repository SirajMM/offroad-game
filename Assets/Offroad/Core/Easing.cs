namespace Offroad.Core
{
    /// <summary>
    /// How far the picture should ease off so that a phone does not get hot: down at once, up again one step after a cool minute. Knows only what the phone says about its heat; what a step means for the
    /// picture is not its business. The values are those at which Android speaks of light, moderate and severe throttling: https://developer.android.com/games/optimize/adpf/thermal
    /// When to go up again is judgement, until it is measured on a phone.
    /// </summary>
    public class Easing
    {
        public const float Cool = 0.75f, Warm = 0.85f, Hot = 0.95f, Severe = 1f;
        public const float CoolFor = 60f; // s
        public const int Most = 3;

        private bool _answers;
        private float _coolSince = float.NaN;

        /// <summary>0: nothing, to <see cref="Most"/>.</summary>
        public int Step { get; private set; }

        /// <param name="now">s, on a clock that only goes forwards</param>
        /// <param name="headroom">1 is where severe throttling begins. Not a number when the phone does not say. A phone that begins with 0 does not know it either.</param>
        /// <param name="status">0 none, 2 moderate, 3 severe and above; -1 when nobody knows. Some phones say 0 whatever happens.</param>
        /// <returns>Whether the step is another one now.</returns>
        public bool Look(float now, float headroom, int status)
        {
            _answers |= headroom > 0f;
            bool known = _answers && headroom >= 0f;
            int wanted = !known || headroom < Warm ? 0 : headroom < Hot ? 1 : headroom < Severe ? 2 : 3;
            if (status == 2 && wanted < 2) wanted = 2;
            if (status >= 3) wanted = 3;
            if (wanted > Step)
            {
                Step = wanted;
                _coolSince = float.NaN;
                return true;
            }
            // Between cool and warm it stays, so that it does not go to and fro.
            bool cool = known ? headroom < Cool && status < 2 : status < 1;
            if (Step == 0 || !cool)
            {
                _coolSince = float.NaN;
                return false;
            }
            if (float.IsNaN(_coolSince)) _coolSince = now;
            if (now - _coolSince < CoolFor) return false;
            _coolSince = now;
            Step--;
            return true;
        }
    }
}
