#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// A file that an earlier version of the game wrote, kept in Tests.Headless/saves and never changed. Only where the project is, so
    /// not on a phone; there tools/phone-check.sh updates a real installation.
    /// </summary>
    internal partial class SaveCheck
    {
        /// <summary>The text of a file without what came later than phase 1.2, and only where that says "nothing". Anything else stays and is found.</summary>
        private static string WithoutNewer(string text)
        {
            foreach (string newer in new[] { ",\"Around\":[]", ",\"SlidX\":0.0,\"SlidZ\":0.0,\"Lashing\":1.0", ",\"OnTrailer\":false", ",\"Parts\":[]", ",\"FuelUsed\":0.0", ",\"Trailer\":" + JsonUtility.ToJson(new TrailerSave()) }) text = text.Replace(newer, "");
            return text;
        }

        private static string Apart(string a, string b)
        {
            int i = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
            return $"from {i} on: {a.Substring(i, Mathf.Min(60, a.Length - i))} / {b.Substring(i, Mathf.Min(60, b.Length - i))}";
        }

        private IEnumerator Earlier()
        {
            yield return Earlier("1.1", "radio-ridge", 777, 5, 1, 37.5f);
            yield return Earlier("1.2", "samples-radio", 888, 6, 2, 21.5f);

            string kept = Kept("1.1");
            if (!File.Exists(kept)) yield break;
            // A kind of truck this game does not have.
            Fresh();
            File.Copy(kept, Main);
            Edit(f => f.Vehicles[0].Type = "from-elsewhere");
            yield return Restart();
            _check.Report("an unknown kind of truck: money, results and job stay, the truck starts as new", _run.Delivery.Money == 777 && _run.Best(1) == 460 && _run.Delivery.Job?.Id == "radio-ridge" && Mathf.Abs(_body.position.z + 20f) < 0.5f && _setup.Preset == 0 && _truck.type == "heavy-6x6", $"at {_body.position.x:0.0} {_body.position.z:0.0}, setup {_setup.Preset}");
        }

        private static string Kept(string phase) => Path.Combine(Application.dataPath, $"../Tests.Headless/saves/phase-{phase}.save");

        private IEnumerator Earlier(string phase, string job, int money, int done, int route, float driven)
        {
            string kept = Kept(phase);
            if (!File.Exists(kept)) { _check.Report("a file of phase " + phase, !Application.isEditor, "not here"); yield break; }
            byte[] bytes = File.ReadAllBytes(kept);
            Fresh();
            File.Copy(kept, Main);
            Time.timeScale = 0f; // the clock of the job must not run on
            yield return Restart();
            Delivery now = _run.Delivery;
            SuspensionConfig s = _truck.suspension;
            DriverInput d = _input.Switches;
            SaveData old = JsonUtility.FromJson<SaveData>(new SaveFile(_folder, "progress").Read(_ => SaveState.Good).Text);
            VehicleSave v = old.Vehicles[0];
            _check.Report($"phase {phase}: truck and job by their IDs", _truck.type == "heavy-6x6" && v.Type == "heavy-6x6" && v.Id == "truck-1" && old.Driving == "truck-1" && now.Job != null && now.Job.Id == job, $"{v.Id}, {v.Type}, {now.Job?.Id}");
            _check.Report($"phase {phase}: money, results and route", now.Money == money && now.Done == done && _run.Best(1) == 460 && _run.Best(5) == 505 && _run.Best(0) == 0 && _guide.Progress.Chosen == route && _guide.Progress.Driven == driven, $"{now.Money}, {now.Done} jobs");
            _check.Report($"phase {phase}: damaged cargo on the bed, towed once", now.Stage == Stage.Carrying && now.State.Condition == old.Job.Condition && now.State.Condition < 0.99f && now.Tows == 1 && now.Clock == old.Job.Clock && _body.mass == v.Mass, $"{now.State?.Condition * 100f:0.0} % whole, {now.Clock:0.0} s, {_body.mass:0} kg");
            _check.Report($"phase {phase}: the player's own setup and switches", _setup.Preset == 3 && s.Travel == 0.41f && s.Frequency == 1.71f && s.BumpDamping == 0.33f && s.ReboundDamping == 0.51f && s.AntiRoll == 0.44f && _truck.tyre.Pressure == 1.9f
                && d.AllWheelDrive && d.DiffLock && d.Handbrake && d.Mode == GearMode.Low, $"{s.Travel} m, {s.Frequency} Hz, {_truck.tyre.Pressure} bar");
            _save.SaveNow();
            string was = new SaveFile(_folder, "progress").Read(_ => SaveState.Good).Text, left = WithoutNewer(was);
            string first = System.Text.Encoding.UTF8.GetString(bytes);
            first = first.Substring(first.IndexOf('\n') + 1).TrimEnd('\n');
            if (!_truck.GivingTyres) _check.Report($"phase {phase}: saving again keeps every byte of it, and what is newer is empty", left == first, left == first ? $"{was.Length - left.Length} of {was.Length} are newer" : Apart(first, left));
            else
            {
                // It was saved on tyres that do not give way. On these it stands a little lower, but in the same place.
                Vector3 away = _body.position - new Vector3(v.X, v.Y, v.Z);
                float turned = Quaternion.Angle(_body.rotation, new Quaternion(v.TurnX, v.TurnY, v.TurnZ, v.TurnW));
                _check.Report($"phase {phase}: on other tyres it stands where it stood", new Vector2(away.x, away.z).magnitude < 0.05f && Mathf.Abs(away.y) < 0.12f && turned < 2f, $"{away.x * 100f:0.0} {away.z * 100f:0.0} cm aside, {away.y * 100f:0.0} up, turned {turned:0.0} degrees");
            }

            var place = new Vector3(v.X, v.Y, v.Z);
            float off = (_body.position - place).magnitude; // up to one step of the numbers, 0.004 mm this far out
            Time.timeScale = 10f;
            Pose before = Now();
            var seen = new Watched();
            yield return Watch(before, seen, 3f);
            _check.Report($"phase {phase}: the truck stands on the hill as it was left", off < 4e-6f && seen.Move < 0.001f && seen.Push < 0.01f, $"put back {off * 1000f:0.000000} mm off, leaning {Vector3.Angle(_truck.transform.up, Vector3.up):0} degrees, then at most {seen}");
        }

        private static string Difference(string a, string b)
        {
            string[] was = a.Split('\n'), now = b.Split('\n');
            for (int i = 0; i < was.Length && i < now.Length; i++) if (was[i] != now[i]) return $"{was[i]} became {now[i]}";
            return $"{was.Length} and {now.Length} lines";
        }

        /// <summary>Two trucks from one asset, and an asset with another name.</summary>
        private IEnumerator Apart()
        {
            var track = Object.FindFirstObjectByType<TestTrack>();
            Vehicle asset = track.vehicle;
            TruckController second = VehicleBuilder.Build(asset.Copy(), track.look, _guide.land.Grounds.Gravel, new Vector3(-60f, 1.8f, -30f));
            yield return Settle(1f); // it puts its own usual logs on its bed
            string asNew = VehicleCheck.Values(second);
            _setup.Use(3, new SuspensionConfig { Travel = 0.41f }, 1.2f);
            _setup.SetLogs(3);
            _truck.powertrain.Gears[1] = 5f; _truck.powertrain.TorqueCurve[3] = 1f; _truck.axles[1].drive.AlwaysDriven = false; _truck.axles[0].z = 2.5f; _winch.config.MaxLength = 12f;
            yield return Settle(3f);
            bool standing = true;
            foreach (Wheel w in second.Wheels) standing &= w.Grounded;
            _check.Report("two trucks of one kind share nothing", VehicleCheck.Values(second) == asNew && second.tyre.Pressure != 1.2f && second.suspension.Travel != 0.41f && second.Powertrain != _truck.Powertrain && standing, $"pressure {second.tyre.Pressure}, travel {second.suspension.Travel}, standing {standing}; {Difference(asNew, VehicleCheck.Values(second))}");
            Object.Destroy(second.gameObject);

            string name = asset.name;
            asset.name = "Renamed";
            yield return Restart();
            _save.SaveNow();
            string type = null;
            Edit(f => type = f.Vehicles[0].Type);
            asset.name = name;
            _check.Report("the name of the asset does not matter to saved games", type == "heavy-6x6", type);
        }
    }
}
#endif
