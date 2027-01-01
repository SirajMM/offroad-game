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
        [Tooltip("What throws the sound back, on trial. Without it there is no echo.")]
        public Land land;
        [Range(0f, 1f)] public float volume = 0.8f;

        private readonly Handover<TruckSound> _steps = new Handover<TruckSound>();
        private TruckSound _now;
        private TruckEar _ear;
        private TruckVoice _voice;
        private readonly Handover<Surroundings> _places = new Handover<Surroundings>();
        private EchoVoice _echo;
        private PlaceEar _place;
        private float _follow, _look, _load;
        private bool _handling;
        private volatile bool _runs;
        private volatile float _gain;
        private volatile bool _inside;

        /// <summary>The player looks from the driver's seat, and hears from there too.</summary>
        public bool Inside { get => _inside; set => _inside = value; }

        /// <summary>How much forest there is round the ear, 0 to 1, from whoever counts the trees.</summary>
        public float Forest { private get; set; }

        /// <summary>What answers now; nothing while <see cref="Option.PlaceSound"/> is off. For the tests.</summary>
        public Surroundings Around { get; private set; }

        /// <summary>What the voice is multiplied with, for the tests.</summary>
        public float Gain => _gain;

        /// <summary>What it heard in the last step, for the tests.</summary>
        public TruckSound Heard { get; private set; }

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

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Anew;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Anew;

        /// <summary>A source whose sound is worked out while it plays, at a place in the world.</summary>
        internal static void Prepare(AudioSource source, string name)
        {
            // A sound that is always 1: Unity turns it into how loud and from which side, and the voice is multiplied with that.
            var ones = new float[1024];
            for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
            AudioClip before = source.clip;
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
            if (before != null) Destroy(before);
        }

        private void Start()
        {
            _ear = new TruckEar(truck.powertrain, winch != null ? winch.config.MaxPull : 1f);
            if (land != null) _place = new PlaceEar(land);
            Anew(false);
        }

        // Also when headphones or a loudspeaker come or go: they may want another number of samples a second, and Unity has stopped every source.
        private void Anew(bool newDevice)
        {
            if (_ear == null) return; // Start comes
            int rate = AudioSettings.outputSampleRate;
            (_gain, _follow) = (volume * Loudness.Truck, 1f - Mathf.Exp(-1f / (0.012f * rate)));
            _echo = new EchoVoice(rate);
            _voice = new TruckVoice(new VoiceConfig(), rate);
            var source = GetComponent<AudioSource>();
            Prepare(source, "Truck");
            source.Play();
        }

        // The map and other pages stop time; without this the engine would hold its last note behind them. While the game hurries, as
        // behind a loading page, there is nothing to hear either.
        private void Update()
        {
            _runs = Time.timeScale == 1f;
            _gain = volume * Loudness.Truck;
            if (Time.time < _look) return;
            _look = Time.time + 0.1f; // one of eight directions each time, a few heights of the land
            Surroundings now = default;
            if (Options.Is(Option.PlaceSound))
            {
                Vector3 at = truck.transform.position;
                _place?.Look(at.x, at.z);
                now = _place != null ? _place.Now(Forest) : new Surroundings { Forest = Forest };
            }
            Around = now.From(_inside);
            _places.Give(Around);
        }

        private void FixedUpdate()
        {
            _ear.CanStall = truck.CanStall;
            _ear.Haul = Options.Is(Option.SoundHaul);
            _ear.Drowned = truck.EngineDead;
            _ear.Begin(truck.State, truck.WheelCount, Time.fixedDeltaTime);
            _ear.Place = Options.Is(Option.PlaceSound);
            for (int i = 0; i < truck.WheelCount; i++) _ear.Add(truck.WheelState(i), truck.suspension);
            if (_ear.Place && Waters.All.Count > 0) Wade();
            if (winch != null && winch.Hooked)
            {
                _ear.Winch(winch.Length, winch.Tension, winch.Reel);
                _ear.Cable(winch.Length, winch.ShownPull, winch.Reel);
            }
            CargoState cargo = run != null ? run.Delivery.State : null;
            if (cargo != null && !cargo.Lost)
            {
                if (_ear.Haul && run.Delivery.Job.Cargo.Kind == CargoKind.Logs) _ear.Logs(cargo, run.OnTrailer ? null : truck.Loose);
                else _ear.Cargo(cargo.Strain);
            }
            Stage stage = run != null ? run.Delivery.Stage : Stage.Free;
            // Also the last piece, with which the stage ends. Not what a saved game puts there at once.
            if (stage == Stage.Loading || stage == Stage.Unloading || _handling) _ear.Handled(Mathf.Abs(truck.load - _load));
            _handling = stage == Stage.Loading || stage == Stage.Unloading;
            _load = truck.load;
            Heard = _ear.End();
            _steps.Give(Heard);
        }

        private void Wade()
        {
            for (int i = 0; i < truck.WheelCount; i++)
            {
                Vector3 hub = truck.WheelMiddle(i);
                Waters water = Waters.At(hub);
                if (water == null) continue;
                WheelState wheel = truck.WheelState(i);
                _ear.Water(water.level - hub.y + truck.tyre.Radius, Mathf.Max(Mathf.Abs(wheel.TreadSpeed), wheel.GroundSpeed));
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            TruckVoice voice = _voice;
            if (voice == null) return;
            float gain = _gain;
            if (gain == 0f) { System.Array.Clear(data, 0, data.Length); return; } // no work for what nobody hears
            bool runs = _runs;
            voice.Inside = _inside ? 1f : 0f;
            ref readonly TruckSound goal = ref _steps.Take();
            ref readonly Surroundings around = ref _places.Take();
            bool echoes = around.Any || !_echo.Silent;
            if (!echoes) _echo.Rest();
            _now.Braked = goal.Braked;
            _now.Driving = goal.Driving;
            for (int i = 0; i < data.Length; i += channels)
            {
                _now.Follow(goal, _follow); // glides, because sound and physics have clocks of their own
                float sample = voice.Next(_now, runs);
                if (echoes) sample = EchoVoice.Join(sample, _echo.Next(sample, around));
                sample *= gain;
                for (int c = 0; c < channels; c++) data[i + c] *= sample;
            }
        }
    }
}
