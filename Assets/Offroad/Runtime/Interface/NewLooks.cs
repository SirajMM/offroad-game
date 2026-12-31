namespace Offroad
{
    /// <summary>
    /// All looks and sounds on trial that belong to the first whole delivery, by one line in the settings of development builds. Only what is seen and heard: tyres, axles, ruts, sinking, cargo and trailer
    /// on trial change how the truck drives and are never in this list. Time of day and rain stay as they were chosen.
    /// </summary>
    public static class NewLooks
    {
        public static readonly Option[] All = { Option.NewTruck, Option.NewForest, Option.ClearView, Option.PlaceSound };

        public static bool On
        {
            get
            {
                foreach (Option one in All) if (!Options.Is(one)) return false;
                return true;
            }
        }

        public static void Set(bool on)
        {
            foreach (Option one in All) Options.Set(one, on ? 1 : 0);
        }
    }
}
