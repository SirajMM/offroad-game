#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The small wheel under the drawbar of the trailer, on trial: what is seen of it, and what it takes to roll it, on hard ground and in mud.</summary>
    internal static class JockeyCheck
    {
        private const float X = -50f;

        private static TruckController _truck;
        private static Winch _winch;
        private static TrailerUse _use;
        private static GroundList _grounds;

        private static TrailerController Trailer => _use.Trailer;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _winch = _truck.GetComponent<Winch>();
            _use = Object.FindFirstObjectByType<TrailerUse>();
            _grounds = Object.FindFirstObjectByType<TestTrack>().grounds.Copy();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Options.Set(Option.Trailer, 1);
            yield return null;

            // Left alone it stands on the ground; on the hook it is up and out of the way.
            _truck.MoveTo(new Vector3(X, 0.3f, 0f), 0f);
            yield return Drive(0f, 2f);
            Trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(0f, 3f);
            var shown = Trailer.GetComponentInChildren<JockeyLook>();
            float stands = Above(shown);
            check.TakePicture("jockey-1-down", Trailer.transform.position + new Vector3(4.2f, 0.6f, 5.2f), Trailer.transform.position + new Vector3(0f, -0.1f, 2.8f));
            bool down = Trailer.OnJockey, hooked = Trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(0f, 4f);
            float hangs = Above(shown);
            check.TakePicture("jockey-2-up", Trailer.transform.position + new Vector3(4.2f, 0.6f, 5.2f), Trailer.transform.position + new Vector3(0f, -0.1f, 2.8f));
            bool up = !Trailer.OnJockey;
            Trailer.Uncouple();
            yield return Drive(0f, 3f);
            check.Report("the small wheel stands on the ground when the trailer is alone, and is up on the hook", down && hooked && up && Trailer.OnJockey && Mathf.Abs(stands) < 0.02f && hangs > 0.25f && Mathf.Abs(Above(shown)) < 0.02f,
                $"{stands * 100f:0.0} cm above the ground, on the hook {hangs * 100f:0.0}, let go again {Above(shown) * 100f:0.0}");

            // Its own strip of ground, between the wheels of the trailer: what the cable pulls differs only by it.
            Time.timeScale = 5f;
            var pulls = new float[2];
            var takes = new float[2];
            float askew = 0f, moved = 0f;
            string[] names = { "gravel", "deep-mud" };
            for (int k = 0; k < 2; k++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.transform.position = new Vector3(X, -0.49f, 16f);
                strip.transform.localScale = new Vector3(0.8f, 1f, 24f);
                strip.AddComponent<SurfaceZone>().surface = _grounds.Get(names[k]);
                _winch.Unhook();
                _truck.MoveTo(new Vector3(X, 0.3f, 0f), 0f);
                Trailer.SetLoad(0f);
                Trailer.PutDown(new Vector3(X, 0f, 24f), 180f);
                yield return Drive(0f, 3f);
                foreach (WinchAnchor hook in WinchAnchor.Moving) if (Vector3.Dot(hook.transform.forward, _winch.PullPoint - hook.transform.position) > 0f) { _winch.Hook(hook); break; }
                yield return Drive(1f, 5f);
                Vector3 from = Trailer.Body.position;
                for (int i = 0; i < 400; i++)
                {
                    yield return Drive(1f, 0.01f);
                    pulls[k] += _winch.Tension / 400f;
                    takes[k] += Trailer.JockeyResistance / 400f;
                }
                moved += Vector3.Distance(from, Trailer.Body.position) * 0.5f;
                askew = Mathf.Max(askew, Vector3.Angle(shown.fork.forward, Trailer.Body.linearVelocity));
                if (k == 1) { _winch.DrawCable(); check.TakePicture("jockey-3-rolls", Trailer.transform.position + new Vector3(3.6f, 0.8f, -6f), Trailer.transform.position + new Vector3(0f, -0.1f, -3f)); }
                strip.SetActive(false);
                Object.Destroy(strip);
            }
            // What presses on it, by the weight of the trailer and where that is.
            TrailerSpec spec = Trailer.spec;
            float presses = spec.KerbMass * Mathx.Gravity * spec.CentreOfMass.Z / spec.Leg.Centre.Z, worse = pulls[1] - pulls[0], wanted = presses * (Mathf.Min(takes[1], 0.6f) - takes[0]);
            check.Report("in mud it rolls harder than on gravel, by what the calculation says, and it turns to where it is pulled", moved > 1f && askew < 5f && takes[0] < 0.1f && takes[1] > takes[0] * 3f && Mathf.Abs(worse / wanted - 1f) < 0.25f,
                $"it takes {takes[0]:P0} and {takes[1]:P0} of the {presses / 1000f:0.0} kN on it; the cable pulls {pulls[0] / 1000f:0.00} and {pulls[1] / 1000f:0.00} kN, {worse / 1000f:0.00} more, worked out {wanted / 1000f:0.00}; {moved:0.0} m, {askew:0.0} degrees askew");
            _winch.Unhook();
            Options.Set(Option.Trailer, 0);
            Time.timeScale = 1f;
        }

        private static float Above(JockeyLook shown)
        {
            Vector3 low = shown.Lowest;
            return Physics.Raycast(low + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? low.y - hit.point.y : float.NaN;
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        private static IEnumerator Drive(float reel, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = _winch.Assist(new DriverInput { Handbrake = !_winch.Hooked });
                yield return Next;
            }
        }
    }
}
#endif
