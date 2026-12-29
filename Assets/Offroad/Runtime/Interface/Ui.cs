using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Makes the pieces pages are put together from. Everything is placed from the top left of what it lies on, in points.</summary>
    public static class Ui
    {
        /// <summary>An empty piece that covers what it lies on.</summary>
        public static RectTransform Child(string name, Transform parent)
        {
            var t = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            t.SetParent(parent, false);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
            return t;
        }

        /// <summary>A piece with a canvas of its own: when it changes, the rest is not put together again.</summary>
        public static RectTransform Apart(string name, Transform parent)
        {
            RectTransform t = Child(name, parent);
            t.gameObject.AddComponent<Canvas>().additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            return t;
        }

        public static void At(RectTransform t, float x, float y, float width, float height)
        {
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0f, 1f);
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(width, height);
        }

        public static void At(Graphic g, float x, float y, float width, float height) => At(g.rectTransform, x, y, width, height);

        /// <summary>The same with the middle of the piece at a place, for what turns or grows.</summary>
        public static void Middle(RectTransform t, float x, float y, float width, float height)
        {
            t.anchorMin = t.anchorMax = new Vector2(0f, 1f);
            t.pivot = new Vector2(0.5f, 0.5f);
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(width, height);
        }

        public static Image Draw(Transform parent, Shape shape, Color color, string name = null)
        {
            var image = Child(name ?? shape.ToString(), parent).gameObject.AddComponent<Image>();
            image.sprite = Look.Of(shape);
            image.color = color;
            image.raycastTarget = false;
            bool stretches = ShapeSheet.Cells[(int)shape].Border > 0;
            image.type = stretches ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !stretches && shape != Shape.Fill;
            return image;
        }

        /// <summary>Gives the ends of a disc or ring this radius, so that a wide one becomes a capsule and not an egg.</summary>
        public static void Round(Image image, float radius)
        {
            // Pixels of the sheet at one side, at its density, are this many points wide.
            image.pixelsPerUnitMultiplier = image.sprite.border.x / ShapeSheet.Density / Mathf.Max(1f, radius);
        }

        /// <summary>A dark plate with a thin light edge.</summary>
        public static Image Plate(Transform parent, Color color, string name)
        {
            Image plate = Draw(parent, Shape.Panel, color, name);
            Draw(plate.transform, Shape.Edge, Look.Border);
            return plate;
        }

        public static TMP_Text Write(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var t = Child("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Look.Letters;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.richText = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.text = text;
            return t;
        }

        /// <summary>Titles, words on buttons and figures: capitals with room between them.</summary>
        public static TMP_Text Head(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.CaplineLeft)
        {
            TMP_Text t = Write(parent, text, size, color, align);
            t.font = Look.Heading;
            t.characterSpacing = Look.Spaced;
            return t;
        }

        /// <summary>For names that come from the game: smaller letters when it is long, and dots when even that is not enough.</summary>
        public static TMP_Text Fitting(TMP_Text t)
        {
            t.enableAutoSizing = true;
            t.fontSizeMin = 9f;
            t.fontSizeMax = t.fontSize;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        /// <summary>
        /// For text that changes while driving. TextMesh Pro asks for new memory whenever a text gets longer than it ever was, so it is
        /// made as long as it can become once, while the page is built.
        /// </summary>
        public static TMP_Text Reserve(TMP_Text t, string longest)
        {
            string now = t.text;
            t.text = longest;
            t.ForceMeshUpdate(true);
            t.text = now;
            return t;
        }

        /// <summary>Another size of the letters, whichever way they fit in.</summary>
        public static void Size(TMP_Text t, float size)
        {
            if (t.enableAutoSizing) { t.fontSizeMax = size; t.fontSizeMin = size * 0.62f; }
            else t.fontSize = size;
        }
    }
}
