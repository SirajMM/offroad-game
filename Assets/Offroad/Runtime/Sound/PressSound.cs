using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial and off: a button that was pressed ticks, also while the game stands still behind a page. Without it there is not even a source of sound.</summary>
    public class PressSound : MonoBehaviour
    {
        private AudioSource _source;
        private AudioClip _tick;

        private void OnEnable()
        {
            Press.Any += Tick;
            AudioSettings.OnAudioConfigurationChanged += Forget;
        }

        private void OnDisable()
        {
            Press.Any -= Tick;
            AudioSettings.OnAudioConfigurationChanged -= Forget;
        }

        private void Forget(bool newDevice)
        {
            if (_tick != null) Destroy(_tick);
            _tick = null;
        }

        private void OnDestroy() => Forget(false);

        private void Tick()
        {
            float loud = Loudness.Buttons;
            if (loud == 0f) return;
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
            }
            if (_tick == null)
            {
                float[] wave = TickVoice.Make(AudioSettings.outputSampleRate);
                _tick = AudioClip.Create("Tick", wave.Length, 1, AudioSettings.outputSampleRate, false);
                _tick.SetData(wave, 0);
            }
            _source.PlayOneShot(_tick, loud);
        }
    }
}
