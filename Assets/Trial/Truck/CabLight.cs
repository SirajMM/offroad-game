using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: the light inside the cab. A stand-in, no calculation of bouncing light: sky, land and sun come in through four panes, each point sees them as large as they are from there
    /// (Shaders/TrialCab.hlsl), and what they throw on dash, seats and floor lights the rest. The colours are worked out when the light outside changes; where the patch of sun lies, for each picture.
    /// </summary>
    public static class CabLight
    {
        private struct Pane { public Vector3 At, In; public float Area; }

        // Middle, way into the cab and size of screen, side windows and rear window, in the frame of the truck: Editor/Cab.cs.
        private static readonly Pane[] Panes =
        {
            new Pane { At = new Vector3(0f, 1.875f, 1.83f), In = new Vector3(0f, -0.305f, -0.952f), Area = 1.16f }, new Pane { At = new Vector3(-1.08f, 1.79f, 1.20f), In = Vector3.right, Area = 0.56f },
            new Pane { At = new Vector3(1.08f, 1.79f, 1.20f), In = Vector3.left, Area = 0.56f }, new Pane { At = new Vector3(0f, 1.95f, 0.45f), In = Vector3.forward, Area = 0.36f },
        };
        /// <summary>Of the light that falls on dash, seats, floor and walls they give back so much; the inside of the cab has so many m2. Judgement.</summary>
        private const float Back = 0.28f, Surface = 17f, Through = 0.85f;
        /// <summary>An eye in the cab gets used to it, the picture has one brightness for inside and outside: the light within is raised by so much. Judgement.</summary>
        private const float Raised = 3.2f;
        /// <summary>Light goes to and fro more than once, most of all in corners, where the four panes are hardly seen. Judgement.</summary>
        private const float Again = 1.5f;
        /// <summary>Of the light of a closed sky so much reaches every place in the cab: it comes through all panes at once and from everywhere behind them, not from one side as the sun does. Judgement.</summary>
        private const float Evenly = 0.20f;
        /// <summary>And so much less comes straight from the panes, for it is the same light. Judgement.</summary>
        private const float Taken = 0.35f;

        private static readonly int X = Shader.PropertyToID("_CabX"), Y = Shader.PropertyToID("_CabY"), Z = Shader.PropertyToID("_CabZ"), Sky = Shader.PropertyToID("_CabSky"), Sides = Shader.PropertyToID("_CabSides"), Ground = Shader.PropertyToID("_CabGround"),
            Room = Shader.PropertyToID("_CabRoom"), RoomSun = Shader.PropertyToID("_CabRoomSun"), Spot = Shader.PropertyToID("_CabSpot"), SpotLight = Shader.PropertyToID("_CabSpotLight"), Outside = Shader.PropertyToID("_CabOutside");
        private static readonly Vector4[] _outside = new Vector4[2];
        private static (Color, Color, Color, Color, float, float) _known;
        private static bool _on;

        /// <summary>False: the cab is lit as it was before, for comparing.</summary>
        public static bool Wanted = true;
        /// <summary>How often the colours were worked out; read by the test.</summary>
        public static int Worked { get; private set; }

        public static void Off()
        {
            if (_on) Shader.SetGlobalVector(X, Vector4.zero);
            _on = false;
        }

        /// <param name="near">Whether somebody is near enough to look into the cab.</param>
        public static void Follow(Transform truck, bool near)
        {
            Light sun = RenderSettings.sun;
            if (!near || !Wanted || sun == null) { Off(); return; }
            _on = true;
            Vector3 toSun = -sun.transform.forward;
            var now = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, sun.color, sun.intensity, toSun.y);
            if (!now.Equals(_known))
            {
                _known = now;
                Worked++;
                Color back = sun.color.linear * (sun.intensity * Mathf.Max(0f, toSun.y) * 0.5f) * new Color(0.12f, 0.10f, 0.065f), sky = RenderSettings.ambientSkyColor.linear * 1.3f, sides = RenderSettings.ambientEquatorColor.linear * 1.25f + back * 0.7f, ground = RenderSettings.ambientGroundColor.linear * 1.2f + back;
                // How much of the light outside is the sky's, on the ground and on upright panes together: about 0.35 on a clear day, 0.5 with a low sun, 0.75 under clouds.
                Color direct = sun.color.linear * (sun.intensity * (toSun.y > 0f ? 0.25f + 0.5f * toSun.y : 0f)), open = RenderSettings.ambientSkyColor.linear;
                float closed = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.39f, 0.72f, Bright(open) / Mathf.Max(1e-4f, Bright(open) + Bright(direct))));
                float area = 0f;
                foreach (Pane p in Panes) area += p.Area;
                // An upright pane sees half sky, half land.
                Color comes = (sky * 0.25f + sides * 0.5f + ground * 0.25f) * (area * Through);
                float straight = Through * Raised * (1f - Taken * closed);
                Shader.SetGlobalVector(Sky, sky * straight);
                Shader.SetGlobalVector(Sides, sides * straight);
                Shader.SetGlobalVector(Ground, ground * straight);
                Color room = comes * Paint * (Raised * Again * Back / (Surface * (1f - Back))) + sky * (closed * Evenly);
                Shader.SetGlobalVector(Room, new Vector4(room.r, room.g, room.b, closed));
            }
            // The world as seen from the truck: w is the shift.
            Vector3 at = truck.position, right = truck.right, up = truck.up, ahead = truck.forward;
            Shader.SetGlobalVector(X, new Vector4(right.x, right.y, right.z, -Vector3.Dot(right, at)));
            Shader.SetGlobalVector(Y, new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, at)));
            Shader.SetGlobalVector(Z, new Vector4(ahead.x, ahead.y, ahead.z, -Vector3.Dot(ahead, at)));

            // The sun: how much of it comes through which pane, and where that lands.
            Vector3 way = new Vector3(Vector3.Dot(right, toSun), Vector3.Dot(up, toSun), Vector3.Dot(ahead, toSun)), middle = Vector3.zero, first = Vector3.zero, second = Vector3.zero;
            float flux = 0f, most = 0f, next = 0f;
            foreach (Pane p in Panes)
            {
                float much = Mathf.Max(0f, -Vector3.Dot(way, p.In)) * p.Area * Through;
                if (much <= 0f) continue;
                flux += much;
                middle += Lands(p.At, -way) * much;
                if (much > most) (second, next, first, most) = (first, most, p.At, much);
                else if (much > next) (second, next) = (p.At, much);
            }
            if (flux > 0f) middle /= flux;
            Color light = sun.color.linear * (sun.intensity * flux * Back * Raised);
            Shader.SetGlobalVector(Spot, middle);
            Shader.SetGlobalVector(SpotLight, light * Paint);
            Shader.SetGlobalVector(RoomSun, light * Paint * (0.5f * Again / (Surface * (1f - Back))));
            // Whether the sun reaches these panes at all is asked outside, clear of roof and visor.
            _outside[0] = truck.TransformPoint(first + way * 1.3f);
            _outside[1] = next > 0f ? truck.TransformPoint(second + way * 1.3f) : truck.TransformPoint(first + way * 1.3f + Vector3.right * 0.6f);
            Shader.SetGlobalVectorArray(Outside, _outside);
        }

        private static float Bright(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        /// <summary>What comes back from olive paint, leather and grey cloth is a little warm.</summary>
        private static readonly Color Paint = new Color(1.02f, 1f, 0.92f);

        /// <summary>Where a ray through the middle of a pane meets the dash, or else the inside of the cab.</summary>
        private static Vector3 Lands(Vector3 from, Vector3 way)
        {
            float far = 3f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(way[i]) < 1e-3f) continue;
                float wall = way[i] > 0f ? High[i] : Low[i], s = (wall - from[i]) / way[i];
                if (s > 0f) far = Mathf.Min(far, s);
            }
            if (way.y < -1e-3f)
            {
                float s = (1.52f - from.y) / way.y;
                if (s > 0f && s < far && from.z + way.z * s > 1.57f) far = s;
            }
            return from + way * far;
        }

        private static readonly Vector3 Low = new Vector3(-0.98f, 0.80f, 0.52f), High = new Vector3(0.98f, 2.20f, 1.80f);
    }
}
