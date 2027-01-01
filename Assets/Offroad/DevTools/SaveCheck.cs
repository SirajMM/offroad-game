#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Saves, builds the whole scene again as a new start does, and compares. Uses a folder and old values of its own, never the
    /// player's. The start command "save" runs all of it; "keep" and "kept" are the two halves of a test in which the app is
    /// killed from outside in between.
    /// </summary>
    internal partial class SaveCheck
    {
        // How far a restored truck may differ from the one that was saved. A hand's breadth is not seen at the start of a
        // session, and cargo feels nothing below 0.5 g; set by judgement.
        private const float MostMove = 0.05f, MostTurn = 1f, MostPush = 0.25f, MostLoad = 0.25f, MostSpring = 0.03f, MostPull = 0.15f;

        private const string OldKeys = "OffroadTest.";
        private readonly DriveCheck _check;
        private readonly string _folder;
        private TruckController _truck;
        private Rigidbody _body;
        private GameSave _save;
        private DeliveryRun _run;
        private Winch _winch;
        private TruckInput _input;
        private TruckSetup _setup;
        private RouteMap _map;
        private RouteGuide _guide;

        public SaveCheck(DriveCheck check, string folder)
        {
            _check = check;
            _folder = Path.Combine(folder, "save-test");
        }

        private void Find()
        {
            _truck = PlayersTruck.Find();
            _body = _truck.GetComponent<Rigidbody>();
            _save = Object.FindFirstObjectByType<GameSave>();
            _run = Object.FindFirstObjectByType<DeliveryRun>();
            _winch = _truck.GetComponent<Winch>();
            _input = Object.FindFirstObjectByType<TruckInput>();
            _setup = _truck.GetComponent<TruckSetup>();
            _map = Object.FindFirstObjectByType<RouteMap>();
            _guide = Object.FindFirstObjectByType<RouteGuide>();
        }

        private void Fresh()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            Directory.CreateDirectory(_folder);
            SavedProgress.Folder = _folder;
            SavedProgress.OldKeys = OldKeys;
            foreach (string key in new[] { "Jobs.Money", "Jobs.Done", "Setup.Preset", "Setup.Travel", "Setup.Frequency", "Setup.Bump", "Setup.Rebound", "Setup.AntiRoll", "Setup.Pressure", "Setup.Logs" }) PlayerPrefs.DeleteKey(OldKeys + key);
            for (int i = 0; i < 8; i++) PlayerPrefs.DeleteKey(OldKeys + "Jobs.Best." + i);
        }

        /// <summary>Everything is thrown away and built again; what is left is the file.</summary>
        private IEnumerator Restart()
        {
            float speed = Time.timeScale;
            Time.timeScale = 0f; // no physics step before this test looks
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            Find();
            Time.timeScale = speed;
        }

        private string Main => Path.Combine(_folder, "progress.save");

        private static readonly string[] Names = { "", "job", "stand", "again", "load", "winch", "changed", "two", "work", "old", "session", "restarts", "files", "cost", "slid", "fuel", "bent", "joined", "towed", "winched", "parked", "left", "ruts", "recover", "tyres" };

        /// <param name="part">One of job, stand, again, load, winch, changed, two, work, old, session, restarts, files, cost, slid, fuel, bent, joined, towed, winched, parked, left, ruts, recover, tyres; everything when empty.</param>
        public IEnumerator Run(string part)
        {
            if (!Names.Contains(part)) { _check.Report($"'save-{part}' is a part", false, "misspelled, or joined with another"); yield break; }
            Object.DontDestroyOnLoad(_check.gameObject);
            Fresh();
            SavedProgress.On = true;
            Time.timeScale = 10f; // more physics steps in a frame; the steps are the same
            yield return Restart();
            _check.Report("a new game starts with an empty purse and is saved", _save.Saving && _run.Delivery.Money == 0 && _run.Delivery.Job == null && _setup.Logs == 7, "");
            if (part == "" || part == "job") { yield return Old(); yield return Everything(); }
            if (part == "" || part == "stand") { yield return Stands(-1); yield return Lies(); }
            if (part == "" || part == "again") yield return Again();
            if (part == "" || part == "load") yield return Stands(3); // 4.6 t of stone
            if (part == "" || part == "winch") { yield return Hangs(); yield return Places(); }
            if (part == "" || part == "changed") yield return Changes();
            if (part == "" || part == "two") { yield return Apart(); yield return Two(); }
            if (part == "" || part == "work") { yield return Work(); yield return Shuffled(); }
            if (part == "" || part == "old") yield return Earlier();
            if (part == "" || part == "slid") yield return Slid();
            if (part == "" || part == "fuel") yield return Fuelled();
            if (part == "" || part == "bent") yield return Bent();
            if (part == "" || part == "joined") yield return Joined();
            if (part == "" || part == "towed") yield return Towed();
            if (part == "" || part == "winched") yield return Winched();
            if (part == "" || part == "parked") yield return Parked();
            if (part == "" || part == "left") yield return Left();
            if (part == "" || part == "ruts") yield return MudKept();
            if (part == "" || part == "recover") yield return Recover();
            if (part == "" || part == "tyres") yield return OtherTyres();
            Time.timeScale = 1f;
            if (part == "" || part == "session") yield return Session();
            if (part == "" || part == "restarts") yield return Restarts();
            if (part == "" || part == "files") { yield return Trouble(); yield return Pausing(); yield return Cost(24); }
            if (part == "cost") yield return Cost(120);
            SavedProgress.On = false;
            Fresh();
        }

        /// <summary>Progress from version 0.1, which had no file.</summary>
        private IEnumerator Old()
        {
            Fresh();
            PlayerPrefs.SetInt(OldKeys + "Jobs.Money", 1240);
            PlayerPrefs.SetInt(OldKeys + "Jobs.Done", 3);
            PlayerPrefs.SetInt(OldKeys + "Jobs.Best.3", 590);
            PlayerPrefs.SetFloat(OldKeys + "Setup.Travel", 0.55f);
            PlayerPrefs.SetFloat(OldKeys + "Setup.Pressure", 1.4f);
            PlayerPrefs.SetInt(OldKeys + "Setup.Logs", 4);
            yield return Restart();
            bool Same() => _run.Delivery.Money == 1240 && _run.Delivery.Done == 3 && _run.Best(3) == 590 && _run.Best(0) == 0 && _truck.suspension.Travel == 0.55f && _truck.tyre.Pressure == 1.4f && _setup.Logs == 4;
            bool taken = Same();
            yield return null;
            yield return null;
            _save.SaveNow();
            PlayerPrefs.SetInt(OldKeys + "Jobs.Money", 9); // from now on the file counts
            yield return Restart();
            _check.Report("progress from before there was a file is taken over once", taken && Same() && File.Exists(Main) && PlayerPrefs.HasKey(OldKeys + "Jobs.Done"), $"{_run.Delivery.Money}, {_run.Delivery.Done} jobs");
            Fresh();
        }

        private IEnumerator Load(int number)
        {
            Job job = _run.jobs.All[number];
            _run.Take(job);
            yield return Put(job.From.X, job.From.Z, 90f);
            _run.Handle();
            yield return Settle(4.6f);
            _check.Report("loaded " + job.Cargo.Name, _run.Delivery.Stage == Stage.Carrying && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f, $"{_truck.load:0} kg");
        }

        /// <summary>A job on the road with everything set to something unusual.</summary>
        private IEnumerator Everything()
        {
            yield return Restart();
            yield return Load(4);
            Job job = _run.jobs.All[4];
            _truck.Recover();
            _run.Towed();
            yield return Settle(4f);
            // One hard knock.
            for (int i = 0; i < 12; i++) _run.Delivery.State.Step(0f, 0f, 3.4f, 0.01f);
            _setup.Use(3, new SuspensionConfig { Travel = 0.41f, Frequency = 1.71f, BumpDamping = 0.33f, ReboundDamping = 0.51f, AntiRoll = 0.44f }, 1.9f);
            _input.Restore(true, true, true, GearMode.Low);
            _guide.Progress.Resume(1, 37.5f, false);
            _run.SetProgress(777, 5, id => id == "logs-depot" ? 460 : 0);
            yield return Settle(3f);
            float condition = _run.Delivery.State.Condition, clock = _run.Delivery.Clock, mass = _body.mass;
            Vector3 centre = _body.centerOfMass, inertia = _body.inertiaTensor;
            Vector3 at = _body.position;
            _save.SaveNow();
            yield return Restart();
            Delivery now = _run.Delivery;
            SuspensionConfig s = _truck.suspension;
            DriverInput d = _input.Switches;
            _check.Report("money, jobs and best results come back", now.Money == 777 && now.Done == 5 && _run.Best(1) == 460 && _run.Best(0) == 0, "");
            _check.Report("the job goes on with its cargo, damage, tow and time", now.Job == _run.jobs.All[4] && now.Stage == Stage.Carrying && now.State.Condition == condition && condition < 0.99f && now.Tows == 1 && Mathf.Abs(now.Clock - clock) < 0.3f, $"{condition * 100f:0.0} % whole, {now.Clock:0.0} s");
            _check.Report("weight and balance are the same", _body.mass == mass && (_body.centerOfMass - centre).magnitude < 1e-4f && (_body.inertiaTensor - inertia).magnitude < 1f && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f, $"{_body.mass:0} kg, middle {_body.centerOfMass.y:0.000} m high");
            int pieces = 0;
            foreach (Transform part in _truck.GetComponentsInChildren<Transform>()) if (part.name.StartsWith("Case")) pieces++;
            _check.Report("setup and switches come back", _setup.Preset == 3 && s.Travel == 0.41f && s.Frequency == 1.71f && s.BumpDamping == 0.33f && s.ReboundDamping == 0.51f && s.AntiRoll == 0.44f && _truck.tyre.Pressure == 1.9f && _setup.Logs == 0
                && d.AllWheelDrive && d.DiffLock && d.Handbrake && d.Mode == GearMode.Low, $"{pieces} pieces on the bed");
            _check.Report("place and route come back", (_body.position - at).magnitude < 0.02f && _guide.Progress.Chosen == 1 && _guide.Progress.Driven == 37.5f && !_guide.Progress.Finished, $"{(_body.position - at).magnitude * 100f:0.0} cm away");

            // Delivered once, saved, started again: paid once.
            _truck.MoveTo(new Vector3(job.To.X, _guide.land.Height(job.To.X, job.To.Z), job.To.Z), 90f);
            _run.Moved();
            yield return Settle(4f);
            _run.Handle();
            yield return Settle(2f);
            _save.SaveNow(); // half unloaded
            yield return Restart();
            bool still = _run.Delivery.Stage == Stage.Carrying && _run.Delivery.Money == 777 && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f;
            yield return Settle(1.5f);
            _run.Handle();
            yield return Settle(5f);
            int paid = _run.Delivery.Money, slip = _run.Delivery.Last != null ? _run.Delivery.Last.Total : -1;
            yield return null;
            yield return Restart(); // without asking: the end of the job is a checkpoint
            _check.Report("stopped while unloading, unloaded again: paid once", still && slip > 0 && paid == 777 + slip && _run.Delivery.Money == paid && _run.Delivery.Done == 6 && _run.Delivery.Job == null && _truck.load < 1f, $"{slip} added once");

            _run.Take(job);
            _truck.MoveTo(new Vector3(job.From.X, _guide.land.Height(job.From.X, job.From.Z), job.From.Z), 90f);
            _run.Moved();
            yield return Settle(3f);
            _run.Handle();
            yield return Settle(2f);
            bool half = _run.Delivery.Stage == Stage.Loading && _truck.load > 1f;
            _save.SaveNow();
            yield return Restart();
            bool empty = _run.Delivery.Stage == Stage.ToPickup && _truck.load < 1f;
            yield return Settle(1.5f);
            _run.Handle();
            yield return Settle(5f);
            _check.Report("stopped while loading: the bed is empty and loading starts again", half && empty && _run.Delivery.Stage == Stage.Carrying && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f, "");

            // Tipped over: the cargo lies on the ground, the job is over, and a restart does not bring it back.
            _body.position += Vector3.up * 1.2f;
            _body.rotation = Quaternion.Euler(0f, 90f, 95f);
            yield return Settle(5f);
            bool lost = _run.Delivery.Last != null && _run.Delivery.Last.Lost;
            yield return null;
            yield return Restart();
            _check.Report("spilled cargo is gone after a restart, and so is the job", lost && _run.Delivery.Job == null && _run.Delivery.Money == paid && _run.Delivery.Done == 6 && _truck.load < 1f, "");
            _truck.Recover();
            yield return Settle(3f);
        }

        private IEnumerator Settle(float seconds)
        {
            var step = new WaitForFixedUpdate();
            _input.enabled = false; // the player's hands off, the switches stay
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) { _truck.Input = _input.Switches; _truck.SteerInput = 0f; yield return step; }
            _input.enabled = true;
        }

        private IEnumerator Drive(DriverInput how, float seconds)
        {
            var step = new WaitForFixedUpdate();
            _input.enabled = false;
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) { _truck.Input = how; _truck.SteerInput = 0f; yield return step; }
            _input.enabled = true;
        }

        private IEnumerator Put(float x, float z, float yaw, float seconds = 5f, bool gently = false)
        {
            _winch.Unhook();
            // Laid along the ground under both ends and both sides, just above it, so that it does not tip over on a slope.
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            Vector3 Ground(float right, float ahead)
            {
                Vector3 p = new Vector3(x, 0f, z) + heading * new Vector3(right, 0f, ahead);
                p.y = _guide.land.Height(p.x, p.z);
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, 100f, p.z), Vector3.down, 120f, _truck.groundMask, QueryTriggerInteraction.Ignore))
                    if (hit.point.y > p.y && hit.collider.GetComponentInParent<SurfaceZone>() != null) p.y = hit.point.y;
                return p;
            }
            Vector3 front = Ground(0f, 2.7f), rear = Ground(0f, -2.6f), left = Ground(-1f, 0f), right = Ground(1f, 0f);
            Vector3 up = Vector3.Cross(front - rear, right - left).normalized;
            _truck.MoveTo((front + rear) * 0.5f, yaw);
            _body.rotation = _truck.transform.rotation = Quaternion.LookRotation((front - rear).normalized, up);
            _body.position = _truck.transform.position = (front + rear + left + right) * 0.25f + up * 1.1f;
            Physics.SyncTransforms();
            // Dropped nose down, an empty truck rolls off: the parking brake holds the rear wheels, and they carry little then.
            if (gently) _truck.SetDown(_body.position, _body.rotation);
            Vector3 wanted = _body.position;
            _run.Moved();
            // Parked with the brake; once it stands, the truck's own hold is enough.
            DriverInput was = _input.Switches;
            _input.Restore(was.AllWheelDrive, was.DiffLock, true, was.Mode);
            yield return Settle(seconds);
            _input.Restore(was.AllWheelDrive, was.DiffLock, was.Handbrake, was.Mode);
            yield return Settle(1f);
            _rolled = (_body.position - wanted).magnitude;
        }

        /// <summary>Parked on every kind of ground, empty and loaded.</summary>
        private IEnumerator Stands(int cargo)
        {
            string with = cargo < 0 ? "" : ", 4.6 t on the bed";
            yield return Restart();
            if (cargo >= 0) yield return Load(cargo);
            else { _run.GiveUp(); _setup.SetLogs(0); }
            _input.Restore(false, false, false, GearMode.Auto);

            yield return Put(-60f, -40f, 30f);
            yield return Same("on flat ground" + with);
            foreach (float hill in new[] { 20f, 34f })
            {
                yield return Put(hill, 30f, 0f, 6f);
                yield return Same($"on the {(hill < 30f ? 15 : 25)} degree hill{with}");
            }
            yield return Put(34f, 30f, 180f, 6f, true);
            yield return Same("facing down the 25 degree hill" + with);
            yield return Put(34f, 30f, 90f, 6f);
            yield return Same("across the 25 degree hill, uphill on its left" + with);
            yield return Put(34f, 30f, 270f, 6f);
            yield return Same("across the 25 degree hill, uphill on its right" + with);
            yield return Put(0f, 57f, 0f, 3f);
            yield return Drive(new DriverInput { Drive = 1f, Mode = GearMode.Auto }, 6f); // digs itself in
            yield return Settle(3f);
            float deep = 0f;
            foreach (Wheel w in _truck.Wheels) deep = Mathf.Max(deep, w.Sink);
            yield return Same($"stuck {deep * 100f:0} cm deep in mud{with}");
            yield return Put(-20f, 50f, 15f);
            yield return Same("on the rocks" + with);
            yield return Put(-20f, 11f, 0f);
            yield return Same("on the logs" + with);
            foreach (int number in new[] { 3, 2 }) // sand, then the ridge up to the snow
            {
                Route route = _guide.land.Routes[number];
                float best = 0f, steepest = -1f;
                for (float along = 12f; along < route.Length - 12f; along += 1f)
                {
                    route.Sample(along, out float px, out float py, out float pz, out _, out _);
                    route.Sample(along + 2f, out _, out float qy, out _, out _, out _);
                    bool all = true; // the whole truck on it
                    foreach (float d in new[] { -4f, 0f, 4f })
                    {
                        route.Sample(along + d, out float sx, out _, out float sz, out _, out _);
                        all &= _guide.land.SurfaceAt(sx, sz).Grip == (number == 3 ? _guide.land.Grounds.Of(Ground.Sand) : _guide.land.Grounds.Snow).Grip;
                    }
                    float grade = Mathf.Abs(qy - py) + (all ? 10f : 0f);
                    if (grade > steepest) { steepest = grade; best = along; }
                }
                route.Sample(best, out float x, out _, out float z, out float dx, out float dz);
                yield return Put(x, z, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 6f);
                float slope = Vector3.Angle(_truck.transform.up, Vector3.up);
                _check.Report($"stands on {(number == 3 ? "sand" : "snow")}", steepest > 10f && _truck.Wheels[0].Surface.Grip == (number == 3 ? _guide.land.Grounds.Of(Ground.Sand) : _guide.land.Grounds.Snow).Grip, $"{slope:0} degrees");
                yield return Same($"on {(number == 3 ? "sand" : "snow")}, {slope:0} degrees{with}");
            }
        }

        private IEnumerator Again()
        {
            // Restarting again and again must not creep down the hill, off a rock or out of the mud.
            foreach (var (where, x, z) in new[] { ("25 degree hill", 34f, 30f), ("rocks", -20f, 50f) })
            {
                yield return Put(x, z, where == "rocks" ? 15f : 0f, 6f);
                Vector3 start = _body.position;
                Quaternion turn = _body.rotation;
                string way = "";
                for (int i = 0; i < 10; i++) { _save.SaveNow(); yield return Restart(); yield return Settle(1f); way += $" {(_body.position - start).magnitude * 100f:0.0}"; }
                _check.Report($"ten restarts on the {where} do not move it on and on", (_body.position - start).magnitude < (_truck.SolidAxles ? 0.01f : 0.05f), $"cm after each:{way}; turned {Quaternion.Angle(turn, _body.rotation):0.0} degrees");
            }

            // The ruts behind the truck are not saved. How much harder is it to back out of the mud without them?
            var got = new float[2];
            for (int i = 0; i < 2; i++)
            {
                yield return Restart(); // smooth mud
                yield return Put(0f, 57f, 0f, 3f);
                yield return Drive(new DriverInput { Drive = 1f, Mode = GearMode.Auto }, 9f);
                yield return Settle(2f);
                if (i == 1) { _save.SaveNow(); yield return Restart(); }
                float from = _body.position.z;
                yield return Drive(new DriverInput { Drive = -1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 12f);
                got[i] = from - _body.position.z;
            }
            _check.Report("backs out of deep mud after a restart too", got[1] > 5f, $"{got[1]:0.0} m in 12 s, {got[0]:0.0} m with its own ruts still there");

            // Saved at speed: it stands still, on its wheels, where it was.
            yield return Put(-60f, -40f, 0f, 3f);
            yield return Drive(new DriverInput { Drive = 1f, Mode = GearMode.Auto }, 9f);
            Vector3 at = _body.position;
            float fast = _truck.Speed * 3.6f;
            _save.SaveNow();
            yield return Restart();
            yield return Settle(3f);
            _check.Report("saved while driving: stands there after the restart", fast > 25f && (_body.position - at).magnitude < 0.2f && Mathf.Abs(_truck.Speed) < 0.05f && Vector3.Angle(_truck.transform.up, Vector3.up) < 3f, $"{fast:0} km/h, {(_body.position - at).magnitude * 100f:0} cm away");
        }

        /// <summary>Hanging on the winch where it could not stay by itself, and what happens when the cable no longer fits.</summary>
        private IEnumerator Hangs()
        {
            var step = new WaitForFixedUpdate();
            yield return HangOnHill();
            yield return Same("hanging on the winch on the 35 degree hill");
            float length = _winch.Length;
            for (float t = 0f; t < 2f; t += Time.fixedDeltaTime) { _input.enabled = false; _winch.Reel = 1f; _truck.Input = _winch.Assist(default); yield return step; }
            _winch.Reel = 0f;
            _check.Report("the winch pulls on after the restart", _winch.Hooked && _winch.Length < length - 0.3f, $"{length:0.0} to {_winch.Length:0.0} m");
            yield return Settle(2f);

            // The post is gone in the next version of the map.
            _save.SaveNow();
            Edit(d => d.Vehicles[0].Winch.AnchorX += 3f);
            yield return Restart();
            bool loose = !_winch.Hooked && _input.Switches.Handbrake;
            Notice told = Object.FindFirstObjectByType<Notice>();
            yield return Settle(1f);
            _check.Report("without its anchor the winch is off, the brake on and the player told", loose && told != null && told.Text.Contains("winch"), told != null ? told.Text : "");

            foreach (string kind in new[] { "tree", "rock" })
            {
                WinchAnchor other = null;
                yield return kind == "tree" ? Put(0f, 85f, 0f) : Put(-20f, 30f, 0f);
                foreach (WinchAnchor a in WinchAnchor.All)
                {
                    float away = Vector3.Distance(a.transform.position, _truck.transform.TransformPoint(_winch.fairlead));
                    if (a.radius > 0f == (kind == "tree") && away > 8f && away < 30f && (other == null || away < Vector3.Distance(other.transform.position, _truck.transform.TransformPoint(_winch.fairlead)))) other = a;
                }
                _winch.Hook(other);
                yield return Settle(1f);
                Vector3 hook = _winch.HookPoint;
                float cable = _winch.Length;
                _save.SaveNow();
                yield return Restart();
                _check.Report($"a loose cable round a {kind} comes back", _winch.Hooked && (_winch.HookPoint - hook).magnitude < 0.01f && Mathf.Abs(_winch.Length - cable) < 0.01f && _winch.Tension < 1f, $"{cable:0.0} m");
            }
            _winch.Unhook();
        }

        private IEnumerator HangOnHill()
        {
            var step = new WaitForFixedUpdate();
            yield return Put(48f, 13f, 0f, 3f);
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 4f);
            _winch.Hook(GameObject.Find("Winch post").GetComponent<WinchAnchor>());
            _input.enabled = false;
            for (float t = 0f; t < 12f; t += Time.fixedDeltaTime) { _winch.Reel = 1f; _truck.Input = _winch.Assist(default); yield return step; }
            _winch.Reel = 0f;
            _input.Restore(false, false, false, GearMode.Neutral);
            yield return Settle(4f);
        }

        private void Edit(Action<SaveData> change)
        {
            var file = new SaveFile(_folder, "progress");
            SaveData data = JsonUtility.FromJson<SaveData>(file.Read(_ => SaveState.Good).Text);
            change(data);
            file.Write(JsonUtility.ToJson(data));
        }

        /// <summary>Places where a truck cannot be, because the file is wrong or the land has changed.</summary>
        private IEnumerator Places()
        {
            yield return Put(-60f, -40f, 0f);
            _save.SaveNow();
            string good = File.ReadAllText(Main).Split('\n')[1];
            var cases = new (string Name, Action<VehicleSave> Change, bool There)[]
            {
                ("below the ground", v => v.Y = -5f, true),
                ("half inside the ground", v => v.Y -= 1.0f, true),
                ("60 m up in the air", v => v.Y = 60f, false),
                ("outside the land", v => v.X = 5000f, false),
                ("inside a hill", v => { v.X = 34f; v.Z = 45f; v.Y = 1f; }, true),
                ("with other wheels", v => v.Sink = new float[4], true),
                ("sunk into hard ground", v => { for (int i = 0; i < 6; i++) v.Sink[i] = 0.44f; }, true),
            };
            foreach (var c in cases)
            {
                Edit(d => { JsonUtility.FromJsonOverwrite(good, d); c.Change(d.Vehicles[0]); });
                float fastest = 0f, tilt = 0f;
                yield return Restart();
                var step = new WaitForFixedUpdate();
                for (float t = 0f; t < 4f; t += Time.fixedDeltaTime) { yield return step; fastest = Mathf.Max(fastest, _body.linearVelocity.magnitude); tilt = Mathf.Max(tilt, Vector3.Angle(_truck.transform.up, Vector3.up)); }
                int down = 0;
                foreach (Wheel w in _truck.Wheels) if (w.Grounded) down++;
                _check.Report("a truck saved " + c.Name + " stands on its wheels", down >= 5 && _body.linearVelocity.magnitude < 0.05f && fastest < 7f && tilt < 40f, $"at {_body.position.x:0} {_body.position.y:0.0} {_body.position.z:0}, {down} wheels down, at most {fastest:0.0} m/s, tilt {tilt:0}");
            }
        }

        /// <summary>Files that are damaged, held by something else or too new, with the real game on top.</summary>
        private IEnumerator Trouble()
        {
            Fresh();
            yield return Restart();
            _run.SetProgress(500, 2, _ => 0);
            _save.SaveNow();
            _run.SetProgress(600, 3, _ => 0);
            _save.SaveNow();
            byte[] newest = File.ReadAllBytes(Main);
            File.WriteAllBytes(Main, new byte[newest.Length]);
            _save.enabled = false;
            yield return Restart();
            Notice told = Object.FindFirstObjectByType<Notice>();
            _check.Report("a damaged save: the one before it counts, and the player is told", _run.Delivery.Money == 500 && _save.Saving && told != null, told != null ? told.Text : "");

            _run.SetProgress(700, 4, _ => 0);
            _save.SaveNow();
            byte[] main = File.ReadAllBytes(Main), backup = File.ReadAllBytes(Main + ".bak");
            using (new FileStream(Main, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                yield return Restart();
                bool off = !_save.Saving && _run.Delivery.Money == 0;
                _run.SetProgress(5, 0, _ => 0); // plays on without saving
                _save.SaveNow();
                yield return new WaitForSecondsRealtime(4f); // it tries again meanwhile
                told = Object.FindFirstObjectByType<Notice>();
                _check.Report("a save out of reach: nothing is saved, and the player is told", off && !_save.Saving && told != null && told.Text.Contains("cannot be read"), told != null ? told.Text : "");
            }
            bool untouched = Same(File.ReadAllBytes(Main), main) && Same(File.ReadAllBytes(Main + ".bak"), backup);
            yield return new WaitForSecondsRealtime(4f);
            _check.Report("once it can be read again, the progress is back by itself", untouched && _save.Saving && _run.Delivery.Money == 700 && _run.Delivery.Done == 4, $"{_run.Delivery.Money}");

            Edit(d => d.Version = SaveData.Newest + 1);
            main = File.ReadAllBytes(Main);
            yield return Restart();
            _run.SetProgress(5, 0, _ => 0);
            _save.SaveNow();
            _check.Report("a save from a newer game stays as it is", !_save.Saving && Same(File.ReadAllBytes(Main), main), "");
            Fresh();
        }

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private IEnumerator Pausing()
        {
            yield return Restart();
            yield return Put(-60f, -40f, 0f);
            _save.SaveNow();
            _save.every = 0.5f;
            _save.Save();
            yield return new WaitForSecondsRealtime(1f);
            int writes = _save.Writes;
            yield return new WaitForSecondsRealtime(3f);
            _check.Report("a parked truck is not written again and again", _save.Writes == writes, $"{_save.Writes - writes} writes in 6 autosaves");
            _run.SetProgress(321, 1, _ => 0);
            _save.SendMessage("OnApplicationPause", true);
            string text = File.ReadAllText(Main); // must be there when the call returns
            _save.SendMessage("OnApplicationFocus", false);
            _save.SendMessage("OnApplicationPause", false);
            _save.SendMessage("OnApplicationFocus", true);
            _save.SendMessage("OnApplicationQuit");
            _check.Report("a pause has saved when it returns, and what follows writes nothing more", text.Contains("\"Money\":321") && _save.Writes == writes + 1, $"{_save.Writes - writes} writes");
            _save.every = 30f;
        }

        /// <summary>What each part of saving costs, parked and while driving, and what it does to the picture.</summary>
        private IEnumerator Cost(int saves)
        {
            yield return Restart();
            yield return Load(0);
            foreach (bool driving in new[] { false, true })
            {
                yield return Put(-60f, -40f, 0f, 2f);
                var parts = new (string Name, FrameMeter.Numbers Of)[] { ("collecting", new FrameMeter.Numbers()), ("making the text", new FrameMeter.Numbers()), ("main thread together", new FrameMeter.Numbers()), ("disk, other thread", new FrameMeter.Numbers()), ("until it is on the disk", new FrameMeter.Numbers()), ("waiting on a pause", new FrameMeter.Numbers()), ("memory in KB", new FrameMeter.Numbers()) };
                var clock = new System.Diagnostics.Stopwatch();
                bool all = true;
                FrameMeter meter = FrameMeter.Begin();
                _input.enabled = false;
                for (int i = 0; i < saves; i++)
                {
                    // Normal frames between two saves, to compare with.
                    for (float until = Time.realtimeSinceStartup + 0.25f; Time.realtimeSinceStartup < until;)
                    {
                        _truck.Input = driving ? new DriverInput { Drive = Mathf.Clamp01(5f - _truck.Speed) } : new DriverInput { Handbrake = true };
                        _truck.SteerInput = driving ? 0.6f : 0f;
                        yield return null;
                    }
                    int writes = _save.Writes;
                    _run.SetProgress(1000 + i, 1, _ => 0);
                    if (i % 4 == 3)
                    {
                        clock.Restart();
                        _save.SaveNow();
                        parts[5].Of.Add(clock.Elapsed.TotalMilliseconds);
                        all &= _save.Writes == writes + 1;
                        continue;
                    }
                    long before = GC.GetTotalMemory(false);
                    _save.Save();
                    long used = GC.GetTotalMemory(false) - before;
                    if (used >= 0) parts[6].Of.Add(used / 1024.0); // less than nothing when a collection fell into it
                    parts[0].Of.Add(_save.LastCollect);
                    parts[1].Of.Add(_save.LastText);
                    parts[2].Of.Add(_save.LastCollect + _save.LastText);
                    for (float until = Time.realtimeSinceStartup + 2f; _save.Writes == writes && Time.realtimeSinceStartup < until;) yield return null;
                    all &= _save.Writes == writes + 1;
                    parts[3].Of.Add(_save.LastWrite);
                    parts[4].Of.Add(_save.LastDone);
                }
                string how = driving ? "while driving" : "parked";
                foreach (var (name, of) in parts) Debug.Log($"DRIVECHECK saving {how}, {name}{(name.Contains("KB") ? "" : ", ms")}: {of.Text("0.000")}, {of.Count} times");
                float with = meter.Saved.At(0.5f), without = meter.Times.At(0.5f);
                meter.Tell("saving " + how);
                Object.Destroy(meter.gameObject);
                _input.enabled = true;
                long size = 0;
                int files = 0;
                foreach (string path in Directory.GetFiles(_folder)) { size += new FileInfo(path).Length; files++; }
                _check.Report("what saving costs " + how, all && parts[2].Of.At(1f) < 16f && with < without + 2f, $"main thread {parts[2].Of.Text()} ms; middle frame with a save {with:0.0} ms, of all {without:0.0}; {files} files, {size} bytes");
            }
        }

        /// <summary>First half: drives a job and saves often, until something from outside kills the app.</summary>
        public IEnumerator Keep()
        {
            Object.DontDestroyOnLoad(_check.gameObject);
            Fresh();
            SavedProgress.On = true;
            yield return Restart();
            yield return Load(0);
            _run.SetProgress(100, 1, _ => 0);
            _save.SaveNow();
            Debug.Log("DRIVECHECK keep ready");
            var step = new WaitForFixedUpdate();
            _input.enabled = false;
            for (int i = 0; ; i++)
            {
                _truck.Input = new DriverInput { Drive = Mathf.Clamp01(3f - _truck.Speed) };
                _truck.SteerInput = 0.6f;
                _run.SetProgress(100 + i, 1, _ => 0);
                _save.Save(); // as fast as it can: the moment of the kill is then likely inside a write
                yield return step;
            }
        }

        /// <summary>A new game that is really saved, in the folder of the tests.</summary>
        public IEnumerator Begin()
        {
            Object.DontDestroyOnLoad(_check.gameObject);
            Fresh();
            SavedProgress.On = true;
            yield return Restart();
        }

        /// <summary>
        /// Parked across a hill with a job, for leaving the app and coming back. What must be there after the app is gone is written
        /// down at every pause, in a file of its own.
        /// </summary>
        public IEnumerator Life()
        {
            yield return Begin();
            yield return Load(4);
            yield return Put(34f, 30f, 90f, 6f);
            _run.SetProgress(100, 1, _ => 0);
        }

        public string Alive()
        {
            Vector3 p = _body.position;
            return FormattableString.Invariant($"{_run.Delivery.Money} {_run.Delivery.Done} {_run.Delivery.Job?.Id} {_run.Delivery.Stage} {_truck.load:0} {p.x:0.000} {p.y:0.000} {p.z:0.000}");
        }

        public void Paused() { File.WriteAllText(Path.Combine(_folder, "expected.txt"), Alive()); }
        public void Back() => _run.SetProgress(_run.Delivery.Money + 1, 1, _ => 0); // something new every time
        public string Saves => $"{_save.Writes} saves, money {_run.Delivery.Money}";

        /// <summary>In a new process, after Android or a script has ended the one before in the background.</summary>
        public IEnumerator Lived()
        {
            Object.DontDestroyOnLoad(_check.gameObject);
            SavedProgress.Folder = _folder;
            SavedProgress.OldKeys = OldKeys;
            SavedProgress.On = true;
            string expected = File.ReadAllText(Path.Combine(_folder, "expected.txt"));
            yield return Restart();
            string now = Alive();
            Vector3 at = _body.position;
            yield return Settle(3f);
            float moved = (_body.position - at).magnitude;
            string[] a = expected.Split(' '), b = now.Split(' ');
            bool same = a.Length == b.Length;
            for (int i = 0; same && i < a.Length; i++)
                same = i < 5 ? a[i] == b[i] : Mathf.Abs(float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture) - float.Parse(b[i], System.Globalization.CultureInfo.InvariantCulture)) < 0.011f; // smaller changes are not written
            _check.Report("ended in the background: all is as it was when the app was left", same && moved < 0.01f, $"left with {expected}; back with {now}; then moves {moved * 1000f:0.000} mm");
        }

        /// <summary>Second half, in a new process.</summary>
        public IEnumerator Kept()
        {
            Object.DontDestroyOnLoad(_check.gameObject);
            SavedProgress.Folder = _folder;
            SavedProgress.OldKeys = OldKeys;
            var file = new SaveFile(_folder, "progress");
            string names = "";
            foreach (string path in Directory.GetFiles(_folder)) names += Path.GetFileName(path) + " ";
            SaveReading found = file.Read(_ => SaveState.Good);
            SavedProgress.On = true;
            yield return Restart();
            int money = _run.Delivery.Money;
            Vector3 at = _body.position;
            yield return Settle(2f);
            _check.Report("killed while saving: the progress is whole", found.State == SaveState.Good && !found.Older && _save.Saving && money >= 100 && _run.Delivery.Stage == Stage.Carrying && _run.Delivery.Done == 1 && Mathf.Abs(_truck.load - 1800f) < 1f && (_body.position - at).magnitude < 0.2f,
                $"save {file.Generation}, money {money}, files {names}{string.Join("; ", found.Problems)}");
        }
    }
}
#endif
