using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// How much work a phone puts into the picture. Only sharpness, edges, shadows and how early distant things get simpler: no level takes anything out of the world, and the
    /// simulation knows nothing of it. The one in the middle is the picture as it always was. The other two are judgement until they are measured on phones.
    /// </summary>
    public readonly struct PictureLevel
    {
        /// <summary>Between these the resolution adapts, as a share of the screen.</summary>
        public readonly float Highest, Lowest;
        /// <summary>Samples at each edge.</summary>
        public readonly int Smoothing;
        /// <summary>How far shadows reach, m, and how many points their picture has.</summary>
        public readonly float Shadows;
        public readonly int ShadowPoints;
        /// <summary>How much later things get simpler with distance.</summary>
        public readonly float Detail;

        private PictureLevel(float highest, float lowest, int smoothing, float shadows, int shadowPoints, float detail)
        {
            Highest = highest;
            Lowest = lowest;
            Smoothing = smoothing;
            Shadows = shadows;
            ShadowPoints = shadowPoints;
            Detail = detail;
        }

        /// <summary>In the order of the choices on the settings page.</summary>
        public static readonly PictureLevel[] All =
        {
            new PictureLevel(0.75f, 0.55f, 2, 35f, 1024, 1f),
            new PictureLevel(0.85f, 0.65f, 2, 45f, 2048, 1f),
            new PictureLevel(1.00f, 0.75f, 4, 60f, 2048, 1.4f),
        };

        /// <param name="detail">The bias of the project, without any level.</param>
        /// <param name="eased">How far it eases off for a cooler phone, 0 to <see cref="Easing.Most"/>.</param>
        public void Use(UniversalRenderPipelineAsset pipeline, float detail, int eased = 0)
        {
            pipeline.msaaSampleCount = Smoothing;
            pipeline.shadowDistance = eased < 2 ? Shadows : Shadows * 0.7f;
            pipeline.mainLightShadowmapResolution = ShadowPoints;
            QualitySettings.lodBias = detail * Detail * (eased < 2 ? 1f : 0.8f);
        }

        /// <summary>The upper end of the resolution when it eases off. The third step does no more than the second: fewer pictures a second would be the next thing, and that is for the owner to decide.</summary>
        public float HighestAt(int eased) => eased == 0 ? Highest : eased == 1 ? Mathf.Max(Lowest, Highest - 0.1f) : Lowest;
    }
}
