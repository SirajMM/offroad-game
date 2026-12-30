#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// What phones do while the place is loaded, twice: at the start and for a new game. Nothing of drawing everything once may be left, and
    /// the resolution must still follow slow pictures. On a computer the parts that only phones have are made for this test.
    /// </summary>
    internal static class NewGameCheck
    {
        private const float SlowFrame = 45f, Longest = 25f; // milliseconds; seconds

        public static IEnumerator Run(DriveCheck check)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (float scale, int smoothing, float shadows, int points) = (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution);
            bool phone = Application.isMobilePlatform;
            while (!WarmUp.Done) yield return null;
            PhoneQuality made = phone ? null : PhoneQuality.Make();
            yield return null; // it sets the picture level when it starts
            float detail = QualitySettings.lodBias;
            for (int n = 0; n < 2; n++)
            {
                string when = n == 0 ? "after loading" : "after loading again";
                float before = PhoneQuality.Scale;
                Time.timeScale = 0f; // as behind the loading page and in the menu
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                Object.FindFirstObjectByType<TruckInput>().enabled = false;
                if (!phone) WarmUp.Begin(Camera.main, Object.FindFirstObjectByType<RouteMap>().land, true);
                int most = 0;
                while (!WarmUp.Done) { most = Mathf.Max(most, Flying()); yield return null; }
                check.Report($"{when} nothing hangs in the air", most > 0 && Flying() == 0, $"{most} while everything was drawn once, {Flying()} afterwards");
                int parts = Object.FindObjectsByType<PhoneQuality>(FindObjectsSortMode.None).Length;
                check.Report($"{when} one part looks after the resolution", parts == 1, $"{parts}");
                check.Report($"{when} the resolution is what it was", PhoneQuality.Scale == before, $"{before:0.00}, {PhoneQuality.Scale:0.00}");
                check.Report($"{when} detailed trees are seen as far as before", QualitySettings.lodBias == detail, $"{detail:0.00}, {QualitySettings.lodBias:0.00}");
                Time.timeScale = 1f;
                float start = Time.realtimeSinceStartup;
                while (PhoneQuality.Scale >= before && Time.realtimeSinceStartup - start < Longest)
                {
                    var clock = Stopwatch.StartNew();
                    while (clock.Elapsed.TotalMilliseconds < SlowFrame) { }
                    yield return null;
                }
                check.Report($"{when} slow pictures lower the resolution", PhoneQuality.Scale < before && Mathf.Approximately(pipeline.renderScale, PhoneQuality.Scale),
                    $"{before:0.00} to {PhoneQuality.Scale:0.00} in {Time.realtimeSinceStartup - start:0.0} s");
            }
            if (made == null) yield break;
            Object.Destroy(made.gameObject);
            (pipeline.renderScale, pipeline.msaaSampleCount, pipeline.shadowDistance, pipeline.mainLightShadowmapResolution) = (scale, smoothing, shadows, points);
        }

        private static int Flying()
        {
            int all = 0;
            foreach (ParticleSystem effect in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) all += effect.particleCount;
            return all;
        }
    }
}
#endif
