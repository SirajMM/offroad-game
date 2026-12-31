#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>"save-ruts": the ruts in the mud are there again after a restart, on trial. Their file never decides about the progress, and without the trial there is none.</summary>
    internal partial class SaveCheck
    {
        private const string UsualMud = "mud.save", LargeMud = "mud-large-map.save";

        private MudField Mud(string name) => Object.FindObjectsByType<MudField>(FindObjectsSortMode.None).First(m => m.name == name);
        private MudRuts KeptMud => Object.FindFirstObjectByType<MudRuts>();
        private string InFolder(string name) => Path.Combine(_folder, name);

        /// <summary>How deep a patch is pressed, every 10 cm, m.</summary>
        private static float[] Depths(MudField mud)
        {
            var all = new List<float>(48000);
            for (float z = -19.95f; z < 20f; z += 0.1f) for (float x = -5.95f; x < 6f; x += 0.1f) all.Add(mud.DepthAt(mud.transform.position + new Vector3(x, 0f, z)));
            return all.ToArray();
        }

        private static float Apart(float[] a, float[] b) => a.Zip(b, (x, y) => Mathf.Abs(x - y)).Max();
        private static int Pressed(float[] a) => a.Count(d => d > 0.02f);

        private IEnumerator MudKept()
        {
            string keys = Options.Keys;
            Options.Keys = "MudTest.";
            Options.Forget();
            var dig = new DriverInput { Drive = 1f, Mode = GearMode.Auto };

            // Off, as every player has it.
            yield return Restart();
            _setup.SetLogs(0);
            yield return Put(0f, 57f, 0f, 3f);
            yield return Drive(dig, 5f);
            yield return Settle(2f);
            float[] driven = Depths(Mud("Deep mud"));
            _save.SaveNow();
            yield return Restart();
            float[] after = Depths(Mud("Deep mud"));
            _check.Report("without the trial mud is smooth after a restart, and there is no file for it", Pressed(driven) > 200 && Pressed(after) == 0 && !File.Exists(InFolder(UsualMud)), $"{Pressed(driven)} places pressed, {Pressed(after)} after");
            // Time stands, so that nothing trembles between the two.
            Time.timeScale = 0f;
            yield return null;
            _save.SaveNow();
            byte[] without = File.ReadAllBytes(Main);
            Options.Set(Option.KeepMud, 1);
            _save.SaveNow();
            _check.Report("the progress is the same with it and without, byte for byte", without.AsSpan().SequenceEqual(File.ReadAllBytes(Main)), $"{without.Length} bytes");
            Time.timeScale = 10f;

            // On: stuck in its own ruts, closed, opened.
            yield return Put(0f, 57f, 0f, 3f);
            yield return Drive(dig, 6f);
            yield return Settle(3f);
            float deep = _truck.Wheels.Max(w => w.Sink);
            yield return Same($"stuck {deep * 100f:0} cm deep in ruts that are kept");
            // The wheels press on for a moment after each start, so what is compared is taken where nothing moves.
            Time.timeScale = 0f;
            yield return null;
            driven = Depths(Mud("Deep mud"));
            float under = 0f;
            for (int i = 0; i < _truck.Wheels.Count; i++) if (_truck.TryGetContact(i, out Vector3 at, out _, out _)) under = Mathf.Max(under, Mathf.Abs(_truck.Wheels[i].Sink - Mud("Deep mud").DepthAt(at)));
            yield return Restart();
            Time.timeScale = 0f;
            after = Depths(Mud("Deep mud"));
            _check.Report("the mud is as it was left", Pressed(driven) > 200 && Pressed(after) > 200 && Apart(driven, after) < 0.0011f, $"{Pressed(driven)} places pressed, up to {driven.Max() * 100f:0.0} cm; {Apart(driven, after) * 1000f:0.00} mm apart at most, whole mm are kept; a wheel and the mud under it {under * 1000f:0} mm apart before");
            Time.timeScale = 10f;
            yield return Costs(dig);

            // The other map has mud of its own.
            Time.timeScale = 0f;
            driven = Depths(Mud("Deep mud"));
            Options.Set(Option.LargeMap, 1);
            yield return Restart();
            Time.timeScale = 0f;
            float[] there = Depths(Mud("Deep mud"));
            MudField mud = Mud("Deep mud");
            for (float z = -10f; z < 10f; z += 0.1f) mud.Press(mud.transform.position + new Vector3(3f, 0f, z), Vector3.forward, 0.2f, _truck.tyre.Radius, _truck.tyre.Width);
            float[] large = Depths(mud);
            yield return Restart();
            Time.timeScale = 0f;
            float same = Apart(large, Depths(Mud("Deep mud")));
            Options.Set(Option.LargeMap, 0);
            yield return Restart();
            Time.timeScale = 0f;
            after = Depths(Mud("Deep mud"));
            _check.Report("each map has ruts of its own", Pressed(there) == 0 && Pressed(large) > 500 && same < 0.0011f && Apart(driven, after) < 0.0011f && File.Exists(InFolder(LargeMud)), $"large map: {Pressed(there)} places at first, {Pressed(large)} pressed, {same * 1000f:0.00} mm apart after a restart; usual map {Apart(driven, after) * 1000f:0.00} mm");

            yield return Broken();
            yield return Full();

            // A new game, also with the trial switched off meanwhile.
            Options.Set(Option.KeepMud, 0);
            string problem = _save.StartOver();
            yield return Restart();
            Options.Set(Option.KeepMud, 1);
            Time.timeScale = 0f;
            after = Depths(Mud("Deep mud"));
            _check.Report("a new game begins on smooth mud, and the old ruts stay as a copy", problem == null && Pressed(after) == 0 && !File.Exists(InFolder(UsualMud)) && Directory.GetFiles(_folder, "mud-before-*.save").Length == 1, $"{Pressed(after)} places pressed");
            Time.timeScale = 10f;
            Options.Forget();
            Options.Keys = keys;
            yield return Restart();
        }

        /// <summary>What a save costs the game while it drives, and what one costs that is waited for when the app goes to the background.</summary>
        private IEnumerator Costs(DriverInput how)
        {
            Time.timeScale = 1f;
            var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var took = new List<double>();
            long most = 0;
            GroundFile.Figures last = default;
            for (int i = 0; i < 6; i++)
            {
                yield return Drive(how, 1f);
                long before = garbage.CurrentValue;
                KeptMud.Save(false);
                if (i > 1) most = Math.Max(most, garbage.CurrentValue - before); // the first ones make the copy, once
                took.Add(KeptMud.LastSave.Took);
                yield return Drive(new DriverInput { Handbrake = true }, 1f);
                last = KeptMud.LastSave;
            }
            garbage.Dispose();
            took.Sort();
            yield return Drive(how, 1f);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            KeptMud.Save(true);
            double waited = clock.Elapsed.TotalMilliseconds;
            long size = new FileInfo(InFolder(UsualMud)).Length;
            _check.Report("saving the mud does not hold up the game", took[took.Count / 2] < 0.5 && size < 400000, $"copied in {took[took.Count / 2]:0.000} ms, at most {took[took.Count - 1]:0.000}, {most} bytes of garbage in that picture with the start of the thread; packed elsewhere in {last.Packed:0.0} ms; {size} bytes on the disk; waited for at a pause {waited:0.0} ms");
            Time.timeScale = 10f;
        }

        /// <summary>A file that is damaged, missing or from later: smooth mud, and progress as always.</summary>
        private IEnumerator Broken()
        {
            string main = InFolder(UsualMud);
            Time.timeScale = 0f;
            yield return null;
            KeptMud.Save(true);
            _run.SetProgress(4321, 9, id => 0);
            _save.SaveNow();
            byte[] good = File.ReadAllBytes(main);
            Vector3 place = _body.position;
            foreach ((string how, Action harm) in new (string, Action)[]
            {
                ("cut in half", () => File.WriteAllBytes(main, good.Take(good.Length / 2).ToArray())),
                ("with one letter wrong", () => { byte[] bad = (byte[])good.Clone(); bad[bad.Length / 2] ^= 4; File.WriteAllBytes(main, bad); }),
                ("empty", () => File.WriteAllBytes(main, new byte[0])),
                ("missing", () => { }),
            })
            {
                foreach (string old in Directory.GetFiles(_folder, "mud.*")) File.Delete(old);
                harm(); // nothing was pressed since the save, so the scene that goes writes nothing over it
                yield return Restart();
                Time.timeScale = 0f;
                float[] found = Depths(Mud("Deep mud"));
                _check.Report($"mud file {how}: the progress does not mind", _run.Delivery.Money == 4321 && _run.Delivery.Done == 9 && _save.Saving && (_body.position - place).magnitude < MostMove && Pressed(found) == 0, $"${_run.Delivery.Money}, {(_body.position - place).magnitude * 100f:0.0} cm away, {Pressed(found)} places pressed");
            }
        }

        /// <summary>A disk that takes nothing for a while: told in the log, and written when it does, also when no wheel has turned since.</summary>
        private IEnumerator Full()
        {
            string blocked = InFolder(UsualMud) + ".new";
            MudField mud = Mud("Deep mud");
            Time.timeScale = 0f;
            for (float z = -5f; z < 5f; z += 0.1f) mud.Press(mud.transform.position + new Vector3(-3f, 0f, z), Vector3.forward, 0.2f, _truck.tyre.Radius, _truck.tyre.Width);
            float[] before = Depths(mud);
            Directory.CreateDirectory(blocked);
            KeptMud.Save(false); // refused on the other thread, after all of it was handed over
            for (float until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;) yield return null;
            bool refused = !File.Exists(InFolder(UsualMud)) || new FileInfo(InFolder(UsualMud)).Length < 1000;
            Directory.Delete(blocked);
            KeptMud.Save(true);
            yield return Restart();
            Time.timeScale = 0f;
            float[] after = Depths(Mud("Deep mud"));
            _check.Report("after a full disk the ruts are written with the next save", refused && Pressed(before) > 200 && Apart(before, after) < 0.0011f, $"refused {refused}, {Pressed(before)} places, {Apart(before, after) * 1000f:0.00} mm apart");
            Time.timeScale = 10f;
        }
    }
}
#endif
