using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Makes the sound of the trailer where the trailer is, while there is one. Reads its wheels and the force in its coupling after each physics step and gives nothing back. On trial with the trailer:
    /// without one it does nothing.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DefaultExecutionOrder(900)] // after truck and trailer have done their step
    public class TrailerSoundSource : MonoBehaviour
    {
        public TrailerUse use;
        [Tooltip("Whether the ear is in its cab.")]
        public TruckSoundSource truck;
        [Range(0f, 1f)] public float volume = 0.8f;

        private readonly Handover<TrailerSound> _steps = new Handover<TrailerSound>();
        private AudioSource _source;
        private TrailerController _trailer;
        private TrailerEar _ear;
        private TrailerVoice _voice;
        private volatile bool _runs, _inside;

        /// <summary>What it hears now, for the tests.</summary>
        public TrailerSound Now { get; private set; }

        /// <param name="use">Null on a map without trailers: then there is nothing to hear.</param>
        public static void Add(TrailerUse use, TruckSoundSource truck)
        {
            if (use == null) return;
            var sound = new GameObject("Trailer sound").AddComponent<TrailerSoundSource>();
            sound.use = use;
            sound.truck = truck;
        }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            TruckSoundSource.Prepare(_source, "Trailer");
            _voice = new TrailerVoice(AudioSettings.outputSampleRate);
        }

        private void Update()
        {
            _runs = Time.timeScale == 1f && _trailer != null;
            _inside = truck != null && truck.Inside;
            if (_trailer != null) transform.position = _trailer.transform.position;
        }

        private void FixedUpdate()
        {
            if (!ReferenceEquals(use.Trailer, _trailer)) // Unity calls one that was taken away the same as none
            {
                _trailer = use.Trailer;
                _ear = _trailer != null ? new TrailerEar() : null;
                if (_trailer != null) _source.Play(); else _source.Stop();
            }
            if (_trailer == null) return;
            TrailerSpec spec = _trailer.spec;
            Vector3 force = _trailer.transform.InverseTransformDirection(_trailer.CouplingForce);
            int count = _trailer.WheelCount;
            _ear.Begin(_trailer.Locked, force.z, force.y, (spec.KerbMass + _trailer.Load) * Mathx.Gravity, _trailer.Load / Mathf.Max(1f, spec.MostLoad), count, Time.fixedDeltaTime);
            for (int i = 0; i < count; i++) _ear.Add(WheelState.Of(_trailer.Wheels[i], spec.Tyre, _trailer.Pushed(i) / spec.Suspension.Travel, 0f, false), spec.Suspension);
            Now = _ear.End();
            _steps.Give(Now);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            TrailerVoice voice = _voice;
            if (voice == null) return;
            bool runs = _runs;
            voice.Inside = _inside ? 1f : 0f;
            ref readonly TrailerSound now = ref _steps.Take();
            for (int i = 0; i < data.Length; i += channels)
            {
                float sample = voice.Next(now, runs) * volume;
                for (int c = 0; c < channels; c++) data[i + c] *= sample;
            }
        }
    }
}
