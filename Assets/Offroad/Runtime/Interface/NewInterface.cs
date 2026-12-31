using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Which interface the game has: the new one, or the one of the prototype. There is one switch for releases, below. In the editor
    /// and in development builds the player can change it while playing, and it is remembered.
    /// </summary>
    public static class NewInterface
    {
        /// <summary>The switch for releases. It stays off until the owner has accepted the new interface.</summary>
        public const bool InReleases = false;

        private const string Key = "Interface.New";
        private static bool? _on;

        /// <summary>For a test: this session behaves like a release, also in the editor.</summary>
        public static bool LikeRelease;

        public static bool CanChange => !LikeRelease && (Application.isEditor || Debug.isDebugBuild);

        public static bool On
        {
            get
            {
                _on ??= CanChange ? PlayerPrefs.GetInt(Key, 1) != 0 : InReleases;
                return _on.Value;
            }
        }

        /// <summary>The game begins with its loading page and main menu. Without it the player is in the truck at once, as in the prototype.</summary>
        public static bool OpensItself = true;

        /// <param name="remember">Also for the next start.</param>
        public static void Use(bool on, bool remember)
        {
            _on = on;
            if (remember) PlayerPrefs.SetInt(Key, on ? 1 : 0);
        }
    }
}
