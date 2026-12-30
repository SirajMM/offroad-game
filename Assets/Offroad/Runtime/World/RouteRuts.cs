using System;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the wheels leave ruts wherever the land is soft, not only in the patches of <see cref="MudField"/>, and roll in them. Switched on by a line in the settings
    /// of development builds. Kept in a file of their own beside the progress: a wheel remembers itself how deep it stands, so ruts that are lost or a little older
    /// than the truck do no harm. docs/plans/route-ruts.md.
    /// </summary>
    public class RouteRuts : MonoBehaviour
    {
        /// <summary>Which form of the land they belong to. Raise it when the routes move.</summary>
        private const int LandForm = 1;
        private const float Every = 30f; // s between saves
        /// <summary>False when a test chooses, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;
        private string _name = "ruts";
        public RutStore Store { get; private set; }
        /// <summary>For the tests: how long collecting the last save held up the game, ms, and its letters.</summary>
        public (double Took, int Letters) LastSave { get; private set; }

        private SaveWriter _writer;
        private float _next;

        /// <summary>Chosen here and not in Start: behind the loading page the saved game can be given back before this part starts.</summary>
        /// <param name="land">Each has a file of its own. Null: the usual one.</param>
        public static RouteRuts Add(GameObject game, TruckController truck, Land land = null)
        {
            var ruts = game.AddComponent<RouteRuts>();
            if (land != null) ruts._name = SavedProgress.File("ruts", land);
            ruts.truck = truck;
            ruts.Follow();
            return ruts;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (truck == null || !Wanted) return;
            Use(Options.Is(Option.Ruts));
            UseSoil(Options.Get(Option.Ruts) == 2);
        }

        /// <summary>Off, the truck knows nothing of them and drives as before. The ruts stay for when they are on again.</summary>
        public void Use(bool on)
        {
            if (on && Store == null) Load();
            truck.Ruts = on ? Store : null;
            var picture = GetComponent<RutPicture>();
            if (on && picture == null) picture = gameObject.AddComponent<RutPicture>();
            if (picture == null) return;
            picture.truck = truck;
            picture.ruts = Store;
            picture.enabled = on;
        }

        /// <summary>First step of milestone A14: wheels sink into measured soils, docs/plans/soil-pressure.md.</summary>
        public void UseSoil(bool on) => truck.SoilGrounds = on ? FindFirstObjectByType<RouteGuide>().land.Grounds : null;

        private static string Folder => SavedProgress.Folder ?? Application.persistentDataPath;

        private void Load()
        {
            Store = new RutStore(LandForm);
            _next = Time.unscaledTime + Every;
            if (!SavedProgress.On) return;
            var file = new SaveFile(Folder, _name);
            SaveReading found = file.Read(text => Read(text, out _));
            foreach (string problem in found.Problems) Debug.LogWarning("Saved ruts: " + problem);
            if (found.State == SaveState.Good && Read(found.Text, out RutStore kept) == SaveState.Good && kept != null) Store = kept;
            // From a newer game, or out of reach now: the ground is whole in this session, and the file is left alone.
            if (found.MayWrite) _writer = new SaveWriter(file, found.Text);
        }

        /// <returns>Good without a store: ruts of a land that is no more.</returns>
        private static SaveState Read(string text, out RutStore kept)
        {
            kept = null;
            byte[] bytes;
            try { bytes = Convert.FromBase64String(text); }
            catch (FormatException) { return SaveState.Damaged; }
            RutStore.Found found = RutStore.Read(bytes, LandForm, RutStore.Usual, out kept);
            return found == RutStore.Found.Newer ? SaveState.Newer : found == RutStore.Found.Damaged ? SaveState.Damaged : SaveState.Good;
        }

        private void LateUpdate()
        {
            if (_writer != null && Time.unscaledTime >= _next) Save(false);
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(true); }
        private void OnApplicationFocus(bool focused) { if (!focused) Save(false); }
        private void OnApplicationQuit() => Save(true);
        private void OnDestroy() => Save(true);

        /// <param name="wait">Until it is on the disk. Otherwise another thread writes it.</param>
        public void Save(bool wait)
        {
            if (_writer == null) return;
            _next = Time.unscaledTime + Every;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string text = Convert.ToBase64String(Store.Write());
            LastSave = (clock.Elapsed.TotalMilliseconds, text.Length);
            _writer.Queue(text);
            if (wait) _writer.Flush();
            string problem = _writer.TakeProblem();
            if (problem != null) Debug.LogWarning("The ruts could not be saved: " + problem);
        }

        /// <summary>For a new game: the ground is whole again. The ruts of the old one stay as a copy, like its progress. After this nothing is saved until the scene starts anew.</summary>
        public void StartOver()
        {
            Save(true);
            _writer = null;
            if (!SavedProgress.On) return;
            var file = new SaveFile(Folder, _name);
            try
            {
                string last = File.Exists(file.Main) ? file.Main : file.Backup; // only the backup, when the newest was damaged and nothing has changed since
                if (File.Exists(last)) File.Copy(last, Path.Combine(Folder, $"{_name}-before-{DateTime.Now:yyyy-MM-dd-HHmmss}.save"), true);
                foreach (string path in new[] { file.Unfinished, file.Backup, file.Main }) File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Debug.LogWarning("The old ruts stay: " + error.Message); }
        }
    }
}
