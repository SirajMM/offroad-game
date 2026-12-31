using System;
using System.IO;
using System.Threading.Tasks;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// What wheels did to the ground, kept in a file of its own beside the progress: one that is lost or a little older than the truck does no harm, because a wheel
    /// remembers itself how deep it stands. Between two steps the ground is only copied; packing it and the disk are work for another thread. docs/save-system.md.
    /// </summary>
    public class GroundFile
    {
        /// <summary>Seconds between saves.</summary>
        public const float Every = 30f;

        /// <summary>For the tests, of the last save: how long it held up the game, how long packing took, ms, and the letters in the file.</summary>
        public struct Figures { public double Took, Packed; public int Letters; }

        private readonly string _name;
        private readonly SaveWriter _writer;
        private readonly Func<bool> _take;
        private readonly Func<byte[]> _pack;
        private readonly Action _packed;
        private Task _work;
        private string _text; // the last one, for when the disk did not take it
        private bool _again;
        private Figures _last;

        public Figures Last => _last;
        /// <summary>Another thread is still packing what was copied: the copy may not be touched.</summary>
        public bool Busy => _work != null;

        private static string Folder => SavedProgress.Folder ?? Application.persistentDataPath;

        /// <summary>Reads what was kept. Damaged, missing or from a newer game: the ground is whole, and the progress has nothing to do with it.</summary>
        /// <param name="read">Judges the bytes; asked again with true for those that count, to lay them.</param>
        /// <param name="take">Copies what changed, quickly, on the main thread. False when nothing did.</param>
        /// <param name="pack">Makes bytes of it, on any thread, never while copying.</param>
        /// <param name="packed">Told on the main thread after that. May be null.</param>
        /// <returns>Null when nothing may be written in this session.</returns>
        public static GroundFile Open(string name, Func<byte[], bool, RutStore.Found> read, Func<bool> take, Func<byte[]> pack, Action packed = null)
        {
            if (!SavedProgress.On) return null;
            var file = new SaveFile(Folder, name);
            SaveReading found = file.Read(text => Judge(text, read, false));
            foreach (string problem in found.Problems) Debug.LogWarning($"Saved {name}: {problem}");
            if (found.State == SaveState.Good) Judge(found.Text, read, true);
            // From a newer game, or out of reach now: the file is left alone.
            return found.MayWrite ? new GroundFile(name, new SaveWriter(file, found.Text), take, pack, packed) : null;
        }

        private static SaveState Judge(string text, Func<byte[], bool, RutStore.Found> read, bool lay)
        {
            byte[] bytes;
            try { bytes = Convert.FromBase64String(text); }
            catch (FormatException) { return SaveState.Damaged; }
            RutStore.Found found = read(bytes, lay);
            return found == RutStore.Found.Newer ? SaveState.Newer : found == RutStore.Found.Damaged ? SaveState.Damaged : SaveState.Good; // good too: of a land that is no more
        }

        private GroundFile(string name, SaveWriter writer, Func<bool> take, Func<byte[]> pack, Action packed) => (_name, _writer, _take, _pack, _packed) = (name, writer, take, pack, packed);

        /// <param name="wait">Until it is on the disk, for the moment the app may be stopped. Otherwise it goes on without the game, and one that is still at work is not disturbed.</param>
        public void Save(bool wait)
        {
            if (_work != null)
            {
                if (!wait && !_work.IsCompleted) return;
                Finish();
            }
            Look(); // the disk may have refused the last one after it was handed over
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool changed = _take();
            _last.Took = clock.Elapsed.TotalMilliseconds;
            if (changed)
            {
                if (wait) Pack();
                else _work = Task.Run(Pack);
            }
            else if (_again) _writer.Queue(_text);
            _again = false;
            if (!wait) return;
            if (changed) _packed?.Invoke();
            _writer.Flush();
            Look();
        }

        // On another thread, except when somebody waits for it.
        private void Pack()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string text = Convert.ToBase64String(_pack());
            _last.Packed = clock.Elapsed.TotalMilliseconds;
            _last.Letters = text.Length;
            _text = text;
            _writer.Queue(text);
        }

        /// <summary>Once a picture: takes back what another thread has finished.</summary>
        public void Step()
        {
            if (_work == null || !_work.IsCompleted) return;
            Finish();
            Look();
        }

        private void Finish()
        {
            Task work = _work;
            _work = null;
            try { work.Wait(); }
            catch (AggregateException error) { Debug.LogException(error.InnerException); return; }
            _packed?.Invoke();
        }

        private void Look()
        {
            string problem = _writer.TakeProblem();
            if (problem == null) return;
            _again = true;
            Debug.LogWarning($"Saved {_name}: could not be written: {problem}");
        }

        /// <summary>For a new game: the file goes, and stays as a copy like the progress of the old one.</summary>
        public static void PutAside(string name)
        {
            if (!SavedProgress.On) return;
            var file = new SaveFile(Folder, name);
            try
            {
                string last = File.Exists(file.Main) ? file.Main : file.Backup; // only the backup, when the newest was damaged and nothing has changed since
                if (File.Exists(last)) File.Copy(last, Path.Combine(Folder, $"{name}-before-{DateTime.Now:yyyy-MM-dd-HHmmss}.save"), true);
                foreach (string path in new[] { file.Unfinished, file.Backup, file.Main }) File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Debug.LogWarning($"Saved {name}: the old one stays: {error.Message}"); }
        }
    }
}
