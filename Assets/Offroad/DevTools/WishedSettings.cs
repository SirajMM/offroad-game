#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Offroad
{
    /// <summary>
    /// The settings a test run is started with, as text: "usual", or "NewTyres=2,Rain=1" by the names of <see cref="Option"/>. Anything else is a mistake
    /// and never half of a wish: a run measured with other settings than one thinks is worse than none.
    /// </summary>
    internal static class WishedSettings
    {
        public const string Usual = "usual";

        /// <returns>Null when the text cannot be read, and why.</returns>
        public static List<(Option Option, int Value)> Read(string text, out string why)
        {
            why = null;
            var list = new List<(Option, int)>();
            if (text == Usual) return list;
            foreach (string part in text.Split(','))
            {
                string[] sides = part.Split('=');
                if (sides.Length != 2 || !Enum.GetNames(typeof(Option)).Contains(sides[0])) why = $"'{part}' names no setting";
                else if (!int.TryParse(sides[1], NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value >= Options.Choices((Option)Enum.Parse(typeof(Option), sides[0]))) why = $"'{part}' is no choice of it";
                else if (list.Any(w => w.Item1.ToString() == sides[0])) why = $"'{sides[0]}' twice";
                else { list.Add(((Option)Enum.Parse(typeof(Option), sides[0]), value)); continue; }
                return null;
            }
            return list;
        }

        /// <summary>A share of the screen's resolution between a quarter and all of it; 0 when nothing was said, -1 when it is not one.</summary>
        public static float Resolution(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return float.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float scale) && scale >= 0.25f && scale <= 1f ? scale : -1f;
        }

        /// <summary>Whether the game stands as it was asked to. Some settings go off by themselves, such as the new forest after a start that did not live long.</summary>
        public static bool Kept(string text, out string now)
        {
            List<(Option Option, int Value)> list = Read(text, out string why);
            now = list == null ? why : list.Count == 0 ? Usual : string.Join(", ", list.Select(w => $"{w.Option} {Options.Get(w.Option)}"));
            return list != null && list.All(w => Options.Get(w.Option) == w.Value);
        }
    }
}
#endif
