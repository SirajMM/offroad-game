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
    }
}
