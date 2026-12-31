#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>Keeps the picture one way for a measurement, so that <see cref="PhoneQuality"/> does not change it meanwhile.</summary>
    internal class FixedPicture
    {
        /// <summary>One way to draw. Nothing said about smoothing means what the level has.</summary>
        public readonly struct PictureWay
        {
            public readonly string Name;
            public readonly int Level, Smoothing;
            public readonly float Scale;
            public readonly UpscalingFilterSelection Filter;

            public PictureWay(string name, int level, float scale, int smoothing = 0, UpscalingFilterSelection filter = UpscalingFilterSelection.Auto)
            {
                Name = name;
                Level = level;
                Scale = scale;
                Smoothing = smoothing > 0 ? smoothing : PictureLevel.All[level].Smoothing;
                Filter = filter;
            }
        }

        private readonly UniversalRenderPipelineAsset _pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        private readonly (float Scale, int Smoothing, float Shadows, int Points, float Detail, UpscalingFilterSelection Filter, bool On) _before;
        private readonly float _detail;

        public FixedPicture()
        {
            _before = (_pipeline.renderScale, _pipeline.msaaSampleCount, _pipeline.shadowDistance, _pipeline.mainLightShadowmapResolution, QualitySettings.lodBias, _pipeline.upscalingFilter, PhoneQuality.On);
            // On a phone the level is in the bias already, on a computer nobody has set one.
            _detail = QualitySettings.lodBias / (Application.isMobilePlatform ? PictureLevel.All[Options.Get(Option.PictureLevel)].Detail : 1f);
        }

        public void Use(PictureWay way)
        {
            PhoneQuality.On = false;
            PictureLevel.All[way.Level].Use(_pipeline, _detail);
            _pipeline.msaaSampleCount = way.Smoothing;
            _pipeline.upscalingFilter = way.Filter;
            _pipeline.renderScale = way.Scale;
        }

        /// <summary>Only the resolution; the rest stays as the settings of this run have it.</summary>
        public void Keep(float scale)
        {
            PhoneQuality.On = false;
            _pipeline.renderScale = scale;
        }

        public bool Is(PictureWay way) => Mathf.Approximately(_pipeline.renderScale, way.Scale) && _pipeline.msaaSampleCount == way.Smoothing && _pipeline.upscalingFilter == way.Filter
            && Mathf.Approximately(_pipeline.shadowDistance, PictureLevel.All[way.Level].Shadows);

        /// <summary>The resolution that is really drawn, whoever chose it.</summary>
        public static float Scale => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline ? pipeline.renderScale : 1f;

        public void Back()
        {
            (_pipeline.renderScale, _pipeline.msaaSampleCount, _pipeline.shadowDistance, _pipeline.mainLightShadowmapResolution, QualitySettings.lodBias, _pipeline.upscalingFilter, PhoneQuality.On) = _before;
        }
    }
}
#endif
