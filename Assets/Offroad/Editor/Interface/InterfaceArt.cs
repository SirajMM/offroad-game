using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Offroad.EditorTools
{
    /// <summary>
    /// Makes what the interface is drawn with: the sheet of shapes, the pedals, the steering wheel and the letters. Run it again after changing a drawing
    /// or a font; the results are in the repository, so nobody else has to.
    /// </summary>
    public static class InterfaceArt
    {
        private const string Folder = "Assets/Offroad/Interface", Result = Folder + "/Resources/Interface";
        // What the texts of the game can hold: Latin letters with their marks, and a few signs.
        private const string Signs = "–—‘’“”…€°×·•²³→←";

        [MenuItem("Offroad/Draw Interface")]
        public static void Draw()
        {
            Directory.CreateDirectory(Result);
            byte[] shapes = ShapeDrawing.Sheet();
            Save("Shapes", ShapeSheet.Width, ShapeSheet.Height, i => new Color32(255, 255, 255, shapes[i]));
            byte[] pedals = PedalDrawing.Sheet();
            Save("Pedals", PedalDrawing.Width, PedalDrawing.Height, i => new Color32(pedals[i * 4], pedals[i * 4 + 1], pedals[i * 4 + 2], pedals[i * 4 + 3]));
            byte[] wheel = WheelDrawing.Sheet();
            Save("SteeringWheel", WheelDrawing.Size, WheelDrawing.Size, i => new Color32(wheel[i * 4], wheel[i * 4 + 1], wheel[i * 4 + 2], wheel[i * 4 + 3]));
            AssetDatabase.Refresh();
            Import("SteeringWheel", false);
            Import("Shapes", true);
            Import("Pedals", false);
            Settings(null); // without it no letters can be made
            TMP_FontAsset heading = Letters("Oswald-Bold", "Heading", 1024, 1024), text = Letters("LiberationSans", "Text", 1024, 1024);
            Settings(text);
            AssetDatabase.SaveAssets();
            Debug.Log($"INTERFACEART {heading.characterTable.Count} and {text.characterTable.Count} letters");
        }

        /// <summary>For the command line.</summary>
        public static void DrawAndLeave()
        {
            Draw();
            EditorApplication.Exit(0);
        }

        private static void Save(string name, int width, int height, System.Func<int, Color32> from)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++) // the drawing begins at the top, Unity at the bottom
                for (int x = 0; x < width; x++) pixels[(height - 1 - y) * width + x] = from(y * width + x);
            picture.SetPixels32(pixels);
            File.WriteAllBytes($"{Result}/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        private static void Import(string name, bool onlyCovered)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{Result}/{name}.png");
            importer.textureType = onlyCovered ? TextureImporterType.SingleChannel : TextureImporterType.Default;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Alpha;
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = !onlyCovered;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true; // icons are shown smaller than they are drawn
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed; // thin lines; one byte for each pixel
            importer.SaveAndReimport();
        }

        /// <summary>A font asset with all its letters drawn, so that nothing is drawn while playing and the font file stays out of the app.</summary>
        private static TMP_FontAsset Letters(string file, string name, int width, int height)
        {
            string path = $"{Result}/{name}.asset";
            var source = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/Fonts/{file}.ttf");
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 54, 7, GlyphRenderMode.SDFAA, width, height, AtlasPopulationMode.Dynamic, false);
            var letters = new System.Text.StringBuilder(Signs);
            for (char c = ' '; c <= 'ſ'; c++) if (c < 0x7F || c >= 0xA0) letters.Append(c);
            if (!font.TryAddCharacters(letters.ToString(), out string missing)) Debug.Log($"INTERFACEART {file} has no {missing.Length} of {letters.Length} signs: {missing}");
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = name;
            font.atlasTexture.name = name + " atlas";
            font.material.name = name + " material";

            var before = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (before != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>TextMesh Pro looks for this file by its name; without it the editor asks to import Unity's examples.</summary>
        private static void Settings(TMP_FontAsset font)
        {
            const string path = Folder + "/Resources/TMP Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(path);
            if (settings == null) AssetDatabase.CreateAsset(settings = ScriptableObject.CreateInstance<TMP_Settings>(), path);
            var values = new SerializedObject(settings);
            values.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            values.FindProperty("m_defaultFontSize").floatValue = 16f;
            values.FindProperty("m_warningsDisabled").boolValue = false;
            values.FindProperty("m_EnableRaycastTarget").boolValue = false;
            values.FindProperty("m_enableEmojiSupport").boolValue = false;
            SerializedProperty version = values.FindProperty("assetVersion");
            if (version != null) version.stringValue = "2";
            values.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
