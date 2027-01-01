#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Hooked to what stands still the winch has to pull the same to the bit, whatever is on trial for what moves: straight, askew, round a post, held, let out and up the steepest hill.
    /// One number for every place, speed and pull of all that.
    /// </summary>
    internal static class WinchTreesCheck
    {
        /// <summary>
        /// Worked out by this test. It was 0x9ad6ba58 from 406f2a4 on, before anything that moves could be hooked, until the truck was no longer thrown up when it is put down. The winch code of before gives this
        /// number too, when the test itself puts the truck down properly: docs/results/2027-01-01-computer-put-down.md.
        /// </summary>
        private const uint Known = 0x89326911;

        private static uint _sum;

        public static IEnumerator Run(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var winch = truck.GetComponent<Winch>();
            Time.timeScale = 5f;
            WinchAnchor far = WinchPathCheck.Post("Post to hook to", new Vector3(-46f, 0f, 10f)), beside = WinchPathCheck.Post("Post beside the way", new Vector3(-48.6f, 0f, -4f));
            _sum = 17;
            string told = "";
            foreach (bool bends in new[] { false, true })
            foreach (float yaw in new[] { 0f, 40f })
            {
                winch.bends = bends;
                truck.MoveTo(new Vector3(-50f, 0.3f, -20f), yaw);
                yield return Pull(truck, winch, 0f, 3f);
                winch.Hook(far);
                yield return Pull(truck, winch, 1f, 6f);
                yield return Pull(truck, winch, 0f, 1f);
                yield return Pull(truck, winch, -1f, 2f);
                yield return Pull(truck, winch, 1f, 6f);
                winch.Unhook();
                told += $"{_sum:x8} ";
            }
            winch.bends = null;
            WinchAnchor top = null;
            foreach (WinchAnchor anchor in WinchAnchor.All) if (anchor.name == "Winch post") top = anchor;
            truck.MoveTo(new Vector3(48f, 0.3f, 13f), 0f);
            yield return Pull(truck, winch, 0f, 3f);
            yield return Pull(truck, winch, 0f, 4f, 1f);
            winch.Hook(top);
            yield return Pull(truck, winch, 1f, 20f);
            float high = truck.transform.position.y, pull = winch.Tension;
            winch.Unhook();
            told += $"{_sum:x8}, on the hill {high:0.0} m up with {pull / 1000f:0} kN";
            Object.Destroy(far.gameObject);
            Object.Destroy(beside.gameObject);
            check.Report("hooked to what stands still the winch pulls as ever, to the bit", _sum == Known && high > 2f, told);
            Time.timeScale = 1f;
        }

        private static IEnumerator Pull(TruckController truck, Winch winch, float reel, float seconds, float drive = 0f)
        {
            var step = new WaitForFixedUpdate();
            var body = truck.GetComponent<Rigidbody>();
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                winch.Reel = reel;
                truck.SteerInput = 0f;
                truck.Input = winch.Assist(new DriverInput { Drive = drive, AllWheelDrive = drive != 0f, DiffLock = drive != 0f, Mode = drive != 0f ? GearMode.Low : GearMode.Auto, Handbrake = !winch.Hooked && drive == 0f });
                yield return step;
                Vector3 p = body.position, v = body.linearVelocity;
                foreach (float f in new[] { p.x, p.y, p.z, v.x, v.y, v.z, winch.Tension, winch.Length }) _sum = _sum * 16777619 ^ (uint)System.BitConverter.SingleToInt32Bits(f);
            }
        }
    }
}
#endif
