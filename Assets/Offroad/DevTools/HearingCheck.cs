#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>From where the player hears, in the real game: from the seat when the view is from there, and what reaches the sound card meanwhile. How it sounds is measured without Unity and judged by ear.</summary>
    internal static partial class HearingCheck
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
            yield return Loud(check, truck, voice, air);
            yield return Trailer(check, truck, air);
            yield return Place(check, truck, voice);
            yield return Haul(check, truck, voice);
            check.Report("three places in the world make all sounds", Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 3, "truck, trailer, air: the number of voices does not grow with what happens");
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
            double loud = watch.Level, bright = watch.Steps - watch.Level;
            watch.Forget();
            Options.Set(Option.View, (int)View.Cab);
            yield return new WaitForSeconds(3f);
            bool inside = follow.Now == View.Cab && voice.Inside && air.Now.Inside == 1f;
            double seated = watch.Level, dull = watch.Steps - watch.Level;
            var steps = new float[2];
            yield return Switched(watch, Option.View, steps, (int)View.Behind, (int)View.Cab);
            Options.Set(Option.View, 0);
            yield return new WaitForSeconds(0.3f);
            check.Report("the view from the seat is heard from the seat, by engine and air, and left again", outside && inside && !voice.Inside && air.Now.Inside == 0f, $"{outside} {inside}");
            // Idling is mostly low tones, and those come in: duller, but about as loud. As the ear weighs it, it is quieter: CabSoundTests.
            check.Report("it is duller there, and no jump in loudness", dull < bright - 3 && System.Math.Abs(seated - loud) < 4, $"at idle {loud:0.0} dB behind the truck, {seated:0.0} dB on the seat; the steps between samples against that {bright:0.0} dB, then {dull:0.0}");
            check.Report("changing the view does not crack", steps[0] < steps[1] * 1.3f, $"largest step to the sound card {steps[0]:0.0000} when changed, {steps[1]:0.0000} right after, in the middle of 14 changes; {watch.Seen} samples seen last");
            Object.Destroy(watch);
            Object.Destroy(trial.gameObject);
            Options.Set(Option.NewTruck, 0);
            yield return null;
        }

        private static IEnumerator Trailer(DriveCheck check, TruckController truck, AirSoundSource air)
        {
            var ear = Object.FindFirstObjectByType<TrailerSoundSource>();
            var use = Object.FindFirstObjectByType<TrailerUse>();
            check.Report("without a trailer nothing is made for one", ear != null && !ear.GetComponent<AudioSource>().isPlaying && ear.Now.Hitch.Count == 0, "");
            if (ear == null) yield break;
            truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            truck.Input = new DriverInput { Handbrake = true };
            Options.Set(Option.Trailer, 1);
            yield return new WaitForSeconds(1f);
            TrailerController trailer = use.Trailer;
            trailer.StandBehind(truck, TrailerBuilder.Hitch, 0.05f);
            yield return new WaitForSeconds(2f);
            int before = ear.Now.Hitch.Count;
            trailer.Couple(truck, TrailerBuilder.Hitch);
            for (float t = 0f; t < 8f && !trailer.Locked; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            int hung = ear.Now.Hitch.Count - before;
            bool stands = ear.Now.Wheels.Driving.Roll.Earth + ear.Now.Wheels.Driving.Roll.Gravel + ear.Now.Rattle == 0f;
            yield return new WaitForSeconds(3f);
            int waits = ear.Now.Hitch.Count - before - hung;
            check.Report("hung in it knocks once, and standing it is quiet", trailer.Locked && hung >= 1 && hung <= 2 && waits == 0 && stands, $"{hung} knocks, then {waits} in 3 s");
            int[] knocks = new int[4];
            float[] rattles = new float[4], hardest = new float[4];
            float rolls = 0f;
            var pedals = new[] { 0.5f, 0.35f, 0f, -0.7f };
            var lasts = new[] { 5f, 6f, 3f, 3f };
            for (int part = 0; part < 4; part++)
            {
                truck.Input = new DriverInput { Drive = pedals[part], AllWheelDrive = true };
                int count = ear.Now.Hitch.Count;
                for (float t = 0f; t < lasts[part]; t += Time.fixedDeltaTime)
                {
                    yield return new WaitForFixedUpdate();
                    rattles[part] = Mathf.Max(rattles[part], ear.Now.Rattle);
                    if (ear.Now.Hitch.Count != count + knocks[part]) hardest[part] = Mathf.Max(hardest[part], ear.Now.Hitch.Strength);
                    knocks[part] = ear.Now.Hitch.Count - count;
                    if (part == 1) rolls = Mathf.Max(rolls, ear.Now.Wheels.Driving.Tread);
                }
            }
            truck.Input = new DriverInput { Handbrake = true };
            string told = "";
            for (int part = 0; part < 4; part++) told += $"{new[] { "setting off", "going", "rolling", "braking" }[part]} {knocks[part]} knocks, hardest {hardest[part]:0.00}, boards {rattles[part]:0.00}; ";
            check.Report("driven with the trailer it knocks when the truck pulls and brakes, not all the time", rolls > 2f && knocks[2] + knocks[3] >= 1 && knocks[1] <= 4, told + $"{rolls:0.0} m/s");
            Options.Set(Option.Trailer, 0);
            yield return new WaitForSeconds(0.5f);
            check.Report("and gone with it", !ear.GetComponent<AudioSource>().isPlaying, "");
        }

        private static IEnumerator Place(DriveCheck check, TruckController truck, TruckSoundSource voice)
        {
            truck.Input = new DriverInput { Handbrake = true };
            Land land = voice.land;
            // The best wall beside a road.
            var look = new PlaceEar(land);
            Vector3 best = default;
            float answers = 0f;
            foreach (Route route in land.Routes)
                for (int k = 0; k < route.Count; k += 12)
                {
                    for (int i = 0; i < PlaceEar.Directions; i++) look.Look(route.X[k], route.Z[k]);
                    float now = look.Now(0f).NearAnswers;
                    if (now > answers) (answers, best) = (now, new Vector3(route.X[k], land.Height(route.X[k], route.Z[k]) + 0.4f, route.Z[k]));
                }
            truck.MoveTo(best, 0f);
            yield return new WaitForSeconds(3f);
            bool off = !voice.Around.Any && voice.Heard.Driving.Water == 0f;
            var watch = voice.gameObject.AddComponent<StepWatch>();
            yield return new WaitForSeconds(2f);
            Options.Set(Option.PlaceSound, 1);
            yield return new WaitForSeconds(2f);
            Surroundings wall = voice.Around;
            var steps = new float[2];
            yield return Switched(watch, Option.PlaceSound, steps);
            check.Report("off there is no echo; on a wall beside a road answers", off && answers > 0f && wall.NearAnswers > 0f, $"at x {best.x:0}, z {best.z:0}: {wall.Near:0} m away, answers {wall.NearAnswers:0.00}; forest {wall.Forest:0.00}");
            check.Report("switching the echo does not crack", steps[0] < steps[1] * 1.4f, $"largest step to the sound card {steps[0]:0.0000} when switched, {steps[1]:0.0000} right after, in the middle of 14 changes");
            Object.Destroy(watch);

            truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            Options.Set(Option.PlaceSound, 1);
            var pool = new GameObject("Water of the test").AddComponent<Waters>();
            pool.area = new Rect(-65f, -40f, 30f, 90f);
            pool.level = 0.45f;
            yield return new WaitForSeconds(2f);
            float stands = voice.Heard.Driving.Water, drives = 0f;
            truck.Input = new DriverInput { Drive = 0.5f, AllWheelDrive = true };
            for (float t = 0f; t < 5f; t += Time.deltaTime) { drives = Mathf.Max(drives, voice.Heard.Driving.Water); yield return null; }
            truck.Input = new DriverInput { Handbrake = true };
            check.Report("wheels that go through water are heard, wheels that stand in it are not", stands < 0.05f && drives > 0.3f, $"{stands:0.00} standing, {drives:0.00} driving");
            Object.Destroy(pool.gameObject);
            Options.Set(Option.PlaceSound, 0);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>
        /// The largest step to the sound card while something is switched, and while it then stays as it is, in turns: the middle of 14, and of 7 in the louder of the two. An engine that idles makes steps that differ by half without anything being
        /// switched, and wanders slowly: the largest of a few seconds against the largest of a few others is chance. docs/results/2027-01-01-computer-echo-check.md.
        /// </summary>
        private static IEnumerator Switched(StepWatch watch, Option option, float[] steps, int one = 1, int other = 0)
        {
            var seen = new[] { new float[14], new float[7], new float[7] }; // when switched; then staying in the one, in the other
            for (int i = 0; i < 28; i++)
            {
                if (i % 2 == 0) Options.Set(option, Options.Get(option) == one ? other : one);
                watch.Forget();
                yield return new WaitForSeconds(0.4f);
                if (i % 2 == 0) seen[0][i / 2] = watch.Largest; else seen[1 + i / 2 % 2][i / 4] = watch.Largest;
            }
            foreach (float[] some in seen) System.Array.Sort(some);
            steps[0] = 0.5f * (seen[0][6] + seen[0][7]);
            steps[1] = Mathf.Max(seen[1][3], seen[2][3]); // going from one to the other, the louder of the two is still or already heard
        }

        private static IEnumerator Silence(DriveCheck check, TruckController truck, TruckSoundSource voice, AirSoundSource air)
        {
            var watch = voice.gameObject.AddComponent<StepWatch>();
            truck.Input = new DriverInput { Handbrake = true };
            truck.EngineDead = true; // the shortest way to an engine that stands; stalling itself is in the part "trials"
            yield return new WaitForSeconds(9f);
            bool silent = voice.EngineSilent && air.Now.Quiet == 1f;
            watch.Forget();
            yield return new WaitForSeconds(1.5f);
            double around = watch.Level;
            air.enabled = false; // muting its source would not do: the voice adds to what comes from there
            yield return new WaitForSeconds(0.5f);
            watch.Forget();
            yield return new WaitForSeconds(1f);
            float alone = watch.Loudest;
            air.enabled = true;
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
        /// <summary>The steps between samples on average, dB: the higher against <see cref="Level"/>, the more high tones there are.</summary>
        public double Steps => 10 * System.Math.Log10(_steps / System.Math.Max(1, Seen) + 1e-14);
        private double _sum, _steps;
        private readonly float[] _part = new float[4096];

        public void Forget() { Largest = Loudest = 0f; Seen = 0; _sum = _steps = 0; }

        private void Update()
        {
            AudioListener.GetOutputData(_part, 0);
            for (int i = 0; i < _part.Length; i++)
            {
                if (i > 0)
                {
                    float step = _part[i] - _part[i - 1];
                    Largest = Mathf.Max(Largest, Mathf.Abs(step));
                    _steps += step * step;
                }
                Loudest = Mathf.Max(Loudest, Mathf.Abs(_part[i]));
                _sum += _part[i] * _part[i];
            }
            Seen += _part.Length;
        }
    }
}
#endif
