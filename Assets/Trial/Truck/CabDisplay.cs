using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// What lights up in the cab: the screen on the dash, the gear between the dials and the row of warning lamps. Every sign on it is a value
    /// the simulation has: gear, speed, engine speed, driven axles, locks, parking brake, winch. It reads them and never sets any. All of it is
    /// one small mesh, drawn anew only when something on it changes.
    /// </summary>
    public class CabDisplay : MonoBehaviour
    {
        [Tooltip("Middle of the screen and of the panel with the dials, in the frame of the truck. They look along their z; the driver sees x to the left.")]
        public Vector3 screen, panel;
        public Quaternion screenTurn, panelTurn;
        [Tooltip("Half the width and height of the screen, m.")] public Vector2 half;
        [Tooltip("A white place in the picture of the material.")] public Vector2 clear;

        private const int Cells = 22;
        private static readonly Color Ink = new Color(0.80f, 0.86f, 0.74f), Dim = new Color(0.085f, 0.095f, 0.085f), Back = new Color(0.010f, 0.016f, 0.014f);
        private static readonly Color Green = new Color(0.16f, 0.72f, 0.22f), Amber = new Color(0.95f, 0.42f, 0.03f), Red = new Color(0.90f, 0.05f, 0.03f);

        private readonly List<Vector3> _at = new List<Vector3>(2048), _way = new List<Vector3>(2048);
        private readonly List<Color> _colour = new List<Color>(2048);
        private readonly List<Vector2> _metres = new List<Vector2>(2048), _atlas = new List<Vector2>(2048);
        private readonly List<Vector4> _stuff = new List<Vector4>(2048), _shade = new List<Vector4>(2048);
        private readonly List<int> _corners = new List<int>(3072);
        private readonly char[] _sign = new char[8];
        private Mesh _mesh;
        private float _burnt, _look;
        private int _fuel; // litres an hour
        private Vector3 _origin, _right, _up, _out;
        private int _shown = -1, _shownPull = -1;

        /// <summary>How often the mesh was drawn anew; read by the test.</summary>
        public int Drawn { get; private set; }

        // What stands on it now; read by the test.
        public string Gear { get; private set; } = "";
        public int Speed { get; private set; }
        public bool Locked { get; private set; }
        public bool AllDriven { get; private set; }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        /// <summary>Takes the readings as they are now.</summary>
        public void Read(TruckController truck, Winch winch)
        {
            Powertrain train = truck.Powertrain;
            if (train == null) return;
            int speed = Mathf.Min(199, Mathf.RoundToInt(Mathf.Abs(truck.Speed) * 3.6f)), turns = Mathf.Clamp(Mathf.RoundToInt(train.Rpm / truck.powertrain.MaxRpm * Cells), 0, Cells);
            bool all = truck.Input.AllWheelDrive, locked = truck.Input.DiffLock, parked = truck.Input.Handbrake, low = train.Mode == GearMode.Low, hooked = winch != null && winch.Hooked;
            // Gear as the simulation calls it: N, R, RL, L, H or the number.
            int gear = train.Mode == GearMode.Neutral ? 'N' : train.Reversing ? 'R' : low ? 'L' : train.Mode == GearMode.High ? 'H' : '1' + train.Gear;
            int now = speed | turns << 8 | (all ? 1 : 0) << 13 | (locked ? 1 : 0) << 14 | (parked ? 1 : 0) << 15 | (low ? 1 : 0) << 16 | (hooked ? 1 : 0) << 17 | gear << 18;
            // Four times a second: what an engine burns jumps with every step of the simulation.
            _burnt += (truck.State.FuelRate - _burnt) * (1f - Mathf.Exp(-3f * Time.deltaTime));
            if (Time.time >= _look) { _look = Time.time + 0.25f; _fuel = Mathf.Clamp(Mathf.RoundToInt(_burnt), 0, 999); }
            int pull = hooked ? Mathf.RoundToInt(winch.Tension * 0.001f) | Mathf.RoundToInt(winch.Length) << 12 : _fuel;
            if (now == _shown && pull == _shownPull) return;
            _shown = now;
            _shownPull = pull;
            Speed = speed;
            Locked = locked;
            AllDriven = all;
            Gear = train.GearLabel;
            Draw((char)gear, low && train.Reversing, speed, turns, all, locked, parked, low, hooked, pull & 4095, pull >> 12);
        }

        private void Draw(char gear, bool lowReverse, int speed, int turns, bool all, bool locked, bool parked, bool low, bool hooked, int pull, int length)
        {
            Drawn++;
            _at.Clear(); _way.Clear(); _colour.Clear(); _metres.Clear(); _atlas.Clear(); _stuff.Clear(); _shade.Clear(); _corners.Clear();

            On(screen, screenTurn);
            Box(0f, 0f, half.x, half.y, 0f, Back, 1f);
            // Top line: what is switched on.
            float y = half.y - 0.0095f;
            Word("6X", -0.0700f, y, 0.0042f, Ink); Sign(all ? '6' : '4', -0.0587f, y, 0.0042f, all ? Green : Ink);
            Word("LOW", -0.0350f, y, 0.0042f, low ? Amber : Dim);
            Word("LOCK", -0.0040f, y, 0.0042f, locked ? Amber : Dim);
            Word("PARK", 0.0290f, y, 0.0042f, parked ? Red : Dim);
            Word("WINCH", 0.0650f, y, 0.0042f, hooked ? Amber : Dim);
            Box(0f, y - 0.0085f, half.x * 0.94f, 0.0003f, 0.0002f, Dim, 1f);
            // Gear on the left, speed beside it.
            if (lowReverse) { Sign('R', -0.0640f, 0.0045f, 0.0140f, Ink); Sign('L', -0.0430f, 0.0045f, 0.0140f, Ink); }
            else Sign(gear, -0.0550f, 0.0045f, 0.0150f, Ink);
            Word("GEAR", -0.0550f, -0.0205f, 0.0028f, Ink * 0.6f);
            Number(speed, 0.0100f, 0.0045f, 0.0140f, Ink);
            Word("KM/H", 0.0100f, -0.0205f, 0.0028f, Ink * 0.6f);
            if (hooked)
            {
                Number(pull, 0.0560f, 0.0095f, 0.0055f, Amber); Word("KN", 0.0755f, 0.0080f, 0.0028f, Ink * 0.6f);
                Number(length, 0.0560f, -0.0075f, 0.0055f, Ink); Word("M", 0.0755f, -0.0090f, 0.0028f, Ink * 0.6f);
                Word("CABLE", 0.0620f, -0.0205f, 0.0028f, Ink * 0.6f);
            }
            else
            {
                Number(pull, 0.0660f, 0.0095f, 0.0055f, Ink);
                Word("L/H", 0.0660f, -0.0060f, 0.0028f, Ink * 0.6f);
            }
            // Engine speed along the bottom, the last cells red.
            Word("RPM", -0.0740f, -0.0345f, 0.0030f, Ink * 0.6f);
            for (int i = 0; i < Cells; i++) Box(-0.0580f + i * 0.00625f, -0.0345f, 0.0024f, 0.0050f, 0.0002f, i >= turns ? Dim : i > Cells - 4 ? Red : Green, 1f);

            On(panel, panelTurn);
            if (lowReverse) { Sign('R', -0.0085f, 0.0290f, 0.0085f, Ink); Sign('L', 0.0070f, 0.0290f, 0.0085f, Ink); }
            else Sign(gear, 0f, 0.0290f, 0.0110f, Ink);
            Lamp("PARK", 0, parked, Red); Lamp("LOCK", 1, locked, Amber); Lamp("6X6", 2, all, Green); Lamp("LOW", 3, low, Amber); Lamp("WINCH", 4, hooked, Amber);

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Cab display" };
                _mesh.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }
            _mesh.Clear();
            _mesh.SetVertices(_at);
            _mesh.SetNormals(_way);
            _mesh.SetColors(_colour);
            _mesh.SetUVs(0, _metres);
            _mesh.SetUVs(1, _atlas);
            _mesh.SetUVs(2, _stuff);
            _mesh.SetUVs(3, _shade);
            _mesh.SetTriangles(_corners, 0);
        }

        private void On(Vector3 at, Quaternion turn)
        {
            _origin = at;
            _right = turn * Vector3.left; // as the driver sees it
            _up = turn * Vector3.up;
            _out = turn * Vector3.forward;
        }

        private void Lamp(string word, int place, bool lit, Color colour)
        {
            float x = (place - 2) * 0.0205f;
            Box(x, -0.0665f, 0.0094f, 0.0055f, 0f, lit ? colour : colour * 0.035f + Dim * 0.25f, lit ? 1f : 0.12f);
            Word(word, x, -0.0665f, 0.0019f, lit ? Back : Dim * 2.2f);
        }

        private void Number(int number, float x, float y, float size, Color colour)
        {
            int n = 0;
            do { _sign[n++] = (char)('0' + number % 10); number /= 10; } while (number > 0 && n < _sign.Length);
            float step = size * 1.62f;
            for (int i = 0; i < n; i++) Sign(_sign[n - 1 - i], x + (i - (n - 1) * 0.5f) * step, y, size, colour);
        }

        private void Word(string word, float x, float y, float size, Color colour)
        {
            float step = size * 1.70f;
            for (int i = 0; i < word.Length; i++) Sign(word[i], x + (i - (word.Length - 1) * 0.5f) * step, y, size, colour);
        }

        /// <param name="size">Half the height.</param>
        private void Sign(char c, float x, float y, float size, Color colour)
        {
            string strokes = Strokes.Of(c);
            float thick = size * 0.13f;
            for (int i = 0; i + 3 < strokes.Length; i += 4)
            {
                var a = new Vector2(x + (strokes[i] - '2') * size * 0.29f, y + (strokes[i + 1] - '3') * size / 3f);
                var b = new Vector2(x + (strokes[i + 2] - '2') * size * 0.29f, y + (strokes[i + 3] - '3') * size / 3f);
                Vector2 d = (b - a).normalized * thick;
                if ((b - a).sqrMagnitude < 1e-10f) d = (b - a) / (b - a).magnitude * thick;
                var n = new Vector2(-d.y, d.x);
                Four(a - d - n, b + d - n, b + d + n, a - d + n, 0.0005f, colour, 1f);
            }
        }

        private void Box(float x, float y, float w, float h, float high, Color colour, float glow) => Four(new Vector2(x - w, y - h), new Vector2(x + w, y - h), new Vector2(x + w, y + h), new Vector2(x - w, y + h), high, colour, glow);

        private void Four(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float high, Color colour, float glow)
        {
            int first = _at.Count;
            Corner(a, high, colour, glow); Corner(b, high, colour, glow); Corner(c, high, colour, glow); Corner(d, high, colour, glow);
            // Seen from the side the frame looks to, with x running to the left there.
            _corners.Add(first); _corners.Add(first + 2); _corners.Add(first + 1);
            _corners.Add(first); _corners.Add(first + 3); _corners.Add(first + 2);
        }

        private void Corner(Vector2 p, float high, Color colour, float glow)
        {
            _at.Add(_origin + _right * p.x + _up * p.y + _out * high);
            _way.Add(_out);
            // As the generator writes it: colour as a square root, smoothness; metal, layer, coat, glow; open to the sky, worn, dirty.
            _colour.Add(new Color(Mathf.Sqrt(colour.r), Mathf.Sqrt(colour.g), Mathf.Sqrt(colour.b), 0.55f));
            _metres.Add(p);
            _atlas.Add(clear);
            _stuff.Add(new Vector4(0f, 0f, 0f, glow));
            _shade.Add(new Vector4(0.5f, 0f, 0f, 0f));
        }
    }
}
