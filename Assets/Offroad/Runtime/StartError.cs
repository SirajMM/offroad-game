using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// The page a player sees when the game cannot start. Everything else in the scene is switched off, so nothing runs
    /// half finished behind it. The full reason is in the log, and on the page in a development build.
    /// </summary>
    public class StartError : MonoBehaviour
    {
        private string _reason;

        public static bool Shown { get; private set; }

        public static void Show(string reason, Scene scene)
        {
            Debug.LogError("The game could not start. " + reason);
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.parent == null && t.gameObject.scene == scene) t.gameObject.SetActive(false);
            var page = new GameObject("Start error");
            page.AddComponent<StartError>()._reason = reason;
            var view = page.AddComponent<Camera>(); // a phone shows leftovers of the last picture without one
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.07f, 0.08f, 0.09f);
            view.cullingMask = 0;
            Shown = true;
        }

        private void OnDestroy() => Shown = false;

        private void OnGUI()
        {
            GuiStyles.Prepare();
            float scale = Screen.height / 720f, x = Screen.width / scale * 0.5f - 320f;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            GUI.Label(new Rect(x, 210f, 640f, 34f), "The game could not start", GuiStyles.Title);
            GUI.Label(new Rect(x, 252f, 640f, 60f), "Part of it is missing or damaged. Your progress is safe. Installing the game again may help.", GuiStyles.WideWrap);
            if (Debug.isDebugBuild) GUI.Label(new Rect(x, 320f, 640f, 170f), _reason, GuiStyles.Small);
            if (Pad.Button(new Rect(x, 510f, 200f, 66f), "Close", GuiStyles.Big)) Application.Quit();
        }
    }
}
