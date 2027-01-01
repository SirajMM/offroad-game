using System;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Reads the game's state from the parts that hold it, and gives it back at the next start. Those parts do not know about
    /// saving; the rules about files and damage are in Offroad.Saving. See docs/save-system.md.
    /// </summary>
    [DefaultExecutionOrder(100)] // starts after the parts it restores, before the first physics step
    public class GameSave : MonoBehaviour
    {
        private const string Truck = "truck-1";
        private const string Stuck = "stuck-1";  // the truck to pull out, on trial
        private const string OldType = "heavy-6x6"; // the only truck there was up to version 0.1

        public TruckController truck;
        public TruckSetup setup;
        public Winch winch;
        public TruckInput input;
        public RouteGuide guide;
        public DeliveryRun run;
        /// <summary>Null in releases, while the trailer is on trial.</summary>
        public TrailerUse trailer;
        /// <summary>Null in releases, while the fuel tank is on trial.</summary>
        public DriveTrials trials;
        /// <summary>Null in releases, while the truck to pull out is on trial.</summary>
        public StuckTruck stuck;
        [Tooltip("Longest time without a save while something changes, s.")]
        public float every = 30f;

        private const float Retry = 3f;          // s between tries to reach the files
        // How hard the truck may start to move after a restart, g, before it is set down anew. Set by judgement.
        private const float StartStill = 0.05f, StartOnCable = 0.25f;
        private const float Damage = 0.05f;      // of the cargo's condition; more than this is saved at once

        private string Map => guide.land.Id;
        private string _name; // of the file, one for each land

        private SaveFile _file;
        private SaveData _data;
        private SaveWriter _writer;
        private float _next, _condition;
        private bool _asked, _waiting;

        // For the tests: writes since the start; how long the last save took, ms: on the disk, from asking until it was there, to
        // collect the values, and to turn them into text.
        public int Writes => _writer == null ? 0 : _writer.Writes;
        public double LastWrite => _writer == null ? 0.0 : _writer.LastWrite;
        public double LastDone => _writer == null ? 0.0 : _writer.LastDone;
        public double LastCollect { get; private set; }
        public double LastText { get; private set; }
        /// <summary>False while the saved progress cannot be read or must not be touched.</summary>
        public bool Saving => _writer != null;
        /// <summary>The progress is put aside and empty; whoever keeps something beside it does the same.</summary>
        public event Action StartedOver;
        /// <summary>The game goes on from progress of an earlier session.</summary>
        public bool Restored { get; private set; }

        private void Start()
        {
            if (!SavedProgress.On) return;
            _name = SavedProgress.File("progress", guide.land);
            _file = new SaveFile(SavedProgress.Folder ?? Application.persistentDataPath, _name);
            Load();
            run.Changed += Ask;
            setup.Closed += Ask;
            if (trailer != null) trailer.Settled += Ask;
            if (stuck != null) stuck.Tell += Ask;
        }

        private void OnDestroy()
        {
            _writer?.Flush();
            if (run != null) run.Changed -= Ask;
            if (setup != null) setup.Closed -= Ask;
            if (trailer != null) trailer.Settled -= Ask;
            if (stuck != null) stuck.Tell -= Ask;
        }

        // One place decides, once a frame and after all physics steps of that frame, so the values fit together and several
        // reasons in one frame make one save.
        private void LateUpdate()
        {
            if (_waiting && Time.unscaledTime >= _next) Load();
            if (_writer == null) return;
            string problem = _writer.TakeProblem();
            if (problem != null)
            {
                Debug.LogError("Progress could not be saved: " + problem);
                Notice.Show("Progress could not be saved. Is the phone's storage full?");
            }
            CargoState cargo = run.Delivery.State;
            if (_asked || Time.unscaledTime >= _next || (cargo != null && cargo.Condition < _condition - Damage)) Save();
        }

        // Unity: Android may end the app at any time after a pause, without calling OnApplicationQuit.
        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        // Comes with a pause, before or after it, but also alone when a message covers the game.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Save();
        }

        private void OnApplicationQuit() => SaveNow();

        private void Ask() => _asked = true;
        private void Ask(string told) => _asked = true;

        /// <summary>Saves without holding up the picture. Writes nothing when nothing has changed.</summary>
        public void Save()
        {
            if (_writer == null) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _asked = false;
            _next = Time.unscaledTime + every;
            Collect();
            LastCollect = clock.Elapsed.TotalMilliseconds;
            string text = JsonUtility.ToJson(_data); // from here on it is only text, so another thread may have it
            LastText = clock.Elapsed.TotalMilliseconds - LastCollect;
            _writer.Queue(text);
        }

        /// <summary>Saves and returns when it is on the disk.</summary>
        public void SaveNow()
        {
            Save();
            _writer?.Flush();
        }

        /// <summary>Saves before the game goes on on another map.</summary>
        /// <returns>Null, or why it is not on the disk. Null too when nothing is kept in this session; the player was told.</returns>
        public string Leave()
        {
            SaveNow();
            return _writer?.TakeProblem();
        }

        /// <summary>
        /// Puts the progress aside as a copy beside its file and writes an empty one, which the next start of the scene finds. This
        /// one saves nothing any more after that.
        /// </summary>
        /// <returns>Null, or why not; then the progress is as it was.</returns>
        public string StartOver()
        {
            if (_writer == null) return "the saved progress cannot be read or written right now.";
            SaveNow();
            string problem = _writer.TakeProblem();
            if (problem != null) return problem;
            try
            {
                // With its first line, so it is a whole save: under its old name the game would take it again.
                string copy = Path.Combine(Path.GetDirectoryName(_file.Main), $"{_name}-before-{DateTime.Now:yyyy-MM-dd-HHmmss}.save");
                File.Copy(_file.Main, copy, true);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { return error.Message; }
            _writer.Queue(JsonUtility.ToJson(new SaveData()));
            _writer.Flush();
            problem = _writer.TakeProblem();
            if (problem != null) return problem;
            _writer = null;
            StartedOver?.Invoke();
            return problem;
        }

        /// <summary>The parts on the truck in the saved game, by ID. Whether the truck has them is another question: the garage is on trial.</summary>
        public string[] Parts => _data?.Vehicle(Truck)?.Parts ?? Array.Empty<string>();

        /// <summary>The same before the scene is built, because a truck is built with its parts. Reads only.</summary>
        /// <param name="type">The kind of truck there will be; parts of another one are not for it.</param>
        /// <param name="land">Each has progress of its own, so also a truck of its own.</param>
        public static string[] ReadParts(string type, Land land)
        {
            VehicleSave v = Peek(land.Id)?.Vehicle(Truck);
            return v != null && v.Type == type ? v.Parts : Array.Empty<string>();
        }

        /// <summary>In the progress of the map that is not open now, the cargo of a job lies on the trailer. Reads only.</summary>
        public bool CargoOnTrailerElsewhere()
        {
            JobSave job = Peek(Map == Land.Usual ? Land.Large : Land.Usual)?.Job;
            return job != null && job.Id != "" && job.Loaded && job.OnTrailer;
        }

        /// <summary>The newest progress of a map as it would be opened, or null. Changes nothing on the disk.</summary>
        private static SaveData Peek(string map)
        {
            if (!SavedProgress.On) return null;
            string name = SavedProgress.File("progress", map);
            string text = new SaveFile(SavedProgress.Folder ?? Application.persistentDataPath, name).Newest(t => SaveUpgrade.Judge(Parse(t)));
            if (text == null) return null;
            SaveData data = Parse(text);
            SaveUpgrade.Run(data);
            SaveRepair.Run(data);
            return data;
        }

        /// <summary>Saves everything as it is now, with other parts on the truck. They are on it once the scene is built again.</summary>
        /// <returns>Null, or why not; then the saved parts are as they were.</returns>
        public string Fit(string[] parts)
        {
            if (_writer == null) return "the saved progress cannot be read or written right now.";
            Collect();
            VehicleSave v = _data.Vehicle(Truck);
            string[] before = v.Parts;
            v.Parts = parts;
            SaveNow();
            string problem = _writer.TakeProblem();
            if (problem == null) return null;
            v.Parts = before;
            _asked = true;
            return problem;
        }

        /// <summary>Finds the newest usable progress and gives it back to the game. Without a clear answer nothing is written.</summary>
        private void Load()
        {
            SaveReading found = _file.Read(text => SaveUpgrade.Judge(Parse(text)));
            bool again = _waiting;
            _waiting = found.State == SaveState.Unreachable;
            if (!again || !_waiting) foreach (string problem in found.Problems) Debug.LogWarning("Saved progress: " + problem);
            if (!found.MayWrite)
            {
                _next = Time.unscaledTime + Retry;
                if (again && _waiting) return;
                Debug.LogError("Saved progress is left alone and nothing is saved: " + (_waiting ? "it cannot be read now. Trying again." : "it comes from a newer game."));
                Notice.Show(_waiting ? "Your progress cannot be read right now. The game keeps trying. Until then nothing is saved."
                    : "Your progress comes from a newer version of the game. Update the game to go on with it. Nothing is saved until then.");
                return;
            }

            SaveData data;
            if (found.State == SaveState.Good)
            {
                data = Parse(found.Text);
                SaveUpgrade.Run(data);
                Restored = true;
            }
            else
            {
                // Version 0.1 had only the usual land; on another one there is nothing to take over.
                OldProgress old = Map == Land.Usual ? ReadOld(SavedProgress.OldKeys) : new OldProgress();
                data = old.Empty ? new SaveData() : old.Convert(Truck, OldType, Map);
                Restored = !old.Empty;
            }
            if (found.State == SaveState.Damaged) Notice.Show("Your saved progress was damaged and could not be read. A copy of it was kept.");
            else if (found.Older) Notice.Show("The last save was damaged. The one before it is used.");
            else if (again) Notice.Show("Your progress is back.");
            List<string> changed = SaveRepair.Run(data);
            if (changed.Count > 0) Debug.LogWarning("Saved progress had impossible values, now inside their limits: " + string.Join(", ", changed));
            _data = data;
            if (trailer != null) trailer.Give(data.Trailer); // the truck has to know what pulls at it
            Restore();
            if (trailer != null) trailer.PutBack();
            _writer = new SaveWriter(_file, found.Text);
            _asked = true; // takes over old progress and repairs at once
        }

        private static SaveData Parse(string text)
        {
            try { return JsonUtility.FromJson<SaveData>(text); }
            catch (ArgumentException) { return null; }
        }

        /// <summary>Progress up to version 0.1, from PlayerPrefs. It stays there, so an older game still finds it.</summary>
        private static OldProgress ReadOld(string keys)
        {
            var old = new OldProgress { Money = PlayerPrefs.GetInt(keys + "Jobs.Money", 0), Done = PlayerPrefs.GetInt(keys + "Jobs.Done", 0), Best = new int[OldProgress.Jobs.Length] };
            for (int i = 0; i < old.Best.Length; i++) old.Best[i] = PlayerPrefs.GetInt(keys + "Jobs.Best." + i, 0);
            if (!PlayerPrefs.HasKey(keys + "Setup.Travel")) return old;
            SuspensionConfig usual = SuspensionPreset.All[0].Suspension;
            float Value(string name, float standard) => PlayerPrefs.GetFloat(keys + "Setup." + name, standard);
            old.Setup = new SetupSave
            {
                Preset = PlayerPrefs.GetInt(keys + "Setup.Preset", 0), Travel = Value("Travel", usual.Travel), Frequency = Value("Frequency", usual.Frequency),
                Bump = Value("Bump", usual.BumpDamping), Rebound = Value("Rebound", usual.ReboundDamping), AntiRoll = Value("AntiRoll", usual.AntiRoll),
                Pressure = Value("Pressure", SuspensionPreset.All[0].Pressure), Logs = PlayerPrefs.GetInt(keys + "Setup.Logs", 7),
            };
            return old;
        }

        // The order matters: springs and weight first, then the place, then what depends on the place. All of it happens before
        // the first physics step.
        private void Restore()
        {
            PlayerSave player = _data.Player;
            run.SetProgress(player.Money, player.JobsDone, id => player.Best.Find(b => b.Job == id)?.Pay ?? 0);

            VehicleSave v = _data.Vehicle(_data.Driving);
            if (v != null && v.Type != truck.type)
            {
                Debug.LogWarning($"Saved progress: there is no truck of type \"{v.Type}\".");
                v = null;
            }
            winch.Unhook();
            JobSave saved = _data.Job;
            Job job = Array.Find(run.jobs.All, j => j.Id == saved.Id);
            if (job == null && saved.Id != "") Debug.LogWarning($"Saved progress: there is no job \"{saved.Id}\" any more.");
            run.Resume(null, false, 1f, 0f, 0); // an empty bed
            if (v != null)
            {
                SetupSave s = v.Setup;
                setup.Use(s.Preset, new SuspensionConfig { Travel = s.Travel, Frequency = s.Frequency, BumpDamping = s.Bump, ReboundDamping = s.Rebound, AntiRoll = s.AntiRoll }, s.Pressure);
                setup.SetLogs(s.Logs);
            }
            bool towed = saved.OnTrailer && job != null && saved.Loaded && trailer != null && Options.Is(Option.Trailer);
            if (saved.OnTrailer && !towed) _data.Trailer.Load = 0f; // no such job, or no trailer in this game: then the cargo is on the truck
            if (job != null) run.Resume(job, saved.Loaded, saved.Condition, saved.Clock, saved.Tows, towed);
            if (job != null && saved.Loaded && !towed) run.bed.Lay(saved.SlidX, saved.SlidZ, saved.Lashing);
            _condition = saved.Condition;
            if (v != null && trials != null) trials.Burned = v.FuelUsed; // it may weigh something

            // The stuck truck first: the player's may hang on it. How it stands is judged after that, with the pull of the cable.
            VehicleSave other = stuck != null ? _data.Vehicle(Stuck) : null;
            if (other != null && other.Placed && (other.Map != Map || !OnLand(other)))
            {
                Debug.LogWarning("Saved progress: the stuck truck's place is not on this land, so it stands where it was found.");
                other.Placed = false;
            }
            if (stuck != null) stuck.Give(other);
            if (v != null && v.Placed && v.Map == Map) Place(v);
            string off = stuck != null ? stuck.PutBack(winch) : null;
            if (off != null) CableOff(off, v);
            if (v != null) input.Restore(v.AllWheelDrive, v.DiffLock, v.Handbrake, (GearMode)v.Gears);
            int route = Array.FindIndex(guide.land.Routes, r => r.Id == _data.Route.Id);
            guide.Progress.Resume(route, route >= 0 ? _data.Route.Driven : 0f, route >= 0 && _data.Route.Finished);
        }

        private void Place(VehicleSave v)
        {
            var place = new Vector3(v.X, v.Y, v.Z);
            if (!OnLand(v))
            {
                Debug.LogWarning("Saved progress: the truck's place is not on this land, so it stands at the start.");
                return;
            }
            guide.Ground(place);
            var turn = new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW).normalized;
            Vector3 start = truck.transform.position;
            float startYaw = truck.transform.eulerAngles.y;
            truck.Restore(place, turn, v.Sink);
            WinchSave w = v.Winch;
            string loose = !w.Hooked ? null : HookAgain(w);
            // While the cable holds, a little unrest is better than letting it go.
            if (trailer != null) truck.Towed = (turn * trailer.Pull, place + turn * TrailerBuilder.Hitch);
            string Stand() => truck.Hold(winch.Pull, winch.PullPoint, v.Stretch, loose == null ? v.Load : Array.Empty<float>(), v.Mass, winch.Hooked ? StartOnCable : StartStill);
            string problem = Stand();
            if (problem != null)
            {
                if (truck.GivingTyres && LetDown(v, ref loose)) problem = null;
            }
            else if (winch.Hooked && truck.CarriedOtherwise(v.Load, winch.Pull, winch.PullPoint, StartStill) && !LetDown(v, ref loose))
            {
                // Then a little unrest on the cable is still better than letting it go.
                truck.Restore(place, turn, v.Sink);
                winch.Unhook();
                loose = HookAgain(w);
                problem = Stand();
            }
            truck.Towed = default;
            if (problem != null)
            {
                Debug.LogWarning($"Saved progress: the truck cannot stand as it did, {problem}. It is set down there on the ground of today.");
                // A cable only fits a truck that stands exactly where it stood.
                if (winch.Hooked) loose = "the truck does not stand where it did";
                winch.Unhook();
                SetDown(place, turn, start, startYaw);
                run.Moved();
            }
            if (loose != null) CableOff(loose, v);
        }

        private string HookAgain(WinchSave w)
            => winch.Restore(new Vector3(w.AnchorX, w.AnchorY, w.AnchorZ), new Vector3(w.HookX, w.HookY, w.HookZ), w.Length, w.Around, stuck != null ? stuck.Hooks : null);

        /// <summary>
        /// A file from tyres that do not give way, opened on tyres that do: the truck stands a little too high, by what these flatten. It comes down where it is, and the cable stays round what it was made fast to, as long as it was.
        /// </summary>
        /// <returns>False when it cannot, or when the cable does not fit there. It then stands somewhere near, and the cable may be off.</returns>
        private bool LetDown(VehicleSave v, ref string loose)
        {
            string problem = truck.LetDown(winch.Pull, winch.PullPoint, v.Stretch);
            if (problem == null && winch.Hooked)
            {
                winch.Unhook(); // so that its pull is that of the place where the truck stands now
                problem = loose = HookAgain(v.Winch);
            }
            problem ??= truck.Hold(winch.Pull, winch.PullPoint, truck.Stretched(), Array.Empty<float>(), 0f, winch.Hooked ? StartOnCable : StartStill);
            if (problem == null) return true;
            Debug.LogWarning($"Saved progress: the truck cannot be let down where it stood, {problem}.");
            return false;
        }

        /// <summary>The land may have changed since. The test hills stand on it, up to 14 m high.</summary>
        private bool OnLand(VehicleSave v)
        {
            Land land = guide.land;
            return !(v.X < land.MinX || v.X > land.MaxX || v.Z < land.MinZ || v.Z > land.MaxZ || v.Y > land.Height(v.X, v.Z) + 30f);
        }

        private static void CableOff(string why, VehicleSave v)
        {
            Debug.LogWarning($"Saved progress: the winch is not hooked, {why}.");
            Notice.Show("The winch cable could not be hooked again. The parking brake is on.");
            v.Handbrake = true;
        }

        /// <summary>Stands the truck where it was, or beside it when something is there now, or else where a new game starts.</summary>
        private void SetDown(Vector3 place, Quaternion turn, Vector3 start, float startYaw)
        {
            foreach (float away in new[] { 0f, 4f, 8f, 12f })
                foreach (Vector3 way in away == 0f ? new[] { Vector3.zero } : new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.left })
                {
                    string problem = truck.SetDown(place + turn * way * away, turn);
                    if (problem == null) return;
                    Debug.LogWarning($"Saved progress: {away:0} m {(away == 0f ? "away" : way.ToString("0"))} it cannot stand, {problem}.");
                }
            truck.MoveTo(start, startYaw);
        }

        private void Collect()
        {
            PlayerSave player = _data.Player;
            player.Money = run.Delivery.Money;
            player.JobsDone = run.Delivery.Done;
            for (int i = 0; i < run.jobs.All.Length; i++)
            {
                if (run.Best(i) <= 0) continue;
                string id = run.jobs.All[i].Id;
                BestSave best = player.Best.Find(b => b.Job == id);
                if (best == null) player.Best.Add(best = new BestSave { Job = id });
                best.Pay = run.Best(i);
            }

            VehicleSave v = _data.Vehicle(Truck);
            if (v == null) _data.Vehicles.Add(v = new VehicleSave { Id = Truck });
            _data.Driving = Truck;
            v.Type = truck.type;
            v.Map = Map;
            CollectPlace(v);
            DriverInput driver = input.Switches;
            v.AllWheelDrive = driver.AllWheelDrive;
            v.DiffLock = driver.DiffLock;
            v.Handbrake = driver.Handbrake;
            v.Gears = (int)driver.Mode;
            if (trials != null && trials.Tank != null) v.FuelUsed = Mathf.Round(trials.Tank.Used * 10f) / 10f; // an engine at idle does not make a new file every time
            SuspensionConfig s = truck.suspension;
            v.Setup.Preset = setup.Preset;
            v.Setup.Travel = s.Travel; v.Setup.Frequency = s.Frequency; v.Setup.Bump = s.BumpDamping; v.Setup.Rebound = s.ReboundDamping; v.Setup.AntiRoll = s.AntiRoll;
            v.Setup.Pressure = truck.tyre.Pressure;
            v.Setup.Logs = setup.Logs;

            Delivery now = run.Delivery;
            JobSave job = _data.Job;
            job.Id = now.Job != null ? now.Job.Id : "";
            job.Vehicle = now.Job != null ? Truck : "";
            job.Loaded = now.HasCargo;
            job.Condition = _condition = now.State != null ? now.State.Condition : 1f;
            job.Clock = now.Clock;
            job.Tows = now.Tows;
            job.OnTrailer = now.HasCargo && run.OnTrailer;
            LooseLoad loose = now.HasCargo && !run.OnTrailer ? truck.Loose : null;
            job.SlidX = loose != null ? loose.X : 0f;
            job.SlidZ = loose != null ? loose.Z : 0f;
            job.Lashing = loose != null ? loose.Lashing : 1f;

            _data.Route.Id = guide.Progress.Chosen >= 0 ? guide.land.Routes[guide.Progress.Chosen].Id : "";
            _data.Route.Driven = Mathf.Round(guide.Progress.Driven * 10f) / 10f;
            _data.Route.Finished = guide.Progress.Finished;
        }

        /// <summary>
        /// Place, wheels and cable belong together, so they are taken over together. A parked truck trembles by less than a
        /// millimetre; the values then stay, the text is the same, and nothing is written.
        /// </summary>
        private void CollectPlace(VehicleSave v)
        {
            Vector3 hook = winch.HookPoint;
            Vector3 foot = winch.Hooked ? winch.Anchor.transform.position : Vector3.zero;
            // On the stuck truck the foot is the hook itself, which tells it from trees and rocks, and it is where physics has it now, like that truck.
            if (winch.Moves && stuck != null && winch.Anchor.carrier == stuck.Body) foot = hook = stuck.Body.position + stuck.Body.rotation * winch.Anchor.transform.localPosition;
            WinchSave w = v.Winch;
            bool same = Stands(v, truck) && w.Hooked == winch.Hooked
                && (!w.Hooked || (Mathf.Abs(w.Length - winch.Length) < 0.005f && (new Vector3(w.HookX, w.HookY, w.HookZ) - hook).sqrMagnitude < 1e-4f && w.Around.Length == winch.Corners * 4));
            VehicleSave other = _data.Vehicle(Stuck);
            bool known = stuck != null && stuck.There && stuck.Known;
            if (!known && stuck != null && other != null) // switched off, it is forgotten
            {
                _data.Vehicles.Remove(other);
                other = null;
            }
            if (known && other == null) _data.Vehicles.Add(other = new VehicleSave { Id = Stuck });
            same &= !known || Stands(other, stuck.Truck);
            TrailerSave towed = trailer != null ? trailer.Collect() : _data.Trailer;
            // Loading and unloading that were not finished start again, for the trailer as for the job.
            if (run.OnTrailer) towed.Load = run.Delivery.HasCargo ? run.Delivery.Job.Cargo.Mass : 0f;
            if (same && TrailerUse.Alike(towed, _data.Trailer)) return;
            _data.Trailer = towed; // all of them or none
            if (known)
            {
                other.Type = stuck.Truck.type;
                other.Map = Map;
                other.Setup = SaveRepair.Setup(0, stuck.Truck.suspension, stuck.Truck.tyre.Pressure, 0); // for the reader of the file: it is always built as new
                Keep(other, stuck.Truck);
            }
            Keep(v, truck);
            w.Hooked = winch.Hooked;
            if (!winch.Hooked) hook = Vector3.zero;
            w.AnchorX = foot.x; w.AnchorY = foot.y; w.AnchorZ = foot.z;
            w.HookX = hook.x; w.HookY = hook.y; w.HookZ = hook.z;
            w.Length = winch.Hooked ? winch.Length : 0f;
            w.Around = winch.Around;
        }

        /// <summary>It stands where it is written down, but for the trembling of a parked truck.</summary>
        private static bool Stands(VehicleSave v, TruckController truck)
        {
            var body = truck.GetComponent<Rigidbody>();
            int wheels = truck.Wheels.Count;
            bool same = v.Placed && v.Sink.Length == wheels && v.Stretch.Length > 0
                && (new Vector3(v.X, v.Y, v.Z) - body.position).sqrMagnitude < 0.01f * 0.01f && Quaternion.Angle(new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW), body.rotation) < 0.2f;
            for (int i = 0; same && i < wheels; i++) same = Mathf.Abs(v.Sink[i] - truck.Wheels[i].Sink) < 0.005f;
            return same;
        }

        private static void Keep(VehicleSave v, TruckController truck)
        {
            var body = truck.GetComponent<Rigidbody>(); // where physics has the truck; the picture is smoothed and a little behind
            Vector3 p = body.position;
            Quaternion q = body.rotation;
            int wheels = truck.Wheels.Count;
            v.Placed = true;
            v.X = p.x; v.Y = p.y; v.Z = p.z;
            v.TurnX = q.x; v.TurnY = q.y; v.TurnZ = q.z; v.TurnW = q.w;
            if (v.Sink.Length != wheels) v.Sink = new float[wheels];
            for (int i = 0; i < wheels; i++) v.Sink[i] = truck.Wheels[i].Sink;
            bool standing = body.linearVelocity.sqrMagnitude < 0.05f * 0.05f && body.angularVelocity.sqrMagnitude < 0.05f * 0.05f;
            if (v.Stretch.Length != (standing ? wheels * 3 : 0)) v.Stretch = new float[standing ? wheels * 3 : 0];
            v.Mass = body.mass;
            if (v.Load.Length != v.Stretch.Length / 3) v.Load = new float[v.Stretch.Length / 3];
            for (int i = 0; i < v.Load.Length; i++) v.Load[i] = truck.Wheels[i].Load;
            for (int i = 0; i < v.Stretch.Length / 3; i++) (v.Stretch[i * 3], v.Stretch[i * 3 + 1], v.Stretch[i * 3 + 2]) = truck.Wheels[i].Stretch;
        }
    }
}
