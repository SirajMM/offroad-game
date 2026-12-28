using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The workshop panel: suspension, tyre pressure and load, changed while driving and remembered.</summary>
    public class TruckSetup : MonoBehaviour
    {
        public TruckController truck;
        [Tooltip("The logs on the bed, taken off one by one as the load goes down.")]
        public GameObject[] logs;
        public float logMass = 415f;

        public bool Open { get; private set; }
        /// <summary>Set while a job's cargo is on the bed; the practice logs are then left alone.</summary>
        public Cargo Carrying;
        private const string Key = "Offroad.Setup.";
        private int _preset, _logs;

        private void Start()
        {
            Use(SuspensionPreset.All[0]);
            SetLogs(logs.Length);
            if (!SavedProgress.On) return; // checks always start from the standard setup
            SuspensionConfig s = truck.suspension;
            _preset = PlayerPrefs.GetInt(Key + "Preset", 0);
            s.Travel = PlayerPrefs.GetFloat(Key + "Travel", s.Travel);
            s.Frequency = PlayerPrefs.GetFloat(Key + "Frequency", s.Frequency);
            s.BumpDamping = PlayerPrefs.GetFloat(Key + "Bump", s.BumpDamping);
            s.ReboundDamping = PlayerPrefs.GetFloat(Key + "Rebound", s.ReboundDamping);
            s.AntiRoll = PlayerPrefs.GetFloat(Key + "AntiRoll", s.AntiRoll);
            truck.tyre.Pressure = PlayerPrefs.GetFloat(Key + "Pressure", truck.tyre.Pressure);
            SetLogs(PlayerPrefs.GetInt(Key + "Logs", logs.Length));
        }

        public void Use(SuspensionPreset preset)
        {
            _preset = System.Array.IndexOf(SuspensionPreset.All, preset);
            truck.suspension = preset.Suspension.Copy();
            truck.tyre.Pressure = preset.Pressure;
        }

        public void SetLogs(int count)
        {
            if (Carrying != null) return;
            _logs = Mathf.Clamp(count, 0, logs.Length);
            for (int i = 0; i < logs.Length; i++) logs[i].SetActive(i < _logs);
            truck.SetLoad(_logs * logMass);
        }

        public void Toggle()
        {
            Open = !Open;
            if (!Open) Save();
        }

        /// <summary>Closes the panel without keeping the changes for next time.</summary>
        public void Close() => Open = false;

        private void Save()
        {
            SuspensionConfig s = truck.suspension;
            PlayerPrefs.SetInt(Key + "Preset", _preset);
            PlayerPrefs.SetFloat(Key + "Travel", s.Travel);
            PlayerPrefs.SetFloat(Key + "Frequency", s.Frequency);
            PlayerPrefs.SetFloat(Key + "Bump", s.BumpDamping);
            PlayerPrefs.SetFloat(Key + "Rebound", s.ReboundDamping);
            PlayerPrefs.SetFloat(Key + "AntiRoll", s.AntiRoll);
            PlayerPrefs.SetFloat(Key + "Pressure", truck.tyre.Pressure);
            PlayerPrefs.SetInt(Key + "Logs", _logs);
            PlayerPrefs.Save();
        }

        // Drawn on a 720 high page that is scaled to the screen.
        private static float Scale => Screen.height / (Pad.OnPhone ? 520f : 720f);
        private static float Extra => Pad.OnPhone ? 14f : 0f; // taller buttons for fingers
        private static Rect Panel => Pad.OnPhone ? new Rect(Pad.Left / Scale + 12f, 26f, 420f, 484f) : new Rect(16f, 206f, 420f, 446f);

        /// <summary>Pixels at the left that the open panel hides on a phone.</summary>
        public static float Covered { get; private set; }

        public bool Owns(Vector2 gui) => Open && Panel.Contains(gui / Scale);

        private void OnGUI()
        {
            Covered = Open && Pad.OnPhone ? Panel.xMax * Scale : 0f;
            if (!Open || truck == null) return;
            Matrix4x4 page = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Scale);
            GuiStyles.Prepare();
            GUI.Box(Panel, GUIContent.none, GuiStyles.Panel);
            float x = Panel.x + 14f, y = Panel.y + 10f, w = Panel.width - 28f;
            GUI.Label(new Rect(x, y, w, 28f), "Truck setup", GuiStyles.Title);
            if (Pad.Button(new Rect(Panel.xMax - 84f - Extra, y, 70f + Extra, 28f + Extra * 0.5f), "Close", GuiStyles.Button)) Toggle();
            y += 36f;
            for (int i = 0; i < SuspensionPreset.All.Length; i++)
            {
                var spot = new Rect(x + i % 3 * (w / 3f), y + i / 3 * (34f + Extra), w / 3f - 6f, 30f + Extra);
                if (Pad.Button(spot, SuspensionPreset.All[i].Name, i == _preset ? GuiStyles.Chosen : GuiStyles.Button)) Use(SuspensionPreset.All[i]);
            }
            y += 74f + Extra * 2f;

            SuspensionConfig s = truck.suspension;
            s.Frequency = Slider(ref y, x, w, "Springs", s.Frequency, 1.0f, 2.4f, $"{s.Frequency:0.00} Hz");
            s.Travel = Slider(ref y, x, w, "Wheel travel", s.Travel, 0.30f, 0.60f, $"{s.Travel * 100f:0} cm");
            s.BumpDamping = Slider(ref y, x, w, "Damping, up", s.BumpDamping, 0.10f, 0.80f, $"{s.BumpDamping * 100f:0} %");
            s.ReboundDamping = Slider(ref y, x, w, "Damping, down", s.ReboundDamping, 0.10f, 0.90f, $"{s.ReboundDamping * 100f:0} %");
            s.AntiRoll = Slider(ref y, x, w, "Anti-roll bar", s.AntiRoll, 0f, 1f, $"{s.AntiRoll * 100f:0} %");
            truck.tyre.Pressure = Slider(ref y, x, w, "Tyre pressure", truck.tyre.Pressure, TyreConfig.LowestPressure, TyreConfig.RoadPressure, $"{truck.tyre.Pressure:0.0} bar");
            if (Carrying != null)
            {
                GUI.Label(new Rect(x, y, w, 26f), $"Cargo             {Carrying.Name}, {Carrying.Mass / 1000f:0.0} t", GuiStyles.Text);
                y += 38f;
            }
            int count = Carrying != null ? _logs : Mathf.RoundToInt(Slider(ref y, x, w, "Logs on board", _logs, 0f, logs.Length, $"{_logs * logMass / 1000f:0.0} t"));
            if (count != _logs) SetLogs(count);

            // Each wheel's travel in use, front to back.
            y += 4f;
            GUI.Label(new Rect(x, y, 130f, 24f), "Springs in use", GuiStyles.Text);
            for (int i = 0; i < truck.Wheels.Count; i++)
            {
                var bar = new Rect(x + 140f + i * 40f + i / 2 * 8f, y - 2f, 30f, 44f);
                float used = Mathf.Clamp01(truck.Compression(i));
                GuiStyles.Fill(bar, new Color(1f, 1f, 1f, 0.15f));
                GuiStyles.Fill(new Rect(bar.x, bar.yMax - bar.height * used, bar.width, bar.height * used), used > 0.8f ? new Color(0.95f, 0.35f, 0.2f) : new Color(0.45f, 0.8f, 0.4f));
            }
            GUI.matrix = page;
        }

        private static float Slider(ref float y, float x, float w, string name, float value, float min, float max, string shown)
        {
            GUI.Label(new Rect(x, y, 130f, 26f), name, GuiStyles.Text);
            float result = GUI.HorizontalSlider(new Rect(x + 130f, y + 4f, w - 200f, 22f), value, min, max, GuiStyles.Track, GuiStyles.Thumb);
            GUI.Label(new Rect(x + w - 62f, y, 62f, 26f), shown, GuiStyles.Text);
            y += 38f;
            return result;
        }
    }

    /// <summary>Shared look of the panels.</summary>
    public static class GuiStyles
    {
        public static GUIStyle Panel, Title, Text, Small, Line, Button, Big, Chosen, BigChosen, Wide, WideWrap, Track, Thumb;
        private static Texture2D _white;

        public static void Prepare()
        {
            if (Panel != null && Panel.normal.background != null) return;
            _white = Plain(Color.white);
            Panel = new GUIStyle { normal = { background = Plain(new Color(0.07f, 0.08f, 0.09f, 0.90f)) } };
            Text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false, normal = { textColor = new Color(0.92f, 0.92f, 0.90f) } };
            Small = new GUIStyle(Text) { fontSize = 14, wordWrap = true, normal = { textColor = new Color(0.75f, 0.76f, 0.75f) } };
            Line = new GUIStyle(Small) { wordWrap = false };
            Title = new GUIStyle(Text) { fontSize = 20, fontStyle = FontStyle.Bold };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
            Big = new GUIStyle(Button) { fontSize = 20, fontStyle = FontStyle.Bold };
            Chosen = new GUIStyle(Button) { fontStyle = FontStyle.Bold, normal = { background = Plain(new Color(0.85f, 0.45f, 0.10f)), textColor = Color.white } };
            Chosen.hover = Chosen.active = Chosen.normal;
            BigChosen = new GUIStyle(Chosen) { fontSize = 20 };
            Wide = new GUIStyle(Line) { fontSize = 18 };
            WideWrap = new GUIStyle(Wide) { wordWrap = true };
            Track = new GUIStyle { fixedHeight = 8f, margin = new RectOffset(0, 0, 7, 7), normal = { background = Plain(new Color(1f, 1f, 1f, 0.25f)) } };
            Thumb = new GUIStyle { fixedWidth = 18f, fixedHeight = 22f, contentOffset = Vector2.zero, overflow = new RectOffset(0, 0, 7, -7), normal = { background = Plain(new Color(0.95f, 0.55f, 0.15f)) } };
        }

        public static void Fill(Rect at, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(at, _white);
            GUI.color = before;
        }

        private static Texture2D Plain(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
