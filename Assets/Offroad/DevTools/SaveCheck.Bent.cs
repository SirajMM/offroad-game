#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    internal partial class SaveCheck
    {
        private static void Posts(Scene scene, LoadSceneMode mode)
        {
            WinchPathCheck.Post("Post to hook to", new Vector3(-46f, 0f, 10f));
            WinchPathCheck.Post("Post beside the way", new Vector3(-48.6f, 0f, -4f));
        }

        /// <summary>A truck pulled tight by a cable that lies against a post, before and after a restart.</summary>
        private IEnumerator Bent()
        {
            SceneManager.sceneLoaded += Posts; // they stand there before the game puts the truck back
            yield return Restart();
            _run.GiveUp();
            yield return Put(-50f, -20f, 0f, 3f);
            _winch.bends = true;
            _winch.Hook(GameObject.Find("Post to hook to").GetComponent<WinchAnchor>());
            yield return Tighten();
            _input.Restore(false, false, true, GearMode.Neutral);
            yield return Settle(4f);
            float length = _winch.Length, tension = _winch.Tension;
            Vector3 pull = _winch.Pull;
            int corners = _winch.Corners;
            _check.Report("the truck is held by a cable round a post", _winch.Hooked && corners == 1 && tension > 100f, $"{length:0.00} m, {tension:0} N");
            yield return Same("on a cable that lies against a post");
            _check.Report("the cable lies against it as before, as long and as tight", _winch.Hooked && _winch.Corners == corners && Mathf.Abs(_winch.Length - length) < 0.01f && Mathf.Abs(_winch.Tension - tension) < 0.05f * tension + 50f
                && Vector3.Angle(_winch.Pull, pull) < 0.5f, $"{_winch.Corners} post, {_winch.Length:0.00} m, {_winch.Tension:0} N, {Vector3.Angle(_winch.Pull, pull):0.00} degrees off");

            // The post is gone in the next version of the map.
            _save.SaveNow();
            Edit(d => d.Vehicles[0].Winch.Around[0] += 3f);
            yield return Restart();
            _check.Report("without that post the winch is off and the brake on", !_winch.Hooked && _input.Switches.Handbrake, "");
            SceneManager.sceneLoaded -= Posts;
            _winch.Unhook();
            yield return Restart();
        }

        /// <summary>Winches it past the post, and then tight against the parking brake.</summary>
        private IEnumerator Tighten()
        {
            var step = new WaitForFixedUpdate();
            _input.enabled = false;
            for (int i = 0; i < 3000 && _winch.PullPoint.z < -7f; i++) { _winch.Reel = 1f; _truck.SteerInput = 0f; _truck.Input = _winch.Assist(default); yield return step; }
            for (int i = 0; i < 1000 && (i < 200 || _winch.Tension < 8000f); i++) { _winch.Reel = i < 200 ? 0f : 1f; _truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            _winch.Reel = 0f;
        }

        /// <summary>Slid cargo on the bed, a trailer on the hook and a cable round a post, all in one saved game.</summary>
        private IEnumerator Joined()
        {
            void Set(Scene scene, LoadSceneMode mode) => Object.FindFirstObjectByType<CargoBed>().slides = true; // before GameSave starts
            SceneManager.sceneLoaded += Posts;
            SceneManager.sceneLoaded += Set;
            Options.Set(Option.Trailer, 1);
            yield return Restart();
            yield return Load(3); // 4.6 t of stone
            yield return Put(-50f, -20f, 0f, 3f);
            _run.bed.Lay(0.05f, 0.31f, 0.4f);
            TrailerController trailer = Object.FindFirstObjectByType<TrailerUse>().Trailer;
            _input.Restore(false, false, true, GearMode.Neutral);
            trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Settle(2f);
            trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(3f);
            _winch.bends = true;
            _winch.Hook(GameObject.Find("Post to hook to").GetComponent<WinchAnchor>());
            yield return Tighten();
            yield return Settle(6f);
            (float x, float z, float lashing) = (_truck.Loose.X, _truck.Loose.Z, _truck.Loose.Lashing);
            float tension = _winch.Tension;
            int corners = _winch.Corners;
            _check.Report("trailer, slid cargo and a cable round a post hold together", trailer.Locked && corners == 1 && tension > 100f && z != 0f, $"cable {tension:0} N, cargo at {x:0.00} and {z:0.00} m");
            // Truck and trailer are written as one: whatever is cut off, they are of the same moment.
            _save.SaveNow();
            TrailerSave kept = OnDisk().Trailer, live = trailer.Collect(_truck);
            Vector3 off = new Vector3(kept.PullX - live.PullX, kept.PullY - live.PullY, kept.PullZ - live.PullZ);
            _check.Report("saved together: the trailer on the disk is the one of this moment", kept.Coupled && off.magnitude < 100f && new Vector3(kept.X - live.X, kept.Y - live.Y, kept.Z - live.Z).magnitude < 0.01f, $"pull {off.magnitude:0} N off");
            yield return Same("with trailer, slid cargo and a cable round a post");
            Vector3 place = _truck.transform.InverseTransformPoint(Object.FindFirstObjectByType<TrailerUse>().Trailer.transform.position);
            yield return Restart(); // once more, without anything having moved
            trailer = Object.FindFirstObjectByType<TrailerUse>().Trailer;
            LooseLoad now = _truck.Loose;
            bool there = now != null && now.X == x && now.Z == z && now.Lashing == lashing && trailer.Locked && _winch.Corners == corners;
            Vector3 stood = trailer.transform.position;
            yield return Settle(4f);
            _check.Report("all three are there again and nothing jumps", there && trailer.Locked && _winch.Hooked && Vector3.Distance(stood, trailer.transform.position) < 0.02f && Vector3.Distance(place, _truck.transform.InverseTransformPoint(trailer.transform.position)) < 0.03f
                && Mathf.Abs(_winch.Tension - tension) < 0.15f * tension + 100f, $"trailer moved {Vector3.Distance(stood, trailer.transform.position) * 1000f:0.0} mm, cable {_winch.Tension:0} N, cargo at {(now == null ? 0f : now.X):0.00} and {(now == null ? 0f : now.Z):0.00} m");
            yield return CutOff();
            Options.Set(Option.Trailer, 0);
            SceneManager.sceneLoaded -= Posts;
            SceneManager.sceneLoaded -= Set;
            Fresh();
            yield return Restart();
        }

        private SaveData OnDisk() => JsonUtility.FromJson<SaveData>(new SaveFile(_folder, "progress").Read(_ => SaveState.Good).Text);

        /// <summary>The trailer is let go and the truck drives off; then the game ends while it saves that.</summary>
        private IEnumerator CutOff()
        {
            _save.SaveNow();
            var file = new SaveFile(_folder, "progress");
            byte[] before = File.ReadAllBytes(file.Main);
            Object.FindFirstObjectByType<TrailerUse>().Trailer.Uncouple();
            _winch.Unhook();
            yield return Put(-50f, 0f, 0f, 3f);
            _save.SaveNow();
            byte[] after = File.ReadAllBytes(file.Main);
            foreach ((string where, byte[] main, byte[] unfinished, byte[] backup, bool coupled) in new (string, byte[], byte[], byte[], bool)[]
            {
                ("half written", before, after[..(after.Length / 2)], null, true), ("written, not yet in its place", before, after, null, false),
                ("between two moves", null, after, before, false), ("damaged afterwards", after[..(after.Length / 2)], null, before, true),
            })
            {
                _save.enabled = false;
                foreach (string path in new[] { file.Main, file.Unfinished, file.Backup }) File.Delete(path);
                if (main != null) File.WriteAllBytes(file.Main, main);
                if (unfinished != null) File.WriteAllBytes(file.Unfinished, unfinished);
                if (backup != null) File.WriteAllBytes(file.Backup, backup);
                yield return Restart();
                TrailerController trailer = Object.FindFirstObjectByType<TrailerUse>().Trailer;
                float z = _body.position.z;
                Vector3 stood = trailer.transform.position, at = _body.position;
                yield return Settle(3f);
                float moved = Mathf.Max(Vector3.Distance(stood, trailer.transform.position), Vector3.Distance(at, _body.position));
                _check.Report($"cut off, {where}: truck and trailer are both from {(coupled ? "before" : "after")}", trailer.Coupled == coupled && z < -3f == coupled && _winch.Hooked == coupled && moved < 0.02f, $"coupled {trailer.Coupled}, truck at {z:0.0}, moved {moved * 1000f:0.0} mm");
            }
        }
    }
}
#endif
