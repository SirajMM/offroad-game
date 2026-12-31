#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The same scripted drive on every <see cref="PictureLevel"/>, and once with the picture changed again and again while it drives, compared bit by bit (A3); and a picture of
    /// each. On the machine of the kept trace the sum of all steps is that of the part "vehicle".
    /// </summary>
    internal static class QualityCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (float scale, int smoothing, float shadows, int points, float detail) = (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, QualitySettings.lodBias);
            PictureLevel usual = PictureLevel.All[1];
            check.Report("the usual picture is the one phones always had", usual.Highest == 0.85f && usual.Lowest == 0.65f && usual.Smoothing == 2 && usual.Shadows == 45f && usual.ShadowPoints == 2048 && usual.Detail == 1f && Options.Get(Option.PictureLevel) == 1, "");
            bool order = true;
            for (int i = 1; i < PictureLevel.All.Length; i++)
            {
                PictureLevel less = PictureLevel.All[i - 1], more = PictureLevel.All[i];
                order &= more.Highest > less.Highest && more.Lowest > less.Lowest && more.Smoothing >= less.Smoothing && more.Shadows > less.Shadows && more.ShadowPoints >= less.ShadowPoints && more.Detail >= less.Detail;
            }
            check.Report("each level does more than the one before", order && PictureLevel.All.Length == Options.Choices(Option.PictureLevel), "");

            string first = null, last = "";
            bool same = true, hundred = true;
            int changes = 0;
            Time.timeScale = 5f;
            for (int n = 0; n <= PictureLevel.All.Length; n++)
            {
                bool changing = n == PictureLevel.All.Length;
                TraceDriver driver = null;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    driver = Object.FindFirstObjectByType<TruckController>().gameObject.AddComponent<TraceDriver>();
                }
                PhoneQuality.On = false;
                PictureLevel level = PictureLevel.All[changing ? 1 : n];
                level.Use(pipeline, detail);
                pipeline.renderScale = level.Lowest;
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                var picture = changing ? new FixedPicture() : null;
                for (int frame = 0; !driver.Done; frame++)
                {
                    // As when a phone gets warm in the middle of a drive, only far more often, and every way there is.
                    if (changing && frame % 7 == 0) picture.Use(LevelsCheck.Ways[changes++ % LevelsCheck.Ways.Length]);
                    hundred &= Mathf.Approximately(Time.fixedDeltaTime, 0.01f);
                    yield return null;
                }
                picture?.Back();
                pipeline.renderScale = level.Highest;
                yield return null;
                if (!changing) Look(folder, "quality-" + n);
                string trace = driver.Text.ToString();
                first ??= trace;
                same &= trace == first;
                last = driver.Last;
            }
            check.Report("the same drive to the bit on every level, and with the picture changing all the way", same && changes > 40, $"{last}, {changes} changes");
            check.Report("100 steps a second on all of them", hundred, "");
            (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, QualitySettings.lodBias) = (scale, smoothing, shadows, points, detail);
        }

        internal static void Look(string folder, string name)
        {
            Camera view = Camera.main;
            if (view == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            // URP takes the samples at edges from the picture it draws into, not from the settings.
            var target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = pipeline.msaaSampleCount };
            var copy = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
        }
    }
}
#endif
