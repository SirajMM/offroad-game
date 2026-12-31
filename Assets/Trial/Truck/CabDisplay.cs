using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// What lights up in the cab: the screen on the dash, the gear between the dials and the row of warning lamps. Every sign on it is a value
    /// the simulation has: gear, driven axles, locks, parking brake, winch, how steep it stands, diesel, load, air in the tyres, and what is left in the tank while there is one. It reads them and never sets any. All of it is
    /// one small mesh, drawn anew only when something on it changes.
    /// </summary>
    public class CabDisplay : MonoBehaviour
    {
        [Tooltip("Middle of the screen and of the panel with the dials, in the frame of the truck. They look along their z; the driver sees x to the left.")]
        public Vector3 screen, panel;
        public Quaternion screenTurn, panelTurn;
        [Tooltip("Half the width and height of the screen, m.")] public Vector2 half;
        [Tooltip("A white place in the picture of the material.")] public Vector2 clear;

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
        private int _fuel, _nose, _lean; // litres an hour; degrees, up in front and down on the right
        private Vector3 _origin, _right, _up, _out;
        private Vector2 _pivot, _turned = Vector2.right; // what is drawn now is turned round this place
        private int _shown = -1, _shownPull = -1, _shownStand = -1, _shownTank = -1;

        /// <summary>How often the mesh was drawn anew; read by the test.</summary>
        public int Drawn { get; private set; }

        // What stands on it now; read by the test.
        public string Gear { get; private set; } = "";
        public int Speed { get; private set; }
        public bool Locked { get; private set; }
        public bool AllDriven { get; private set; }
        public int Nose { get; private set; }
        public int Lean { get; private set; }
        /// <summary>What the fuel gauge says, in 32 parts of a full tank; -1: there is no tank and so no gauge.</summary>
        public int Tank { get; private set; } = -1;

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        /// <summary>Takes the readings as they are now.</summary>
        /// <param name="tank">Null while the truck has none, which is usual: the tank is a trial.</param>
        public void Read(TruckController truck, Winch winch, FuelTank tank)
        {
            Powertrain train = truck.Powertrain;
            if (train == null) return;
            int speed = Mathf.Min(199, Mathf.RoundToInt(Mathf.Abs(truck.Speed) * 3.6f));
            bool all = truck.Input.AllWheelDrive, locked = truck.Input.DiffLock, parked = truck.Input.Handbrake, low = train.Mode == GearMode.Low, hooked = winch != null && winch.Hooked;
            // Gear as the simulation calls it: N, R, RL, L, H or the number.
            int gear = train.Mode == GearMode.Neutral ? 'N' : train.Reversing ? 'R' : low ? 'L' : train.Mode == GearMode.High ? 'H' : '1' + train.Gear;
            int now = speed | (all ? 1 : 0) << 13 | (locked ? 1 : 0) << 14 | (parked ? 1 : 0) << 15 | (low ? 1 : 0) << 16 | (hooked ? 1 : 0) << 17 | gear << 18;
            // Four times a second: what an engine burns jumps with every step of the simulation, and nobody reads a number that trembles.
            _burnt += (truck.State.FuelRate - _burnt) * (1f - Mathf.Exp(-3f * Time.deltaTime));
            if (Time.time >= _look)
            {
                _look = Time.time + 0.25f;
                _fuel = Mathf.Clamp(Mathf.RoundToInt(_burnt), 0, 999);
                Transform t = truck.transform;
                _nose = Mathf.RoundToInt(Mathf.Asin(Mathf.Clamp(t.forward.y, -1f, 1f)) * Mathf.Rad2Deg);
                _lean = Mathf.RoundToInt(Mathf.Atan2(-t.right.y, t.up.y) * Mathf.Rad2Deg);
            }
            int pull = hooked ? Mathf.RoundToInt(winch.ShownPull * 0.001f) | Mathf.RoundToInt(winch.Length) << 12 : _fuel;
            int air = Mathf.Clamp(Mathf.RoundToInt(truck.tyre.Pressure * 10f), 0, 99), load = Mathf.Clamp(Mathf.RoundToInt(truck.State.Load * 0.01f), 0, 999); // tenths of a bar and of a tonne
            int stand = air | load << 7 | (_nose + 180 & 511) << 17 | (_lean + 180 >> 3) << 26;
            int left = tank == null ? -1 : Mathf.Clamp(Mathf.CeilToInt(tank.Left / tank.Capacity * GaugeParts), 0, GaugeParts); // empty only when it is
            if (now == _shown && pull == _shownPull && stand == _shownStand && left == _shownTank && _lean == Lean) return;
            _shown = now;
            _shownPull = pull;
            _shownStand = stand;
            _shownTank = Tank = left;
            Speed = speed;
            Locked = locked;
            AllDriven = all;
            Gear = train.GearLabel;
            Nose = _nose;
            Lean = _lean;
            Draw((char)gear, low && train.Reversing, all, locked, parked, low, hooked, pull & 4095, pull >> 12, air, load);
        }

        private void Draw(char gear, bool lowReverse, bool all, bool locked, bool parked, bool low, bool hooked, int pull, int length, int air, int load)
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
            // How the truck stands: from its right side and from behind, over a level line. On rough ground one feels it, but does not know it.
            Stand(-0.0560f, _nose, true);
            Stand(-0.0060f, _lean, false);
            Box(0.0215f, -0.0110f, 0.0003f, 0.0300f, 0.0002f, Dim, 1f);
            // What else the simulation can tell: diesel now, or the cable while it is hooked; air in the tyres; load on the bed.
            if (hooked) { Row(0.0175f, pull, false, "CABLE KN", Amber); Row(-0.0060f, length, false, "CABLE M", Ink); }
            else { Row(0.0175f, pull, false, "DIESEL L/H", Ink); Row(-0.0060f, load, true, "LOAD T", Ink); }
            Row(-0.0295f, air, true, "TYRES BAR", Ink);

            On(panel, panelTurn);
            if (lowReverse) { Sign('R', -0.0095f, 0.0410f, 0.0100f, Ink); Sign('L', 0.0085f, 0.0410f, 0.0100f, Ink); }
            else Sign(gear, 0f, 0.0410f, 0.0135f, Ink);
            Lamp("PARK", 0, parked, Red); Lamp("LOCK", 1, locked, Amber); Lamp("6X6", 2, all, Green); Lamp("LOW", 3, low, Amber); Lamp("WINCH", 4, hooked, Amber);

            if (Tank >= 0) Gauge(Tank);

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

        /// <summary>A small truck that leans as the large one does, and by how many degrees.</summary>
        /// <param name="degrees">Nose up, seen from the right side; or down on the right, seen from behind.</param>
        private void Stand(float x, int degrees, bool side)
        {
            const float ground = 0.0020f;
            Box(x, ground, 0.0215f, 0.0003f, 0.0002f, Dim * 3f, 1f);
            _pivot = new Vector2(x, ground);
            float a = (side ? degrees : -degrees) * Mathf.Deg2Rad; // up in front turns the picture against the clock
            _turned = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            if (side)
            {
                Box(x - 0.0060f, ground + 0.0085f, 0.0085f, 0.0026f, 0.0004f, Ink, 1f);  // bed
                Box(x + 0.0058f, ground + 0.0100f, 0.0030f, 0.0052f, 0.0004f, Ink, 1f);  // cab
                Box(x + 0.0120f, ground + 0.0082f, 0.0034f, 0.0032f, 0.0004f, Ink, 1f);  // bonnet
                foreach (float w in Axles) Box(x + w, ground + 0.0024f, 0.0024f, 0.0024f, 0.0005f, Ink, 1f);
            }
            else
            {
                Box(x, ground + 0.0112f, 0.0072f, 0.0066f, 0.0004f, Ink, 1f);
                Box(x, ground + 0.0034f, 0.0060f, 0.0008f, 0.0004f, Ink, 1f);
                Box(x - 0.0066f, ground + 0.0030f, 0.0020f, 0.0030f, 0.0005f, Ink, 1f);
                Box(x + 0.0066f, ground + 0.0030f, 0.0020f, 0.0030f, 0.0005f, Ink, 1f);
            }
            _turned = Vector2.right;
            Number(Mathf.Abs(degrees), x, -0.0165f, 0.0085f, Ink);
            Word(side ? degrees >= 0 ? "NOSE UP" : "NOSE DOWN" : degrees > 0 ? "RIGHT DOWN" : degrees < 0 ? "LEFT DOWN" : "LEVEL", x, -0.0350f, 0.0026f, Ink * 0.6f);
        }

        private const int GaugeParts = 32;

        /// <summary>Fuel, between the lower halves of the two large dials: eight fields from E to F. The last field but one lights amber, the last one red.</summary>
        private void Gauge(int left)
        {
            const float y = -0.0480f, step = 0.0058f, half = 0.0024f, high = 0.0043f;
            Color colour = left <= GaugeParts / 16 ? Red : left <= GaugeParts / 8 ? Amber : Ink;
            Word("FUEL", 0f, y + 0.0100f, 0.0030f, Ink * 0.6f);
            Sign('E', -4f * step - 0.0040f, y, 0.0042f, left <= GaugeParts / 8 ? colour : Ink);
            Sign('F', 4f * step + 0.0040f, y, 0.0042f, Ink);
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * step, full = Mathf.Clamp01((left - i * GaugeParts / 8f) / (GaugeParts / 8f));
                Box(x, y, half, high, 0f, Dim, 0.6f);
                if (full > 0f) Box(x - half * (1f - full), y, half * full, high, 0.0003f, colour, 1f);
            }
        }

        private static readonly float[] Axles = { -0.0118f, -0.0062f, 0.0118f };

        /// <summary>A number with what it means below it.</summary>
        private void Row(float y, int number, bool tenths, string word, Color colour)
        {
            const float x = 0.0530f, size = 0.0056f;
            if (tenths)
            {
                Number(number / 10, x - (number >= 100 ? 0.0085f : 0.0055f), y, size, colour);
                Box(x + 0.0004f, y - size * 0.92f, 0.0008f, 0.0008f, 0.0005f, colour, 1f);
                Sign((char)('0' + number % 10), x + 0.0062f, y, size, colour);
            }
            else Number(number, x, y, size, colour);
            Word(word, x, y - 0.0102f, 0.0023f, Ink * 0.6f);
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
            float x = (place - 2) * 0.0310f;
            Box(x, -0.0668f, 0.0146f, 0.0072f, 0f, lit ? colour : colour * 0.035f + Dim * 0.25f, lit ? 1f : 0.12f);
            Word(word, x, -0.0668f, 0.0030f, lit ? Back : Dim * 3.5f);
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
            Vector2 d = p - _pivot;
            p = _pivot + new Vector2(d.x * _turned.x - d.y * _turned.y, d.x * _turned.y + d.y * _turned.x);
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
