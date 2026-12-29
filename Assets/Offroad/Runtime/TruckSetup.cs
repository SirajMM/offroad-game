using System;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What a player can turn on the truck, apart from the load.</summary>
    public enum SetupValue { Pressure, Springs, Travel, DampingUp, DampingDown, AntiRoll }

    /// <summary>The workshop: suspension, tyre pressure and practice load, and the panel of the prototype to change them while driving.</summary>
    public class TruckSetup : MonoBehaviour
    {
        public TruckController truck;
        [Tooltip("The logs on the bed, taken off one by one as the load goes down.")]
        public GameObject[] logs;
        public float logMass;

        public bool Open { get; private set; }
        /// <summary>Set while a job's cargo is on the bed; the practice logs are then left alone.</summary>
        public Cargo Carrying;
        /// <summary>The player closed the panel.</summary>
        public event Action Closed;
        private int _preset, _logs;
        public int Preset => _preset;
        /// <summary>Practice logs on the bed.</summary>
        public int Logs => _logs;

        private void Start()
        {
            Use(SuspensionPreset.All[0]);
            SetLogs(logs.Length);
        }

        public void Use(SuspensionPreset preset)
        {
            Use(Array.IndexOf(SuspensionPreset.All, preset), preset.Suspension.Copy(), preset.Pressure);
        }

        /// <summary>Settings of the player's own, begun from a ready-made one.</summary>
        public void Use(int preset, SuspensionConfig suspension, float pressure)
        {
            _preset = preset;
            truck.suspension = suspension;
            truck.tyre.Pressure = pressure;
        }

        // What a setting is now and how far it goes, in the units of the simulation. The limits are those of Core.
        public float Get(SetupValue value)
        {
            SuspensionConfig s = truck.suspension;
            switch (value)
            {
                case SetupValue.Pressure: return truck.tyre.Pressure;
                case SetupValue.Springs: return s.Frequency;
                case SetupValue.Travel: return s.Travel;
                case SetupValue.DampingUp: return s.BumpDamping;
                case SetupValue.DampingDown: return s.ReboundDamping;
                default: return s.AntiRoll;
            }
        }

        public static (float Least, float Most) Limits(SetupValue value)
        {
            switch (value)
            {
                case SetupValue.Pressure: return (TyreConfig.LowestPressure, TyreConfig.RoadPressure);
                case SetupValue.Springs: return (SetupLimits.LeastFrequency, SetupLimits.MostFrequency);
                case SetupValue.Travel: return (SetupLimits.LeastTravel, SetupLimits.MostTravel);
                case SetupValue.DampingUp: return (SetupLimits.LeastDamping, SetupLimits.MostBump);
                case SetupValue.DampingDown: return (SetupLimits.LeastDamping, SetupLimits.MostRebound);
                default: return (0f, SetupLimits.MostAntiRoll);
            }
        }

        /// <summary>Turns one setting. Too much stops at the limit; what is no number changes nothing.</summary>
        public void Turn(SetupValue value, float to)
        {
            if (float.IsNaN(to)) return;
            (float least, float most) = Limits(value);
            to = Mathf.Clamp(to, least, most);
            SuspensionConfig s = truck.suspension;
            switch (value)
            {
                case SetupValue.Pressure: truck.tyre.Pressure = to; break;
                case SetupValue.Springs: s.Frequency = to; break;
                case SetupValue.Travel: s.Travel = to; break;
                case SetupValue.DampingUp: s.BumpDamping = to; break;
                case SetupValue.DampingDown: s.ReboundDamping = to; break;
                default: s.AntiRoll = to; break;
            }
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
            if (!Open) Closed?.Invoke();
        }

        /// <summary>Closes the panel without telling anyone.</summary>
        public void Close() => Open = false;

        // Drawn on a 720 high page that is scaled to the screen.
        private static float Scale => Screen.height / (Pad.OnPhone ? 520f : 720f);
        private static float Extra => Pad.OnPhone ? 14f : 0f; // taller buttons for fingers
        private static Rect Panel => Pad.OnPhone ? new Rect(Pad.Left / Scale + 12f, 26f, 420f, 484f) : new Rect(16f, 206f, 420f, 446f);

        public bool Owns(Vector2 gui) => Open && Panel.Contains(gui / Scale);

        private void OnGUI()
        {
            Pad.Covered = Open && Pad.OnPhone ? Panel.xMax * Scale : 0f;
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
            Slider(ref y, x, w, "Springs", SetupValue.Springs, $"{s.Frequency:0.00} Hz");
            Slider(ref y, x, w, "Wheel travel", SetupValue.Travel, $"{s.Travel * 100f:0} cm");
            Slider(ref y, x, w, "Damping, up", SetupValue.DampingUp, $"{s.BumpDamping * 100f:0} %");
            Slider(ref y, x, w, "Damping, down", SetupValue.DampingDown, $"{s.ReboundDamping * 100f:0} %");
            Slider(ref y, x, w, "Anti-roll bar", SetupValue.AntiRoll, $"{s.AntiRoll * 100f:0} %");
            Slider(ref y, x, w, "Tyre pressure", SetupValue.Pressure, $"{truck.tyre.Pressure:0.0} bar");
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
            for (int i = 0; i < truck.WheelCount; i++)
            {
                var bar = new Rect(x + 140f + i * 40f + i / 2 * 8f, y - 2f, 30f, 44f);
                float used = Mathf.Clamp01(truck.WheelState(i).Compression);
                GuiStyles.Fill(bar, new Color(1f, 1f, 1f, 0.15f));
                GuiStyles.Fill(new Rect(bar.x, bar.yMax - bar.height * used, bar.width, bar.height * used), used > 0.8f ? new Color(0.95f, 0.35f, 0.2f) : new Color(0.45f, 0.8f, 0.4f));
            }
            GUI.matrix = page;
        }

        private void Slider(ref float y, float x, float w, string name, SetupValue value, string shown)
        {
            float now = Get(value);
            (float least, float most) = Limits(value);
            float to = Slider(ref y, x, w, name, now, least, most, shown);
            if (to != now) Turn(value, to); // only what was moved: a value from an old save stays as it is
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
}
