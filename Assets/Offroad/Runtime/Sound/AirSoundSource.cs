using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Wind and forest where the camera is: stronger on the high passes and when the ear moves fast, softer and full of needles between trees. Reads the land, the trees and its own way; it changes
    /// nothing, and no wind pushes the truck.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AirSoundSource : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.8f;
        public bool Inside { private get; set; }
        [Tooltip("When its engine stands, wind and forest are heard better. May be missing.")]
        public TruckSoundSource truck;
        /// <summary>0 to 1.</summary>
        public float Rain { private get; set; }

        private const float Calm = 2.2f, High = 7.5f, Reach = 38f, Crowd = 9f; // m/s in the valleys and on the snow, m, trees that make a forest; judgement
        private readonly Handover<AirSound> _steps = new Handover<AirSound>();
        private AirVoice _voice;
        private Vector3 _was;
        private float _speed, _trees, _look;
        private volatile bool _runs;
        private volatile float _gain;

        /// <summary>What it hears now, for the tests.</summary>
        public AirSound Now { get; private set; }

        public static AirSoundSource Add(Camera ear)
        {
            var holder = new GameObject("Air");
            holder.transform.SetParent(ear.transform, false);
            return holder.AddComponent<AirSoundSource>();
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Anew;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Anew;

        private void Start()
        {
            _was = transform.position;
            Anew(false);
        }

        // Also when headphones or a loudspeaker come or go, as in TruckSoundSource.
        private void Anew(bool newDevice)
        {
            _gain = volume * Loudness.Around;
            _voice = new AirVoice(AudioSettings.outputSampleRate);
            var source = GetComponent<AudioSource>();
            if (source.clip != null) Destroy(source.clip);
            var nothing = AudioClip.Create("Air", 1024, 2, AudioSettings.outputSampleRate, false);
            source.clip = nothing;
            source.loop = true;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.priority = 200;
            source.Play();
        }

        private void LateUpdate()
        {
            _runs = Time.timeScale == 1f;
            _gain = volume * Loudness.Around;
            if (!_runs || Time.deltaTime <= 0f) { _was = transform.position; return; }
            Vector3 at = transform.position;
            float speed = (at - _was).magnitude / Time.deltaTime;
            _was = at;
            if (speed < 45f) _speed += (speed - _speed) * (1f - Mathf.Exp(-4f * Time.deltaTime)); // faster than that it was put elsewhere
            if (Time.time >= _look)
            {
                _look = Time.time + 0.5f;
                float near = 0f;
                foreach (WinchAnchor tree in WinchAnchor.All)
                    if (tree.radius > 0f) near += Mathf.Clamp01(1.4f - Vector3.Distance(tree.transform.position, at) / Reach);
                _trees = Mathf.Clamp01(near / Crowd);
                if (truck != null) truck.Forest = _trees;
            }
            float wind = Mathf.Lerp(Calm, High, Mathf.Clamp01(at.y / Land.SnowLine));
            Now = new AirSound { Wind = wind + 0.8f * _speed, Trees = _trees, Inside = Inside ? 1f : 0f, Rain = Rain, Quiet = truck != null && truck.EngineSilent ? 1f : 0f };
            _steps.Give(Now);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            AirVoice voice = _voice;
            float gain = _gain;
            if (voice == null || gain == 0f) return;
            bool runs = _runs;
            ref readonly AirSound air = ref _steps.Take();
            for (int i = 0; i < data.Length; i += channels)
            {
                voice.Next(air, runs, out float left, out float right);
                if (channels == 1) { data[i] += (left + right) * 0.5f * gain; continue; }
                data[i] += left * gain;
                data[i + 1] += right * gain;
            }
        }
    }
}
