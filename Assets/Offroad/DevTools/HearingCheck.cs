#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>From where the player hears, in the real game: from the seat when the view is from there, and what reaches the sound card meanwhile. How it sounds is measured without Unity and judged by ear.</summary>
    internal static class HearingCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            while (!WarmUp.Done) yield return null;
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var voice = truck.GetComponentInChildren<TruckSoundSource>();
            var air = Object.FindFirstObjectByType<AirSoundSource>();
            var follow = Object.FindFirstObjectByType<TruckCamera>();
            string keys = Options.Keys;
            Options.Keys = "HearingTest.";
            Options.Forget();
            check.Report("truck and air have a voice", voice != null && air != null, "");
            if (voice == null || air == null) yield break;
            yield return Cab(check, truck, voice, air, follow);
            yield return Silence(check, truck, voice, air);
            Options.Forget();
            Options.Keys = keys;
        }

        private static IEnumerator Cab(DriveCheck check, TruckController truck, TruckSoundSource voice, AirSoundSource air, TruckCamera follow)
        {
            // The part of development builds that knows the view and the voices; the tests leave it out otherwise.
            TyreTrial trial = TyreTrial.Add(new GameObject("Trials"), truck, Object.FindFirstObjectByType<TestTrack>().look);
            Options.Set(Option.NewTruck, 1); // today's truck has no cab to look out of
            truck.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(2f);
            bool outside = !voice.Inside && air.Now.Inside == 0f;
            var watch = voice.gameObject.AddComponent<StepWatch>();
            yield return new WaitForSeconds(3f);
            float usual = watch.Largest;
            double loud = watch.Level;
            watch.Forget();
            Options.Set(Option.View, (int)View.Cab);
            yield return new WaitForSeconds(3f);
            bool inside = follow.Now == View.Cab && voice.Inside && air.Now.Inside == 1f;
            double quieter = watch.Level;
            for (int i = 0; i < 12; i++)
            {
                Options.Set(Option.View, i % 2 == 0 ? (int)View.Behind : (int)View.Cab);
                yield return new WaitForSeconds(0.37f);
            }
            float changing = watch.Largest;
            Options.Set(Option.View, 0);
            yield return new WaitForSeconds(0.3f);
            check.Report("the view from the seat is heard from the seat, by engine and air, and left again", outside && inside && !voice.Inside && air.Now.Inside == 0f, $"{outside} {inside}");
            check.Report("it is quieter there, but not silent", quieter < loud && quieter > loud - 14, $"at idle {loud:0.0} dB behind the truck, {quieter:0.0} dB on the seat");
            check.Report("changing the view does not crack", changing < usual * 1.3f, $"largest step to the sound card {changing:0.0000} in 13 changes, {usual:0.0000} before; {watch.Seen} samples seen");
            Object.Destroy(watch);
            Object.Destroy(trial.gameObject);
            Options.Set(Option.NewTruck, 0);
            yield return null;
        }

        private static IEnumerator Silence(DriveCheck check, TruckController truck, TruckSoundSource voice, AirSoundSource air)
        {
            var wind = air.GetComponent<AudioSource>();
            var watch = voice.gameObject.AddComponent<StepWatch>();
            truck.Input = new DriverInput { Handbrake = true };
            truck.EngineDead = true; // the shortest way to an engine that stands; stalling itself is in the part "trials"
            yield return new WaitForSeconds(9f);
            bool silent = voice.EngineSilent && air.Now.Quiet == 1f;
            watch.Forget();
            yield return new WaitForSeconds(1.5f);
            double around = watch.Level;
            wind.mute = true;
            yield return new WaitForSeconds(0.5f);
            watch.Forget();
            yield return new WaitForSeconds(1f);
            float alone = watch.Loudest;
            wind.mute = false;
            truck.EngineDead = false;
            yield return new WaitForSeconds(3f);
            check.Report("an engine that stands is silent, and the air around is heard", silent && alone < 1e-5f && around > -75, $"{alone:0.0000000} of the truck, {around:0.0} dB of the air");
            check.Report("and it comes back", !voice.EngineSilent && air.Now.Quiet == 0f, "");
            Object.Destroy(watch);
        }
    }

    /// <summary>What goes to the sound card, looked at in every frame: the largest step between two samples, the loudest and how loud on average.</summary>
    internal class StepWatch : MonoBehaviour
    {
        public float Largest { get; private set; }
        public float Loudest { get; private set; }
        public int Seen { get; private set; }
        public double Level => 10 * System.Math.Log10(_sum / System.Math.Max(1, Seen) + 1e-14);
        private double _sum;
        private readonly float[] _part = new float[4096];

        public void Forget() { Largest = Loudest = 0f; Seen = 0; _sum = 0; }

        private void Update()
        {
            AudioListener.GetOutputData(_part, 0);
            for (int i = 0; i < _part.Length; i++)
            {
                if (i > 0) Largest = Mathf.Max(Largest, Mathf.Abs(_part[i] - _part[i - 1]));
                Loudest = Mathf.Max(Loudest, Mathf.Abs(_part[i]));
                _sum += _part[i] * _part[i];
            }
            Seen += _part.Length;
        }
    }
}
#endif
