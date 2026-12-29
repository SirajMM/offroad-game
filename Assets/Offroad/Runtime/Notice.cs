using UnityEngine;

namespace Offroad
{
    /// <summary>A line at the top of the screen for things the player should know. Goes away by itself.</summary>
    public class Notice : MonoBehaviour
    {
        private const float Seconds = 10f;
        private static Notice _current;
        private string _text;
        private float _until;

        /// <summary>The new interface draws the text in its own look.</summary>
        public static bool ShownElsewhere;
        /// <summary>What there is to read now, or null.</summary>
        public static string Now => _current != null && WarmUp.Done ? _current._text : null;

        public static void Show(string text)
        {
            var notice = FindFirstObjectByType<Notice>();
            if (notice == null) notice = new GameObject("Notice").AddComponent<Notice>();
            notice._text = text;
            notice._until = 0f;
            _current = notice;
        }

        public string Text => _text;

        private void Update()
        {
            if (!WarmUp.Done) return;
            if (_until <= 0f) _until = Time.unscaledTime + Seconds;
            else if (Time.unscaledTime > _until) Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (!WarmUp.Done || ShownElsewhere) return;
            GuiStyles.Prepare();
            float scale = Screen.height / 720f;
            Matrix4x4 page = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            var box = new Rect(Screen.width / scale * 0.5f - 270f, 150f, 540f, 62f);
            GuiStyles.Fill(box, new Color(0.07f, 0.08f, 0.09f, 0.92f));
            GuiStyles.Fill(new Rect(box.x, box.y, 8f, box.height), new Color(0.95f, 0.55f, 0.15f));
            GUI.Label(new Rect(box.x + 20f, box.y + 6f, box.width - 30f, box.height - 10f), _text, GuiStyles.WideWrap);
            GUI.matrix = page;
        }
    }
}
