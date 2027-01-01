#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// A file that was saved on today's tyres and is opened on those of this run. With "giving-" before the name those are tyres that give way, on which the truck stands lower; without it they are the same, and nothing may move.
    /// Nothing is lost, every wheel stays on the ground it stood on, the truck is at rest, and from then on the file stays the same to the byte. docs/results/2027-01-02-computer-jockey-and-saves.md.
    /// </summary>
    internal partial class SaveCheck
    {
        // Across its own spring. So far apart the game itself takes two places for the same one and writes nothing: GameSave.Stands.
        private const float SameGround = 0.01f;
        private const float AtRest = 0.002f; // m in the last second of three; judged, a tenth of what the restarts above call still moving

        private readonly List<string> _warned = new List<string>();

        private void Warned(string text, string where, LogType type)
        {
            if (type == LogType.Warning && text.StartsWith("Saved")) _warned.Add(text);
        }

        private static void Today(Scene scene, LoadSceneMode mode)
        {
            foreach (TruckController truck in Object.FindObjectsByType<TruckController>(FindObjectsSortMode.None)) truck.GivingTyres = false;
        }

        private IEnumerator OtherTyres()
        {
            _save.enabled = false;
            // What players have: files that earlier builds wrote, never changed since.
            foreach ((string name, bool trailer, bool rescue) in new[] { ("public-game", false, false), ("app-23", true, false), ("stuck-truck", false, true), ("stuck-truck-after-app-23", false, true), ("phase-1.1", false, false), ("phase-1.2", false, false) })
            {
                string kept = Path.Combine(Application.dataPath, $"../Tests.Headless/saves/{name}.save");
                if (!File.Exists(kept)) { _check.Report("the file " + name, !Application.isEditor, "not here"); continue; }
                _save.enabled = false; // the options ask it to save, and that must not go over the file put there
                Options.Set(Option.Trailer, trailer ? 1 : 0);
                Options.Set(Option.Rescue, rescue ? 1 : 0);
                yield return Opened("the file " + name, File.ReadAllText(kept));
                if (name == "public-game") yield return WithoutFile(File.ReadAllText(kept));
            }
            _save.enabled = false;
            Options.Set(Option.Trailer, 0);
            Options.Set(Option.Rescue, 0);

            // What those do not have: logs, a heavy load on a slope, and a cable that carries the truck.
            bool gives = _truck.GivingTyres;
            foreach (string what in new[] { "logs on the bed, on the 15 degree hill", "4.6 t of a job on the bed, on the 15 degree hill", "hanging on the winch on the 35 degree hill" })
            {
                _save.enabled = false;
                Fresh();
                SceneManager.sceneLoaded += Today;
                yield return Restart();
                SceneManager.sceneLoaded -= Today;
                _run.SetProgress(1234, 3, id => id == "logs-depot" ? 460 : 0);
                if (what[0] == '4') yield return Load(3);
                if (what[0] == 'h') yield return HangOnHill();
                else
                {
                    yield return Put(20f, 30f, 0f, 6f);
                    _input.Restore(true, false, true, GearMode.Auto);
                    yield return Settle(1f);
                }
                _save.SaveNow();
                string file = File.ReadAllText(Main);
                _save.enabled = false;
                yield return Opened(what, file);
                if (gives) yield return Back(what);
            }
        }

        /// <summary>How far this wheel has moved over the ground: across the line on which its spring stood in the file, whatever the tyre and the spring give along it.</summary>
        private float Across(int wheel, Vector3 place, Quaternion turn)
        {
            Transform t = _truck.transform;
            Vector3 mount = t.InverseTransformPoint(_truck.WheelMiddle(wheel)), now = _body.position + _body.rotation * mount, was = place + turn * mount;
            return Vector3.ProjectOnPlane(now - was, turn * Vector3.up).magnitude;
        }

        private float Farthest(Vector3 place, Quaternion turn)
        {
            float most = 0f;
            for (int i = 0; i < _truck.Wheels.Count; i++) most = Mathf.Max(most, Across(i, place, turn));
            return most;
        }

        private string Stood(Vector3 place, Quaternion turn)
        {
            Vector3 away = (_body.position - place) * 1000f, nod = (Quaternion.Inverse(turn) * _body.rotation).eulerAngles;
            return $"body {away.x:0.0} {away.y:0.0} {away.z:0.0} mm (right, up, ahead on the map), nods {Mathf.DeltaAngle(0f, nod.x):0.00} and leans {Mathf.DeltaAngle(0f, nod.z):0.00} and turns {Mathf.DeltaAngle(0f, nod.y):0.00} degrees, wheels up to {Farthest(place, turn) * 1000f:0.0} mm over the ground";
        }

        private IEnumerator Opened(string what, string file)
        {
            SaveData old = JsonUtility.FromJson<SaveData>(file.Split('\n')[1]);
            VehicleSave v = old.Vehicle(old.Driving);
            Vector3 place = new Vector3(v.X, v.Y, v.Z);
            Quaternion turn = new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW).normalized;
            Fresh();
            File.WriteAllText(Main, file);
            Time.timeScale = 0f; // the clock of the job must not run on
            _warned.Clear();
            Application.logMessageReceived += Warned;
            yield return Restart();
            Application.logMessageReceived -= Warned;

            string lost = Lost(old, v);
            Notice told = Object.FindFirstObjectByType<Notice>();
            if (told != null && told.Text.Contains("winch")) lost += $", the player is told \"{told.Text}\"";
            _check.Report($"{what}: nothing is lost", lost == "", (lost == "" ? "money, results, job, cargo, logs, switches and cable" : lost.Substring(2)) + (_warned.Count > 0 ? "; " + string.Join(" / ", _warned) : ""));
            float first = Farthest(place, turn);
            string opened = Stood(place, turn);

            Time.timeScale = 10f;
            Pose start = Now();
            var seen = new Watched();
            float last = 0f, cable = _winch.Length, pull = _winch.Tension;
            string way = "";
            for (int i = 0; i < 3; i++)
            {
                Vector3 before = _body.position;
                yield return Watch(start, seen, 1f);
                last = Vector3.Distance(before, _body.position);
                way += $" {last * 1000f:0.00}";
            }
            float after = Farthest(place, turn);
            if (_winch.Hooked) way += $", the cable {(_winch.Length - cable) * 1000f:0.000} mm longer and its pull from {pull / 1000f:0.00} to {_winch.Tension / 1000f:0.00} kN";
            _check.Report($"{what}: the wheels stand on the same ground", first < SameGround && after < SameGround, $"when opened: {opened}; 3 s later: {Stood(place, turn)}");
            _check.Report($"{what}: it is at rest", seen.Move < SameGround && last < AtRest && seen.Push < MostPush, $"mm in each second:{way}; from when it was opened at most {seen}");

            // From here on it is a file of these tyres.
            string Truck() => JsonUtility.ToJson(OnDisk().Vehicle(old.Driving));
            _save.SaveNow();
            string mine = Truck();
            Time.timeScale = 0f;
            _save.SaveNow();
            string whole = Text;
            VehicleSave own = OnDisk().Vehicle(old.Driving);
            yield return Restart();
            float off = Vector3.Distance(_body.position, new Vector3(own.X, own.Y, own.Z)); // on its own tyres it comes back exactly
            _save.SaveNow();
            bool same = Text == whole;
            string differs = same ? "" : Apart(Text, whole);
            Time.timeScale = 10f;
            Vector3 again = _body.position;
            yield return Settle(3f);
            float went = Vector3.Distance(again, _body.position);
            _save.SaveNow();
            bool still = Truck() == mine;
            string left = Lost(old, v);
            _check.Report($"{what}: saved and opened again it is the same to the byte", same && still && left == "" && off < 1e-4f,
                (same && still && left == "" ? $"{whole.Length} characters" : $"{differs} {(still ? "" : "3 s later: " + Apart(Truck(), mine))}{left}") + $"; put back {off * 1000f:0.000} mm off, {went * 1000f:0.00} mm further 3 s later");
        }

        /// <returns>Each thing that is not as the file says, with ", " before it.</returns>
        private string Lost(SaveData old, VehicleSave v)
        {
            Delivery d = _run.Delivery;
            DriverInput s = _input.Switches;
            string lost = "";
            void Is(string name, bool same) { if (!same) lost += ", " + name; }
            Is("money", d.Money == old.Player.Money && d.Done == old.Player.JobsDone);
            for (int i = 0; i < _run.jobs.All.Length; i++) Is("the result of " + _run.jobs.All[i].Id, _run.Best(i) == (old.Player.Best.Find(b => b.Job == _run.jobs.All[i].Id)?.Pay ?? 0));
            Is("the job", (d.Job?.Id ?? "") == old.Job.Id && d.Tows == old.Job.Tows);
            Is("the cargo", d.HasCargo == old.Job.Loaded && (!d.HasCargo || d.State.Condition == old.Job.Condition));
            Is("the logs", _setup.Logs == v.Setup.Logs);
            Is("weight", Mathf.Abs(_body.mass - v.Mass) < 1f);
            Is("the switches", s.Handbrake == v.Handbrake && s.AllWheelDrive == v.AllWheelDrive && s.DiffLock == v.DiffLock && (int)s.Mode == v.Gears);
            Is("the cable", _winch.Hooked == v.Winch.Hooked);
            if (_winch.Hooked && v.Winch.Hooked)
            {
                var hook = new Vector3(v.Winch.HookX, v.Winch.HookY, v.Winch.HookZ);
                Is("where the cable was made fast", Vector3.Distance(_winch.HookPoint, hook) < SameGround);
                Is("the length of the cable", Mathf.Abs(_winch.Length - v.Winch.Length) < 0.001f);
            }
            return lost;
        }

        /// <summary>Measured only: where the same truck comes to rest at that place without a file, set down by the game's own search, and let go a little above the ground.</summary>
        private IEnumerator WithoutFile(string file)
        {
            SaveData old = JsonUtility.FromJson<SaveData>(file.Split('\n')[1]);
            VehicleSave v = old.Vehicle(old.Driving);
            Vector3 place = new Vector3(v.X, v.Y, v.Z);
            Quaternion turn = new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW).normalized;
            _winch.Unhook();
            _truck.Restore(place, turn, v.Sink);
            string problem = _truck.SetDown(place, turn);
            Debug.Log($"DRIVECHECK save-tyres measured: searched for by the game at that place: {problem ?? "it stands"}; {Stood(place, turn)}");
            yield return Settle(3f);
            Debug.Log($"DRIVECHECK save-tyres measured: the same 3 s later: {Stood(place, turn)}");
            foreach (float above in new[] { 0f, 0.05f })
            {
                _truck.Restore(place + Vector3.up * above, turn, v.Sink);
                yield return Settle(6f);
                float deep = 0f;
                for (int i = 0; i < v.Sink.Length; i++) deep = Mathf.Max(deep, Mathf.Abs(_truck.Wheels[i].Sink - v.Sink[i]));
                Debug.Log($"DRIVECHECK save-tyres measured: let go {above * 100f:0} cm above where it stood, 6 s later: {Stood(place, turn)}; its wheels up to {deep * 1000f:0.0} mm deeper or less deep than in the file");
            }
        }

        /// <summary>Measured only: the file that these tyres wrote, opened on today's. Nobody but who tries the trial and switches it off again has one.</summary>
        private IEnumerator Back(string what)
        {
            _save.SaveNow();
            string file = File.ReadAllText(Main);
            SaveData old = JsonUtility.FromJson<SaveData>(file.Split('\n')[1]);
            VehicleSave v = old.Vehicle(old.Driving);
            _save.enabled = false;
            Fresh();
            File.WriteAllText(Main, file);
            SceneManager.sceneLoaded += Today;
            _warned.Clear();
            Application.logMessageReceived += Warned;
            yield return Restart();
            Application.logMessageReceived -= Warned;
            SceneManager.sceneLoaded -= Today;
            string lost = Lost(old, v);
            yield return Settle(3f);
            Debug.Log($"DRIVECHECK save-tyres measured: {what}, the other way, from tyres that give way to today's: {(lost == "" ? "nothing is lost" : "lost: " + lost.Substring(2))}; {Stood(new Vector3(v.X, v.Y, v.Z), new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW).normalized)}{(_warned.Count > 0 ? "; " + string.Join(" / ", _warned) : "")}");
        }
    }
}
#endif
