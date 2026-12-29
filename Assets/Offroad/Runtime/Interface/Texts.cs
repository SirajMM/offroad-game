namespace Offroad
{
    /// <summary>Every text of the interface in one list, so that languages can follow. "{0}" is filled in while playing.</summary>
    public static class Texts
    {
        public const string Name = "OFF-ROAD", Place = "PROVING GROUND";

        // Main menu
        public const string Continue = "CONTINUE", NewGame = "NEW GAME", Settings = "SETTINGS", Quit = "QUIT";
        public const string NewGameNote = "From the start, with an empty purse", SettingsNote = "Controls, picture, reading", QuitNote = "Your progress is saved", QuitUnsaved = "Nothing is saved right now";
        public const string StartNote = "Take the truck out for the first time";
        public const string Money = "${0}", JobsDone = "{0} of {1} jobs driven";

        // Where the truck is
        public const string AtPlace = "At the {0}", OnRoad = "On the {0}", OnField = "On the test field", InHills = "Off the road, in the hills";

        // A new game
        public const string NewGameTitle = "START ALL OVER?", Lost = "This will be gone from the game:", Hold = "HOLD TO START OVER", KeepOn = "KEEP MY GAME";
        public const string KeptCopy = "The old saved game stays on this device as a copy. The game itself cannot bring it back yet.";
        public const string LostMoney = "Your money, ${0}", LostJobs = "{0} jobs done, and your best pay for each", LostJob = "1 job done, and your best pay";
        public const string LostUnderway = "The job under way: {0}", LostCargo = "{0}, with the cargo on the bed", LostTruck = "Where the truck stands, and how it is set up";
        public const string CannotStart = "The new game could not be saved, so your old one goes on. Is the storage full?";

        // While loading
        public const string Loading = "LOADING", LoadLand = "Reading the land", LoadField = "Laying out the field", LoadHills = "Raising the hills", LoadRoutes = "Cutting the roads into the hills",
            LoadPlaces = "Setting up camps and depots", LoadTrees = "Planting the forest", LoadTruck = "Putting the truck together",
            LoadPictures = "Drawing everything once", LoadStand = "Setting the truck on its wheels";
        public static readonly string[] Tips =
        {
            "Lower tyre pressure makes the tyres longer on the ground. In mud and sand that is often the difference.",
            "Lock the differentials before the mud, not in it. On firm ground open them again, or the truck will not turn.",
            "Wheels that spin dig. Less throttle often gets you further.",
            "The winch can hook to trees, rocks and posts in front of the truck. Keep the engine running while it pulls.",
            "Low gear is slow and strong. Take it before a steep climb.",
            "Cargo feels every knock. Slowly over rocks keeps your pay whole.",
        };

        // Pause
        public const string Paused = "PAUSED", DriveOn = "DRIVE ON", MapAndJobs = "MAP AND JOBS", SetUpTruck = "TRUCK SETUP", Leave = "SAVE AND LEAVE";
        public const string NoJob = "No job under way", NoJobNote = "The map has jobs to take. The truck is yours to drive wherever you like.";
        public const string FromTo = "{0} to {1}", CargoWhole = "CARGO WHOLE", TimeLeft = "LEFT FOR THE BONUS", Pay = "PAY, +${0} ON TIME", StillToLoad = "Not loaded yet", Late = "Late";

        // Driving
        public const string Km = "KM/H", Mph = "MPH", AllWheel = "AWD", DiffLock = "LOCK", ParkBrake = "PARK", Auto = "AUTO", Low = "LOW", High = "HIGH", Neutral = "NEUTRAL";
        public const string Drive = "DRIVE", Brake = "BRAKE · BACK", Load = "LOAD", Unload = "UNLOAD";
        public const string PickUp = "Pick up at the {0}", TakeTo = "Take it to the {0}", At = "At the {0}", StopHere = "Stop here: {0}", LoadingCargo = "Loading...", UnloadingCargo = "Unloading...";
        public const string Free = "FREE DRIVING", FreeNote = "Tap for jobs", OnRoute = "{0:0} of {1:0} m", RouteDone = "Driven to the end";
        public const string Metres = "{0} m", Percent = "{0} %", Centimetres = "cm", Time = "{0}:{1:00}", Dollars = "${0}";
        public const string Cable = "CABLE {0} m", Pull = "{0:1} t pull", Loose = "Cable loose", Stalled = "Too heavy, stalled", PullIn = "PULL IN", LetOut = "LET OUT", Unhook = "UNHOOK";
        public const string NothingToHook = "Nothing in reach for the winch. Stand still and point the front at a tree, a rock or a post.";
        public const string UseWinch = "WINCH", Recover = "RECOVER", HoldToRecover = "Hold the button to have the truck put back on its wheels. With cargo that costs a part of the pay.";
        public const string FramesPerSecond = "{0} FPS";

        // Settings
        public const string Controls = "CONTROLS", Picture = "PICTURE", Reading = "READING";
        public const string Steering = "Steering", SteeringNote = "What your steering thumb does";
        public const string Hand = "Steer with", HandNote = "The pedals go to the other side";
        public const string Size = "Control size", SizeNote = "Buttons, steering and pedals";
        public const string Resolution = "Automatic resolution", ResolutionNote = "Draws less sharply when the phone gets slow. Off: stays as it is now";
        public const string FrameRate = "Show the frame rate", FrameRateNote = "Development only. Pictures drawn in a second";
        public const string Letters = "Text size", LettersNote = "On every page and while driving";
        public const string Movement = "Movement", MovementNote = "The slow camera in the menu, and pages that fade";
        public const string Units = "Speed", UnitsNote = "On the driving display";
        public const string Interface = "Interface", InterfaceNote = "Development only. Back key in the old one: this one again";
        public static readonly string[] SteeringChoices = { "BUTTONS", "SLIDER" }, HandChoices = { "LEFT", "RIGHT" }, SizeChoices = { "SMALL", "NORMAL", "LARGE" }, OffOn = { "OFF", "ON" },
            LetterChoices = { "NORMAL", "LARGE", "LARGEST" }, MovementChoices = { "FULL", "LESS" }, UnitChoices = { "KM/H", "MPH" }, InterfaceChoices = { "OLD", "NEW" };
    }
}
