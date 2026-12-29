using UnityEngine;

namespace Offroad
{
    /// <summary>Shared look of the panels.</summary>
    public static class GuiStyles
    {
        public static GUIStyle Panel, Title, Text, Small, Line, Button, Big, Chosen, BigChosen, Wide, WideWrap, Track, Thumb;
        private static Texture2D _white;

        public static void Prepare()
        {
            if (Panel != null && Panel.normal.background != null) return;
            _white = Plain(Color.white);
            Panel = new GUIStyle { normal = { background = Plain(new Color(0.07f, 0.08f, 0.09f, 0.90f)) } };
            Text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false, normal = { textColor = new Color(0.92f, 0.92f, 0.90f) } };
            Small = new GUIStyle(Text) { fontSize = 14, wordWrap = true, normal = { textColor = new Color(0.75f, 0.76f, 0.75f) } };
            Line = new GUIStyle(Small) { wordWrap = false };
            Title = new GUIStyle(Text) { fontSize = 20, fontStyle = FontStyle.Bold };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
            Big = new GUIStyle(Button) { fontSize = 20, fontStyle = FontStyle.Bold };
            Chosen = new GUIStyle(Button) { fontStyle = FontStyle.Bold, normal = { background = Plain(new Color(0.85f, 0.45f, 0.10f)), textColor = Color.white } };
            Chosen.hover = Chosen.active = Chosen.normal;
            BigChosen = new GUIStyle(Chosen) { fontSize = 20 };
            Wide = new GUIStyle(Line) { fontSize = 18 };
            WideWrap = new GUIStyle(Wide) { wordWrap = true };
            Track = new GUIStyle { fixedHeight = 8f, margin = new RectOffset(0, 0, 7, 7), normal = { background = Plain(new Color(1f, 1f, 1f, 0.25f)) } };
            Thumb = new GUIStyle { fixedWidth = 18f, fixedHeight = 22f, contentOffset = Vector2.zero, overflow = new RectOffset(0, 0, 7, -7), normal = { background = Plain(new Color(0.95f, 0.55f, 0.15f)) } };
        }

        public static void Fill(Rect at, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(at, _white);
            GUI.color = before;
        }

        private static Texture2D Plain(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
