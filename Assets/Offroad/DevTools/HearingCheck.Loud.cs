#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>The page for sound: what each line does to what reaches the sound card, silence behind a page, the tick of a button, and headphones that come or go.</summary>
    internal static partial class HearingCheck
    {
        private static IEnumerator Loud(DriveCheck check, TruckController truck, TruckSoundSource voice, AirSoundSource air)
        {
            truck.Input = new DriverInput { Handbrake = true };
            var watch = voice.gameObject.AddComponent<StepWatch>();
            check.Report("nobody has chosen: as loud as before there was a choice, and buttons are silent", voice.Gain == voice.volume && AudioListener.volume == 1f && Loudness.Around == 1f && Loudness.Buttons == 0f, $"{voice.Gain} of {voice.volume}");

            double level = 0;
            float loudest = 0f;
            IEnumerator Listen(float seconds = 2.5f)
            {
                yield return new WaitForSecondsRealtime(0.4f); // what was on its way to the sound card
                watch.Forget();
                yield return new WaitForSecondsRealtime(seconds);
                (level, loudest) = (watch.Level, watch.Loudest);
            }

            // How long until nothing at all arrives any more; then a whole second of it is listened to. At most 1 s, by judgement: it fades and does not crack.
            float after = 0f;
            IEnumerator Silence()
            {
                float asked = Time.realtimeSinceStartup, last = asked;
                while (Time.realtimeSinceStartup - last < 0.3f && Time.realtimeSinceStartup - asked < 3f)
                {
                    watch.Forget();
                    yield return null;
                    yield return null;
                    if (watch.Loudest > 0f) last = Time.realtimeSinceStartup;
                }
                after = last - asked;
                watch.Forget();
                yield return new WaitForSecondsRealtime(1f);
                loudest = watch.Loudest;
            }

            yield return Listen();
            double full = level;
            Options.Set(Option.SoundWhole, 1);
            yield return Listen();
            double low = level;
            Options.Set(Option.SoundWhole, 0);
            yield return Silence();
            check.Report("the line for all sound: low is 8 dB less, off is nothing", System.Math.Abs(full - low - 8) < 1.5 && loudest == 0f && after < 1f, $"{full:0.0} dB, low {low:0.0} dB, off after {after:0.00} s, then at most {loudest}");
            Options.Set(Option.SoundWhole, 2);

            Options.Set(Option.SoundTruck, 0);
            yield return Listen();
            (double wind, float some) = (level, loudest);
            Options.Set(Option.SoundAround, 0);
            yield return Listen(1f);
            float none = loudest;
            Options.Set(Option.SoundTruck, 2);
            yield return Listen();
            double engine = level;
            Options.Set(Option.SoundAround, 2);
            check.Report("truck and surroundings each have their own", some > 0f && none == 0f && wind < full - 3 && System.Math.Abs(engine - full) < 1.5, $"both {full:0.0} dB, surroundings alone {wind:0.0}, truck alone {engine:0.0}, neither at most {none}");

            Time.timeScale = 0f; // as every page does it
            yield return Silence();
            check.Report("nothing is heard behind a page", loudest == 0f && after < 1f, $"silent after {after:0.00} s, then at most {loudest}");

            var press = Press.Make(new GameObject("Canvas", typeof(Canvas)).transform, "Test", PressLook.Plate);
            var finger = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            int sources = Count();
            press.OnPointerClick(finger);
            yield return Listen(0.5f);
            bool silent = loudest == 0f && Count() == sources;
            Options.Set(Option.SoundButtons, 2);
            yield return new WaitForSecondsRealtime(0.4f);
            watch.Forget();
            press.OnPointerClick(finger);
            yield return new WaitForSecondsRealtime(0.5f);
            float tick = watch.Loudest;
            press.Shut = true;
            yield return new WaitForSecondsRealtime(0.4f);
            watch.Forget();
            press.OnPointerClick(finger);
            yield return new WaitForSecondsRealtime(0.5f);
            check.Report("a button ticks only where that was chosen, also while time stands, and not when it cannot be used", silent && tick > 0.02f && tick <= TickVoice.Loudest * 1.05f && watch.Loudest == 0f, $"loudest {tick:0.000}, shut {watch.Loudest}");
            Options.Set(Option.SoundButtons, 0);
            foreach (AudioSource source in Object.FindFirstObjectByType<PressSound>().GetComponents<AudioSource>()) Object.Destroy(source);
            Object.Destroy(press.transform.parent.gameObject);
            Time.timeScale = 1f;

            // Headphones with another number of samples a second.
            AudioConfiguration before = AudioSettings.GetConfiguration(), other = before;
            other.sampleRate = AudioSettings.outputSampleRate == 44100 ? 48000 : 44100;
            bool changed = AudioSettings.Reset(other);
            int rate = AudioSettings.outputSampleRate;
            yield return null;
            bool plays = voice.GetComponent<AudioSource>().isPlaying && air.GetComponent<AudioSource>().isPlaying && voice.GetComponent<AudioSource>().clip.frequency == rate;
            yield return Listen();
            check.Report("another way out for the sound: all goes on, made for its number of samples", changed && plays && System.Math.Abs(level - full) < 2, $"{rate} a second, {level:0.0} dB against {full:0.0}");
            AudioSettings.Reset(before);
            yield return Listen(0.5f);
            Object.Destroy(watch);
        }

        private static int Count() => Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    }
}
#endif
