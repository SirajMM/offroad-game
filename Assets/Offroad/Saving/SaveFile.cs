using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Offroad.Saving
{
    /// <summary>What is known about one file, or about a text inside it.</summary>
    public enum SaveState
    {
        /// <summary>There is none.</summary>
        Missing,
        Good,
        /// <summary>It was read, and its content is not what was written.</summary>
        Damaged,
        /// <summary>It is there, or may be, but the phone would not hand it over now. It can be perfectly fine.</summary>
        Unreachable,
        /// <summary>Written by a newer game.</summary>
        Newer,
    }

    /// <summary>What reading found.</summary>
    public class SaveReading
    {
        /// <summary>
        /// Good: a text was found. Missing: there never was one. Damaged: there was, but nothing whole is left.
        /// Unreachable and Newer: hands off, nothing may be written.
        /// </summary>
        public SaveState State;
        /// <summary>The newest whole text that could be read. Can be there with Unreachable too, but is then perhaps not the newest.</summary>
        public string Text;
        /// <summary>True when the newest save was damaged and an older one is used.</summary>
        public bool Older;
        /// <summary>For the log: each file that was not in order, and why.</summary>
        public readonly List<string> Problems = new List<string>();
        public bool MayWrite => State == SaveState.Good || State == SaveState.Missing || State == SaveState.Damaged;
    }

    /// <summary>
    /// One saved text on disk that survives being cut off at any moment. A new save is written completely beside the old one, read
    /// back, and only then do they change places; the old one stays as a backup. The first line holds a number that grows with
    /// every save, the length and a checksum. The number decides which file is newest, not the date.
    /// </summary>
    public class SaveFile
    {
        private const string Mark = "OFFROAD-SAVE ";
        /// <summary>The first line keeps this form for good; what changes over time is the version inside the text.</summary>
        private const string Format = "1";

        public readonly string Main, Unfinished, Backup;
        private readonly string _folder;
        private bool _mayWrite;

        /// <summary>The number of the newest save. Known after reading.</summary>
        public long Generation { get; private set; }

        public SaveFile(string folder, string name)
        {
            _folder = folder;
            Main = Path.Combine(folder, name + ".save");
            Unfinished = Main + ".new";
            Backup = Main + ".bak";
        }

        /// <summary>Where a damaged file is kept.</summary>
        public static string Kept(string path) => path + ".damaged";

        private struct Entry { public string Path, Text, Problem; public SaveState State; public long Generation; }

        /// <summary>
        /// Finds the newest whole save and puts the files in order, so that writing can go on. Changes nothing while any file is
        /// out of reach or comes from a newer game. Must be called before writing.
        /// </summary>
        /// <param name="judge">Says whether a whole text can be used: Good, Damaged or Newer.</param>
        public SaveReading Read(Func<string, SaveState> judge)
        {
            var found = new SaveReading();
            _mayWrite = false;
            Entry main = Open(Main, judge), unfinished = Open(Unfinished, judge), backup = Open(Backup, judge);
            Entry best = default;
            bool any = false;
            foreach (Entry e in new[] { main, unfinished, backup })
            {
                if (e.Problem != null) found.Problems.Add($"{Path.GetFileName(e.Path)}: {e.Problem}");
                if (e.State == SaveState.Newer) found.State = SaveState.Newer;
                if (e.State == SaveState.Unreachable && found.State != SaveState.Newer) found.State = SaveState.Unreachable;
                if (e.State != SaveState.Good || (any && e.Generation <= best.Generation)) continue;
                best = e;
                any = true;
            }
            found.Text = any ? best.Text : null;
            Generation = any ? best.Generation : 0;
            if (found.State == SaveState.Newer || found.State == SaveState.Unreachable) return found;

            // A half-written new file is the normal trace of being stopped while saving; the save before it is whole.
            bool lost = main.State == SaveState.Damaged || backup.State == SaveState.Damaged;
            found.State = any ? SaveState.Good : lost ? SaveState.Damaged : SaveState.Missing;
            found.Older = any && main.State == SaveState.Damaged && best.Path == Backup;
            try
            {
                if (main.State == SaveState.Damaged) Keep(Main);
                if (backup.State == SaveState.Damaged) Keep(Backup);
                if (any && best.Path == Unfinished) Swap(main.State == SaveState.Good); // stopped just before the end
                _mayWrite = true;
            }
            catch (Exception error) when (IsStorage(error))
            {
                found.Problems.Add("the files could not be put in order: " + error.Message);
                found.State = SaveState.Unreachable;
            }
            return found;
        }

        /// <summary>
        /// The newest whole text, for whoever has to know something of it before the game is there. Looks only: it moves no file, and writing is
        /// allowed only after <see cref="Read"/>. Null when there is none, or when Read would say hands off.
        /// </summary>
        public string Newest(Func<string, SaveState> judge)
        {
            Entry best = default;
            foreach (string path in new[] { Main, Unfinished, Backup })
            {
                Entry e = Open(path, judge);
                if (e.State == SaveState.Newer || e.State == SaveState.Unreachable) return null;
                if (e.State == SaveState.Good && (best.Text == null || e.Generation > best.Generation)) best = e;
            }
            return best.Text;
        }

        /// <summary>Throws when the disk refuses; the saves that were there are then still there.</summary>
        public void Write(string text)
        {
            if (!_mayWrite) throw new InvalidOperationException("the files were not read first, or must not be touched");
            long next = Generation + 1;
            byte[] body = Encoding.UTF8.GetBytes(text);
            byte[] head = Encoding.UTF8.GetBytes($"{Mark}{Format} {next} {body.Length} {Checksum(next, body, 0):x8}\n");
            using (var stream = new FileStream(Unfinished, FileMode.Create, FileAccess.Write))
            {
                stream.Write(head, 0, head.Length);
                stream.Write(body, 0, body.Length);
                stream.Flush(true); // to the disk itself, before it takes the old one's place
            }
            Entry check = Open(Unfinished, _ => SaveState.Good);
            if (check.State != SaveState.Good || check.Generation != next) throw new IOException("the new save did not read back: " + check.Problem);
            Swap(File.Exists(Main));
            Generation = next;
        }

        /// <summary>The new file takes its place. At every step two of the three files are whole.</summary>
        private void Swap(bool keepMain)
        {
            if (keepMain)
            {
                File.Delete(Backup);
                File.Move(Main, Backup);
            }
            File.Move(Unfinished, Main);
        }

        /// <summary>Out of the way, or the next save would make it the backup.</summary>
        private static void Keep(string path)
        {
            File.Delete(Kept(path));
            File.Move(path, Kept(path));
        }

        private Entry Open(string path, Func<string, SaveState> judge)
        {
            var e = new Entry { Path = path };
            byte[] all;
            // File.Exists says no when it may not look, so the file is opened and the error tells.
            try { all = File.ReadAllBytes(path); }
            catch (FileNotFoundException) { return e; }
            catch (Exception error) when (IsStorage(error))
            {
                e.State = SaveState.Unreachable;
                e.Problem = error is DirectoryNotFoundException ? "the folder is not there" : error.Message;
                return e;
            }
            e.State = SaveState.Damaged;
            int end = Array.IndexOf(all, (byte)'\n');
            string head = end > 0 && end < 80 ? Encoding.UTF8.GetString(all, 0, end) : "";
            if (!head.StartsWith(Mark, StringComparison.Ordinal)) { e.Problem = "it does not begin like a save"; return e; }
            string[] parts = head.Substring(Mark.Length).Split(' ');
            int length = all.Length - end - 1;
            if (parts.Length != 4 || parts[0] != Format || !long.TryParse(parts[1], out e.Generation) || e.Generation < 1) { e.Problem = "its first line is damaged"; return e; }
            if (parts[2] != length.ToString()) { e.Problem = "it was cut off"; return e; }
            if (parts[3] != Checksum(e.Generation, all, end + 1).ToString("x8")) { e.Problem = "its content was changed"; return e; }
            e.Text = Encoding.UTF8.GetString(all, end + 1, length);
            e.State = judge(e.Text);
            if (e.State == SaveState.Damaged) e.Problem = "it cannot be understood";
            if (e.State == SaveState.Newer) e.Problem = "it comes from a newer game";
            return e;
        }

        private static bool IsStorage(Exception error) => error is IOException || error is UnauthorizedAccessException || error is System.Security.SecurityException;

        /// <summary>CRC-32, as in zip files, over the number and the text. It finds damage; it does not keep anyone from cheating.</summary>
        private static uint Checksum(long generation, byte[] data, int from)
        {
            uint crc = 0xFFFFFFFF;
            void Add(byte value)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
            for (int shift = 0; shift < 64; shift += 8) Add((byte)(generation >> shift));
            for (int i = from; i < data.Length; i++) Add(data[i]);
            return ~crc;
        }
    }
}
