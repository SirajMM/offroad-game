#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Easing off before a phone gets hot, on trial, with a phone that is none: off it asks nothing and changes nothing; on it follows the heat; and the scripted drive is the same to the bit while it
    /// goes down and is taken back all the way. When it eases off is tested without Unity.
    /// </summary>
    internal static class EasingCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            string keys = Options.Keys;
            Options.Keys = "EasingTest.";
            Options.Forget();
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (float scale, int smoothing, float shadows, int points, float detail) = (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, QualitySettings.lodBias);
            while (!WarmUp.Done) yield return null;
            float hot = 1.2f;
            int asked = 0;
            PhoneQuality.On = true;
            PhoneQuality quality = PhoneQuality.Make(new HeatWatch(_ => { asked++; return hot; }, () => -1, 0.05));
            PictureLevel usual = PictureLevel.All[1];
            string Picture() => $"scale {pipeline.renderScale:0.00}, shadows {pipeline.shadowDistance:0.0} m, detail {QualitySettings.lodBias / detail:0.00}, {pipeline.msaaSampleCount} samples";
            yield return new WaitForSecondsRealtime(1f);
            check.Report("off until somebody asks, and then the phone is not asked either", !Options.Is(Option.EaseOff) && asked == 0 && quality.Eased == 0 && pipeline.shadowDistance == usual.Shadows, $"asked {asked} times, {Picture()}");
            Options.Set(Option.EaseOff, 1);
            string all = "";
            bool right = true;
            float[] ends = { usual.Highest, usual.Highest - 0.1f, usual.Lowest, usual.Lowest };
            float[] heat = { 0.6f, 0.9f, 0.97f, 1.1f };
            for (int i = 0; i < heat.Length; i++)
            {
                hot = heat[i];
                yield return new WaitForSecondsRealtime(0.5f);
                right &= quality.Eased == i && pipeline.renderScale <= ends[i] + 0.001f && pipeline.renderScale >= usual.Lowest - 0.001f && pipeline.msaaSampleCount == usual.Smoothing
                    && Mathf.Approximately(pipeline.shadowDistance, usual.Shadows * (i < 2 ? 1f : 0.7f)) && Mathf.Approximately(QualitySettings.lodBias, detail * (i < 2 ? 1f : 0.8f));
                all += $"{hot:0.00}: step {quality.Eased}, {Picture()}; ";
            }
            check.Report("the hotter, the less work for the picture, and never below the level", right && asked > 0, all);
            Options.Set(Option.EaseOff, 0);
            check.Report("switched off, the picture is as before", quality.Eased == 0 && pipeline.shadowDistance == usual.Shadows && Mathf.Approximately(QualitySettings.lodBias, detail) && Mathf.Approximately(pipeline.renderScale, usual.Highest), Picture());

            string first = null, last = "";
            bool same = true, hundred = true;
            int downs = 0;
            Time.timeScale = 5f;
            for (int n = 0; n < 2; n++)
            {
                TraceDriver driver = null;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    driver = Object.FindFirstObjectByType<TruckController>().gameObject.AddComponent<TraceDriver>();
                }
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                float next = 0f;
                int before = 0;
                while (!driver.Done)
                {
                    // Every half a second, on and hotter or off again.
                    if (n == 1 && Time.realtimeSinceStartup > next)
                    {
                        next = Time.realtimeSinceStartup + 0.5f;
                        hot = heat[1 + downs % 3];
                        Options.Set(Option.EaseOff, 1 - Options.Get(Option.EaseOff));
                    }
                    if (quality.Eased > before) downs++;
                    before = quality.Eased;
                    hundred &= Mathf.Approximately(Time.fixedDeltaTime, 0.01f);
                    yield return null;
                }
                Options.Set(Option.EaseOff, 0);
                string trace = driver.Text.ToString();
                first ??= trace;
                same &= trace == first;
                last = driver.Last;
            }
            Time.timeScale = 1f;
            check.Report("the same drive to the bit while it eases off and is taken back", same && downs >= 3, $"{last}, eased off {downs} times");
            check.Report("100 steps a second all the way", hundred, "");
            Object.Destroy(quality.gameObject);
            (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, QualitySettings.lodBias) = (scale, smoothing, shadows, points, detail);
            Options.Forget();
            Options.Keys = keys;
        }
    }
}
#endif
