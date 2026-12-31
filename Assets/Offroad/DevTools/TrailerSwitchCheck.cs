#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The trailer on trial, switched off and on in the settings while the truck does something else than stand, with the setting itself and not with the button.</summary>
    internal static class TrailerSwitchCheck
    {
        private static TruckController _truck;
        private static TrailerUse _use;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _use = Object.FindFirstObjectByType<TrailerUse>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 1f; // at the pace of the game: how far the picture is behind the physics depends on it
            var body = _truck.GetComponent<Rigidbody>();

            Options.Set(Option.Trailer, 1);
            yield return null;
            _truck.MoveTo(new Vector3(-50f, 0.3f, -30f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            _use.Trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
            bool hooked = _use.Trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(new DriverInput { Handbrake = true }, 4f);
            hooked &= _use.Trailer.Locked;
            Options.Set(Option.Trailer, 0);
            yield return null;
            bool gone = _use.Trailer == null;

            for (int i = 0; i < 1500 && _truck.Speed < 8f; i++) yield return Drive(new DriverInput { Drive = 1f }, 0.01f);
            yield return Drive(new DriverInput { FreeRoll = true }, 0.5f);
            yield return null; // as a finger does it: in a picture, not in a step
            float before = _truck.Speed;
            Options.Set(Option.Trailer, 1);
            TrailerController trailer = _use.Trailer;
            float hardest = 0f, slowest = before, gap = 0f, had = Vector3.Dot(body.linearVelocity, _truck.transform.forward);
            for (int i = 0; i < 100; i++)
            {
                yield return Drive(new DriverInput { FreeRoll = true }, 0.01f);
                float now = Vector3.Dot(body.linearVelocity, _truck.transform.forward);
                hardest = Mathf.Max(hardest, Mathf.Abs(now - had) / Time.fixedDeltaTime / 9.81f);
                had = now;
                slowest = Mathf.Min(slowest, now);
                gap = Mathf.Max(gap, trailer.Gap);
            }
            check.Report("switched on while the truck rolls, the trailer rolls along on its hook without a blow", hooked && gone && before > 6f && trailer.Locked && hardest < 0.5f && slowest > before - 0.6f && gap < 0.03f,
                $"{before * 3.6f:0.0} km/h, after a second {had * 3.6f:0.0}, trailer {trailer.Body.linearVelocity.magnitude * 3.6f:0.0}; at most {hardest:0.00} g along; ring {gap * 1000f:0} mm from the hook; hung {hooked}, went {gone}");
            yield return Drive(new DriverInput { Drive = -1f }, 4f);

            // Air let out in the truck setup, in sand, where it shows; then the trailer built anew from what was saved, as a restart does.
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(-50f, 0.1f, 0f);
            ground.transform.localScale = new Vector3(12f, 1f, 40f);
            ground.AddComponent<SurfaceZone>().surface = Object.FindFirstObjectByType<TestTrack>().grounds.Copy().Get("sand");
            var setup = _truck.GetComponent<TruckSetup>();
            float usual = _truck.tyre.Pressure;
            setup.Turn(SetupValue.Pressure, 1.2f);
            yield return null;
            yield return null;
            float follows = trailer.spec.Tyre.Pressure;
            _truck.MoveTo(new Vector3(-50f, 0.8f, 8f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.02f);
            yield return Drive(new DriverInput { Handbrake = true }, 1f);
            trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(new DriverInput { Handbrake = true }, 8f);
            string stood = State(trailer);
            Vector3 place = trailer.Body.position;
            float sank = trailer.Wheels[0].Sink;
            Options.Set(Option.Trailer, 0);
            yield return null;
            Options.Set(Option.Trailer, 1);
            trailer = _use.Trailer;
            string again = State(trailer);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            check.Report("the tyres of the trailer follow the pressure of the truck, and the saved trailer stands as it stood", follows == 1.2f && stood == again && Vector3.Distance(place, trailer.Body.position) < 0.005f && Mathf.Abs(trailer.Wheels[0].Sink - sank) < 0.002f && sank > 0.03f,
                $"{follows:0.0} bar; before {stood}, after {again}, then moved {Vector3.Distance(place, trailer.Body.position) * 1000f:0.0} mm");
            setup.Turn(SetupValue.Pressure, usual);
            Object.Destroy(ground);
            Options.Set(Option.Trailer, 0);
            yield return null;
        }

        private static string State(TrailerController t) => $"{t.spec.Tyre.Pressure:0.00} bar, {t.Wheels[0].Sink * 1000f:0.0} and {t.Wheels[3].Sink * 1000f:0.0} mm deep, {(t.Locked ? "hooked" : "loose")}";

        private static IEnumerator Drive(DriverInput input, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = 0f;
                yield return step;
            }
        }
    }
}
#endif
