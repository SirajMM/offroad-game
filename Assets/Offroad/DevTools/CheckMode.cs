using System;
using UnityEngine;
using Object = UnityEngine.Object;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace Offroad
{
    /// <summary>
    /// Tells whether the game is driving itself for a test. In the editor the OFFROAD_CHECK and OFFROAD_PARTS
    /// environment variables start one; on a phone (development builds only) the start command does:
    /// adb shell am start -n com.offroad.prototype/com.unity3d.player.UnityPlayerGameActivity -e offroad phone
    /// Nothing is saved during a test. "-e settings NewTyres=2,Rain=1" (OFFROAD_SETTINGS) chooses settings for this run alone, "-e scale 0.75"
    /// (OFFROAD_SCALE) keeps the resolution.
    /// </summary>
    public static class CheckMode
    {
        public static bool On => Folder != null;
        public static string Folder { get; private set; }
        public static string Parts { get; private set; } = "";
        /// <summary>Any test with "giving-" before its name runs with tyres that give way, <see cref="TruckController.GivingTyres"/>.</summary>
        public static bool Giving { get; private set; }
        /// <summary>With "axles-" they stand on solid axles too, <see cref="TruckController.SolidAxles"/>.</summary>
        public static bool Solid { get; private set; }
        /// <summary>With "pair-" the rear ones share their load on top of that, <see cref="TruckController.PairedAxles"/>.</summary>
        public static bool Paired { get; private set; }
        /// <summary>With "bending-" before those they bend to the side too, <see cref="TruckController.BendingTyres"/>.</summary>
        public static bool Bending { get; private set; }
        public static bool Soil { get; private set; }
        /// <summary>With "grip-" the grip of the tyres depends on their load, <see cref="GripByLoad"/>.</summary>
        public static bool Grip { get; private set; }
        /// <summary>With "steady-" the wheels of the truck sink together with what their springs answer, <see cref="TruckController.SteadySinking"/>.</summary>
        public static bool Steady { get; private set; }
        /// <summary>With "breaking-" the truck can take damage, <see cref="DamageModel"/>.</summary>
        public static bool Breaking { get; private set; }
        /// <summary>With "fuelled-" the truck feels the weight of its fuel, <see cref="TruckController.Fuel"/>.</summary>
        public static bool Fuelled { get; private set; }
        /// <summary>With "clear-" before all of that, trees give way in the picture, <see cref="Trial.ClearView"/>.</summary>
        public static bool Clear { get; private set; }

        /// <summary>The settings this run was started with, "usual" for those of a new player; null when nobody said: <see cref="WishedSettings"/>.</summary>
        public static string Settings { get; private set; }
        /// <summary>The share of the screen's resolution this run shall keep, 0 when it may adapt.</summary>
        public static float Scale { get; private set; }

        // With "ruts-" before all of that, the wheels leave ruts on the routes: RouteRuts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Read()
        {
            Find();
            SavedProgress.On = !On;
            if (!On) return;
            // The tests know the old interface and start in the truck. InterfaceCheck switches to the new one by itself.
            NewInterface.OpensItself = false;
            NewInterface.Use(false, false);
            // What the player chose in the settings must not reach a test. Measurements are the exception: they measure what is chosen.
            // A run that says its settings is measured with those, so that two runs can be compared whatever the player changed between them.
            if (Settings == null && (Parts == "phone" || Parts == "cost" || Parts == "screen" || Parts.StartsWith("play"))) return;
            Options.Keys = "Check.";
            PlayerPrefs.DeleteKey(TyreTrial.Starting); // left by a run that was cut off, or by one beside this
            Options.Forget();
            TyreTrial.Wanted = false; // a test chooses the tyres itself
            RouteRuts.Wanted = false;
            if (Settings != null)
            {
                TyreTrial.Wanted = RouteRuts.Wanted = true;
                WishedSettings.Read(Settings, out _)?.ForEach(w => Options.Set(w.Option, w.Value)); // what cannot be read is reported when the test begins
            }
            const string giving = "giving-", solid = "axles-", pair = "pair-", ruts = "ruts-", soil = "soil-";
            // With "grip-" before everything else, tyres grip a little less for each kilo under a heavy load: GripByLoad.
            const string grip = "grip-";
            if (Parts.StartsWith(grip))
            {
                Parts = Parts.Substring(grip.Length);
                Options.Set(Option.LoadGrip, 1);
                Grip = true;
            }
            const string breaking = "breaking-";
            if (Parts.StartsWith(breaking))
            {
                Parts = Parts.Substring(breaking.Length);
                Options.Set(Option.Damage, 1);
                Breaking = true;
            }
            const string fuelled = "fuelled-";
            if (Parts.StartsWith(fuelled))
            {
                Parts = Parts.Substring(fuelled.Length);
                Options.Set(Option.FuelTank, 2);
                Fuelled = true;
            }
            // With "steady-" after that, the wheels of the truck sink together with their springs: TruckController.SteadySinking.
            const string steady = "steady-";
            if (Parts.StartsWith(steady))
            {
                Parts = Parts.Substring(steady.Length);
                Steady = true;
                DriveTrials.SinkingWanted = false;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
                {
                    foreach (TruckController truck in Object.FindObjectsByType<TruckController>(FindObjectsSortMode.None)) truck.SteadySinking = true;
                };
            }
            Clear = Parts.StartsWith("clear-");
            if (Clear) Parts = Parts.Substring(6);
            // "soil-" is ruts in measured soils, TruckController.SoilGrounds.
            Soil = Parts.StartsWith(soil);
            if (Soil || Parts.StartsWith(ruts))
            {
                Parts = Parts.Substring(ruts.Length);
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
                {
                    foreach (TruckController truck in Object.FindObjectsByType<TruckController>(FindObjectsSortMode.None)) 
                    {
                        RouteRuts tracks = RouteRuts.Add(new GameObject("Ruts"), truck);
                        tracks.Use(true);
                        tracks.UseSoil(Soil);
                    }
                };
            }
            const string bending = "bending-";
            Bending = Parts.StartsWith(bending);
            if (Bending) Parts = Parts.Substring(bending.Length);
            Paired = Parts.StartsWith(pair);
            Solid = Paired || Parts.StartsWith(solid);
            Giving = Solid || Parts.StartsWith(giving);
            if (!Giving && !Bending) return;
            if (Giving) Parts = Parts.Substring(Paired ? pair.Length : Solid ? solid.Length : giving.Length);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
            {
                foreach (TruckController truck in Object.FindObjectsByType<TruckController>(FindObjectsSortMode.None)) Choose(truck);
            };
        }

        private static void Choose(TruckController truck)
        {
            truck.BendingTyres = Bending;
            truck.PairedAxles = Paired;
            truck.SolidAxles = Solid;
            truck.GivingTyres = Giving; // else the test chooses them itself
        }

        private static void Find()
        {
            Folder = null;
            Parts = "";
            Settings = null;
            Scale = 0f;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            string parts = intent.Call<string>("getStringExtra", "offroad");
            if (string.IsNullOrEmpty(parts)) return;
            Parts = parts;
            Folder = Application.persistentDataPath;
            Say(intent.Call<string>("getStringExtra", "settings"), intent.Call<string>("getStringExtra", "scale"));
#else
            string folder = Environment.GetEnvironmentVariable("OFFROAD_CHECK");
            if (string.IsNullOrEmpty(folder)) return;
            Folder = folder;
            Parts = Environment.GetEnvironmentVariable("OFFROAD_PARTS") ?? "";
            Say(Environment.GetEnvironmentVariable("OFFROAD_SETTINGS"), Environment.GetEnvironmentVariable("OFFROAD_SCALE"));
#endif
        }

        private static void Say(string settings, string scale)
        {
            Settings = string.IsNullOrEmpty(settings) ? null : settings;
            Scale = WishedSettings.Resolution(scale);
        }
    }
}
