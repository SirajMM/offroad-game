#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The winch cable that lies against a trunk, on trial. The same pull with and without it, past a post that stands a little beside the straight way.</summary>
    internal static class WinchPathCheck
    {
        private static readonly Vector3 Start = new Vector3(-50f, 0.3f, -20f);

        public static IEnumerator Run(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var winch = truck.GetComponent<Winch>();
            WinchAnchor far = Post("Post to hook to", new Vector3(-46f, 0f, 10f)), beside = Post("Post beside the way", new Vector3(-48.6f, 0f, -4f));
            var step = new WaitForFixedUpdate();
            var aside = new float[2];
            var turned = new float[2];
            foreach (bool bends in new[] { false, true })
            {
                winch.bends = bends;
                truck.MoveTo(Start, 0f);
                for (int i = 0; i < 200; i++) { truck.SteerInput = 0f; truck.Input = new DriverInput { Handbrake = true }; yield return step; }
                bool hooked = winch.Hook(far);
                float through = 0f, jerk = 0f, last = 0f, towards = 180f, most = 0f, moved = 0f;
                int corners = 0;
                Vector3 before = truck.transform.position;
                for (int i = 0; i < 1500; i++)
                {
                    winch.Reel = 1f;
                    truck.Input = winch.Assist(new DriverInput());
                    yield return step;
                    Vector3 from = winch.PullPoint, pull = winch.Pull;
                    if (beside.transform.position.z - from.z < 2.5f) break; // close enough to it
                    if (winch.Corners > 0 && corners == 0)
                    {
                        corners = 1;
                        jerk = Mathf.Abs(winch.Tension - last);
                    }
                    last = winch.Tension;
                    most = Mathf.Max(most, last);
                    // How deep the straight line from the truck goes into the post beside it.
                    if (pull.sqrMagnitude > 1f)
                    {
                        Vector3 way = new Vector3(pull.x, 0f, pull.z).normalized, to = beside.Centre - from;
                        to.y = 0f;
                        through = Mathf.Max(through, beside.radius - Vector3.Cross(way, to).magnitude);
                        turned[bends ? 1 : 0] = Vector3.Angle(Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up), way);
                        if (winch.Corners > 0) towards = Vector3.Angle(way, to);
                    }
                }
                moved = truck.transform.position.z - before.z;
                aside[bends ? 1 : 0] = truck.transform.position.x - before.x;
                winch.DrawCable();
                Vector3 look = beside.transform.position + Vector3.up;
                check.TakePicture(bends ? "winch-path-2-bent" : "winch-path-1-straight", look + new Vector3(-4.5f, 4.5f, 6.5f), look + new Vector3(-0.3f, -0.4f, -0.5f));
                if (!bends) check.Report("as it is today the cable goes right through a post", hooked && through > 0.1f && moved > 5f, $"up to {through * 100f:0} cm inside, pulled {moved:0.0} m");
                else check.Report("on trial it lies against it", hooked && corners > 0 && through < 0.02f && moved > 5f, $"up to {through * 100f:0.0} cm inside, pulled {moved:0.0} m with up to {most / 1000f:0} kN");
                if (bends) check.Report("without a jerk when it touches, and pulls towards the post", jerk < 3000f && towards < 12f, $"{jerk:0} N from one step to the next, {towards:0.0} degrees beside the middle of the post");
                winch.Unhook();
            }
            check.Report("close to the post it pulls the truck another way", turned[1] > turned[0] + 2f, $"{turned[0]:0} degrees to the side before, {turned[1]:0} now; rolling on its wheels the truck itself comes out only {Mathf.Abs(aside[1] - aside[0]) * 100f:0} cm elsewhere");
            winch.bends = false;
            Object.Destroy(far.gameObject);
            Object.Destroy(beside.gameObject);
        }

        private static WinchAnchor Post(string name, Vector3 at)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = name;
            post.transform.position = at + Vector3.up * 1.5f;
            post.transform.localScale = new Vector3(0.5f, 1.5f, 0.5f);
            post.GetComponent<Renderer>().sharedMaterial = Object.FindFirstObjectByType<TestTrack>().look.trunk;
            var anchor = post.AddComponent<WinchAnchor>();
            anchor.solid = post.GetComponent<Collider>();
            anchor.height = -0.6f; // from the middle of the post: 0.9 m above the ground
            anchor.radius = 0.25f;
            return anchor;
        }
    }
}
#endif
