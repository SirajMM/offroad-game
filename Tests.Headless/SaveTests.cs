using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Offroad.Core;
using Offroad.Saving;

/// <summary>Saved games without Unity: the files, damage, old progress, limits and going on with a job.</summary>
internal static class SaveTests
{
    // Unity writes the same fields with its JsonUtility; the driving tests check that one.
    private static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true };
    private static string _folder;

    public static void Run(Action<string, bool, string> check)
    {
        _folder = Path.Combine(Path.GetTempPath(), "offroad-save-" + Guid.NewGuid().ToString("N"));
        try
        {
            Files(check);
            OutOfReach(check);
            Interrupted(check);
            Pair(check);
            Writer(check);
            Old(check);
            Limits(check);
            Job(check);
        }
        finally { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }
    }

    private static SaveFile New(string folder = null)
    {
        folder ??= Path.Combine(_folder, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return new SaveFile(folder, "progress");
    }

    /// <summary>A file with these saves in it, one after the other.</summary>
    private static SaveFile With(params string[] texts)
    {
        SaveFile file = New();
        Read(file);
        foreach (string text in texts) file.Write(text);
        return file;
    }

    private static SaveReading Read(SaveFile file) => file.Read(text => text.StartsWith("newer game") ? SaveState.Newer : text.StartsWith("useless") ? SaveState.Damaged : SaveState.Good);
    /// <summary>What the next start of the game would find.</summary>
    private static SaveReading Again(SaveFile file) => Read(New(Path.GetDirectoryName(file.Main)));
    private static string All(SaveFile file) => string.Join("|", Directory.GetFiles(Path.GetDirectoryName(file.Main)).OrderBy(f => f).Select(f => Path.GetFileName(f) + "=" + Convert.ToBase64String(File.ReadAllBytes(f))));

    private static void Files(Action<string, bool, string> check)
    {
        SaveFile file = New();
        SaveReading found = Read(file);
        check("no save reads as missing, without a problem", found.State == SaveState.Missing && found.Text == null && found.MayWrite && found.Problems.Count == 0, "");
        file.Write("first, with ü and €");
        file.Write("second");
        found = Again(file);
        check("a save comes back as it was written", found.State == SaveState.Good && found.Text == "second" && !found.Older && found.Problems.Count == 0, "");
        check("the save before is kept as a backup", File.ReadAllText(file.Backup).EndsWith("first, with ü and €") && !File.Exists(file.Unfinished), "");

        byte[] whole = File.ReadAllBytes(file.Main), before = File.ReadAllBytes(file.Backup);
        int noticed = 0, cut = 0;
        for (int i = 0; i < whole.Length; i++)
        {
            byte[] broken = (byte[])whole.Clone();
            broken[i] ^= 0x10;
            File.WriteAllBytes(file.Main, broken);
            found = Again(file);
            if (found.Text == "first, with ü and €" && found.Older && found.MayWrite && found.Problems.Count == 1 && File.ReadAllBytes(SaveFile.Kept(file.Main)).SequenceEqual(broken)) noticed++;
            File.WriteAllBytes(file.Main, whole.Take(i).ToArray());
            found = Again(file);
            if (found.Text == "first, with ü and €" && found.Older && found.Problems.Count == 1) cut++;
        }
        check("one changed byte anywhere is noticed, the backup is used and the damaged file kept", noticed == whole.Length, $"{noticed} of {whole.Length}");
        check("a file cut off anywhere is noticed and the backup used", cut == whole.Length, $"{cut} of {whole.Length}");
        check("recovery leaves the backup as it was", File.ReadAllBytes(file.Backup).SequenceEqual(before), "");

        file = New(Path.GetDirectoryName(file.Main));
        Read(file);
        file.Write("third");
        check("saving goes on after damage and keeps the good backup", Again(file).Text == "third" && File.ReadAllText(file.Backup).EndsWith("first, with ü and €"), "");
        File.WriteAllText(file.Main, "x");
        File.WriteAllText(file.Backup, "");
        found = Again(file);
        check("when nothing whole is left it says damaged, not missing, and keeps both", found.State == SaveState.Damaged && found.Text == null && found.MayWrite && File.Exists(SaveFile.Kept(file.Main)) && File.Exists(SaveFile.Kept(file.Backup)), string.Join("; ", found.Problems));
        file = With("good", "useless content in a whole file");
        found = Again(file);
        check("a whole file with useless content falls back too", found.Text == "good" && found.Older && found.Problems.Count == 1, found.Problems[0]);

        file = With("old", "newer game, layout 2");
        string all = All(file);
        found = Again(file);
        bool refused = false;
        SaveFile next = New(Path.GetDirectoryName(file.Main));
        Read(next);
        try { next.Write("mine"); } catch (InvalidOperationException) { refused = true; }
        check("a save from a newer game is not touched, and writing is refused", found.State == SaveState.Newer && !found.MayWrite && refused && All(file) == all, found.Problems[0]);
        file = With("newer game, layout 2", "old");
        check("not even when only the backup is from a newer game", Again(file).State == SaveState.Newer, "");
        refused = false;
        try { New().Write("mine"); } catch (InvalidOperationException) { refused = true; }
        check("nothing can be written before reading", refused, "");
    }

    /// <summary>Files that are there but cannot be opened now: another program holds them, no permission, no folder.</summary>
    private static void OutOfReach(Action<string, bool, string> check)
    {
        foreach (string which in new[] { "main", "backup", "new" })
        {
            SaveFile file = With("older", "newest");
            string path = which == "main" ? file.Main : which == "backup" ? file.Backup : file.Unfinished;
            if (which == "new") File.WriteAllText(path, "half");
            string all = All(file);
            SaveReading found;
            bool refused = false;
            var next = New(Path.GetDirectoryName(file.Main));
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                found = Read(next);
                try { next.Write("a new game"); } catch (InvalidOperationException) { refused = true; }
            }
            bool untouched = All(file) == all;
            SaveReading later = Read(next);
            next.Write("goes on");
            check($"{which} file held by another program: nothing is written, later it is all there", found.State == SaveState.Unreachable && !found.MayWrite && refused && untouched && later.Text == "newest" && Again(file).Text == "goes on" && File.ReadAllText(file.Backup).EndsWith("newest"), string.Join("; ", found.Problems));
        }
        if (OperatingSystem.IsWindows()) return;
        SaveFile locked = With("older", "newest");
        string folder = Path.GetDirectoryName(locked.Main), state = All(locked);
        File.SetUnixFileMode(locked.Main, UnixFileMode.None);
        SaveReading none = Again(locked);
        File.SetUnixFileMode(locked.Main, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        // As root everything can be read; the check would say nothing then.
        bool root = Environment.UserName == "root";
        check("no permission for the file is not a missing file", root || (none.State == SaveState.Unreachable && All(locked) == state), string.Join("; ", none.Problems));
        File.SetUnixFileMode(folder, UnixFileMode.None);
        none = Read(new SaveFile(folder, "progress"));
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        check("no permission for the folder is not a missing file", root || none.State == SaveState.Unreachable, none.Problems.FirstOrDefault() ?? "");
        none = new SaveFile(Path.Combine(_folder, "not there"), "progress").Read(_ => SaveState.Good);
        check("a storage that is gone is not a missing file", none.State == SaveState.Unreachable && !none.MayWrite, none.Problems[0]);

        // Damaged, and it cannot be set aside: writing would make it the backup.
        SaveFile stuck = With("older", "newest");
        folder = Path.GetDirectoryName(stuck.Main);
        File.WriteAllText(stuck.Main, "x");
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        none = Read(new SaveFile(folder, "progress"));
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        check("a damaged file that cannot be set aside stops saving, and the backup stays", root || (!none.MayWrite && none.Text == "older" && File.ReadAllText(stuck.Backup).EndsWith("older")), string.Join("; ", none.Problems));
    }

    /// <summary>A truck and what it tows, saved again and again and cut off at every byte of the file: never one of today with the other of yesterday.</summary>
    private static void Pair(Action<string, bool, string> check)
    {
        string Text(int n)
        {
            var data = new SaveData { Trailer = new TrailerSave { Placed = true, Coupled = n % 2 == 0, X = n, PullZ = n * 1000f } };
            data.Vehicles.Add(new VehicleSave { Id = "truck", X = n });
            return JsonSerializer.Serialize(data, Fields);
        }
        SaveFile file = With(Text(1), Text(2)), next = With(Text(1), Text(2), Text(3));
        byte[] whole = File.ReadAllBytes(next.Main);
        int wrong = 0, before = 0, after = 0;
        for (int length = 0; length <= whole.Length; length++)
        {
            File.WriteAllBytes(file.Unfinished, whole.Take(length).ToArray());
            SaveData read = JsonSerializer.Deserialize<SaveData>(new SaveFile(Path.GetDirectoryName(file.Main), "progress").Read(_ => SaveState.Good).Text, Fields);
            float truck = read.Vehicles[0].X;
            if (read.Trailer.X != truck || read.Trailer.PullZ != truck * 1000f || read.Trailer.Coupled != (truck == 2f)) wrong++;
            if (truck == 2f) before++; else if (truck == 3f) after++;
        }
        check("cut off at any byte, truck and trailer are of the same moment", wrong == 0 && before == whole.Length && after == 1, $"{before} times the one before, {after} the new one, {wrong} mixed");

        SaveData old = JsonSerializer.Deserialize<SaveData>("{\"Version\":1,\"Player\":{\"Money\":5}}", Fields), odd = JsonSerializer.Deserialize<SaveData>(Text(4), Fields);
        odd.Trailer.X = float.NaN;
        List<string> none = SaveRepair.Run(old), said = SaveRepair.Run(odd);
        check("progress from before there was a trailer is taken as it is, one that makes no sense is left out", none.Count == 0 && old.Player.Money == 5 && !old.Trailer.Placed && said.Contains("trailer") && !odd.Trailer.Placed && odd.Vehicles[0].X == 4f, string.Join(", ", said));
    }

    /// <summary>The state of the folder after each step of a write that was stopped there.</summary>
    private static void Interrupted(Action<string, bool, string> check)
    {
        SaveFile done = With("older", "old", "new");
        byte[] older = File.ReadAllBytes(With("older").Main), old = File.ReadAllBytes(done.Backup), next = File.ReadAllBytes(done.Main);
        string failed = "";
        int stops = 0;
        void Stop(string where, string expected, byte[] main, byte[] unfinished, byte[] backup)
        {
            stops++;
            SaveFile file = New();
            if (main != null) File.WriteAllBytes(file.Main, main);
            if (unfinished != null) File.WriteAllBytes(file.Unfinished, unfinished);
            if (backup != null) File.WriteAllBytes(file.Backup, backup);
            // Newer dates on older files: only the number inside may count.
            if (backup != null) File.SetLastWriteTimeUtc(file.Backup, DateTime.UtcNow.AddHours(5));
            if (main != null) File.SetLastWriteTimeUtc(file.Main, DateTime.UtcNow.AddHours(2));
            SaveReading found = Read(file);
            SaveReading second = Again(file); // stopped again straight after recovering
            var after = New(Path.GetDirectoryName(file.Main));
            Read(after);
            after.Write("after");
            string kept = File.Exists(file.Backup) ? Again(file).Text + "/" + File.ReadAllText(file.Backup).Split('\n')[1] : Again(file).Text + "/";
            if (found.Text != expected || found.Older || second.Text != expected || kept != "after/" + expected) failed += $"{where}: {found.Text}, {second.Text}, {kept}; ";
        }
        for (int length = 0; length < next.Length; length++) Stop($"after {length} bytes", "old", old, next.Take(length).ToArray(), older);
        Stop("new one whole", "new", old, next, older);
        Stop("backup deleted", "new", old, next, null);
        Stop("old one moved", "new", null, next, old);
        Stop("done", "new", next, null, old);
        Stop("a forgotten older new file", "new", next, older, old);
        Stop("only half a first save", null, null, next.Take(9).ToArray(), null);
        check("stopped anywhere while saving: the newest whole save counts, also after the next save", failed.Length == 0, failed.Length == 0 ? $"{stops} places" : failed);
    }

    private static void Writer(Action<string, bool, string> check)
    {
        SaveFile file = With("start");
        var writer = new SaveWriter(file, "start");
        for (int i = 0; i < 200; i++) writer.Queue("save " + i);
        writer.Flush();
        check("many saves at once: the last one is on the disk", Again(file).Text == "save 199" && writer.TakeProblem() == null, $"{writer.Writes} writes for 200 saves");
        int writes = writer.Writes;
        writer.Queue("save 199");
        writer.Flush();
        check("the same again is not written", writer.Writes == writes, "");
        writer.Queue("a");
        writer.Queue("save 199");
        writer.Flush();
        check("going back to an earlier state is written", Again(file).Text == "save 199", "");

        // One thread hands over states while others wait for the disk, as a pause does during an autosave.
        long last = 0;
        bool backwards = false, stop = false;
        var waiting = Enumerable.Range(0, 3).Select(_ => System.Threading.Tasks.Task.Run(() => { while (!System.Threading.Volatile.Read(ref stop)) writer.Flush(); })).ToArray();
        for (int i = 1; i <= 1500; i++)
        {
            writer.Queue("state " + i);
            if (i % 50 != 0) continue;
            writer.Flush();
            string text = File.ReadAllText(file.Main).Split('\n')[1];
            long on = long.Parse(text.Split(' ')[1]);
            backwards |= on < last || on != i;
            last = on;
        }
        System.Threading.Volatile.Write(ref stop, true);
        System.Threading.Tasks.Task.WaitAll(waiting);
        writer.Flush();
        check("an older save never lands on a newer one, and none is missing after waiting", !backwards && Again(file).Text == "state 1500" && writer.TakeProblem() == null, $"{writer.Writes - writes} writes for 1500 states");

        if (OperatingSystem.IsWindows() || Environment.UserName == "root") return;
        string folder = Path.GetDirectoryName(file.Main), state = All(file);
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        writer.Queue("refused");
        writer.Flush();
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        string problem = writer.TakeProblem();
        bool untouched = All(file) == state;
        writer.Queue("refused");
        writer.Flush();
        check("a refused write leaves the saves alone, is told once and tried again", problem != null && untouched && writer.TakeProblem() == null && Again(file).Text == "refused", problem ?? "");
    }

    private static void Old(Action<string, bool, string> check)
    {
        var jobs = new Jobs(Land.Create(On.List), UnityAsset.Read<CargoList>("Content/Cargo", "list"), UnityAsset.Read<WorkList>("Content/Work", "list"));
        string[] ids = jobs.All.Select(j => j.Id).ToArray(), routes = jobs.Land.Routes.Select(r => r.Id).ToArray();
        check("every job and route has an ID of its own", ids.Distinct().Count() == ids.Length && routes.Distinct().Count() == routes.Length && ids.Concat(routes).All(i => !string.IsNullOrEmpty(i)), string.Join(", ", routes));
        check("every job of the old list still exists", OldProgress.Jobs.All(ids.Contains), string.Join(", ", OldProgress.Jobs.Except(ids)));
        // The names as they were when best results were saved by place in the list.
        string[] names =
        {
            "Food and tools for the loggers", "Logs for the depot", "Fuel for the drill site", "Stone from the quarry",
            "Radio parts for the ridge", "Fuel for the quarry", "Rock samples from the drill site", "Logs for the radio cabin",
        };
        check("old places in the list mean the same jobs", OldProgress.Jobs.Select(id => jobs.All.First(j => j.Id == id).Name).SequenceEqual(names), "");

        var old = new OldProgress { Money = 1240, Done = 3, Best = new[] { 440, 0, 0, 590, 0, 0, 0, 700 }, Setup = SaveRepair.Setup(2, SuspensionPreset.All[2].Suspension, 1.4f, 5) };
        SaveData data = old.Convert("truck-1", "6x6", "proving-ground");
        check("old money, results and setup are taken over", data.Player.Money == 1240 && data.Player.JobsDone == 3
            && string.Join(" ", data.Player.Best.Select(b => b.Job + "=" + b.Pay)) == "supplies-camp=440 stone-depot=590 logs-radio=700"
            && data.Vehicles.Single().Setup.Travel == 0.55f && data.Vehicles[0].Setup.Logs == 5 && !data.Vehicles[0].Placed, "");
        check("nothing old is no progress", new OldProgress { Best = new int[8] }.Empty && !old.Empty, "");
        check("the layout version is judged", SaveUpgrade.Judge(new SaveData { Version = SaveData.Newest + 1 }) == SaveState.Newer && SaveUpgrade.Judge(new SaveData()) == SaveState.Good
            && SaveUpgrade.Judge(new SaveData { Version = 0 }) == SaveState.Damaged && SaveUpgrade.Judge(null) == SaveState.Damaged, "");
    }

    private static void Limits(Action<string, bool, string> check)
    {
        SaveData first = JsonSerializer.Deserialize<SaveData>("{\"Version\":1,\"Player\":{\"Money\":50},\"Something\":{\"New\":1}}", Fields);
        List<string> changed = SaveRepair.Run(first);
        check("missing parts get their usual values, unknown ones are left out", first.Player.Money == 50 && first.Player.Best.Count == 0 && first.Job.Id == "" && first.Vehicles.Count == 0 && changed.Count == 0, "");

        SaveData nulls = JsonSerializer.Deserialize<SaveData>("{\"Player\":null,\"Vehicles\":[null,{\"Id\":\"a\",\"Setup\":null,\"Sink\":null}],\"Driving\":null,\"Job\":null,\"Route\":null}", Fields);
        SaveRepair.Run(nulls);
        check("empty parts do no harm", nulls.Player.Money == 0 && nulls.Vehicles.Count == 1 && nulls.Vehicles[0].Setup.Travel == 0.45f && nulls.Vehicles[0].Sink.Length == 0, "");

        var wild = new SaveData();
        wild.Player.Money = -5;
        wild.Vehicles.Add(new VehicleSave
        {
            Id = "truck-1", Placed = true, X = float.NaN, Gears = 9, FuelUsed = -3f, Sink = new[] { 0.1f, float.PositiveInfinity }, Stretch = new[] { 0.01f, 5f, 0f }, Winch = new WinchSave { Hooked = true, Length = float.NaN },
            Setup = new SetupSave { Preset = 77, Travel = -1f, Frequency = 90f, Bump = float.NaN, Rebound = 0.45f, AntiRoll = 0.2f, Pressure = 0f, Logs = -3 },
        });
        wild.Job = new JobSave { Id = "logs-depot", Loaded = true, Condition = 7f, Clock = -1f, Tows = -1, SlidX = float.NaN, SlidZ = 400f, Lashing = -2f };
        changed = SaveRepair.Run(wild);
        VehicleSave v = wild.Vehicles[0];
        check("impossible values are brought inside the limits and named", wild.Player.Money == 0 && !v.Placed && !v.Winch.Hooked && v.Gears == 0 && v.FuelUsed == 0f && v.Sink.Length == 0 && v.Stretch.Length == 0
            && v.Setup.Preset == 0 && v.Setup.Travel == SetupLimits.LeastTravel && v.Setup.Frequency == SetupLimits.MostFrequency && v.Setup.Bump == 0.30f && v.Setup.Pressure == TyreConfig.LowestPressure
            && wild.Job.Condition == 1f && wild.Job.Clock == 0f && wild.Job.Tows == 0 && wild.Job.SlidX == 0f && wild.Job.SlidZ == 20f && wild.Job.Lashing == 0f, string.Join(", ", changed));

        WinchSave Cable(float[] around)
        {
            var data = new SaveData();
            data.Vehicles.Add(new VehicleSave { Id = "truck-1", Winch = new WinchSave { Hooked = true, Length = 12f, Around = around } });
            SaveRepair.Run(data);
            return data.Vehicles[0].Winch;
        }
        check("a cable from before it could bend stays hooked, straight", Cable(null).Hooked && Cable(null).Around.Length == 0 && Cable(new[] { 1f, 2f, 1f, 0.4f }).Around.Length == 4, "");
        check("a cable with a broken way comes off", !Cable(new[] { 1f, 2f, 1f }).Hooked && !Cable(new[] { 1f, float.NaN, 1f, 0f }).Hooked, "");

        bool allInside = true;
        foreach (SuspensionPreset preset in SuspensionPreset.All)
        {
            var data = new SaveData();
            data.Vehicles.Add(new VehicleSave { Id = "a", Setup = SaveRepair.Setup(0, preset.Suspension, preset.Pressure, 7) });
            allInside &= SaveRepair.Run(data).Count == 0;
        }
        check("every ready-made setup is inside the limits", allInside, "");

        var random = new Random(5);
        string text = JsonSerializer.Serialize(Example(), Fields);
        int failed = 0;
        for (int i = 0; i < 2000; i++)
        {
            char[] letters = text.ToCharArray();
            for (int k = 0; k < 3; k++) letters[random.Next(letters.Length)] = (char)random.Next(32, 127);
            SaveData read;
            try { read = JsonSerializer.Deserialize<SaveData>(new string(letters), Fields); }
            catch (JsonException) { continue; } // counts as damaged
            try { SaveRepair.Run(read); SaveUpgrade.Run(read); }
            catch (Exception) { failed++; }
        }
        check("2000 scrambled saves are repaired or refused, never a crash", failed == 0, $"{failed} crashes");
    }

    private static SaveData Example()
    {
        var data = new SaveData { Driving = "truck-1", Job = new JobSave { Id = "radio-ridge", Vehicle = "truck-1", Loaded = true, Condition = 0.83f, Clock = 61.5f, Tows = 2 } };
        data.Player = new PlayerSave { Money = 900, JobsDone = 2, Best = { new BestSave { Job = "logs-depot", Pay = 460 } } };
        data.Vehicles.Add(new VehicleSave
        {
            Id = "truck-1", Type = "6x6", Map = "proving-ground", Placed = true, X = 12.25f, Y = 1.5f, Z = -8f, TurnY = 0.6f, TurnW = 0.8f, AllWheelDrive = true, Gears = 1,
            Sink = new[] { 0.1f, 0.2f, 0.3f, 0.3f, 0.4f, 0.44f },
            Stretch = new[] { 0.01f, -0.02f, 0f, 0.01f, 0.02f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f },
            Winch = new WinchSave { Hooked = true, AnchorX = 5.5f, AnchorZ = 101f, HookX = 5.3f, HookY = 1f, HookZ = 100.8f, Length = 21.4f },
            Setup = SaveRepair.Setup(3, SuspensionPreset.All[3].Suspension, 1f, 0),
        });
        return data;
    }

    private static void Job(Action<string, bool, string> check)
    {
        SaveData data = Example();
        string text = JsonSerializer.Serialize(data, Fields);
        SaveData back = JsonSerializer.Deserialize<SaveData>(text, Fields);
        check("everything goes in and comes out the same", SaveRepair.Run(back).Count == 0 && JsonSerializer.Serialize(back, Fields) == text, $"{text.Length} letters");

        var jobs = new Jobs(Land.Create(On.List), UnityAsset.Read<CargoList>("Content/Cargo", "list"), UnityAsset.Read<WorkList>("Content/Work", "list"));
        Offroad.Core.Job job = jobs.All.First(j => j.Id == back.Job.Id);
        var delivery = new Delivery { Money = back.Player.Money, Done = back.Player.JobsDone };
        delivery.Resume(job, back.Job.Loaded, back.Job.Condition, back.Job.Clock, back.Job.Tows);
        check("a job on the road goes on where it was", delivery.Stage == Stage.Carrying && delivery.Goal == job.To && delivery.State.Condition == 0.83f && delivery.Clock == 61.5f && delivery.Tows == 2, "");
        delivery.Handle(job.To.X, job.To.Z, 0f);
        for (int i = 0; i < 500; i++) delivery.Step(job.To.X, job.To.Z, 0f, 0.01f);
        int pay = (int)MathF.Round(job.Pay * 0.83f), expected = pay + job.Bonus - (int)MathF.Round(job.Pay * 0.2f);
        check("... and pays once, for the damage, bonus and tows it had", delivery.Last.Total == expected && delivery.Money == 900 + expected && delivery.Done == 3 && delivery.Stage == Stage.Free, $"{delivery.Last.Total} of {job.Pay} + {job.Bonus}");

        Stop at = job.To;
        for (int i = 0; i < 500; i++) { delivery.Handle(at.X, at.Z, 0f); delivery.Step(at.X, at.Z, 0f, 0.01f); }
        check("... and waiting there longer pays nothing more", delivery.Money == 900 + expected && delivery.Done == 3, "");
        delivery.Resume(job, false, 1f, 0f, 0);
        check("a job without cargo goes on to the pickup", delivery.Stage == Stage.ToPickup && delivery.Goal == job.From && delivery.State == null && delivery.Last == null, "");

        Restarts(check, jobs);
        Cable(check);
        Depth(check);
    }

    /// <summary>
    /// Plays whole jobs and restarts the game after every single step of 0.1 s, always from what a save holds. Money, damage,
    /// tows and time must come out as without restarting; only loading and unloading begin again.
    /// </summary>
    private static void Restarts(Action<string, bool, string> check, Jobs jobs)
    {
        string failed = "";
        foreach (Offroad.Core.Job job in jobs.All)
            for (int restart = -1; restart < 260; restart++)
            {
                var d = new Delivery { Money = 100, Done = 1 };
                d.Take(job);
                bool tipped = false;
                int step = 0, paid = 0;
                for (float drive = 0f; step < 400 && d.Stage != Stage.Free; step++)
                {
                    bool carrying = d.Stage == Stage.Carrying;
                    // Drives for ten seconds with one bad bump and one tow, then stands at the goal.
                    if (carrying && drive < 10f) drive += 0.1f;
                    Stop place = !d.HasCargo ? job.From : drive < 10f ? null : job.To;
                    float x = place == null ? 9999f : place.X, z = place == null ? 9999f : place.Z;
                    if (carrying && !tipped && drive > 5f) { tipped = true; d.Towed(); for (int i = 0; i < 10; i++) d.State.Step(0f, 0f, 3.2f, 0.01f); }
                    if (place != null) d.Handle(x, z, 0f);
                    d.Step(x, z, place == null ? 5f : 0f, 0.1f);
                    if (d.Last != null) paid++;
                    if (step != restart) continue;
                    var saved = JsonSerializer.Deserialize<JobSave>(JsonSerializer.Serialize(new JobSave { Id = d.Job?.Id ?? "", Loaded = d.HasCargo, Condition = d.State?.Condition ?? 1f, Clock = d.Clock, Tows = d.Tows }, Fields), Fields);
                    var next = new Delivery { Money = d.Money, Done = d.Done };
                    Offroad.Core.Job again = jobs.All.FirstOrDefault(j => j.Id == saved.Id);
                    if (again != null) next.Resume(again, saved.Loaded, saved.Condition, saved.Clock, saved.Tows);
                    d = next;
                }
                string result = $"{d.Money} {d.Done} {d.Stage}";
                if (restart < 0) Expected = result;
                if (result != Expected || d.Done != 2) failed += $"{job.Id} at {restart}: {result}, not {Expected}; ";
            }
        check("a restart at any moment of any job changes neither pay nor damage nor tows", failed.Length == 0, failed.Length == 0 ? $"{jobs.All.Length} jobs, 260 moments each" : failed.Substring(0, Math.Min(300, failed.Length)));

        // Cargo that was lost is gone: the job is over, so a save holds no job and no pay.
        Offroad.Core.Job lost = jobs.All[0];
        var delivery = new Delivery { Money = 100 };
        delivery.Resume(lost, true, 0.3f, 10f, 0);
        for (int i = 0; i < 200; i++) delivery.State?.Step(0f, 1f, 0f, 0.01f);
        delivery.Step(0f, 0f, 0f, 0.01f);
        check("lost cargo leaves no job behind and no pay", delivery.Job == null && delivery.Money == 100 && delivery.Done == 0 && delivery.Last.Lost, "");
        delivery.Resume(lost, true, 1f, 10f, 0);
        delivery.Handle(lost.To.X, lost.To.Z, 0f);
        for (int i = 0; i < 200; i++) delivery.State.Step(0f, 1f, 0f, 0.01f);
        for (int i = 0; i < 500; i++) delivery.Step(lost.To.X, lost.To.Z, 0f, 0.01f);
        check("cargo lost while unloading is not paid", delivery.Money == 100 && delivery.Last != null && delivery.Last.Lost, "");
        var spent = new SaveData { Job = new JobSave { Id = lost.Id, Loaded = true, Condition = 0f } };
        SaveRepair.Run(spent);
        check("a save cannot bring destroyed cargo back", spent.Job.Id == "", "");
    }

    private static string Expected;

    private static void Cable(Action<string, bool, string> check)
    {
        WinchConfig config = VehicleTests.Heavy.Winch.Motor;
        var live = new WinchModel(config);
        live.Hook(20f);
        for (int i = 0; i < 100; i++) live.Step(20f, 0f, 1f, 0.01f);
        for (int i = 0; i < 100; i++) live.Step(20f, 0f, 0f, 0.01f);
        var back = new WinchModel(config);
        bool fits = back.Restore(live.Length, 20f);
        float first = back.Tension;
        back.Step(20f, 0f, 0f, 0.01f);
        check("a tight cable holds again with the same pull from the first step", fits && MathF.Abs(back.Tension - live.Tension) < 50f && MathF.Abs(first - live.Tension) < 50f && live.Tension > 40000f, $"{live.Tension / 1000f:0.0} and {back.Tension / 1000f:0.0} kN");
        var loose = new WinchModel(config);
        loose.Restore(25f, 20f);
        loose.Step(20f, 0f, 0f, 0.01f);
        check("a loose cable stays loose", loose.Length == 25f && loose.Tension == 0f, "");
        check("cables that cannot be are refused", !back.Restore(10f, 20f) && !back.Restore(41f, 20f) && !back.Restore(1f, 1f) && !back.Restore(float.NaN, 20f) && !back.Restore(20f, float.NaN), "");
    }

    private static void Depth(Action<string, bool, string> check)
    {
        bool same = true;
        foreach (float pressure in new[] { 1f, 2.4f, 3.2f })
            foreach (Surface ground in new[] { On.Mud, On.DeepMud, On.Sand, On.Snow, On.WetEarth, On.Grass, On.Gravel })
            {
                TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
                tyre.Pressure = pressure;
                var wheel = new Wheel { Grounded = true, Surface = ground, Load = 17000f, SlipSpeed = 9f };
                for (int i = 0; i < 6000; i++) TyreModel.StepSink(tyre, wheel, 17000f, 0.01f);
                same &= MathF.Abs(wheel.Sink - TyreModel.MostSink(tyre, ground)) < 0.002f;
            }
        check("the deepest a wheel may be put back is what digging reaches", same, "7 grounds, 3 pressures");

        // The balance of a restored truck is worked out before the first step, so both ways must give the same force.
        float most = 0f;
        foreach (Surface ground in new[] { On.Mud, On.Sand, On.Grass, On.Ice })
            foreach (float load in new[] { 2000f, 15000f, 40000f })
                foreach (float stretch in new[] { -0.15f, -0.02f, 0f, 0.01f, 0.08f })
                {
                    TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
                    tyre.Pressure = 1.4f;
                    var wheel = new Wheel { Grounded = true, Surface = ground, Load = load, Sink = 0.2f, RutAhead = 0.1f, Stretch = (stretch, 0.5f * stretch, -stretch) };
                    (float along, float side) = TyreModel.Standing(tyre, wheel);
                    TyreModel.Step(tyre, wheel, 0.001f);
                    most = MathF.Max(most, MathF.Max(MathF.Abs(along - wheel.StepLong - wheel.StepGround), MathF.Abs(side - wheel.StepLat)));
                }
        check("a standing tyre holds with the force of the next step", most < 1f, $"at most {most:0.000} N off, 4 grounds, 3 loads, 5 stretches");
    }
}
