using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// Keeps the game smooth as a phone warms up: draws the world at a lower resolution when frames come late, and
    /// tries a higher one again after a calm spell. The buttons and text stay sharp. Does nothing on a computer.
    /// On trial and switched off: eases off before the phone gets hot, as <see cref="Easing"/> says.
    /// </summary>
    public class PhoneQuality : MonoBehaviour
    {
        private const float Step = 0.1f;
        private UniversalRenderPipelineAsset _pipeline;
        private int _frames, _late;
        private float _since, _calm, _patience = 20f, _lastRise = -1000f;
        private bool _back;
        private int _level;
        private float _detail;
        private Easing _easing; // null while nobody wants it
        private HeatWatch _heat;

        public static bool On = true;
        public static float Scale { get; private set; } = PictureLevel.All[1].Highest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!Application.isMobilePlatform || StartError.Shown) return;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Make();
        }

        /// <summary>How far the picture eases off, 0 for not at all.</summary>
        public int Eased => _easing?.Step ?? 0;

        /// <summary>Public so that a test can have one on a computer too.</summary>
        /// <param name="heat">Another phone to ask, for a test.</param>
        public static PhoneQuality Make(HeatWatch heat = null)
        {
            var holder = new GameObject("Phone quality");
            DontDestroyOnLoad(holder); // Unity calls Begin once in the life of the app, and a new game loads the scene again
            var quality = holder.AddComponent<PhoneQuality>();
            quality._heat = heat;
            return quality;
        }

        private void Start()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_pipeline == null) return;
            _detail = QualitySettings.lodBias;
            Options.Changed += Follow;
            _level = -1;
            Follow();
            SceneManager.sceneLoaded += Loaded;
            Again(5f); // loading
        }

        private void OnDestroy()
        {
            Options.Changed -= Follow;
            SceneManager.sceneLoaded -= Loaded;
        }

        private void Loaded(Scene scene, LoadSceneMode mode)
        {
            // The scene has just set how far one sees the detailed trees to what suits the machine, without the picture level.
            _detail = QualitySettings.lodBias;
            PictureLevel.All[_level].Use(_pipeline, _detail, Eased);
            Again(5f); // as at the first start
        }

        /// <summary>Forgets the frames so far and counts anew after some seconds.</summary>
        private void Again(float wait)
        {
            _frames = _late = 0;
            _since = Mathf.Max(_since, Time.unscaledTime + wait);
        }

        private void Follow()
        {
            // Releases have no such setting yet, so what a development build left behind does not count there.
            int level = NewInterface.CanChange ? Options.Get(Option.PictureLevel) : 1;
            bool ease = Options.Is(Option.EaseOff);
            if (level == _level && ease == (_easing != null)) return;
            if (!ease) _easing = null;
            else _easing ??= new Easing();
            _level = level;
            PictureLevel.All[level].Use(_pipeline, _detail, Eased);
            _patience = 20f;
            Again(1f); // the first pictures at another size are late
            Use(Highest);
        }

        private float Highest => PictureLevel.All[_level].HighestAt(Eased);

        private void Ease()
        {
            if (_easing == null) return;
            _heat ??= HeatWatch.Phone;
            _heat.Look(Time.realtimeSinceStartupAsDouble);
            // The hotter of now and in 10 s; what is not a number does not count.
            float headroom = float.IsNaN(_heat.Soon) || _heat.Now > _heat.Soon ? _heat.Now : _heat.Soon;
            if (!_easing.Look(Time.realtimeSinceStartup, headroom, _heat.Status)) return;
            PictureLevel.All[_level].Use(_pipeline, _detail, Eased);
            Again(1f);
            if (Scale > Highest) Use(Highest); // up again it goes by itself, as after late pictures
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
            if (On) Ease();
            if (Time.unscaledTime < _since) return;
            _frames++;
            if (Time.unscaledDeltaTime > 1.3f / Application.targetFrameRate) _late++;
            if (Time.unscaledTime - _since < 3f) return;
            float late = (float)_late / _frames;
            _calm = late < 0.02f ? _calm + 3f : 0f;
            if (late > 0.08f && Scale > PictureLevel.All[_level].Lowest + 0.01f)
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
            Scale = Mathf.Clamp(scale, PictureLevel.All[_level].Lowest, Highest);
            _pipeline.renderScale = Scale;
            _calm = 0f;
        }
    }
}
