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
    /// <summary>The same scripted drive on every <see cref="PictureLevel"/>, compared bit by bit (A3), and a picture of each.</summary>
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
            bool same = true;
            Time.timeScale = 5f;
            for (int n = 0; n < PictureLevel.All.Length; n++)
            {
                TraceDriver driver = null;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    driver = Object.FindFirstObjectByType<TruckController>().gameObject.AddComponent<TraceDriver>();
                }
                PhoneQuality.On = false;
                PictureLevel.All[n].Use(pipeline, detail);
                pipeline.renderScale = PictureLevel.All[n].Lowest;
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                while (!driver.Done) yield return null;
                pipeline.renderScale = PictureLevel.All[n].Highest;
                yield return null;
                Look(folder, "quality-" + n);
                string trace = driver.Text.ToString();
                first ??= trace;
                same &= trace == first;
                last = driver.Last;
            }
            check.Report("the same drive to the bit on every level", same, last);
            (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, QualitySettings.lodBias) = (scale, smoothing, shadows, points, detail);
        }

        private static void Look(string folder, string name)
        {
            Camera view = Camera.main;
            if (view == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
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
