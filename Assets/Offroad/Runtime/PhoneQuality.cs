using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// Keeps the game smooth as a phone warms up: draws the world at a lower resolution when frames come late, and
    /// tries a higher one again after a calm spell. The buttons and text stay sharp. Does nothing on a computer.
    /// </summary>
    public class PhoneQuality : MonoBehaviour
    {
        private const float Highest = 0.85f, Lowest = 0.65f, Step = 0.1f;
        private UniversalRenderPipelineAsset _pipeline;
        private int _frames, _late;
        private float _since, _calm, _patience = 20f, _lastRise = -1000f;
        private bool _back;

        public static bool On = true;
        public static float Scale { get; private set; } = Highest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!Application.isMobilePlatform || StartError.Shown) return;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Make();
        }

        /// <summary>Public so that a test can have one on a computer too.</summary>
        public static PhoneQuality Make()
        {
            var holder = new GameObject("Phone quality");
            DontDestroyOnLoad(holder); // Unity calls Begin once in the life of the app, and a new game loads the scene again
            return holder.AddComponent<PhoneQuality>();
        }

        private void Start()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _pipeline.renderScale = Scale;
            _pipeline.msaaSampleCount = 2;
            _pipeline.shadowDistance = 45f;
            SceneManager.sceneLoaded += Loaded;
            Again(5f); // loading
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= Loaded;

        private void Loaded(Scene scene, LoadSceneMode mode) => Again(5f); // as at the first start

        /// <summary>Forgets the frames so far and counts anew after some seconds.</summary>
        private void Again(float wait)
        {
            _frames = _late = 0;
            _since = Mathf.Max(_since, Time.unscaledTime + wait);
        }

        private void Update()
        {
            if (_pipeline == null) return;
            if (_back || !On || !WarmUp.Done)
            {
                // The time in another app counts as one late frame, and the first pictures after it are late as well. In a short
                // window that was enough to lower the resolution of a game that was not slow. The same goes for loading, at the
                // start and for a new game. So: a new window, once it runs again.
                _back = false;
                Again(2f);
            }
            if (Time.unscaledTime < _since) return;
            _frames++;
            if (Time.unscaledDeltaTime > 1.3f / Application.targetFrameRate) _late++;
            if (Time.unscaledTime - _since < 3f) return;
            float late = (float)_late / _frames;
            _calm = late < 0.02f ? _calm + 3f : 0f;
            if (late > 0.08f && Scale > Lowest + 0.01f)
            {
                // Too much straight after trying more: wait longer before the next try.
                if (Time.unscaledTime - _lastRise < 15f) _patience = Mathf.Min(_patience * 2f, 240f);
                Use(Scale - Step);
            }
            else if (_calm >= _patience && Scale < Highest - 0.01f)
            {
                _lastRise = Time.unscaledTime;
                Use(Scale + Step);
            }
            _frames = _late = 0;
            _since = Time.unscaledTime;
        }

        private void OnApplicationPause(bool paused) => _back |= !paused;

        private void Use(float scale)
        {
            Scale = Mathf.Clamp(scale, Lowest, Highest);
            _pipeline.renderScale = Scale;
            _calm = 0f;
        }
    }
}
