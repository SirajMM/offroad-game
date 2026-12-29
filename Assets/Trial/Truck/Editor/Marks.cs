using System;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>Plain signs made of straight strokes, for dials and for the size on a tyre. A type face of our own: no font is used.</summary>
    public static class Marks
    {
        // Strokes: 0 top, 1 upper right, 2 lower right, 3 bottom, 4 lower left, 5 upper left, 6 middle, 7 slanting up to the right, 8 leg of the R.
        private static string Strokes(char c)
        {
            switch (c)
            {
                case '0': return "012345";
                case '1': return "12";
                case '2': return "01643";
                case '3': return "01623";
                case '4': return "5612";
                case '5': return "05623";
                case '6': return "056234";
                case '7': return "012";
                case '8': return "0123456";
                case '9': return "012356";
                case '/': return "7";
                case 'R': return "054618";
                case 'E': return "05643";
                case 'F': return "0564";
                case 'C': return "0543";
                case 'H': return "54612";
                case 'N': return "54812";
                case 'L': return "543";
                case 'P': return "05461";
            }
            return "";
        }

        /// <summary>Words, in the strokes the display in the cab uses. Drawn like Text.</summary>
        public static void Word(Sculpt s, Vector3 at, string text, float size, bool mirrored = false)
        {
            float step = size * 1.70f, t = size * 0.13f, way = mirrored ? -1f : 1f;
            for (int i = 0; i < text.Length; i++)
            {
                string strokes = Trial.Strokes.Of(text[i]);
                float x = (i - (text.Length - 1) * 0.5f) * step;
                for (int k = 0; k + 3 < strokes.Length; k += 4)
                {
                    var a = new Vector2(x + (strokes[k] - '2') * size * 0.29f, (strokes[k + 1] - '3') * size / 3f);
                    var b = new Vector2(x + (strokes[k + 2] - '2') * size * 0.29f, (strokes[k + 3] - '3') * size / 3f);
                    Vector2 d = (b - a).Unit() * t, n = new Vector2(-d.y, d.x);
                    a -= d;
                    b += d;
                    Vector3 P(Vector2 p) => new Vector3(at.x + p.x * way, at.y + p.y, 0f);
                    s.Place(0f, 0f, at.z).Plate(Line.Of(2, true, P(a - n), P(b - n), P(b + n), P(a + n)), 0.0004f, 0f, null, null, null, false, false);
                }
            }
        }

        /// <summary>Writes along x, upright along y, in the frame and the bend that are set. Two triangles for each stroke.</summary>
        /// <param name="size">Half the height of a sign.</param>
        /// <param name="mirrored">For a panel that is turned round to face the driver, so that its x runs to the left.</param>
        public static void Text(Sculpt s, Vector3 at, string text, float size, bool mirrored = false)
        {
            float w = size * 0.55f, step = size * 1.55f, t = size * 0.24f, way = mirrored ? -1f : 1f;
            for (int i = 0; i < text.Length; i++)
            {
                float x = (i - (text.Length - 1) * 0.5f) * step;
                foreach (char c in Strokes(text[i]))
                {
                    int k = c - '0';
                    Vector2 a, b;
                    switch (k)
                    {
                        case 0: a = new Vector2(-w, size); b = new Vector2(w, size); break;
                        case 1: a = new Vector2(w, size); b = new Vector2(w, 0f); break;
                        case 2: a = new Vector2(w, 0f); b = new Vector2(w, -size); break;
                        case 3: a = new Vector2(-w, -size); b = new Vector2(w, -size); break;
                        case 4: a = new Vector2(-w, 0f); b = new Vector2(-w, -size); break;
                        case 5: a = new Vector2(-w, size); b = new Vector2(-w, 0f); break;
                        case 6: a = new Vector2(-w, 0f); b = new Vector2(w, 0f); break;
                        case 7: a = new Vector2(-w, -size); b = new Vector2(w, size); break;
                        default: a = new Vector2(text[i] == 'N' ? -w : 0f, text[i] == 'N' ? size : 0f); b = new Vector2(w, -size); break;
                    }
                    Vector2 d = (b - a).Unit() * (t * 0.5f), n = new Vector2(-d.y, d.x);
                    if (k == 0 || k == 3 || k == 6) { a -= d; b += d; } // fills the corners
                    Vector3 P(Vector2 p) => new Vector3(at.x + (x + p.x) * way, at.y + p.y, 0f);
                    s.Place(0f, 0f, 0f);
                    float z = at.z;
                    Func<Vector3, Vector3> bend = s.Bend;
                    s.Bend = p => { p.z += z; return bend == null ? p : bend(p); };
                    s.Plate(Line.Of(2, true, P(a - n), P(b - n), P(b + n), P(a + n)), 0.0004f, 0f, null, null, null, false, false);
                    s.Bend = bend;
                }
            }
        }
    }
}
