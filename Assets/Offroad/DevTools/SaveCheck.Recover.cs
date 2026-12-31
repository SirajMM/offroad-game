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
    /// Step R4 of the plan for recovery, on trial: the stuck truck is saved. The game ends at any moment of pulling it out and goes on there: both trucks, the cable, and what the player was
    /// told. Money, job and the player's truck stay whole whatever happens to the entry of the other one.
    /// </summary>
    internal partial class SaveCheck
    {
        private StuckTruck _stuck;
        private readonly List<string> _said = new List<string>();

        private int Best() => _run.jobs.All.Length > 1 ? _run.Best(1) : 0; // the large map has other jobs
        private Rigidbody Pulled => _stuck.Body;
        private Pose OtherNow() => Of(_stuck.Truck, Pulled, 0f);
        private string Text => File.ReadAllText(Main).Split('\n')[1];

        private void FindStuck()
        {
            _stuck = Object.FindFirstObjectByType<StuckTruck>();
            _said.Clear();
            _stuck.Tell += word => _said.Add(word);
        }

        private IEnumerator Anew() { yield return Restart(); FindStuck(); }

        private IEnumerator Recover()
        {
            Fresh();
            Options.Set(Option.Rescue, 1);
            yield return Anew();
            _setup.SetLogs(0);
            _run.SetProgress(1234, 3, id => id == "logs-depot" ? 460 : 0);
            _run.Resume(Array.Find(_run.jobs.All, j => j.Id == "radio-ridge"), true, 0.9f, 20f, 1);
            _input.Restore(true, false, true, GearMode.Auto);

            yield return Along(60f);
            yield return Stopped("before anybody came near", false, false, false);
            _check.Report("nobody knows of it, so nothing of it is written", OnDisk().Vehicles.Count == 1, "");
            yield return Along(182f);
            yield return Settle(6f);
            _check.Report("the player is told", _said.Count == 1 && _stuck.Known, string.Join(" / ", _said));
            yield return Stopped("found, not hooked", true, false, false);
            _check.Report("now there is a second truck in the file, and the player's is the first", OnDisk().Vehicles.Count == 2 && OnDisk().Vehicles[0].Id == "truck-1" && OnDisk().Driving == "truck-1", "");

            Hang();
            yield return Stopped("hooked, the cable loose", true, true, false);
            Vector3 stood = Pulled.position;
            // It stands on a slope down to the road: once it comes it rolls on by itself, so the cable is loose again when the drum stops. Tight and still it is on the hill below.
            for (int i = 0; i < 400 && Vector3.Distance(stood, Pulled.position) < 0.3f; i++) yield return Reel(1f, 0.02f);
            yield return Reel(0f, 3f);
            yield return Stopped($"after the first pull, {Vector3.Distance(stood, Pulled.position):0.0} m", true, true, false);
            File.Copy(Main, Path.Combine(Path.GetDirectoryName(_folder), "stuck-truck.save"), true); // for other builds to open
            for (int i = 0; i < 400 && (Vector3.Distance(stood, Pulled.position) < 1.5f || _winch.Tension < 5000f); i++) yield return Reel(1f, 0.02f);
            _check.Report("the winch pulls, and the game ends in the middle of it", _winch.Tension >= 5000f && Pulled.linearVelocity.magnitude > 0.2f, $"{_winch.Tension / 1000f:0} kN, {Pulled.linearVelocity.magnitude:0.0} m/s");
            yield return Stopped("while the winch pulls", true, true, false, true);
            for (int i = 0; i < 400 && Vector3.Distance(stood, Pulled.position) < 5f; i++) yield return Reel(1f, 0.02f);
            yield return Reel(0f, 3f);
            yield return Stopped($"half out, {Vector3.Distance(stood, Pulled.position):0.0} m, on the cable", true, true, false);
            _winch.Unhook();
            yield return Settle(3f);
            yield return Stopped("half out, let go", true, false, false);
            Hang();
            for (int i = 0; i < 400 && Vector3.Distance(_winch.PullPoint, _winch.HookPoint) > 2.6f; i++) yield return Reel(1f, 0.1f);
            _winch.Unhook();
            _said.Clear();
            yield return Settle(5f);
            _check.Report("it is out, and the player is told once", _stuck.Free && _said.Count == 1 && _said[0] == Texts.StuckFree, string.Join(" / ", _said));
            yield return Stopped("free on the road", true, false, true);
            yield return Along(60f);
            yield return Settle(5f);
            yield return Stopped($"free, and {Vector3.Distance(_body.position, Pulled.position):0} m away", true, false, true);

            // On a hill of 15 degrees, the own truck above, looking down at it.
            foreach (bool tight in new[] { true, false })
            {
                yield return OnHill();
                Hang();
                if (tight)
                {
                    float from = Pulled.position.z;
                    for (int i = 0; i < 100 && Pulled.position.z < from + 0.6f; i++) yield return Reel(1f, 0.1f);
                }
                yield return Reel(0f, 4f);
                _check.Report(tight ? "on the hill the cable holds it, its brakes are open" : "on the hill the cable is loose, its brakes hold it", tight ? _winch.Tension > 15000f && !_stuck.Truck.Parked : _winch.Tension == 0f && _stuck.Truck.Parked,
                    $"{_winch.Tension / 1000f:0.0} kN");
                yield return Stopped(tight ? "hanging on the cable on the hill" : "on the hill, the cable loose", true, true, null);
            }
            yield return Neighbours();
            yield return BrokenEntry();
            yield return WithoutIt();
            yield return OnLargeMap();
            yield return OtherApps();
            Options.Set(Option.Rescue, 0);
        }

        /// <summary>The player's truck on the Forest Track, looking the way it goes.</summary>
        private IEnumerator Along(float along)
        {
            Route road = Array.Find(_guide.land.Routes, r => r.Id == "forest-track");
            road.Sample(along, out float x, out _, out float z, out float dx, out float dz);
            _winch.Unhook();
            var at = new Vector3(x, _guide.land.Height(x, z), z);
            _guide.Ground(at);
            Set(_truck, at, Quaternion.LookRotation(new Vector3(dx, 0f, dz)));
            _run.Moved();
            yield return Settle(4f);
        }

        private static void Set(TruckController truck, Vector3 at, Quaternion heading)
        {
            truck.Restore(at + Vector3.up * 1.5f, heading, new float[0]);
            string problem = truck.SetDown(at, heading);
            if (problem != null) Debug.Log($"DRIVECHECK recover-save: {truck.name} does not stand well: {problem}");
        }

        private IEnumerator OnHill()
        {
            _winch.Unhook();
            Set(_truck, new Vector3(20f, 5.5f, 37f), Quaternion.Euler(0f, 180f, 0f));
            Set(_stuck.Truck, new Vector3(20f, 2.5f, 24f), Quaternion.identity);
            _run.Moved();
            yield return Settle(4f);
        }

        private void Hang()
        {
            WinchAnchor best = null;
            foreach (WinchAnchor hook in _stuck.Hooks)
                if (best == null || Vector3.Distance(hook.transform.position, _winch.PullPoint) < Vector3.Distance(best.transform.position, _winch.PullPoint)) best = hook;
            _check.Report("hooked to the stuck truck", _winch.Hook(best), $"{_winch.Length:0.0} m of cable");
        }

        private IEnumerator Reel(float reel, float seconds)
        {
            _input.enabled = false;
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = _winch.Assist(_input.Switches);
                yield return new WaitForFixedUpdate();
            }
            _winch.Reel = 0f;
        }

        /// <summary>The game ends here and starts again: both trucks have to stand as they stood, within the limits of save-stand.</summary>
        /// <param name="free">Null where it does not matter.</param>
        private IEnumerator Stopped(string when, bool known, bool hooked, bool? free, bool moving = false)
        {
            if (!moving)
            {
                Pose a = Now(), b = OtherNow();
                yield return Settle(1f);
                if (Vector3.Distance(a.Place, _body.position) > 0.02f || Vector3.Distance(b.Place, Pulled.position) > 0.02f)
                {
                    _check.Report("stopped " + when, false, $"the test is not valid: they still move, {Vector3.Distance(a.Place, _body.position) * 100f:0.0} and {Vector3.Distance(b.Place, Pulled.position) * 100f:0.0} cm in a second");
                    yield break;
                }
            }
            Pose own = Now(), other = OtherNow();
            float length = _winch.Length, speed = Pulled.linearVelocity.magnitude;
            Delivery d = _run.Delivery;
            var things = (d.Money, d.Done, Best: Best(), d.Job?.Id, d.Stage, d.State?.Condition, d.Tows, _input.Switches.Handbrake);
            _save.SaveNow();
            yield return Anew();
            d = _run.Delivery;
            bool same = things.Equals((d.Money, d.Done, Best(), d.Job?.Id, d.Stage, d.State?.Condition, d.Tows, _input.Switches.Handbrake));
            yield return new WaitForFixedUpdate(); // where nothing was saved it is put there when it starts
            bool cable = _winch.Hooked == hooked && (!hooked || _winch.Anchor.carrier == Pulled && Mathf.Abs(_winch.Length - length) < 0.001f), loose = _winch.Tension <= 0f, brakes = _stuck.Truck.Parked == loose;
            Watched mine = new Watched(), its = new Watched();
            mine.See(own, Now(), _body);
            its.See(other, OtherNow(), Pulled);
            var step = new WaitForFixedUpdate();
            float pull = 0f;
            _input.enabled = false;
            for (int i = 0; i < 300; i++)
            {
                _truck.Input = _input.Switches;
                _truck.SteerInput = 0f;
                yield return step;
                mine.See(own, Now(), _body);
                its.See(other, OtherNow(), Pulled);
                pull = Mathf.Max(pull, Mathf.Abs(_winch.Tension - own.Pull));
            }
            _input.enabled = true;
            yield return Settle(1f);
            bool told = _stuck.Known == known && _said.Count == 0 && (free == null || _stuck.Free == free);
            bool Fine(Watched w, Pose p) => w.Move < (moving ? 0.2f : MostMove) && w.Turn < (moving ? 2f : MostTurn) && w.Push < (moving ? ChangedPush : MostPush) && (moving || w.Load < Mathf.Max(p.Load) * MostLoad && w.Spring < MostSpring);
            _check.Report("stopped " + when + ", and it goes on there", same && cable && brakes && told && Fine(mine, own) && Fine(its, other) && (moving || pull <= own.Pull * MostPull),
                $"own: {mine}; other: {its}; cable {(hooked ? $"{length:0.00} m, {own.Pull / 1000f:0.0} kN, differs by {pull:0} N" : "off")}"
                + (moving ? $"; it came with {speed:0.0} m/s" : "") + (same ? "" : "; money, job or switches differ") + (cable ? "" : "; the cable is another") + (brakes ? "" : "; its brakes are wrong in the first step")
                + (told ? "" : $"; known {_stuck.Known}, free {_stuck.Free}, said {string.Join(" / ", _said)}"));
        }

        private static Vector3 _postAt;
        private static WinchAnchor Post()
        {
            var post = new GameObject("Post of the test").AddComponent<WinchAnchor>();
            post.transform.position = _postAt;
            post.radius = 0.12f;
            return post;
        }

        /// <summary>A tree and the hook of the stuck truck a hand's breadth apart: each is found again as itself.</summary>
        private IEnumerator Neighbours()
        {
            void Grow(Scene scene, LoadSceneMode mode) => Post();
            yield return Along(182f);
            foreach (bool tree in new[] { false, true })
            {
                WinchAnchor hook = _stuck.Hooks[0];
                _postAt = hook.transform.position + new Vector3(0.15f, 0.05f, 0.1f);
                WinchAnchor post = Post();
                yield return OnHill();
                hook = _stuck.Hooks[0];
                _postAt = post.transform.position = hook.transform.position + new Vector3(0.15f, 0.05f, 0.1f);
                bool on = _winch.Hook(tree ? post : hook);
                yield return Reel(0f, 1f);
                _save.SaveNow();
                SceneManager.sceneLoaded += Grow;
                yield return Anew();
                SceneManager.sceneLoaded -= Grow;
                bool right = _winch.Hooked && (tree ? _winch.Anchor.carrier == null && _winch.Anchor.name.StartsWith("Post") : _winch.Anchor.carrier == Pulled);
                _check.Report(tree ? "a tree beside its hook: the cable is round the tree again" : "its hook beside a tree: the cable is on the hook again", on && right, _winch.Hooked ? _winch.Anchor.name : "off");
                _winch.Unhook();
                foreach (WinchAnchor a in Object.FindObjectsByType<WinchAnchor>(FindObjectsSortMode.None)) if (a.name.StartsWith("Post")) Object.Destroy(a.gameObject);
                yield return Settle(1f);
            }
        }

        /// <summary>Whatever is wrong with the entry, the player's truck, money and job are as they were, and the other truck stands somewhere where it can.</summary>
        private IEnumerator BrokenEntry()
        {
            yield return OnHill();
            yield return Along(182f);
            Set(_stuck.Truck, StuckTruck.Place(_guide.land).At, Quaternion.Euler(0f, StuckTruck.Place(_guide.land).Yaw, 0f));
            yield return Settle(4f);
            Hang();
            yield return Reel(0f, 2f);
            _save.SaveNow();
            string good = Text;
            Pose own = Now();
            VehicleSave its(SaveData d) => d.Vehicle("stuck-1");
            foreach ((string what, Action<SaveData> change, bool hooked) in new (string, Action<SaveData>, bool)[]
            {
                ("a place that is none", d => its(d).X = 1e9f, false), ("no direction", d => its(d).TurnX = its(d).TurnY = its(d).TurnZ = its(d).TurnW = 0f, false),
                ("a place outside the land", d => its(d).X = 5000f, false), ("a place high in the air", d => its(d).Y = 200f, false), ("a place below the ground", d => its(d).Y -= 3f, false),
                ("a truck there is none of", d => its(d).Type = "from-elsewhere", false), ("another map", d => its(d).Map = "somewhere", false),
                ("four wheels", d => { its(d).Sink = new float[4]; its(d).Stretch = new float[12]; its(d).Load = new float[4]; }, false),
                ("tyre values that are far too large", d => { for (int i = 0; i < 18; i++) its(d).Stretch[i] = 5f; }, true),
                ("nothing but its ID", d => d.Vehicles[1] = new VehicleSave { Id = "stuck-1" }, false),
                ("empty parts", d => { its(d).Sink = its(d).Stretch = its(d).Load = null; its(d).Setup = null; its(d).Winch = null; its(d).Type = its(d).Map = null; }, false),
                ("no entry, but the cable on it", d => d.Vehicles.RemoveAt(1), false),
                ("twice the same", d => d.Vehicles.Add(its(d)), true),
                ("a cable that is far too short", d => d.Vehicles[0].Winch.Length = 3f, false),
            })
            {
                Edit(d => { JsonUtility.FromJsonOverwrite(good, d); change(d); });
                yield return Anew();
                Notice told = Object.FindFirstObjectByType<Notice>();
                string word = told != null ? told.Text : "";
                bool on = _winch.Hooked, right = on == hooked && (on || word.Contains("winch") && _input.Switches.Handbrake);
                float fastest = 0f;
                _input.enabled = false;
                for (int i = 0; i < 400; i++)
                {
                    _truck.Input = _input.Switches;
                    yield return new WaitForFixedUpdate();
                    fastest = Mathf.Max(fastest, Pulled.linearVelocity.magnitude);
                }
                _input.enabled = true;
                float moved = Vector3.Distance(own.Place, _body.position), end = Pulled.linearVelocity.magnitude;
                Delivery d = _run.Delivery;
                _check.Report("broken entry, " + what + ": the player's truck, money and job are whole and the other one stands", right && moved < MostMove && d.Money == 1234 && d.Job?.Id == "radio-ridge" && d.Stage == Stage.Carrying && d.Tows == 1
                    && _stuck.There && end < 0.05f && fastest < 1f && _stuck.Truck.transform.up.y > 0.7f, $"own {moved * 1000f:0.0} mm; other at {Pulled.position:0.0}, up to {fastest:0.00} m/s; cable {(on ? "on" : "off")}, \"{word}\"");
            }
            Edit(d => JsonUtility.FromJsonOverwrite(good, d));
            yield return Anew();
        }

        /// <summary>Switched off: nothing of it is written, and the bytes are those of a game that never had it. A cable that hung on it is let go with a word.</summary>
        private IEnumerator WithoutIt()
        {
            yield return Settle(2f);
            _save.SaveNow();
            byte[] with = File.ReadAllBytes(Main);
            Pose own = Now();
            Options.Set(Option.Rescue, 0);
            yield return null;
            _save.SaveNow();
            _check.Report("switched off, it is out of the file at once", !_winch.Hooked && OnDisk().Vehicles.Count == 1 && !Text.Contains("stuck"), "");
            foreach (string path in Directory.GetFiles(_folder)) File.Delete(path);
            File.WriteAllBytes(Main, with);
            yield return Anew();
            Notice told = Object.FindFirstObjectByType<Notice>();
            string word = told != null ? told.Text : "";
            bool off = !_winch.Hooked && _input.Switches.Handbrake && word.Contains("winch");
            yield return Settle(3f);
            float moved = Vector3.Distance(own.Place, _body.position);
            Delivery d = _run.Delivery;
            _check.Report("opened with the trial off: the cable is let go with a word, all of the player's is whole", off && !_stuck.There && moved < MostMove && d.Money == 1234 && d.Job?.Id == "radio-ridge" && d.Stage == Stage.Carrying && _run.Best(1) == 460,
                $"own {moved * 1000f:0.0} mm, \"{word}\"");

            // The clock of a job runs, so without one.
            _run.GiveUp();
            yield return Settle(2f);
            _save.SaveNow();
            yield return Anew();
            _save.SaveNow();
            SaveData never = OnDisk();
            Time.timeScale = 0f;
            Options.Set(Option.Rescue, 1);
            yield return new WaitForSecondsRealtime(0.2f);
            Time.timeScale = 10f;
            yield return Settle(6f);
            _save.SaveNow();
            bool there = OnDisk().Vehicles.Count == 2;
            Options.Set(Option.Rescue, 0);
            yield return null;
            _save.SaveNow();
            // While both were there the own truck was written down anew with the other one, a hair from where it was: that is no difference in the layout, so it is taken over.
            VehicleSave before = never.Vehicles[0], now = OnDisk().Vehicles[0];
            float hair = Vector3.Distance(new Vector3(before.X, before.Y, before.Z), new Vector3(now.X, now.Y, now.Z));
            (before.X, before.Y, before.Z, before.TurnX, before.TurnY, before.TurnZ, before.TurnW) = (now.X, now.Y, now.Z, now.TurnX, now.TurnY, now.TurnZ, now.TurnW);
            (before.Sink, before.Stretch, before.Load, before.Mass) = (now.Sink, now.Stretch, now.Load, now.Mass);
            string was = JsonUtility.ToJson(never);
            _check.Report("on and off again, the file is that of a game that never had it", there && Text == was && hair < 0.01f, there ? Text == was ? $"{was.Length} characters, the truck {hair * 1000f:0.0} mm away" : Apart(Text, was) : "it was not there");
        }

        /// <summary>
        /// Files that other builds wrote, kept in Tests.Headless/saves: the public game and app 23, neither of which knows the stuck truck, and one with the stuck truck that app 23 opened and
        /// saved again. How they were made: docs/plans/recovery-and-progress.md, step R4.
        /// </summary>
        private IEnumerator OtherApps()
        {
            foreach ((string name, bool trailer) in new[] { ("public-game", false), ("app-23", true) })
            {
                string kept = Path.Combine(Application.dataPath, $"../Tests.Headless/saves/{name}.save");
                if (!File.Exists(kept)) { _check.Report("a file of " + name, !Application.isEditor, "not here"); continue; }
                foreach (bool on in new[] { false, true })
                {
                    _save.enabled = false; // the options ask it to save, and that must not go over the file put there
                    Options.Set(Option.Trailer, trailer ? 1 : 0);
                    Options.Set(Option.Rescue, on ? 1 : 0);
                    Fresh();
                    File.Copy(kept, Main);
                    string first = File.ReadAllText(kept).Split('\n')[1];
                    SaveData old = JsonUtility.FromJson<SaveData>(first);
                    VehicleSave v = old.Vehicles[0];
                    Time.timeScale = 0f; // the clock of the job must not run on
                    GameSave before = _save;
                    int writes = before.Writes;
                    string found = null; // what lies there when the old scene is gone and the new one has not read it yet
                    void Loaded(Scene scene, LoadSceneMode mode) => found = File.ReadAllText(Main);
                    SceneManager.sceneLoaded += Loaded;
                    yield return Anew();
                    SceneManager.sceneLoaded -= Loaded;
                    bool untouched = found == File.ReadAllText(kept);
                    Delivery d = _run.Delivery;
                    float off = Vector3.Distance(_body.position, new Vector3(v.X, v.Y, v.Z));
                    bool whole = d.Money == 999 && d.Done == 7 && _run.Best(1) == 460 && _run.Best(5) == 505 && d.Job?.Id == "radio-ridge" && d.Stage == Stage.Carrying && d.Tows == 1 && v.Winch.Hooked && _winch.Hooked && _winch.Anchor.carrier == null
                        && Mathf.Abs(_winch.Length - v.Winch.Length) < 1e-4f && off < 1e-4f;
                    _save.SaveNow();
                    string now = trailer ? Text.Replace(",\"FuelUsed\":0.0", "") : WithoutNewer(Text); // app 23 knew all but the fuel
                    Time.timeScale = 10f;
                    yield return Settle(3f);
                    float moved = Vector3.Distance(_body.position, new Vector3(v.X, v.Y, v.Z));
                    _check.Report($"a file of {name}, opened with the trial {(on ? "on" : "off")}: all is there, round the tree it was made fast to, and saved again it is the same to the byte", untouched && whole && now == first && moved < 0.01f && _stuck.There == on,
                        $"{(now == first ? first.Length + " characters" : Apart(now, first))}; moved {moved * 1000f:0.0} mm; the game before wrote over the file {before.Writes - writes} times, it was {(untouched ? "as it was put there" : "another one")} when this one started");
                }
            }
            _save.enabled = false;
            Options.Set(Option.Trailer, 0);
            Options.Set(Option.Rescue, 1);
            foreach ((string name, bool cable) in new[] { ("stuck-truck", true), ("stuck-truck-after-app-23", false) })
            {
                string kept = Path.Combine(Application.dataPath, $"../Tests.Headless/saves/{name}.save");
                if (!File.Exists(kept)) { _check.Report("the file " + name, !Application.isEditor, "not here"); continue; }
                Fresh();
                File.Copy(kept, Main);
                _save.enabled = false;
                VehicleSave its = JsonUtility.FromJson<SaveData>(File.ReadAllText(kept).Split('\n')[1]).Vehicles[1];
                yield return Anew();
                yield return Settle(4f);
                float moved = Vector3.Distance(Pulled.position, new Vector3(its.X, its.Y, its.Z));
                _check.Report($"the file {name}: the stuck truck is where it was, {(cable ? "on the cable" : "off the cable, which that app let go")}", _winch.Hooked == cable && (!cable || _winch.Anchor.carrier == Pulled) && moved < MostMove && _stuck.Known && _said.Count == 0
                    && _run.Delivery.Money == 1234, $"{moved * 1000f:0.0} mm, said {_said.Count}");
            }
        }

        private IEnumerator OnLargeMap()
        {
            Options.Set(Option.LargeMap, 1);
            Options.Set(Option.Rescue, 1);
            yield return Anew();
            _setup.SetLogs(0);
            _input.Restore(true, false, true, GearMode.Auto);
            yield return Along(182f);
            yield return Settle(6f);
            Hang();
            Vector3 stood = Pulled.position;
            for (int i = 0; i < 400 && Vector3.Distance(stood, Pulled.position) < 0.3f; i++) yield return Reel(1f, 0.02f);
            yield return Reel(0f, 3f);
            yield return Stopped("on the large map, on the cable", true, true, false);
            _check.Report("ground is kept for it there", _guide.stream.Holds == 1, $"{_guide.stream.Holds}");
            Options.Set(Option.LargeMap, 0);
            yield return Anew();
        }
    }
}
#endif
