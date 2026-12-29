using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Offroad.EditorTools
{
    /// <summary>The name and the icon under which the app stands on a phone. The pictures are drawn by tools/draw_icon.py.</summary>
    public static class AppIcon
    {
        public const string Name = "WILDGRADE";
        private const string Folder = "Assets/Offroad/Art/Icon/Icon-";

        /// <summary>Gives Android every kind of icon it knows. The caller puts the project settings back.</summary>
        public static void Use()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                // Adaptive: the launcher cuts its own shape out of two layers. Unity 6000.0 packs these two; the third, in one colour, is for versions that take it.
                string name = kind.ToString();
                string[] layers = name.StartsWith("Adaptive") ? new[] { "background", "foreground", "monochrome" } : new[] { name.StartsWith("Round") ? "round" : "square" };
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (PlatformIcon icon in icons) icon.SetTextures(layers.Take(icon.maxLayerCount).Select(Load).ToArray());
                PlayerSettings.SetPlatformIcons(android, kind, icons);
                Debug.Log($"ANDROIDBUILD icon {name}: {icons.Length} sizes, {Math.Min(layers.Length, icons.Length > 0 ? icons[0].maxLayerCount : 0)} layers");
            }
        }

        private static Texture2D Load(string layer) => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + layer + ".png")
            ?? throw new InvalidOperationException("There is no picture " + Folder + layer + ".png");
    }
}
