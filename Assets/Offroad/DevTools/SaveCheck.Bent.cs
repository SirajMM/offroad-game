#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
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
            _input.enabled = false;
            var step = new WaitForFixedUpdate();
            for (int i = 0; i < 3000 && _winch.PullPoint.z < -7f; i++) { _winch.Reel = 1f; _truck.Input = _winch.Assist(default); yield return step; }
            _winch.Reel = 0f;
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
    }
}
#endif
