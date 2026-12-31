using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Offroad
{
    /// <summary>What the thumbs hold, in groups that are moved as a whole.</summary>
    public enum ButtonGroup { Steering, Pedals, Switches, Winch }

    /// <summary>A place on the driving display that a group takes, or that stays as it is.</summary>
    public struct Taken { public int Group; public Rect Place; public const int Fixed = -1; }

    /// <summary>
    /// On trial: how far the player moved each group from its usual place, points towards the middle and upwards, so that it means the same for either hand. Kept beside the settings, phones and tablets
    /// apart. Whatever is stored, no arrangement may hide a button: <see cref="Fit"/>. docs/plans/movable-buttons.md.
    /// </summary>
    public static class MovedButtons
    {
        public const int Groups = 4;
        public const float Step = 8f, Edge = 4f; // points
        private const float Far = 2000f;

        private static string Key(bool tablet) => Options.Keys + (tablet ? "PlacesTablet" : "Places");

        /// <summary>What is stored; nothing where trials cannot be chosen.</summary>
        public static Vector2[] Stored(bool tablet) => NewInterface.CanChange ? Read(PlayerPrefs.GetString(Key(tablet), "")) : new Vector2[Groups];

        public static void Store(bool tablet, Vector2[] shifts)
        {
            if (Array.TrueForAll(shifts, s => s == Vector2.zero)) PlayerPrefs.DeleteKey(Key(tablet));
            else PlayerPrefs.SetString(Key(tablet), Write(shifts));
            PlayerPrefs.Save();
        }

        public static string Write(Vector2[] shifts)
        {
            string text = "1";
            foreach (Vector2 s in shifts) text += $";{Mathf.RoundToInt(s.x)},{Mathf.RoundToInt(s.y)}";
            return text;
        }

        /// <summary>Anything that is not whole and sensible gives the usual places.</summary>
        public static Vector2[] Read(string text)
        {
            var none = new Vector2[Groups];
            string[] parts = text.Split(';');
            if (parts.Length != Groups + 1 || parts[0] != "1") return none;
            var all = new Vector2[Groups];
            for (int i = 0; i < Groups; i++)
            {
                string[] two = parts[i + 1].Split(',');
                if (two.Length != 2 || !int.TryParse(two[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int x) || !int.TryParse(two[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int y) || Mathf.Abs((float)x) > Far || Mathf.Abs((float)y) > Far) return none;
                all[i] = new Vector2(x, y);
            }
            return all;
        }

        /// <summary>From "towards the middle and upwards" to points right and down, or back.</summary>
        public static Vector2 Turn(Vector2 shift, bool atRight) => new Vector2(atRight ? -shift.x : shift.x, -shift.y);

        /// <summary>Whether nothing lies outside the page or on anything it did not lie on before.</summary>
        /// <param name="moves">Points right and down, for each group.</param>
        public static bool Free(List<Taken> places, Vector2 page, Vector2[] moves)
        {
            for (int i = 0; i < places.Count; i++)
            {
                Taken a = places[i];
                if (a.Group == Taken.Fixed) continue;
                Vector2 move = moves[a.Group];
                Rect at = Moved(a.Place, move);
                if (move.x < 0f && at.xMin < Edge || move.y < 0f && at.yMin < Edge || move.x > 0f && at.xMax > page.x - Edge || move.y > 0f && at.yMax > page.y - Edge) return false;
                for (int k = 0; k < places.Count; k++)
                {
                    Taken b = places[k];
                    if (b.Group == a.Group || a.Place.Overlaps(b.Place)) continue;
                    if (at.Overlaps(b.Group == Taken.Fixed ? b.Place : Moved(b.Place, moves[b.Group]))) return false;
                }
            }
            return true;
        }

        /// <summary>The moves as far as they are possible here: with larger buttons, larger text or on a smaller screen all are made shorter together until nothing is hidden.</summary>
        public static Vector2[] Fit(List<Taken> places, Vector2 page, Vector2[] moves)
        {
            var now = new Vector2[Groups];
            for (int tenth = 10; tenth > 0; tenth--)
            {
                for (int i = 0; i < Groups; i++) now[i] = moves[i] * (tenth * 0.1f);
                if (Free(places, page, now)) return now;
            }
            return new Vector2[Groups];
        }

        private static Rect Moved(Rect r, Vector2 by) => new Rect(r.position + by, r.size);
    }
}
