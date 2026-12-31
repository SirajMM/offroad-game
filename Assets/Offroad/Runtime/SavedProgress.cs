namespace Offroad
{
    /// <summary>Whether progress is read and kept, and where. Self-driving tests switch it off or point it somewhere else.</summary>
    public static class SavedProgress
    {
        public static bool On = true;
        /// <summary>Null for the app's own folder.</summary>
        public static string Folder;
        /// <summary>What the names of the values from before there was a file begin with, in PlayerPrefs.</summary>
        public static string OldKeys = "Offroad.";

        /// <summary>The name of a file for one land. The usual one keeps the names it always had; another has files of its own beside them.</summary>
        public static string File(string name, Core.Land land) => File(name, land.Id);
        public static string File(string name, string map) => map == Core.Land.Usual ? name : $"{name}-{map}";
    }
}
