using System.Globalization;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Money, lengths, weights and times as the player reads them, written the same way on every page and whatever the language of the
    /// device. What changes while driving is written without garbage from the same texts.
    /// </summary>
    public static class Say
    {
        private const float Fragile = 1.5f, Heavy = 4000f; // Fragility; kg. By judgement

        public static string With(string text, params object[] values) => string.Format(CultureInfo.InvariantCulture, text, values);

        public static string Money(int dollars) => With(dollars < 0 ? Texts.LessMoney : Texts.Money, Mathf.Abs(dollars));
        public static string Metres(float metres) => With(Texts.Metres, Mathf.RoundToInt(metres));
        public static string Centimetres(float metres) => With(Texts.SomeCentimetres, Mathf.RoundToInt(metres * 100f));
        public static string Tonnes(float kilograms) => With(Texts.Tonnes, kilograms / 1000f);
        /// <summary>A value of the truck's description in the unit the garage shows it in.</summary>
        public static string Figure(TruckFigure figure, float value) => With(Texts.FigureUnits[(int)figure], figure == TruckFigure.WinchPull || figure == TruckFigure.WinchHold ? value / 1000f : value);
        /// <summary>Of something that breaks: 99.9 % is not whole yet.</summary>
        public static string Whole(float share) => With(Texts.Percent, Mathf.FloorToInt(share * 100f + 0.01f));
        public static string Percent(float share) => With(Texts.Percent, Mathf.RoundToInt(share * 100f));

        public static string Time(float seconds)
        {
            int whole = Mathf.Max(0, (int)seconds);
            return With(Texts.Time, whole / 60, whole % 60);
        }

        /// <summary>What a driver has to know about a cargo beside its weight, or nothing.</summary>
        public static string Care(Cargo cargo) => cargo.Fragility > Fragile ? Texts.Fragile : cargo.Mass > Heavy ? Texts.Heavy : "";
        public static string Load(Cargo cargo) => cargo.Name + ", " + Tonnes(cargo.Mass) + Care(cargo);
    }
}
