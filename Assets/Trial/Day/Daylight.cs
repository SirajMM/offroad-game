using UnityEngine;

namespace Offroad.Trial
{
    public enum DayTime { Day, Evening, Night }

    /// <summary>
    /// Trial: the same place in the evening and by moonlight, and the truck's headlights. Only light and sky change; nothing here is read by the simulation. The time stands still, there is no weather, and
    /// headlights throw no shadows.
    /// </summary>
    public class Daylight : MonoBehaviour
    {
        private static readonly int LampAt = Shader.PropertyToID("_LampAt"), LampWay = Shader.PropertyToID("_LampWay"), LampRight = Shader.PropertyToID("_LampRight"), LampColour = Shader.PropertyToID("_LampColour"), DialAt = Shader.PropertyToID("_DialAt");
        private static readonly int RainNow = Shader.PropertyToID("_TrialRain"), RainMist = Shader.PropertyToID("_TrialRainMist");
        private static readonly int DayHaze = Shader.PropertyToID("_TrialDayHaze"), SunHaze = Shader.PropertyToID("_TrialSunHaze"), SunWay = Shader.PropertyToID("_TrialSunWay");
        // Where the glass is, in the frame of the truck, and how it looks down a little.
        private static readonly Vector3 Lamp = new Vector3(0.95f, 0.80f, 3.62f);
        private static readonly Color Bulb = new Color(1f, 0.90f, 0.74f); // halogen, about 3200 K against daylight, as the eye sees it at night
        private const float Dip = 0.6f; // degrees
        private static readonly Vector4 Usual = new Vector4(0.18f, 0.145f, 0.095f); // haze towards the sun by day, as GroundLook sets it
        private const float Strength = 2000f;

        public TruckController truck;
        private readonly Vector4[] _at = new Vector4[2];
        private Light _sun, _left, _right;
        private Material _today, _other;
        private Quaternion _sunTurn;
        private Color _sunColour, _skyColour, _sides, _ground, _fog;
        private float _sunStrength, _mirror, _shade;
        private RainFall _fall;
        private (DayTime, float) _mirrors = (DayTime.Day, 0f);
        private CabDisplay _dials; // only the new truck has them

        public DayTime Now { get; private set; }
        public bool Lamps { get; private set; }
        public float Rain { get; private set; }

        public static Daylight Begin(TruckController truck)
        {
            var day = new GameObject("Trial: time of day").AddComponent<Daylight>();
            day.truck = truck;
            return day;
        }

        private void Awake()
        {
            _sun = RenderSettings.sun;
            _today = RenderSettings.skybox;
            (_sunTurn, _sunColour, _sunStrength) = (_sun.transform.rotation, _sun.color, _sun.intensity);
            (_skyColour, _sides, _ground) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            (_fog, _mirror) = (RenderSettings.fogColor, RenderSettings.reflectionIntensity);
            _shade = _sun.shadowStrength;
            _other = new Material(TrialParts.Find<Shader>("TrialSky")) { name = "Trial sky" };
            _other.SetTexture("_MainTex", _today.GetTexture("_MainTex"));
            _other.SetFloat("_Rotation", _today.GetFloat("_Rotation"));
            _left = Spot("left");
            _right = Spot("right");
        }

        /// <summary>For the few things that keep Unity's own shader: logs, crates and huts.</summary>
        private Light Spot(string side)
        {
            var spot = new GameObject("Headlight " + side).AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.type = LightType.Spot;
            spot.spotAngle = 80f;
            spot.innerSpotAngle = 20f;
            spot.range = 70f;
            spot.color = Bulb;
            spot.intensity = Strength * 0.5f;
            spot.shadows = LightShadows.None;
            spot.enabled = false;
            return spot;
        }

        private void OnDestroy()
        {
            if (_sun != null) Show(DayTime.Day, false);
            // When the whole scene goes, its sun may be gone before this. What every shader reads stays, so it is put back either way.
            foreach (int id in new[] { DialAt, LampWay, DayHaze }) Shader.SetGlobalVector(id, Vector4.zero);
            foreach (int id in new[] { RainNow, RainMist }) Shader.SetGlobalFloat(id, 0f);
            Shader.SetGlobalVector(SunHaze, Usual);
            Destroy(_other);
            if (_fall != null) Destroy(_fall.gameObject);
        }

        /// <param name="rain">0 to 1.</param>
        public void Show(DayTime time, bool lamps, float rain = 0f)
        {
            (Now, Lamps, Rain) = (time, lamps, rain);
            _left.enabled = _right.enabled = lamps;
            Shader.SetGlobalVector(DialAt, Vector4.zero);
            if (!lamps) Shader.SetGlobalVector(LampWay, Vector4.zero);
            if (time == DayTime.Day)
            {
                Light(_sunTurn, _sunColour, _sunStrength, _skyColour, _sides, _ground, _fog, _mirror);
                RenderSettings.skybox = _today;
                Shader.SetGlobalVector(DayHaze, Vector4.zero);
                Shader.SetGlobalVector(SunHaze, Usual);
            }
            else if (time == DayTime.Evening)
            {
                // The sun 9 degrees up, further round than by day: long shadows across the roads, its light through much air.
                Quaternion turn = Quaternion.Euler(9f, _sunTurn.eulerAngles.y + 38f, 0f);
                Light(turn, new Color(1f, 0.60f, 0.30f), 2.3f, Linear(0.34f, 0.40f, 0.55f), Linear(0.42f, 0.33f, 0.28f), Linear(0.145f, 0.112f, 0.085f), Linear(0.36f, 0.25f, 0.20f), _mirror);
                Sky(1.4f, 0.35f, new Vector4(1.02f, 0.60f, 0.40f), new Vector4(0.30f, 0.36f, 0.54f), new Vector4(1.5f, 0.62f, 0.22f), new Vector4(40f, 20f, 8f), 0f);
                Shader.SetGlobalVector(DayHaze, new Vector4(0.52f, 0.36f, 0.30f, 1f));
                Shader.SetGlobalVector(SunHaze, new Vector4(0.62f, 0.27f, 0.095f));
            }
            else
            {
                // The moon stands where the sun of the picture is. Far brighter against the lamps than a real one, as in films: an eye gets used to the dark, a screen does not.
                Light(_sunTurn, new Color(0.62f, 0.76f, 1f), 0.50f, Linear(0.058f, 0.078f, 0.118f), Linear(0.042f, 0.054f, 0.080f), Linear(0.021f, 0.024f, 0.030f), Linear(0.010f, 0.014f, 0.022f), _mirror);
                Sky(0.9f, 0.45f, new Vector4(0.020f, 0.028f, 0.044f), new Vector4(0.014f, 0.021f, 0.040f), new Vector4(0.030f, 0.038f, 0.052f), new Vector4(1.6f, 1.7f, 1.8f), 0.5f);
                Shader.SetGlobalVector(DayHaze, new Vector4(0.018f, 0.025f, 0.040f, 1f));
                Shader.SetGlobalVector(SunHaze, new Vector4(0.006f, 0.008f, 0.011f));
            }
            Wet(time, rain);
            Follow();
            // Paint, glass and water mirror the sky that is there now, not that of the day made darker: its bright horizon would still show.
            if (_mirrors == (time, rain)) return;
            _mirrors = (time, rain);
            DynamicGI.UpdateEnvironment();
            foreach (ReflectionProbe probe in FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) if (probe.cullingMask == 0) probe.RenderProbe(); // the one of the game, of the sky only
            var ground = FindFirstObjectByType<GroundLook>();
            if (ground != null) ground.MirrorsAgain();
        }

        /// <summary>Clouds take most of the sun and all colour from what is there at this time; the haze comes nearer.</summary>
        private void Wet(DayTime time, float rain)
        {
            _sun.shadowStrength = _shade * (1f - 0.75f * rain);
            _other.SetVector("_Cover", Vector4.zero);
            Shader.SetGlobalFloat(RainNow, rain);
            Shader.SetGlobalFloat(RainMist, 0.006f * rain);
            if (rain > 0f && _fall == null) _fall = RainFall.Begin(truck);
            if (_fall != null) _fall.Now = rain;
            if (!(rain > 0f)) return;
            Color Grey(Color c, float much) { Color l = c.linear; float g = l.r * 0.3f + l.g * 0.59f + l.b * 0.11f; return new Color(Mathf.Lerp(l.r, g * 0.97f, rain * 0.8f) * much, Mathf.Lerp(l.g, g, rain * 0.8f) * much, Mathf.Lerp(l.b, g * 1.05f, rain * 0.8f) * much).gamma; }
            Vector4 cover = time == DayTime.Day ? new Vector4(0.40f, 0.43f, 0.46f, rain) : time == DayTime.Evening ? new Vector4(0.115f, 0.110f, 0.120f, rain) : new Vector4(0.008f, 0.010f, 0.014f, rain);
            Light(_sun.transform.rotation, Color.Lerp(_sun.color, new Color(0.88f, 0.94f, 1f), rain * 0.8f), _sun.intensity * (1f - 0.80f * rain), Grey(RenderSettings.ambientSkyColor, 1.10f), Grey(RenderSettings.ambientEquatorColor, 0.95f),
                Grey(RenderSettings.ambientGroundColor, 0.85f), Grey(RenderSettings.fogColor, 0.75f), RenderSettings.reflectionIntensity);
            if (time == DayTime.Day) Sky(1f, 0.8f, Vector4.one, Vector4.one, Vector4.zero, Vector4.zero, 0f);
            _other.SetVector("_Cover", cover);
            Shader.SetGlobalVector(DayHaze, new Vector4(cover.x * 0.85f, cover.y * 0.85f, cover.z * 0.85f, 2f)); // w above 1: this colour itself, not a share of that of the day
            Shader.SetGlobalVector(SunHaze, Vector4.zero);
        }

        private static Color Linear(float r, float g, float b) => new Color(r, g, b).gamma; // amounts of light

        private void Light(Quaternion turn, Color colour, float strength, Color sky, Color sides, Color ground, Color fog, float mirror)
        {
            _sun.transform.rotation = turn;
            (_sun.color, _sun.intensity) = (colour, strength);
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (sky, sides, ground);
            (RenderSettings.fogColor, RenderSettings.reflectionIntensity) = (fog, mirror);
            Shader.SetGlobalVector(SunWay, -_sun.transform.forward);
            GroundLook.SoftLight(); // the ground and the trees read it from there
        }

        private void Sky(float most, float grey, Vector4 low, Vector4 high, Vector4 glow, Vector4 disc, float stars)
        {
            _other.SetFloat("_Exposure", _today.GetFloat("_Exposure"));
            _other.SetFloat("_Most", most);
            _other.SetFloat("_Grey", grey);
            _other.SetVector("_Low", low);
            _other.SetVector("_High", high);
            _other.SetVector("_Glow", glow);
            _other.SetVector("_Disc", disc);
            _other.SetFloat("_Stars", stars);
            RenderSettings.skybox = _other;
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (!Lamps || truck == null) return;
            Transform t = truck.transform;
            Quaternion turn = t.rotation * Quaternion.Euler(Dip, 0f, 0f);
            Vector3 way = turn * Vector3.forward, right = turn * Vector3.right;
            Vector3 a = t.TransformPoint(new Vector3(-Lamp.x, Lamp.y, Lamp.z)), b = t.TransformPoint(Lamp);
            (_at[0], _at[1]) = (a, b);
            Shader.SetGlobalVectorArray(LampAt, _at);
            Shader.SetGlobalVector(LampRight, right);
            Shader.SetGlobalVector(LampWay, new Vector4(way.x, way.y, way.z, Strength));
            Shader.SetGlobalColor(LampColour, Bulb.linear);
            if (_dials == null) _dials = truck.GetComponentInChildren<CabDisplay>(true);
            if (_dials != null)
            {
                Vector3 at = t.TransformPoint(_dials.panel);
                Shader.SetGlobalVector(DialAt, new Vector4(at.x, at.y, at.z, 0.55f));
            }
            _left.transform.SetPositionAndRotation(a, turn);
            _right.transform.SetPositionAndRotation(b, turn);
        }
    }
}
