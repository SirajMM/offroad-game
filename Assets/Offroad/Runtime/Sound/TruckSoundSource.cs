using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Makes the sound of the truck where the truck is. Reads the copy of its state after each physics step and gives nothing back. The
    /// sound itself is worked out on Unity's sound thread; between the two threads only whole snapshots are handed over, and neither waits for the other.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DefaultExecutionOrder(900)] // after the truck has written down its step
    public class TruckSoundSource : MonoBehaviour
    {
        public TruckController truck;
        public Winch winch;
        [Tooltip("The job whose cargo may shift. Without it cargo is silent.")]
        public DeliveryRun run;
        [Range(0f, 1f)] public float volume = 0.8f;

        private readonly Handover<TruckSound> _steps = new Handover<TruckSound>();
        private TruckSound _now;
        private TruckEar _ear;
        private TruckVoice _voice;
        private float _follow;
        private volatile bool _runs;
        private volatile bool _inside;

        /// <summary>The player looks from the driver's seat, and hears from there too.</summary>
        public bool Inside { get => _inside; set => _inside = value; }

        /// <summary>Neither the engine nor its starter turns: only what is around the truck can be heard.</summary>
        public bool EngineSilent => _ear != null && _ear.Silent;

        /// <summary>Puts the sound where the engine is.</summary>
        public static TruckSoundSource Add(TruckController truck, Winch winch, DeliveryRun run = null)
        {
            var holder = new GameObject("Truck sound");
            holder.transform.SetParent(truck.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.2f, 2.4f);
            var sound = holder.AddComponent<TruckSoundSource>();
            sound.truck = truck;
            sound.winch = winch;
            sound.run = run;
            return sound;
        }

        private void Awake() => Prepare(GetComponent<AudioSource>(), "Truck");

        /// <summary>A source whose sound is worked out while it plays, at a place in the world.</summary>
        internal static void Prepare(AudioSource source, string name)
        {
            // A sound that is always 1: Unity turns it into how loud and from which side, and the voice is multiplied with that.
            var ones = new float[1024];
            for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
            AudioClip clip = AudioClip.Create(name, ones.Length, 1, AudioSettings.outputSampleRate, false);
            clip.SetData(ones, 0);
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 9f;
            source.maxDistance = 400f;
            source.playOnAwake = false;
        }

        private void Start()
        {
            _ear = new TruckEar(truck.powertrain, winch != null ? winch.config.MaxPull : 1f);
            _voice = new TruckVoice(new VoiceConfig(), AudioSettings.outputSampleRate);
            _follow = 1f - Mathf.Exp(-1f / (0.012f * AudioSettings.outputSampleRate));
            GetComponent<AudioSource>().Play();
        }

        // The map and other pages stop time; without this the engine would hold its last note behind them. While the game hurries, as
        // behind a loading page, there is nothing to hear either.
        private void Update() => _runs = Time.timeScale == 1f;

        private void FixedUpdate()
        {
            _ear.CanStall = truck.CanStall;
            _ear.Drowned = truck.EngineDead;
            _ear.Begin(truck.State, truck.WheelCount, Time.fixedDeltaTime);
            for (int i = 0; i < truck.WheelCount; i++) _ear.Add(truck.WheelState(i), truck.suspension);
            if (winch != null && winch.Hooked) _ear.Winch(winch.Length, winch.Tension, winch.Reel);
            CargoState cargo = run != null ? run.Delivery.State : null;
            if (cargo != null && !cargo.Lost) _ear.Cargo(cargo.Strain);
            _steps.Give(_ear.End());
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            TruckVoice voice = _voice;
            if (voice == null) return;
            bool runs = _runs;
            voice.Inside = _inside ? 1f : 0f;
            ref readonly TruckSound goal = ref _steps.Take();
            _now.Braked = goal.Braked;
            _now.Driving = goal.Driving;
            for (int i = 0; i < data.Length; i += channels)
            {
                _now.Follow(goal, _follow); // glides, because sound and physics have clocks of their own
                float sample = voice.Next(_now, runs) * volume;
                for (int c = 0; c < channels; c++) data[i + c] *= sample;
            }
        }
    }
}
