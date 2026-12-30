using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// Draws the whole place once from above, behind a plain screen, before the player sees it. A phone prepares
    /// each material and shape the first time it is drawn, and that would otherwise stop the picture while driving.
    /// </summary>
    public class WarmUp : MonoBehaviour
    {
        public static bool Done { get; private set; } = true;

        /// <param name="anywhere">On a computer too, for a test.</param>
        public static void Begin(Camera view, Core.Land land, bool anywhere = false)
        {
            if (!Application.isMobilePlatform && !anywhere) return;
            Done = false;
            var warm = view.gameObject.AddComponent<WarmUp>();
            warm.StartCoroutine(warm.Run(view, land));
        }

        private IEnumerator Run(Camera view, Core.Land land)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var follow = view.GetComponent<TruckCamera>();
            follow.enabled = false;
            yield return null; // everything has started
            float far = view.farClipPlane, shadows = pipeline.shadowDistance, detail = QualitySettings.lodBias;
            ParticleSystem[] effects = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
            foreach (ParticleSystem effect in effects) effect.Emit(1);
            view.orthographic = true;
            view.orthographicSize = Mathf.Max(land.MaxX - land.MinX, land.MaxZ - land.MinZ) * 0.5f;
            view.farClipPlane = 1500f;
            pipeline.shadowDistance = 1500f;
            view.transform.SetPositionAndRotation(new Vector3((land.MinX + land.MaxX) * 0.5f, 700f, (land.MinZ + land.MaxZ) * 0.5f), Quaternion.Euler(90f, 0f, 0f));
            yield return null;
            QualitySettings.lodBias = 1000f; // the detailed trees too
            yield return null;
            yield return null;
            QualitySettings.lodBias = detail;
            pipeline.shadowDistance = shadows;
            view.farClipPlane = far;
            view.orthographic = false;
            follow.enabled = true;
            // Time stands still in the menu: what was sent out would hang there as a white ball under the truck.
            foreach (ParticleSystem effect in effects)
                if (effect != null) effect.Clear();
            yield return null;
            Done = true;
            Destroy(this);
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            GuiStyles.Prepare();
            GuiStyles.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.07f, 0.08f, 0.09f));
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            GUI.Label(new Rect(Screen.width / scale * 0.5f - 50f, 340f, 200f, 40f), "Loading...", GuiStyles.Title);
        }
    }
}
