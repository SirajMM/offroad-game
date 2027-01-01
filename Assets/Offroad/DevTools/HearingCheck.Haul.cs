#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Recovering and carrying logs in the real game: whether cable, logs and springs reach the ear when they should. How loud and how they sound is measured without Unity.</summary>
    internal static partial class HearingCheck
    {
        private static IEnumerator Haul(DriveCheck check, TruckController truck, TruckSoundSource voice)
        {
            var winch = truck.GetComponent<Winch>();
            var run = Object.FindFirstObjectByType<DeliveryRun>();
            IEnumerator Reels(float reel, float seconds)
            {
                for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
                {
                    winch.Reel = reel;
                    truck.Input = winch.Assist(new DriverInput { AllWheelDrive = true });
                    yield return new WaitForFixedUpdate();
                }
            }

            truck.MoveTo(new Vector3(0f, 0.3f, 57f), 0f);
            truck.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(3f);
            bool hooked = winch.HookBest();
            check.Report("the truck at the mud finds something to hook to", hooked, "");
            if (!hooked) yield break;
            yield return Reels(1f, 3f);
            yield return Reels(-1f, 1f);
            bool none = voice.Heard.Driving.Haul.Equals(default(HaulSound));
            winch.Unhook();
            check.Report("without the trial the ear takes nothing of it", none, "");

            var watch = voice.gameObject.AddComponent<StepWatch>();
            yield return new WaitForSeconds(2f);
            float usual = watch.Largest;
            Options.Set(Option.SoundHaul, 1);
            winch.HookBest();
            yield return Reels(0f, 1f);
            HaulSound waits = voice.Heard.Driving.Haul;
            yield return Reels(1f, 5f);
            HaulSound pulls = voice.Heard.Driving.Haul;
            float pull = winch.ShownPull;
            yield return Reels(-1f, 2f);
            HaulSound falls = voice.Heard.Driving.Haul;
            winch.Unhook();
            check.Report("the cable is heard coming tight and falling, not while it hangs", waits.Taut.Count == 0 && pulls.Taut.Count >= 1 && pulls.Taut.Count <= 3 && falls.Slack.Count >= 1 && falls.LetOut == 1f,
                $"tight {waits.Taut.Count}, then {pulls.Taut.Count} in 5 s with {pull / 1000f:0} kN at the end, fallen {falls.Slack.Count}");

            Job job = System.Array.Find(run.jobs.All, j => j.Cargo.Kind == CargoKind.Logs);
            truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            truck.Input = new DriverInput { Handbrake = true };
            run.Resume(job, true, 1f, 0f, 0);
            yield return new WaitForSeconds(4f);
            int before = voice.Heard.Driving.Haul.Log.Count;
            yield return new WaitForSeconds(2f);
            bool quiet = voice.Heard.Driving.Haul.Log.Count == before && voice.Heard.Driving.Haul.Logs == 0f && voice.Heard.Driving.Haul.Springs == 0f;
            int takes = voice.Heard.Driving.Haul.TakeUp.Count;
            float logs = 0f, springs = 0f, lean = 0f;
            for (float t = 0f; t < 9f; t += Time.fixedDeltaTime)
            {
                truck.Input = new DriverInput { Drive = t < 7.5f ? 0.8f : -1f, AllWheelDrive = true };
                truck.SteerInput = t < 4f ? 0f : Mathf.Sin((t - 4f) * 3.5f);
                yield return new WaitForFixedUpdate();
                logs = Mathf.Max(logs, voice.Heard.Driving.Haul.Logs);
                springs = Mathf.Max(springs, voice.Heard.Driving.Haul.Springs);
                lean = Mathf.Max(lean, Mathf.Abs(run.Delivery.State.Aside));
            }
            truck.Input = new DriverInput { Handbrake = true };
            truck.SteerInput = 0f;
            check.Report("logs are silent on a truck that stands, and creak when it swerves", quiet && logs > 0.05f && voice.Heard.Driving.Haul.TakeUp.Count > takes, $"creaking {logs:0.00}, {voice.Heard.Driving.Haul.Log.Count - before} knocks at up to {lean:0.00} g to the side, springs {springs:0.00}, play taken up {voice.Heard.Driving.Haul.TakeUp.Count - takes} times");

            yield return new WaitForSeconds(2f);
            watch.Forget();
            for (int i = 0; i < 9; i++)
            {
                Options.Set(Option.SoundHaul, i % 2);
                yield return new WaitForSeconds(0.3f);
            }
            check.Report("switching it does not crack", watch.Largest < usual * 1.4f, $"largest step to the sound card {watch.Largest:0.0000}, {usual:0.0000} without");
            Object.Destroy(watch);
            Options.Set(Option.SoundHaul, 0);
            run.GiveUp();
            yield return null;
        }
    }
}
#endif
