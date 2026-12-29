using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Makes the sound of the truck where the truck is. Reads the copy of its state after each physics step and gives nothing back. The
    /// sound itself is worked out on Unity's sound thread; between the two threads only whole snapshots are handed over.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DefaultExecutionOrder(900)] // after the truck has written down its step
    public class TruckSoundSource : MonoBehaviour
    {
        public TruckController truck;
        public Winch winch;
        [Range(0f, 1f)] public float volume = 0.8f;

        private readonly TruckSound[] _steps = new TruckSound[4];
        private readonly object _door = new object();
        private int _newest;
        private TruckSound _now;
        private TruckVoice _voice;
        private float _mostTorque, _mostPull, _length, _follow;
        private volatile bool _runs;

        /// <summary>Puts the sound where the engine is.</summary>
        public static void Add(TruckController truck, Winch winch)
        {
            var holder = new GameObject("Truck sound");
            holder.transform.SetParent(truck.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.2f, 2.4f);
            var sound = holder.AddComponent<TruckSoundSource>();
            sound.truck = truck;
            sound.winch = winch;
        }

        private void Awake()
        {
            var source = GetComponent<AudioSource>();
            // A sound that is always 1: Unity turns it into how loud and from which side, and the voice is multiplied with that.
            var ones = new float[1024];
            for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
            AudioClip clip = AudioClip.Create("Truck", ones.Length, 1, AudioSettings.outputSampleRate, false);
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
            PowertrainConfig engine = truck.powertrain;
            foreach (float torque in engine.TorqueCurve) _mostTorque = Mathf.Max(_mostTorque, torque);
            _mostPull = winch != null ? winch.config.MaxPull : 1f;
            _voice = new TruckVoice(new VoiceConfig(), AudioSettings.outputSampleRate);
            _follow = 1f - Mathf.Exp(-1f / (0.012f * AudioSettings.outputSampleRate));
            GetComponent<AudioSource>().Play();
        }

        // The map and other pages stop time; without this the engine would hold its last note behind them. While the game hurries, as
        // behind a loading page, there is nothing to hear either.
        private void Update() => _runs = Time.timeScale == 1f;

        private void FixedUpdate()
        {
            TruckSound s = TruckSound.Of(truck.State, _mostTorque);
            float share = 1f / truck.WheelCount;
            for (int i = 0; i < truck.WheelCount; i++) s.Add(truck.WheelState(i), share);
            if (winch != null && winch.Hooked)
            {
                s.WinchSpeed = winch.Reel != 0f ? Mathf.Abs(winch.Length - _length) / Time.fixedDeltaTime : 0f;
                s.WinchPull = Mathf.Clamp01(winch.Tension / _mostPull);
                _length = winch.Length;
            }
            lock (_door) { _newest = (_newest + 1) & 3; _steps[_newest] = s; }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            TruckVoice voice = _voice;
            if (voice == null) return;
            bool runs = _runs;
            TruckSound goal;
            lock (_door) goal = _steps[_newest];
            for (int i = 0; i < data.Length; i += channels)
            {
                _now = TruckSound.Between(_now, goal, _follow); // glides, because sound and physics have clocks of their own
                float sample = voice.Next(_now, runs) * volume;
                for (int c = 0; c < channels; c++) data[i + c] *= sample;
            }
        }
    }
}
