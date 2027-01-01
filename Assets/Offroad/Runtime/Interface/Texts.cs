namespace Offroad
{
    /// <summary>Every text of the interface in one list, so that languages can follow. "{0}" is filled in while playing.</summary>
    public static class Texts
    {
        public const string Name = "WILDGRADE", Place = "PROVING GROUND", LargePlace = "LARGE MAP, ON TRIAL";

        // Main menu
        public const string Continue = "CONTINUE", NewGame = "NEW GAME", Settings = "SETTINGS", Quit = "QUIT";
        public const string NewGameNote = "From the start, with an empty purse", SettingsNote = "Controls, picture, reading", QuitNote = "Your progress is saved", QuitUnsaved = "Nothing is saved right now";
        public const string StartNote = "Take the truck out for the first time";
        public const string Money = "${0}", LessMoney = "–${0}", JobsDone = "{0} of {1} jobs driven";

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
        public const string AtTrailer = "At the {0}: loads the trailer", TrailerHere = "Drive on: the trailer has to stand here", HookFirst = "Your cargo is on the trailer: hook it up";
        public const string AtTruck = "Too heavy for the trailer: loads the truck", TooSteepUp = "Too steep for the trailer: loads the truck";
        public const string Free = "FREE DRIVING", FreeNote = "Tap for jobs", OnRoute = "{0:0} of {1:0} m", RouteDone = "Driven to the end";
        public const string Metres = "{0} m", Percent = "{0} %", Centimetres = "cm", SomeCentimetres = "{0} cm", Tonnes = "{0:0.0} t", Time = "{0}:{1:00}";
        public const string Cable = "CABLE {0} m", Pull = "{0:1} t pull", Loose = "Cable loose", NoPull = "Tight, no pull", Stalled = "Too heavy, stalled", PullIn = "PULL IN", LetOut = "LET OUT", Unhook = "UNHOOK";
        public const string LogsLeft = "The practice logs were taken off the truck. The cargo of the job waits at the {0}.";
        public const string NothingToHook = "Nothing in reach for the winch. Stand still and point the front at a tree, a rock or a post.";
        public const string UseWinch = "WINCH", Recover = "RECOVER", HoldToRecover = "Hold the button to have the truck put back on its wheels. With cargo that costs a part of the pay.";
        public const string FramesPerSecond = "{0} FPS";
        public const string HookUp = "HOOK UP", LetGo = "LET GO", StandUp = "UPRIGHT", BackUp = "Back up until the hook is at the ring of the trailer. {0} m to go.", StopFirst = "Stop first.";
        public const string NotStraight = "The trailer stands too far askew. Drive forward and back up to it straight.", TrailerOn = "The trailer is hooked up. Its brakes follow yours.";
        public const string TrailerOff = "The trailer stands on its leg, brakes on.", TrailerUp = "The trailer stands on its wheels again.", TrailerUpAway = "The trailer is upright. Back up to its ring, {0} m to go.", TrailerLost = "The trailer has come off the hook. The map shows where it stands.";
        public const string TooSteep = "Too steep here: let go, the trailer would tip over backwards.";

        // Map, jobs and routes
        public const string Jobs = "JOBS", Routes = "ROUTES", TakeJob = "TAKE JOB", GiveUp = "GIVE UP", UnloadFirst = "UNLOAD FIRST", GoToStart = "GO TO START", Choose = "CHOOSE", IsChosen = "CHOSEN";
        public const string UnderWay = "Under way", Chosen = "Chosen", Finished = "Finished", Best = "Best {0}", BestLine = "Your best pay for it: {0}", NeverDriven = "Not driven yet", Fragile = ", fragile", Heavy = ", heavy";
        public const string JobLine = "{0} by road, {1} more within {2}", CarryingJob = "Still on the bed: {0}", CarryingRoute = "The cargo on the bed has to be driven";
        public const string SteepForTrailer = "The way up is too steep for a loaded trailer. The truck carries it.", HeavyForTrailer = "Too heavy for the trailer. The truck carries it.",
            SoftForTrailer = "The empty trailer gets up there only with little air in the tyres.";
        public const string RouteShort = "{0}, up to {1} steep", RouteLine = "{0} long, {1:0.0} m wide, up to {2} steep and {3} high";
        public const string RouteNew = "Choose it to follow how far you get", RouteChosen = "Chosen, not driven yet", RouteDriven = "{0} of {1} driven";
        public const string MapLegend = "North is up, a line every 5 m of height", Larger = "Larger", Smaller = "Smaller";

        // Giving a job up
        public const string GiveUpTitle = "GIVE UP THIS JOB?", GiveUpCargo = "On the bed: {0}. It is lost then, and there is no pay for the way so far.", GiveUpEmpty = "Nothing is loaded yet, so nothing is lost.";
        public const string TakeAgain = "You can take the job again later.", KeepJob = "KEEP THE JOB", GiveUpNow = "GIVE IT UP";

        // Receipt
        public const string Delivered = "DELIVERED", CargoLost = "CARGO LOST", CargoLostNote = "The load came off the bed, so there is no pay. The job can be taken again.";
        public const string PayRow = "Pay, cargo {0} whole", OnTime = "On time", TooLate = "Late, no bonus", PutBack = "Put back on the wheels", Total = "TOTAL", Purse = "You have {0} now";
        public const string NewBest = "New best for this job, {0} more than before", OldBest = "Your best for this job stays {0}", NextJob = "NEXT JOB";

        // Truck setup
        public const string Cargo = "Cargo", CargoNote = "Stays on the bed until the job is delivered or given up", Logs = "Logs on board", LogsNote = "To practise with weight: {0} of {1} logs", SpringsInUse = "SPRINGS IN USE";
        public const string YourOwn = "Your own, begun from {0}", ReadyMade = "Ready-made: {0}";
        /// <summary>In the order of <see cref="SetupValue"/>, with the unit of each value.</summary>
        public static readonly string[] SetupNames = { "Tyre pressure", "Springs", "Wheel travel", "Damping, up", "Damping, down", "Anti-roll bar" },
            SetupUnits = { "{0:0.0} bar", "{0:0.00} Hz", "{0:0} cm", "{0:0} %", "{0:0} %", "{0:0} %" },
            SetupNotes =
            {
                "Less air: sinks {0} less in soft ground than at road pressure",
                "Softer rides calmer. Now pressed in by {0}",
                "How far a wheel can drop into holes and climb over rocks",
                "Slows a wheel on its way up, over bumps",
                "Slows it on its way back down, into holes",
                "More: leans less in bends. Less: keeps wheels on the ground",
            };

        // Garage, on trial. What Workshop says is put into GarageNo.
        public const string GarageMoving = "The truck is still rolling. Drive on, stop, and come back.", GarageLies = "The truck does not stand on its wheels. Recover it first.";
        public const string GarageHooked = "The winch is hooked to something. Unhook it first.", GarageUnsaved = "Nothing can be saved right now, so nothing can be fitted.";
        public const string GarageTitle = "GARAGE", GarageNote = "On trial: other parts for the truck", GarageNow = "NOW", GarageThen = "WITH IT", FitThem = "FIT", FittedAll = "FITTED", FitCount = "FIT {0} PARTS";
        public const string FactoryPart = "From the factory", TrialPart = "Trial part", SourcedPart = "Published values", OnTruck = "On the truck", ToFit = "To be fitted";
        public const string JudgedNote = "Set by judgement, for the test: {0}.", SourcedNote = "Every value of this part was read from a published page.", TurnTruck = "Turn the truck with a finger", PartWeight = "weight";
        /// <summary>In the order of <see cref="Core.PartSlot"/>.</summary>
        public static readonly string[] GaragePlaces = { "ENGINE", "AXLES", "TYRES", "WINCH" }, FactoryParts = { "Factory engine", "Factory axles", "Factory tyres", "Factory winch" },
            PlaceNotes = { "There is no other engine yet.", "A higher ratio pulls harder and drives slower.", "Larger tyres lift the truck and make every gear longer.", "The motor is as strong as before: more pull, less speed." };
        /// <summary>In the order of <see cref="Core.TruckFigure"/>, with the unit of each value.</summary>
        public static readonly string[] FigureNames = { "Truck, empty", "Most torque", "Clutch carries", "Highest speed", "Axle ratio", "Low range", "Diameter", "Width", "Wheel inertia", "Pulls", "Brake holds", "Free speed", "Cable" },
            FigureUnits = { "{0:0} kg", "{0:0} N m", "{0:0} N m", "{0:0} rpm", "{0:0.00} : 1", "{0:0.00} : 1", "{0:0.00} m", "{0:0.00} m", "{0:0} kg m²", "{0:0} kN", "{0:0} kN", "{0:0.00} m/s", "{0:0} m" };
        public const string GarageOld = "The truck does not have its saved parts yet. Open the garage again.", GarageNo = "Not possible: {0}.", GarageStays = "Your progress could not be saved, so the truck stays as it is. Is the storage full?";

        // Settings
        public const string Controls = "CONTROLS", Picture = "PICTURE", Reading = "READING", TrialTruck = "TRUCK", TrialPlace = "PLACE", TrialLoad = "LOADS", TrialSound = "SOUND";
        public const string Steering = "Steering", SteeringNote = "What your steering thumb does";
        public const string Hand = "Steer with", HandNote = "The pedals go to the other side";
        public const string Gears = "Gears", GearsNote = "On trial. By hand: buttons, or 1 and 2",  GearUp = "GEAR +", GearDown = "GEAR -";
        public const string Size = "Control size", SizeNote = "Buttons, steering and pedals";
        public const string View = "Camera", ViewNote = "Or tap twice. Cab: new truck";
        public const string Trailer = "Trailer", TrailerNote = "On trial. For jobs: with their cargo";
        public const string TrailerWithCargo = "Trailer with cargo";
        public const string TrailerFull = "Not now: the cargo of your job lies on it";
        public const string LooseCargo = "Loose cargo", LooseCargoNote = "On trial. Slides, from the next loading";
        public const string BentCable = "Winch cable", BentCableNote = "On trial. Bends, from the next hooking";
        public const string PlaceSound = "Echo", PlaceSoundNote = "On trial. Rock, water, mud, loading";
        public const string LoadGrip = "Tyre grip", LoadGripNote = "On trial. Less for each kilo when heavy";
        public const string Tank = "Fuel tank", TankNote = "On trial. One that weighs can run empty", TankLeft = "On trial. {0:0.0} of {1:0} l left";
        public const string TankEmpty = "The tank is empty, the engine has stopped. For now only the setting Fuel tank brings it back.";
        public const string SteadySinking = "Soft ground", SteadySinkingNote = "On trial. Wheels press evenly in mud";
        public const string Differentials = "Differentials", DifferentialsNote = "On trial. In every axle";
        public const string Damage = "Damage", DamageNote = "On trial. Blows break it. Off repairs it";
        public const string Harmed = "Damage. Worst: {0}, {1} % broken.", HarmedEngine = "engine", HarmedGears = "gearbox and clutch", HarmedSprings = "springs", HarmedTyre = "a tyre";
        public const string EngineStalled = "The engine stalled: too slow for this gear. Let go of the pedal, change down, and press it again.";
        public const string Resolution = "Automatic resolution", ResolutionNote = "Draws less sharply when the phone gets slow. Off: stays as it is now";
        public const string Level = "Picture quality", LevelNote = "Sharpness and shadows. Driving is the same on each";
        public const string FrameRate = "Show the frame rate", FrameRateNote = "Development only. Pictures drawn in a second";
        public const string Tyres = "Tyres", TyresNote = "On trial. New: they give way";
        public const string TruckLook = "Truck", TruckNote = "On trial. New: more detail. It drives the same";
        public const string FitParts = "Garage", FitPartsNote = "On trial. In the main menu: other parts";
        public const string Rain = "Rain", RainNote = "On trial. To see and hear; it drives the same";
        public const string DayTime = "Time of day", DayTimeNote = "On trial. With headlights";
        public const string ForestLook = "Forest and ground", ForestNote = "On trial. New: plants, trees, wet roads. May run slowly";
        public const string Ruts = "Ruts", RutsNote = "On trial. On soft ground everywhere";
        public const string NewLooks = "All new looks", NewLooksNote = "On trial. Truck, forest, echo. Drives the same";
        public const string Places = "Places of the buttons", PlacesNote = "On trial. Drag them to your thumbs", MoveHow = "DRAG A GROUP TO WHERE YOUR THUMB IS", NoRoom = "NO ROOM THERE, IT GOES BACK", UsualPlaces = "USUAL", Done = "DONE";
        public const string EaseOff = "Cooler phone", EaseOffNote = "On trial. Softer picture before heat";
        public const string Stuck = "Stuck truck", StuckNote = "On trial. Off puts it back there";
        public const string StuckFound = "A truck with a dead engine stands off the road. Pull it out with the winch.", StuckFree = "It is free: the truck stands on the road.";
        public const string RearPair = "Rear axles as a pair", RearPairNote = "On trial. Only with NEW + AXLES";
        public const string Bending = "Tyres that bend", BendingNote = "On trial. Only with NEW tyres";
        public const string Vibration = "Vibration", VibrationNote = "On trial, phones. Blows, winch, spinning";
        public const string SoundWhole = "All sound", SoundWholeNote = "On trial. Everything in the game";
        public const string SoundTruck = "Truck", SoundTruckNote = "Engine, gears, tyres, winch, trailer";
        public const string SoundAround = "Surroundings", SoundAroundNote = "Wind, forest, rain";
        public const string SoundHaul = "Recovery", SoundHaulNote = "On trial. Cable, logs, play, springs";
        public const string SoundButtons = "Buttons", SoundButtonsNote = "A tick in menus when you press";
        public const string KeepMud = "Ruts in mud", KeepMudNote = "On trial. After closing the game";
        public const string LargeMap = "Map", LargeMapNote = "On trial. 2 by 2 km, own progress";
        public const string MapStays = "Not now: your progress could not be saved", OnUsualMap = "On the usual map only", NotWithTyres = "Not with the new tyres: today's first", TrailerFullThere = "Not now: loaded, on the other map";
        public const string Letters = "Text size", LettersNote = "On every page and while driving";
        public const string Movement = "Movement", MovementNote = "The slow camera in the menu, and pages that fade";
        public const string Clear = "Trees in the way", ClearNote = "On trial. Give way: they fade where they would hide the truck";
        public const string Calm = "Driving display", CalmNote = "On trial. Shows what matters just now";
        public const string Units = "Speed", UnitsNote = "On the driving display";
        public const string Interface = "Interface", InterfaceNote = "Development only. Back key in the old one: this one again";
        public static readonly string[] SteeringChoices = { "BUTTONS", "SLIDER", "WHEEL" }, HandChoices = { "LEFT", "RIGHT" }, SizeChoices = { "SMALL", "NORMAL", "LARGE" }, OffOn = { "OFF", "ON" },
            LetterChoices = { "NORMAL", "LARGE", "LARGEST" }, MovementChoices = { "FULL", "LESS" }, UnitChoices = { "KM/H", "MPH" }, InterfaceChoices = { "OLD", "NEW" }, TyreChoices = { "TODAY", "NEW", "NEW + AXLES" },
            LevelChoices = { "SAVING", "USUAL", "FINE" },
            ViewChoices = { "BEHIND", "WHEEL", "CAB" },
            CalmChoices = { "TODAY", "CALM" },
            ClearChoices = { "STAY", "GIVE WAY" }, KeepChoices = { "GONE", "KEPT" }, SoundChoices = { "OFF", "LOW", "FULL" }, PlacesChoices = { "USUAL", "MOVE" }, GroupNames = { "STEERING", "PEDALS", "SWITCHES", "WINCH" }, MapChoices = { "USUAL", "LARGE" },
            TrailerChoices = { "OFF", "EMPTY", "FOR JOBS" },
            DifferentialChoices = { "TODAY", "PLATES", "SENSING" },
            GearChoices = { "TRUCK", "BY HAND", "CAN STALL" }, TimeChoices = { "DAY", "EVENING", "NIGHT" },
            TankChoices = { "OFF", "COUNTS", "WEIGHS" }, RutChoices = { "OFF", "ON", "NEW SOIL" };
    }
}
