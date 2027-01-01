#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Drives the truck over each part of the test track by itself, logs the result and saves pictures.
    /// Runs only when the OFFROAD_CHECK environment variable names a folder for the pictures.
    /// </summary>
    public class DriveCheck : MonoBehaviour
    {
        private string _folder;
        private TruckController _truck;
        private float _maxTilt, _maxHeight;
        private bool _failed, _slow;
        private int _checked;

        /// <summary>Text of the one exception a test makes on purpose. Every other one ends the test.</summary>
        public static string Expected;

        /// <summary>Any script error ends the check at once instead of leaving it waiting.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StopOnError()
        {
            if (!Application.isBatchMode || !CheckMode.On) return;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type != LogType.Exception || (Expected != null && message.Contains(Expected))) return;
                Console.WriteLine("DRIVECHECK FAIL script error: " + message + " " + trace.Split('\n')[0]);
                Quit(1);
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (CheckMode.On) new GameObject("Drive check").AddComponent<DriveCheck>()._folder = CheckMode.Folder;
        }

        private static void Quit(int code)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }

        private IEnumerator Start()
        {
            _truck = PlayersTruck.Find();
            if (CheckMode.Giving) Report("the tyres give way in this run", _truck != null && _truck.GivingTyres, "");
            if (CheckMode.Grip) Report("grip depends on load in this run", _truck != null && _truck.tyre.LoadLoss == TyreModel.PublishedLoss, "");
            if (CheckMode.Breaking) Report("the truck can break in this run, and is whole", _truck != null && _truck.Damage != null && _truck.Damage.Harm.Whole, "");
            if (CheckMode.Fuelled) Report("the truck feels its fuel in this run, and the tank is full", _truck != null && _truck.Fuel != null && _truck.Fuel.Used < 0.1f, "");
            if (CheckMode.Steady) Report("the wheels sink together with their springs in this run", _truck != null && _truck.SteadySinking, "");
            string parts = CheckMode.Parts.Replace(Trial.TruckModelCheck.Word, "");
            if (CheckMode.Settings != null || CheckMode.Scale != 0f)
            {
                bool kept = WishedSettings.Kept(CheckMode.Settings ?? WishedSettings.Usual, out string now);
                Report("this run has the settings it was started with", kept && CheckMode.Scale >= 0f, now + (CheckMode.Scale > 0f ? $", resolution {CheckMode.Scale:0.00}" : CheckMode.Scale < 0f ? ", and the resolution cannot be read" : ""));
                if (_failed) { Finish(); yield break; }
            }
            if (CheckMode.Bending) Report("the tyres bend in this run", _truck != null && _truck.BendingTyres && _truck.GivingTyres == CheckMode.Giving, "");
            if (CheckMode.Solid) Report("the truck stands on solid axles in this run", _truck != null && _truck.SolidAxles, "");
            if (_truck == null)
            {
                Debug.Log("DRIVECHECK FAIL the game did not start; the reason is in the log");
                Quit(1);
                yield break;
            }
            if (parts == "start")
            {
                yield return StartCheck.Run(this);
                Finish();
                yield break;
            }
            if (parts == "recover-save") parts = "save-recover";
            if (parts.StartsWith("save")) { yield return new SaveCheck(this, _folder).Run(parts.Substring(4).TrimStart('-')); Finish(); yield break; }
            if (parts == "timing" || parts == "steps" || parts == "resume") { yield return TimingCheck.Run(this, parts, new SaveCheck(this, _folder)); Finish(); yield break; }
            if (parts == "order") { yield return DrawOrderCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "glints") { yield return GlintCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "newgame") { yield return NewGameCheck.Run(this); Finish(); yield break; }
            if (parts == "scene") { yield return SceneCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "truckmodel" || parts.StartsWith("truckmodel-")) { yield return Trial.TruckModelCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "vehicle") { yield return VehicleCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "joined") { yield return JoinedCheck.Run(this); Finish(); yield break; }
            if (parts.StartsWith("towing")) { yield return TowCheck.Run(this, parts.Substring(6).TrimStart('-')); Finish(); yield break; }
            if (parts == "trailer") { yield return TrailerCheck.Run(this); Finish(); yield break; }
            if (parts == "trailer-wheels") { yield return TrailerWheelsCheck.Run(this); Finish(); yield break; }
            if (parts == "trailer-switch") { yield return TrailerSwitchCheck.Run(this); Finish(); yield break; }
            if (parts == "differentials") { yield return DifferentialCheck.Run(this); Finish(); yield break; }
            if (parts == "fuel") { yield return FuelCheck.Run(this); Finish(); yield break; }
            if (parts == "damage") { yield return DamageCheck.Run(this); Finish(); yield break; }
            if (parts == "loose") { yield return LooseCheck.Run(this); Finish(); yield break; }
            if (parts == "ford") { yield return FordCheck.Run(this); Finish(); yield break; }
            if (parts == "water") { yield return WaterCheck.Run(this); Finish(); yield break; }
            if (parts == "winch-path") { yield return WinchPathCheck.Run(this); Finish(); yield break; }
            if (parts == "jockey-wheel") { yield return JockeyCheck.Run(this); Finish(); yield break; }
            if (parts == "recover-trailer") { yield return RecoverTrailerCheck.Run(this); Finish(); yield break; }
            if (parts == "stuck-truck") { yield return StuckTruckCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "lone-truck") { yield return LoneTruckCheck.Run(this); Finish(); yield break; }
            if (parts == "own-truck") { yield return OwnTruckCheck.Run(this, _folder); Finish(); yield break; }
            if (parts.StartsWith("part-roads-")) { yield return PartRoadCheck.Run(this, _folder, parts.Substring(11)); Finish(); yield break; }
            if (parts == "step-cost") { yield return StepCostCheck.Run(this); Finish(); yield break; }
            if (parts == "winch-trees") { yield return WinchTreesCheck.Run(this); Finish(); yield break; }
            if (parts == "world") { yield return WorldCheck.Run(this); Finish(); yield break; }
            if (parts == "forest-stream") { yield return ForestStreamCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "forest-far") { yield return ForestStreamCheck.Far(this, _folder); Finish(); yield break; }
            if (parts == "forest-drives") { yield return ForestStreamCheck.Drives(this); Finish(); yield break; }
            if (parts == "far") { yield return FarCheck.Run(this); Finish(); yield break; }
            if (parts == "borders") { yield return BorderCheck.Run(this); Finish(); yield break; }
            if (parts == "trials") { yield return DriveTrialsCheck.Run(this); Finish(); yield break; }
            if (parts == "sinking" || parts == "sinking-climb") { yield return SinkCheck.Run(this, parts != "sinking"); Finish(); yield break; }
            if (parts == "brakes") { yield return BrakeCheck.Run(this); Finish(); yield break; }
            if (parts == "weights") { yield return WeightCheck.Run(this); Finish(); yield break; }
            if (parts == "tyres") { yield return TyreCheck.Run(this); Finish(); yield break; }
            if (parts == "tracks+forest")
            {
                var ground = Trial.GroundLook.Begin(_truck, FindFirstObjectByType<RouteMap>().land, FindFirstObjectByType<DeliveryRun>().jobs, FindFirstObjectByType<TestTrack>().look);
                ground.Show(Trial.GroundPart.All);
                RutCheck.BeforePicture = ground.Draw;
                parts = "tracks";
            }
            if (CheckMode.Clear) { Trial.ClearView.Begin(Camera.main.GetComponent<TruckCamera>(), FindFirstObjectByType<TestTrack>().look).Show(true); Report("trees give way in this run", true, ""); }
            if (CheckMode.Soil) Report("the wheels stand in measured soils in this run", _truck != null && _truck.SoilGrounds != null, "");
            if (parts == "soil") { yield return SoilCheck.Run(this); Finish(); yield break; }
            if (parts == "tracks") { yield return RutCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "tyres-bend") { yield return BendingCheck.Run(this); Finish(); yield break; }
            if (parts.StartsWith("rear-pair")) { yield return RearPairCheck.Run(this, parts.Substring(9).TrimStart('-')); Finish(); yield break; }
            if (parts == "moving-save" || parts == "moving-save-forest") { yield return MovingSaveCheck.Run(this, parts == "moving-save" ? "" : "Forest Track"); Finish(); yield break; }
            if (parts == "beams") { yield return AxleCheck.Run(this); Finish(); yield break; }
            if (parts == "spray") { yield return SprayCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "levels") { yield return LevelsCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "route-pictures") { yield return RoutePictures.Run(this, _folder); Finish(); yield break; }
            if (parts == "memory") { yield return MemoryCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "land-file") { yield return LandFileCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "built") { yield return BuiltCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "white") { yield return WhiteCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "terrain") { yield return TerrainTrial.Run(this); Finish(); yield break; }
            if (parts == "log-ends") { yield return LogEndsCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "session") { yield return SessionCheck.Run(this); Finish(); yield break; }
            if (parts == "track" || parts == "blind") { yield return TrackParts(parts == "blind"); yield break; }
            if (parts == "quality") { yield return QualityCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "day") { yield return DayCheck.Run(this, _folder); Finish(); yield break; }
            if (parts == "views+new")
            {
                var ground = Trial.GroundLook.Begin(_truck, FindFirstObjectByType<RouteMap>().land, FindFirstObjectByType<DeliveryRun>().jobs, FindFirstObjectByType<TestTrack>().look);
                ground.Show(Trial.GroundPart.All);
                Trial.TruckPrototype.Show(_truck, true);
                FindFirstObjectByType<TruckCamera>().Eyes = new Vector3(-0.52f, 1.80f, 0.84f);
                ViewCheck.BeforePicture = ground.Draw;
                parts = "views";
            }
            if (parts == "clear" || parts == "clear+new") { yield return ClearCheck.Run(this, _folder, parts == "clear+new"); Finish(); yield break; }
            if (parts == "views") { yield return ViewCheck.Run(this, _folder); Finish(); yield break; }
            if (parts.StartsWith("interface")) { yield return new InterfaceCheck(this, _folder).Run(parts.Substring(9).TrimStart('-')); Finish(); yield break; }
            if (parts == "big-map" || parts == "big-map-garbage" || parts == "garage") { yield return new InterfaceCheck(this, _folder).Run(parts); Finish(); yield break; }
            if (parts == "air") { yield return AirCheck.Run(this); Finish(); yield break; }
            if (parts == "easing") { yield return EasingCheck.Run(this); Finish(); yield break; }
            if (parts == "vibration") { yield return VibrationCheck.Run(this); Finish(); yield break; }
            if (parts == "hearing") { yield return HearingCheck.Run(this); Finish(); yield break; }
            if (parts == "keep") { yield return new SaveCheck(this, _folder).Keep(); yield break; }
            if (parts == "kept") { yield return new SaveCheck(this, _folder).Kept(); Finish(); yield break; }
            if (parts == "resumed") { yield return new SaveCheck(this, _folder).Lived(); Finish(); yield break; }
            if (parts.StartsWith("play")) { yield return PlayParts(int.TryParse(parts.Substring(4), out int minutes) ? minutes : 20); yield break; }
            if (parts == "cost") { yield return CostParts(); yield break; }
            if (parts.StartsWith("ground")) { yield return new GroundTrial(_truck, _folder).Run(this, parts.Substring(6)); Finish(); yield break; }
            if (parts == "phone") { yield return PhoneParts(); yield break; }
            if (parts == "screen") { yield return ScreenParts(); yield break; }
            foreach (string part in parts.Split(',', ' '))
                if (part != "" && !Joined.Contains(part)) Report($"'{part}' is a part that can be joined with others", false, "misspelled, or it runs only alone");
            if (_failed) { Finish(); yield break; }
            FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = _slow ? 1f : 5f;
            if (parts == "" || parts.Contains("drive")) yield return DriveParts();
            if (parts == "" || parts.Contains("winch")) yield return WinchParts();
            if (parts == "" || parts.Contains("real")) yield return RealParts();
            for (int i = 0; i < 4; i++)
                if (parts == "" || parts.Contains("route" + (i + 1))) yield return FollowRoute(i);
            for (int i = 0; i < 8; i++)
                if (parts == "" || parts.Contains("job" + (i + 1))) yield return DriveJob(i);
            if (parts == "" || parts.Contains("spill")) yield return SpillParts();
            if (parts == "" || parts.Contains("route")) File.WriteAllBytes(Path.Combine(_folder, "20-map.png"), FindFirstObjectByType<RouteMap>().Picture.EncodeToPNG());
            Finish();
        }

        // Everything else runs alone.
        private static readonly string[] Joined = { "drive", "winch", "real", "route1", "route2", "route3", "route4", "job1", "job2", "job3", "job4", "job5", "job6", "job7", "job8", "spill" };

        private void Finish()
        {
            if (_checked == 0) Report("something was checked", false, $"parts '{CheckMode.Parts}'");
            Trial.TruckModelCheck.Shown(this);
            Debug.Log("DRIVECHECK " + (_failed ? "FAILED" : "PASSED"));
            if (Application.isBatchMode) Quit(_failed ? 1 : 0);
        }

        /// <summary>Reels the truck out of the deep mud and up the steepest hill.</summary>
        private IEnumerator WinchParts()
        {
            Transform t = _truck.transform;
            var winch = _truck.GetComponent<Winch>();
            var rear = new DriverInput { Drive = 1f, Mode = GearMode.Auto };
            var all = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };

            yield return Place(0f, 57f);
            yield return Drive(rear, 0f, 9f);
            float from = t.position.z;
            Report("stuck truck finds something to hook to", winch.HookBest(), $"{winch.InReach.Count} left over, cable {(winch.Hooked ? winch.Length : 0f):0} m");
            WinchAnchor ahead = null;
            foreach (WinchAnchor anchor in WinchAnchor.All)
                if ((anchor.transform.position - new Vector3(5.5f, 0f, 101f)).sqrMagnitude < 1f) ahead = anchor;
            // The tree is as far away as the cable is long. A few centimetres further back it is out of reach; then a player pulls closer with the near one first.
            for (int i = 0; i < 10 && !winch.Hook(ahead); i++) yield return Reel(winch, 1f, 1f);
            yield return Reel(winch, 1f, 9f);
            winch.DrawCable();
            Picture("11-winch", t.position + new Vector3(-6f, 3f, 9f), t.position + new Vector3(0.5f, 0.6f, 5f));
            Picture("12-hook", ahead.Centre + new Vector3(-2.2f, 0.6f, -2.6f), ahead.Centre - Vector3.forward * 0.4f);
            float pull = winch.Tension;
            yield return Reel(winch, 1f, 55f);
            Report("winch pulls it out of the deep mud", t.position.z > 90f && _maxTilt < 25f, $"z {from:0.0} to {t.position.z:0.0}, {pull / 1000f:0} kN, tilt {_maxTilt:0}");
            Report("winch stops before the tree", Vector3.Distance(t.TransformPoint(winch.fairlead), winch.HookPoint) > 1.5f && Mathf.Abs(_truck.Speed) < 0.1f, $"{Vector3.Distance(t.TransformPoint(winch.fairlead), winch.HookPoint):0.0} m left");
            winch.Unhook();

            yield return Place(48f, 13f);
            yield return Drive(all, 0f, 18f);
            float driven = _maxHeight;
            yield return Place(48f, 13f);
            yield return Drive(all, 0f, 4f);
            WinchAnchor post = GameObject.Find("Winch post").GetComponent<WinchAnchor>();
            winch.Search();
            bool seen = false;
            foreach (WinchAnchor anchor in winch.InReach) seen |= anchor == post;
            winch.Hook(post);
            yield return Reel(winch, 1f, 14f);
            winch.DrawCable();
            Picture("13-hill-winch", t.position + new Vector3(-9f, 2f, -4f), t.position + new Vector3(0f, 1.5f, 3f));
            Vector3 stop = t.position;
            yield return Reel(winch, 0f, 5f);
            float slid = Vector3.Distance(stop, t.position);
            Report("winch holds on the 35 degree hill", slid < 0.4f, $"moved {slid * 100f:0} cm");
            yield return Reel(winch, 1f, 40f);
            Report("winch climbs the 35 degree hill", seen && _maxHeight > 10.8f && _maxHeight > driven + 2f && _maxTilt < 50f, $"post in reach {seen}, height {_maxHeight:0.0}, driving alone {driven:0.0}, tilt {_maxTilt:0}");
            winch.Unhook();
        }

        /// <summary>Does a whole job: loads, drives the way the map shows, unloads and is paid.</summary>
        private IEnumerator DriveJob(int number)
        {
            Transform t = _truck.transform;
            var run = FindFirstObjectByType<DeliveryRun>();
            Job job = run.jobs.All[number];
            Stop from = job.From, to = job.To;
            var pilot = new JobPilot(_truck, run, from.X, from.Z, from.Route, from.Along, to);
            _truck.GetComponent<TruckSetup>().Use(SuspensionPreset.All[0]);
            _truck.MoveTo(new Vector3(from.X, run.land.Height(from.X, from.Z), from.Z), pilot.Yaw);
            run.Take(job);
            run.Moved();
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 3f);
            run.Handle();
            Delivery now = run.Delivery;
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 5f);
            bool loaded = now.Stage == Stage.Carrying && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f;
            Picture($"job{number + 1}-a", t.position - t.forward * 9f + t.right * -7f + Vector3.up * 4.5f, t.position + Vector3.up);

            _maxTilt = 0f;
            Time.timeScale = _slow ? 1f : 8f;
            float worst = 0f, crawl = 0f;
            var step = new WaitForFixedUpdate();
            bool shot = false;
            while (now.Stage == Stage.Carrying && pilot.Clock < 500f && pilot.Stuck < 25f && !pilot.There)
            {
                float v = _truck.Speed;
                pilot.Steer();
                Watch();
                if (now.State != null) worst = Mathf.Max(worst, now.State.Strain);
                crawl = v < 0.5f ? crawl + Time.fixedDeltaTime : crawl;
                if (!shot && pilot.At > pilot.Points * 0.55f)
                {
                    shot = true;
                    Picture($"job{number + 1}-b", t.position + t.forward * 9f + t.right * 5f + Vector3.up * 3.5f, t.position + Vector3.up);
                }
                yield return step;
            }
            Time.timeScale = _slow ? 1f : 5f;
            for (int i = 0; i < 40 && Mathf.Abs(_truck.Speed) > 0.1f; i++) yield return Drive(new DriverInput { Handbrake = true }, 0f, 0.1f);
            float whole = now.State != null ? now.State.Condition : 0f;
            Picture($"job{number + 1}-c", t.position - t.forward * 10f - t.right * 6f + Vector3.up * 5f, t.position + Vector3.up + t.right * 2f);
            run.Handle();
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 5f);
            Delivery.Receipt slip = now.Last;
            bool paid = slip != null && !slip.Lost && slip.Total == slip.Pay + slip.Bonus && _truck.load < 1f;
            Report($"job {number + 1} {job.Name}", loaded && paid && whole > 0.85f && slip.Bonus > 0,
                $"{pilot.At * 0.5f:0} of {pilot.Points * 0.5f:0} m in {pilot.Clock:0} s of {job.Par:0}, cargo {whole * 100f:0} % whole, strain {worst:0.00}, tilt {_maxTilt:0}, slow {crawl:0} s, paid {(slip != null ? slip.Total : -1)}");
            run.GiveUp();
            run.Delivery.Dismiss();
        }

        /// <summary>Putting the truck back up keeps the cargo and costs money; rolling over loses it.</summary>
        private IEnumerator SpillParts()
        {
            Transform t = _truck.transform;
            var run = FindFirstObjectByType<DeliveryRun>();
            Job job = run.jobs.All[0];
            _truck.MoveTo(new Vector3(job.From.X, 0f, job.From.Z), 90f);
            run.Take(job);
            run.Moved();
            var parked = new DriverInput { Handbrake = true };
            yield return Drive(parked, 0f, 3f);
            run.Handle();
            yield return Drive(parked, 0f, 5f);
            _truck.Recover();
            run.Towed();
            yield return Drive(parked, 0f, 3f);
            CargoState state = run.Delivery.State;
            Report("putting the truck back up keeps the cargo", state != null && state.Condition > 0.99f && run.Delivery.Tows == 1, $"{(state != null ? state.Condition * 100f : 0f):0} % whole");
            var body = _truck.GetComponent<Rigidbody>();
            body.position += Vector3.up * 1.2f;
            body.rotation = Quaternion.Euler(0f, 90f, 95f);
            yield return Drive(default, 0f, 4f);
            int loose = 0;
            foreach (Rigidbody piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (piece != body && piece.name.StartsWith("Crate")) loose++;
            Picture("40-spill", t.position + new Vector3(-6f, 4f, 8f), t.position);
            Delivery.Receipt slip = run.Delivery.Last;
            Report("rolling over loses the cargo", slip != null && slip.Lost && loose == 8 && _truck.load < 1f && slip.Total == 0, $"{loose} crates on the ground, load {_truck.load:0} kg");
            // Loose crates lie where the camera looks from; it stays outside the truck. A wall there still pushes it in.
            var follow = FindFirstObjectByType<TruckCamera>();
            Vector3 focus = t.position + Vector3.up * follow.height, eye = follow.transform.position;
            Debug.Log($"DRIVECHECK the overturned truck lies at {t.position}, up {t.up}, moves {body.linearVelocity.magnitude:0.000} m/s, turns {body.angularVelocity.magnitude:0.000}, camera {Vector3.Distance(eye, focus):0.0} m away");
            Rigidbody near = null;
            foreach (Rigidbody piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (piece != body && piece.name.StartsWith("Crate")) near = piece;
            near.isKinematic = true;
            near.position = near.transform.position = Vector3.Lerp(focus, eye, 0.35f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            float past = Vector3.Distance(follow.transform.position, focus);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetPositionAndRotation(Vector3.Lerp(focus, eye, 0.6f), follow.transform.rotation);
            wall.transform.localScale = new Vector3(6f, 6f, 0.2f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            float before = Vector3.Distance(follow.transform.position, focus);
            Destroy(wall);
            Report("the camera looks past lost cargo, but not through a wall", past > follow.distance * 0.8f && before < follow.distance * 0.65f, $"{past:0.0} m behind a crate, {before:0.0} m before a wall, of {follow.distance:0.0} m");
            run.Delivery.Dismiss();
            _truck.Recover();

            // Set down where its own lost crates lie: it stands on the ground, and what lies further away stays.
            near.isKinematic = false;
            _truck.MoveTo(new Vector3(0f, 0f, -40f), 90f);
            run.Moved();
            yield return Drive(parked, 0f, 3f);
            float free = t.position.y;
            _truck.MoveTo(new Vector3(-20f, 0f, -30f), 90f);
            run.Moved();
            yield return Drive(parked, 0f, 1f);
            var crates = new System.Collections.Generic.List<Rigidbody>();
            foreach (Rigidbody piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (piece != body && piece.name.StartsWith("Crate")) crates.Add(piece);
            for (int i = 0; i < crates.Count; i++) crates[i].position = crates[i].transform.position = new Vector3(i == 0 ? 6f : -3f + i * 0.7f, 0.6f, i == 0 ? -46f : -40f + i % 2 * 1.1f);
            Physics.SyncTransforms();
            yield return Drive(parked, 0f, 1.5f);
            _truck.MoveTo(new Vector3(0f, 0f, -40f), 90f);
            run.Moved();
            yield return Drive(parked, 0f, 3f);
            int left = 0;
            foreach (Rigidbody piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (piece != body && piece.name.StartsWith("Crate")) left++;
            float leans = Vector3.Angle(t.up, Vector3.up);
            Picture("41-room", t.position + new Vector3(-7f, 4f, 8f), t.position);
            Report("set down where lost cargo lies, it stands on the ground, and cargo further away stays", crates.Count == 8 && leans < 2f && Mathf.Abs(t.position.y - free) < 0.03f && left >= 1 && left < 8,
                $"leans {leans:0.0} degrees, {(t.position.y - free) * 100f:0} cm higher than without it, {left} of {crates.Count} crates left");

            // Over the logs with crates: carefully, then flat out.
            foreach (Rigidbody piece in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (piece != body) Destroy(piece.gameObject);
            var kept = new float[2];
            for (int i = 0; i < 2; i++)
            {
                _truck.MoveTo(new Vector3(job.From.X, 0f, job.From.Z), 90f);
                run.Take(job);
                run.Moved();
                yield return Drive(parked, 0f, 3f);
                run.Handle();
                yield return Drive(parked, 0f, 5f);
                _truck.MoveTo(new Vector3(-20f, 0f, i == 0 ? -6f : -30f), 0f);
                run.Moved();
                yield return Drive(parked, 0f, 3f);
                float fastest = 0f;
                for (float clock = 0f; clock < 60f && t.position.z < 36f && run.Delivery.State != null; clock += 0.1f)
                {
                    yield return Drive(i == 0 ? new DriverInput { Drive = Mathf.Clamp01(1.3f - _truck.Speed), AllWheelDrive = true, Mode = GearMode.Low } : new DriverInput { Drive = 1f, AllWheelDrive = true }, 0f, 0.1f);
                    fastest = Mathf.Max(fastest, _truck.Speed * 3.6f);
                }
                kept[i] = run.Delivery.State != null ? run.Delivery.State.Condition : 0f;
                Report(i == 0 ? "careful over the logs spares the cargo" : "flat out over the logs breaks some of it", i == 0 ? kept[0] > 0.95f && t.position.z > 35f : kept[1] < 0.95f && kept[1] < kept[0], $"{kept[i] * 100f:0} % whole, up to {fastest:0} km/h, got to z {t.position.z:0}");
                run.GiveUp();
            }

            // Given up half loaded, nothing of it stays on the truck.
            _truck.MoveTo(new Vector3(job.From.X, 0f, job.From.Z), 90f);
            run.Moved();
            yield return Drive(parked, 0f, 3f);
            float bare = body.mass;
            run.Take(job);
            run.Handle();
            yield return Drive(parked, 0f, 2f);
            Stage stage = run.Delivery.Stage;
            float half = _truck.load;
            var setup = _truck.GetComponent<TruckSetup>();
            run.GiveUp();
            bool shown = FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(p => p.IsChildOf(t) && (p.name.StartsWith("Crate") || p.name == "Straps"));
            Report("given up while loading, the truck is empty again", stage == Stage.Loading && half > 100f && half < job.Cargo.Mass - 100f && _truck.load < 1f && Mathf.Abs(body.mass - bare) < 1f && !shown && setup.Carrying == null,
                $"{half:0} of {job.Cargo.Mass:0} kg were on it, {_truck.load:0} kg after{(shown ? ", crates still to be seen" : "")}");
        }

        /// <summary>Drives at normal speed and reports how smoothly the phone draws it.</summary>
        private IEnumerator PhoneParts()
        {
            _slow = true;
            Debug.Log($"DRIVECHECK phone {SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.systemMemorySize} MB, screen {Screen.width}x{Screen.height}");
            FindFirstObjectByType<TruckInput>().enabled = false;
            while (!WarmUp.Done) yield return null;
            Debug.Log($"DRIVECHECK ready {Time.realtimeSinceStartup:0.0} s after the start");
            if (CheckMode.Scale > 0f) new FixedPicture().Keep(CheckMode.Scale);
            yield return new WaitForSecondsRealtime(3f);
            var meter = StartCoroutine(Frames());
            FrameMeter area = FrameMeter.Begin(false), whole = FrameMeter.Begin(false);
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 0f, 32f);
            Debug.Log($"DRIVECHECK mud driven, at z {_truck.transform.position.z:0}");
            area.Tell("mud");
            foreach (int route in new[] { 2, 0, 1, 3 })
            {
                yield return FollowRoute(route);
                area.Tell(FindFirstObjectByType<RouteMap>().land.Routes[route].Name);
            }
            whole.Tell("whole run");
            StopCoroutine(meter);
            Debug.Log("DRIVECHECK phone " + (_failed ? "FAILED" : "PASSED"));
        }

        /// <summary>
        /// The Forest Track once, to compare what this run was started with to another: by itself, or driven by hand for three minutes. Whoever drives by hand is not told what the
        /// resolution is; it stands in the log only.
        /// </summary>
        private IEnumerator TrackParts(bool byHand)
        {
            _slow = Application.isMobilePlatform;
            while (!WarmUp.Done) yield return null;
            if (CheckMode.Scale > 0f) new FixedPicture().Keep(CheckMode.Scale);
            FindFirstObjectByType<TruckInput>().enabled = byHand;
            yield return new WaitForSecondsRealtime(3f);
            FrameMeter meter = FrameMeter.Begin();
            if (byHand)
            {
                FindFirstObjectByType<RouteGuide>().GoTo(0);
                yield return new WaitForSecondsRealtime(_slow ? 180f : 3f);
            }
            else yield return FollowRoute(0);
            meter.Tell("Forest Track");
            // Some settings go off by themselves, and the resolution must not have adapted: then the run measured something else than its name says.
            bool kept = WishedSettings.Kept(CheckMode.Settings ?? WishedSettings.Usual, out string now);
            Report("it kept what it was started with to the end", kept && (CheckMode.Scale <= 0f || Mathf.Approximately(FixedPicture.Scale, CheckMode.Scale)), $"{now}, resolution {FixedPicture.Scale:0.00}");
            Finish();
        }

        /// <summary>Drives one job after the other over all kinds of ground, with real saves, and sums up every minute.</summary>
        private IEnumerator PlayParts(int minutes)
        {
            _slow = true;
            while (!WarmUp.Done) yield return null;
            var saves = new SaveCheck(this, _folder);
            yield return saves.Begin();
            _truck = PlayersTruck.Find();
            FindFirstObjectByType<TruckInput>().enabled = false;
            if (CheckMode.Scale > 0f) new FixedPicture().Keep(CheckMode.Scale);
            yield return new WaitForSecondsRealtime(3f);
            FrameMeter minute = FrameMeter.Begin(), whole = FrameMeter.Begin(false);
            float until = Time.realtimeSinceStartup + minutes * 60f;
            StartCoroutine(Minutes());
            for (int job = 0; Time.realtimeSinceStartup < until; job++) yield return DriveJob(job % 8);
            whole.Tell("whole drive");
            Debug.Log($"DRIVECHECK play {saves.Saves}");
            Finish();

            IEnumerator Minutes()
            {
                for (int n = 1; ; n++) { yield return new WaitForSecondsRealtime(60f); minute.Tell("minute " + n); }
            }
        }

        /// <summary>Stands in the forest and leaves out one thing at a time, to see what the phone spends its time on.</summary>
        private IEnumerator CostParts()
        {
            PhoneQuality.On = false;
            FindFirstObjectByType<TruckInput>().enabled = false;
            var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            var land = FindFirstObjectByType<RouteMap>().land;
            land.Routes[0].Sample(200f, out float x, out _, out float z, out float dx, out float dz);
            _truck.MoveTo(new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            Application.targetFrameRate = 120;
            yield return new WaitForSecondsRealtime(4f);
            var all = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            void Show(string name, bool on) { foreach (MeshRenderer r in all) if (r.name == name) r.enabled = on; }
            void Far(bool on) { foreach (MeshRenderer r in all) if ((r.name.StartsWith("Needles") || r.name == "Trunk") && Vector3.Distance(r.transform.position, _truck.transform.position) > 80f) r.enabled = on; }
            var volume = FindFirstObjectByType<UnityEngine.Rendering.Volume>();
            Camera view = Camera.main;
            yield return Cost("everything");
            pipeline.renderScale = 0.65f; yield return Cost("resolution 65 %"); pipeline.renderScale = 1f; yield return Cost("resolution 100 %"); pipeline.renderScale = PhoneQuality.Scale;
            pipeline.msaaSampleCount = 1; yield return Cost("no edge smoothing"); pipeline.msaaSampleCount = 4; yield return Cost("full edge smoothing"); pipeline.msaaSampleCount = 2;
            float shadows = pipeline.shadowDistance;
            pipeline.shadowDistance = 0f; yield return Cost("no shadows"); pipeline.shadowDistance = shadows;
            Show("Needles", false); Show("Needles, plain", false); yield return Cost("no needles"); Show("Needles", true); Show("Needles, plain", true);
            Far(false); yield return Cost("no trees beyond 80 m"); Far(true);
            Show("Land", false); Show("Land, fine", false); yield return Cost("no land"); Show("Land", true); Show("Land, fine", true);
            volume.enabled = false; yield return Cost("no grading"); volume.enabled = true;
            view.allowHDR = false; yield return Cost("no HDR"); view.allowHDR = true;
            yield return Cost("everything again");
            Application.targetFrameRate = 60;
            Debug.Log("DRIVECHECK cost PASSED");
        }

        private static IEnumerator Cost(string what)
        {
            yield return new WaitForSecondsRealtime(0.7f);
            var timing = new FrameTiming[1];
            float since = Time.realtimeSinceStartup, cpu = 0f, gpu = 0f, render = 0f;
            int frames = 0, counted = 0;
            while (Time.realtimeSinceStartup - since < 2.8f)
            {
                yield return null;
                frames++;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0 || timing[0].gpuFrameTime > 1000.0) continue;
                cpu += (float)timing[0].cpuMainThreadFrameTime;
                render += (float)timing[0].cpuRenderThreadFrameTime;
                gpu += (float)timing[0].gpuFrameTime;
                counted++;
            }
            counted = Mathf.Max(1, counted);
            Debug.Log($"DRIVECHECK cost {what}: {(Time.realtimeSinceStartup - since) * 1000f / frames:0.0} ms a frame, GPU {gpu / counted:0.0}, main thread {cpu / counted:0.0}, render thread {render / counted:0.0}");
        }

        private bool _away;
        private void OnApplicationPause(bool paused) { if (paused) _away = true; }

        /// <summary>One line about frame times every ten seconds.</summary>
        private IEnumerator Frames()
        {
            var times = new System.Collections.Generic.List<float>();
            var timing = new FrameTiming[1];
            float since = Time.realtimeSinceStartup, cpu = 0f, gpu = 0f;
            int counted = 0;
            while (true)
            {
                yield return null;
                times.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (_away) { _away = false; Debug.Log($"DRIVECHECK the app was in the background, back after {times[times.Count - 1]:0} ms"); times.RemoveAt(times.Count - 1); continue; } // not a slow picture
                if (times[times.Count - 1] > 100f) Debug.Log($"DRIVECHECK long frame {times[times.Count - 1]:0} ms at {_truck.transform.position.x:0} {_truck.transform.position.z:0}");
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime < 1000.0) { cpu += (float)timing[0].cpuMainThreadFrameTime; gpu += (float)timing[0].gpuFrameTime; counted++; }
                if (Time.realtimeSinceStartup - since < 10f) continue;
                times.Sort();
                float total = 0f;
                foreach (float time in times) total += time;
                Vector3 p = _truck.transform.position;
                Debug.Log($"DRIVECHECK frames {1000f * times.Count / total:0} a second, 95 % within {times[times.Count * 95 / 100]:0.0} ms, worst {times[times.Count - 1]:0} ms, main thread {cpu / Mathf.Max(1, counted):0.0} ms, GPU {gpu / Mathf.Max(1, counted):0.0} ms, scale {PhoneQuality.Scale:0.00}, at {p.x:0} {p.z:0}, {(_truck.Speed * 3.6f):0} km/h");
                times.Clear();
                cpu = gpu = 0f;
                counted = 0;
                since = Time.realtimeSinceStartup;
            }
        }

        /// <summary>The panels as the player sees them. Needs a real window, so it does not run in batch mode.</summary>
        private IEnumerator ScreenParts()
        {
            IEnumerator Shot(string name)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                yield return new WaitForEndOfFrame();
                // On a phone Unity adds the folder by itself.
                ScreenCapture.CaptureScreenshot(Application.isMobilePlatform ? name + ".png" : Path.Combine(_folder, name + ".png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }
            var map = FindFirstObjectByType<RouteMap>();
            var setup = _truck.GetComponent<TruckSetup>();
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot("30-start");
            setup.Toggle();
            yield return Shot("31-setup");
            setup.SetLogs(3);
            setup.Use(SuspensionPreset.All[2]);
            yield return Shot("32-setup-changed");
            setup.SetLogs(7);
            setup.Close();
            map.Toggle();
            yield return Shot("33-map");
            map.guide.GoTo(2);
            map.Toggle();
            yield return new WaitForSeconds(2f);
            yield return Shot("34-route");
            var input = FindFirstObjectByType<TruckInput>();
            input.showTouchControls = true;
            yield return Shot("35-touch");
            input.showTouchControls = false;
            var run = FindFirstObjectByType<DeliveryRun>();
            map.OpenJobs();
            yield return Shot("36-jobs");
            run.Take(run.jobs.All[1]);
            map.OpenJobs();
            yield return Shot("37-pickup");
            Stop camp = run.jobs.All[1].From;
            _truck.MoveTo(new Vector3(camp.X, map.land.Height(camp.X, camp.Z), camp.Z), 0f);
            run.Moved();
            yield return new WaitForSeconds(4f);
            yield return Shot("38-load");
            run.Handle();
            yield return new WaitForSeconds(6f);
            yield return Shot("39-carry");
            Stop goal = run.jobs.All[1].To;
            _truck.MoveTo(new Vector3(goal.X, map.land.Height(goal.X, goal.Z), goal.Z), 0f);
            run.Moved();
            yield return new WaitForSeconds(4f);
            run.Handle();
            yield return new WaitForSeconds(6f);
            yield return Shot("40-receipt");
            float frames = Time.frameCount, since = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(4f);
            Debug.Log($"DRIVECHECK screen {Screen.width}x{Screen.height}, {(Time.realtimeSinceStartup - since) / (Time.frameCount - frames) * 1000f:0.0} ms a frame");
            Quit(0);
        }

        /// <summary>Things measured on real trucks: tipping angle, stopping distance, turning circle.</summary>
        private IEnumerator RealParts()
        {
            Transform t = _truck.transform;
            var setup = _truck.GetComponent<TruckSetup>();
            foreach (int logs in new[] { 7, 0 })
            {
                setup.SetLogs(logs);
                var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.transform.position = new Vector3(0f, 200f, 0f);
                table.transform.localScale = new Vector3(30f, 1f, 30f);
                table.AddComponent<SurfaceZone>().surface = new Surface(2f, 1f, 0.01f, 0f); // so that it tips before it slides
                table.AddComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                _truck.MoveTo(new Vector3(0f, 200.6f, 0f), 0f);
                yield return Drive(new DriverInput { Handbrake = true }, 0f, 4f);
                float angle = 0f;
                bool lifted = false;
                var step = new WaitForFixedUpdate();
                while (angle < 60f && !lifted)
                {
                    angle += 2f * Time.fixedDeltaTime;
                    table.GetComponent<Rigidbody>().MoveRotation(Quaternion.Euler(0f, 0f, -angle)); // the left side goes up
                    _truck.Input = new DriverInput { Handbrake = true };
                    lifted = _truck.Wheels[0].Load + _truck.Wheels[2].Load + _truck.Wheels[4].Load < 500f;
                    yield return step;
                }
                Report($"tips on a tilt table, {logs} logs", angle > 25f && angle < 42f, $"{angle:0} degrees, {Mathf.Tan(angle * Mathf.Deg2Rad):0.00} g");
                Destroy(table);
                yield return Place(-60f, -40f);
            }
            setup.SetLogs(7);

            yield return Place(-60f, -40f);
            float reached = 0f;
            while (_truck.Speed * 3.6f < 50f && reached < 40f) { yield return Drive(new DriverInput { Drive = 1f }, 0f, 0.1f); reached += 0.1f; }
            Vector3 from = t.position;
            float v = _truck.Speed, time = 0f;
            while (_truck.Speed > 0.3f && time < 15f) { yield return Drive(new DriverInput { Drive = -1f }, 0f, 0.02f); time += 0.02f; }
            float stop = Vector3.Distance(from, t.position), best = v * v / (2f * 0.70f * 9.81f), worst = v * v / (2f * 0.51f * 9.81f) * 1.15f;
            Report("stops from 50 km/h on gravel", stop > best * 0.95f && stop < worst && _maxTilt < 12f, $"{stop:0.0} m, published grip gives {best:0}-{worst:0} m, took {reached:0} s to reach it, nose dips {_maxTilt:0.0} degrees");

            // Turning circle at walking pace: distance driven over change of heading, both ways round.
            foreach (float side in new[] { 1f, -1f })
            {
                yield return Place(-38f, 150f);
                float driven = 0f, turned = 0f;
                for (float clock = 0f; clock < 40f; clock += 0.1f)
                {
                    Vector3 before = t.position;
                    float heading = t.eulerAngles.y;
                    yield return Drive(new DriverInput { Drive = Mathf.Clamp01((1.6f - _truck.Speed) * 1.5f), Mode = GearMode.Low }, side, 0.1f);
                    if (clock < 6f) continue;
                    driven += Vector3.Distance(before, t.position);
                    turned += Mathf.Abs(Mathf.DeltaAngle(heading, t.eulerAngles.y)) * Mathf.Deg2Rad;
                }
                // The outer front wheel runs further out than the middle of the truck.
                float middle = driven / Mathf.Max(turned, 0.01f), outer = Mathf.Sqrt(Mathf.Pow(middle + 1f, 2f) + 9f);
                Report("turning circle to the " + (side > 0f ? "right" : "left"), outer > 9f && outer < 12.5f, $"{outer:0.0} m radius at the outer front wheel, {middle:0.0} m at the middle, {turned * Mathf.Rad2Deg:0} degrees driven");
            }
        }

        /// <summary>Drives a route from end to end like a careful driver, looking ahead along the line.</summary>
        private IEnumerator FollowRoute(int number)
        {
            Transform t = _truck.transform;
            var guide = FindFirstObjectByType<RouteGuide>();
            Route route = guide.land.Routes[number];
            bool soft = route.Ground == Ground.Sand || route.Ground == Ground.WetEarth;
            _truck.GetComponent<TruckSetup>().Use(SuspensionPreset.All[route.Ground == Ground.Rock ? 2 : soft ? 3 : 0]);
            guide.GoTo(number);
            yield return Drive(default, 0f, 2f);
            _maxTilt = _maxHeight = 0f;
            Time.timeScale = _slow ? 1f : 8f;
            float along = 6f, time = 0f, widest = 0f, stuck = 0f, travel = 0f, bottomed = 0f;
            int shots = 0, falls = 0;
            float cruise = route.Ground == Ground.Rock ? 2.6f : route.Width < 3.5f ? 4f : 4.5f;
            var step = new WaitForFixedUpdate();
            var gear = GearMode.Auto;
            while (along < route.Length - 8f && time < 420f && stuck < 25f)
            {
                Vector3 p = t.position;
                float nearest = float.MaxValue, best = along;
                for (float a = along - 3f; a < along + 6f; a += 0.5f)
                {
                    route.Sample(a, out float x, out _, out float z, out _, out _);
                    float d = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                    if (d < nearest) { nearest = d; best = a; }
                }
                stuck = best > along + 0.01f ? 0f : stuck + Time.fixedDeltaTime;
                along = Mathf.Max(along, best);
                widest = Mathf.Max(widest, Mathf.Sqrt(nearest));
                float ahead = 5.5f + _truck.Speed * 0.7f;
                route.Sample(along + ahead, out float tx, out _, out float tz, out _, out _);
                Vector3 rear = t.TransformPoint(0f, 0f, -1.95f), aim = t.InverseTransformDirection(new Vector3(tx - rear.x, 0f, tz - rear.z));
                float angle = Mathf.Atan2(aim.x, aim.z), wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(angle) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                float speed = Mathf.Lerp(cruise, 2f, Mathf.Abs(wanted) / 25f), gap = speed - _truck.Speed;
                gear = gear == GearMode.Auto && gap > speed * 0.7f && time > 4f ? GearMode.Low : gear == GearMode.Low && _truck.Speed > 1.2f && travel > 6f ? GearMode.Auto : gear;
                travel = gear == GearMode.Low ? travel + Time.fixedDeltaTime : 0f;
                _truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
                _truck.Input = new DriverInput { Drive = Mathf.Clamp(gap * 0.9f, _truck.Speed > 1.5f ? -0.6f : 0f, 1f), AllWheelDrive = true, DiffLock = gear == GearMode.Low, Mode = gear };
                Watch();
                for (int i = 0; i < 6; i++) if (_truck.Compression(i) > 1f) { bottomed += Time.fixedDeltaTime; break; }
                if (guide.land.Height(p.x, p.z) > p.y + 1.5f) falls++;
                time += Time.fixedDeltaTime;
                if (!_slow && shots < 2 && along > route.Length * (shots == 0 ? 0.30f : 0.62f))
                {
                    route.Sample(along + 14f, out float cx, out float cy, out float cz, out _, out _);
                    Vector3 eye = new Vector3(cx, cy + 2.6f, cz) + t.right * (shots == 0 ? 1.5f : -1.5f);
                    eye.y = Mathf.Max(eye.y, guide.land.Height(eye.x, eye.z) + 1.2f);
                    Picture($"route{number + 1}-{(shots == 0 ? "a" : "b")}", eye, p + Vector3.up);
                    Picture($"route{number + 1}-{(shots == 0 ? "c" : "d")}", p - t.forward * 11f + Vector3.up * 5f, p + t.forward * 8f);
                    shots++;
                }
                yield return step;
            }
            Time.timeScale = _slow ? 1f : 5f;
            bool done = along >= route.Length - 8f;
            Report($"autopilot drives {route.Name}", done && widest < 1.6f && _maxTilt < 35f && falls == 0,
                $"{along:0} of {route.Length:0} m in {time:0} s, at most {widest:0.0} m off the middle, tilt {_maxTilt:0}, height {_maxHeight:0}, bump stops {bottomed:0.0} s, gear {gear}");
        }

        private IEnumerator Reel(Winch winch, float reel, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = winch.Assist(default);
                Watch();
                yield return step;
            }
        }

        private void Watch()
        {
            _maxTilt = Mathf.Max(_maxTilt, Vector3.Angle(Vector3.up, _truck.transform.up));
            _maxHeight = Mathf.Max(_maxHeight, _truck.transform.position.y);
        }

        private IEnumerator DriveParts()
        {
            Transform t = _truck.transform;
            var all = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
            var auto = new DriverInput { Drive = 1f, Mode = GearMode.Auto };

            yield return Drive(default, 0f, 3f);
            int grounded = 0;
            foreach (Wheel w in _truck.Wheels) if (w.Grounded) grounded++;
            Report("stands still", grounded == 6 && Mathf.Abs(_truck.Speed) < 0.05f && _maxTilt < 5f, $"{grounded} wheels down, height {t.position.y:0.00}");
            Picture("1-start");

            yield return Place(-60f, -40f);
            yield return Drive(auto, 0f, 14f);
            float speed = _truck.Speed * 3.6f, drift = t.position.x + 60f;
            Report("drives straight on the flat", speed > 40f && Mathf.Abs(drift) < 1.5f, $"{speed:0} km/h, drift {drift:0.0} m");
            yield return Drive(auto, 1f, 4f);
            Report("steers right and stays upright", t.position.x > -58f && _maxTilt < 25f, $"moved {t.position.x + 60f:0.0} m right, tilt {_maxTilt:0}");
            Picture("2-turn");

            yield return Place(0f, 0f);
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true }, 0f, 12f);
            Report("crosses the mud with AWD", t.position.z > 40f, $"z {t.position.z:0.0}");

            MudField mud = GameObject.Find("Mud").GetComponent<MudField>();
            float left = Deepest(mud, -1.05f, 25f), middle = Deepest(mud, 0f, 25f), aside = Deepest(mud, 4f, 25f);
            Report("leaves two ruts in the mud", left > 0.08f && middle < 0.03f && aside < 0.001f, $"under wheels {left * 100f:0} cm, between {middle * 100f:0} cm, beside {aside * 100f:0} cm");
            Picture("6-ruts", new Vector3(3.5f, 3f, 12f), new Vector3(0f, 0f, 24f));

            var low = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
            yield return Place(0f, 8f);
            yield return Drive(low, 0f, 8f);
            Report("drives again in its own ruts", t.position.z > 15f && _maxTilt < 15f, $"z {t.position.z:0.0}, tilt {_maxTilt:0}");
            Picture("7-again");

            yield return Place(0f, 57f);
            yield return Drive(auto, 0f, 3f);
            Time.timeScale = 1f; // particles need normal speed to look right
            yield return Drive(auto, 0f, 1.5f);
            Picture("10-spray", t.position - t.forward * 5.5f + t.right * 3.6f + Vector3.up * 0.9f, t.position - t.forward * 1.9f);
            Time.timeScale = _slow ? 1f : 5f;
            yield return Drive(auto, 0f, 6f);
            float sink = 0f;
            foreach (Wheel w in _truck.Wheels) sink = Mathf.Max(sink, w.Sink);
            Report("rear drive digs into deep mud", t.position.z < 72f && sink > 0.3f, $"z {t.position.z:0.0}, sunk {sink * 100f:0} cm");
            Picture("3-stuck");
            yield return Drive(new DriverInput { Drive = -1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 0f, 12f);
            Report("backs out with AWD and lock", t.position.z < 52f, $"z {t.position.z:0.0}");
            Picture("8-hole", new Vector3(4.5f, 2.6f, 52f), new Vector3(0f, -0.1f, 57f));

            yield return Place(34f, 16f);
            yield return Drive(all, 0f, 26f);
            Report("climbs the 25 degree hill", _maxHeight > 9f, $"height {_maxHeight:0.0}, z {t.position.z:0.0}, tilt {_maxTilt:0}");
            Picture("4-hill");

            yield return Place(-20f, -2f);
            yield return Drive(all, 0f, 28f);
            Report("crosses the logs", t.position.z > 30f && _maxTilt < 30f, $"z {t.position.z:0.0}, tilt {_maxTilt:0}");

            yield return Place(-20f, 36f);
            yield return Drive(all, 0f, 10f);
            Picture("5-rocks");
            yield return Drive(all, 0f, 20f);
            Report("crosses the rocks", t.position.z > 66f && _maxTilt < 45f, $"z {t.position.z:0.0}, tilt {_maxTilt:0}");

            Picture("0-front", t.position + t.forward * 6.5f + t.right * 4.2f + Vector3.up * 1.6f, t.position + Vector3.up * 0.7f);
            Picture("9-chase", t.position - t.forward * 9f - t.right * 3f + Vector3.up * 4f, t.position + t.forward * 3f + Vector3.up);
            Report("draws fast enough", MeasureFrame() < 33f, $"{_frameMs:0.0} ms a frame at 1280x720 on this computer");
        }

        private IEnumerator Place(float x, float z)
        {
            _truck.transform.SetPositionAndRotation(new Vector3(x, 0.3f, z), Quaternion.identity);
            Physics.SyncTransforms();
            _truck.Recover();
            yield return Drive(default, 0f, 2f);
            _maxTilt = _maxHeight = 0f;
        }

        private IEnumerator Drive(DriverInput input, float steer, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                Watch();
                yield return step;
            }
        }

        internal void Report(string name, bool ok, string detail)
        {
            _failed |= !ok;
            _checked++;
            Debug.Log($"DRIVECHECK {(ok ? "PASS" : "FAIL")} {name} [{detail}]");
        }

        private float _frameMs;

        /// <summary>Time to draw one frame and wait for the graphics chip to finish it.</summary>
        private float MeasureFrame()
        {
            Camera view = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            view.targetTexture = target;
            float start = 0f;
            for (int i = 0; i < 45; i++)
            {
                if (i == 15) start = Time.realtimeSinceStartup;
                view.Render();
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            }
            _frameMs = (Time.realtimeSinceStartup - start) * 1000f / 30f;
            view.targetTexture = null;
            RenderTexture.active = null;
            return _frameMs;
        }

        private static float Deepest(MudField mud, float x, float z)
        {
            float depth = 0f;
            for (float d = -0.3f; d <= 0.3f; d += 0.05f) depth = Mathf.Max(depth, mud.DepthAt(new Vector3(x + d, 0f, z)));
            return depth;
        }

        private void Picture(string name)
            => Picture(name, _truck.transform.position + new Vector3(7f, 3.5f, 9f), _truck.transform.position + Vector3.up * 0.5f);

        internal void TakePicture(string name, Vector3 from, Vector3 at) => Picture(name, from, at);

        private void Picture(string name, Vector3 from, Vector3 at)
        {
            if (_slow) return; // it would show in the frame times
            Camera view = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            view.transform.position = from;
            view.transform.LookAt(at);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            view.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), image.EncodeToPNG());
            Destroy(target);
            Destroy(image);
        }
    }
}
#endif
