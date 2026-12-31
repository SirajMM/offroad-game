using System;
using System.Globalization;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace Offroad
{
    /// <summary>
    /// What Android says about the heat of the phone, for <see cref="PhoneQuality"/> and for the lines of the self-driving test. Headroom is 1 where strong throttling begins. Android answers
    /// "not a number" to those who ask too often and advises once in 10 s, so the two questions, now and in 10 s, are asked by turns, and never at once.
    /// https://developer.android.com/games/optimize/adpf/thermal
    /// Built without a phone: not tried on one.
    /// </summary>
    public class HeatWatch
    {
        public const double Gap = 10.5;

        private readonly Func<int, float> _headroom;
        private readonly Func<int> _status;
        private readonly double _gap;
        private double _next = double.MinValue;
        private bool _ahead;

        /// <summary>Not a number until there was an answer, and after an answer that was none.</summary>
        public float Now { get; private set; } = float.NaN;
        public float Soon { get; private set; } = float.NaN;
        /// <summary>0 none to 6; -1 when nobody knows.</summary>
        public int Status { get; private set; } = -1;

        /// <param name="headroom">Asks for the headroom in so many seconds.</param>
        /// <param name="gap">Another time between two questions, for a test with a phone that is none.</param>
        public HeatWatch(Func<int, float> headroom, Func<int> status, double gap = Gap)
        {
            _gap = gap;
            _headroom = headroom;
            _status = status;
        }

        public void Look(double now)
        {
            if (now < _next) return;
            _next = now + _gap;
            if (_ahead) Soon = _headroom(10); else Now = _headroom(0);
            _ahead = !_ahead;
            Status = _status();
        }

        public string Text(int worst) => $"heat: status {(worst < 0 ? "not known" : worst.ToString(CultureInfo.InvariantCulture))}, headroom {Say(Now)} now, {Say(Soon)} in 10 s";

        private static string Say(float value) => float.IsNaN(value) ? "no answer" : value.ToString("0.00", CultureInfo.InvariantCulture);

        private static HeatWatch _phone;

        /// <summary>The one of this phone. Everybody shares it, or two would ask too often. Elsewhere nobody answers.</summary>
        public static HeatWatch Phone => _phone ??= Make();

        private static HeatWatch Make()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int level = version.GetStatic<int>("SDK_INT");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            AndroidJavaObject power = activity.Call<AndroidJavaObject>("getSystemService", "power");
            return new HeatWatch(ahead => level >= 30 ? power.Call<float>("getThermalHeadroom", ahead) : float.NaN, () => level >= 29 ? power.Call<int>("getCurrentThermalStatus") : -1);
#else
            return new HeatWatch(_ => float.NaN, () => -1);
#endif
        }
    }
}
