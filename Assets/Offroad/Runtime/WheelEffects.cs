using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Mud thrown up by the wheels, dust on dry ground, and dirt that builds up on the truck.</summary>
    public class WheelEffects : MonoBehaviour
    {
        public TruckController truck;
        public Material clodMaterial, dustMaterial;
        [Tooltip("Materials that get dirty as the truck drives through mud.")]
        public Material[] body, wheels;

        /// <summary>
        /// Spray that matches the ground: clods of damp earth, clouds of sand or snow. On trial and off: without it everything but mud gives dry dust, on wet earth and snow too.
        /// </summary>
        public GroundSpray ByGround;
        /// <summary>Thrown so far, for the tests.</summary>
        public int Clods { get; private set; }
        public int Puffs { get; private set; }

        private static readonly int Dirt = Shader.PropertyToID("_Dirt");
        private ParticleSystem _clods, _dust;
        private float[] _owedClods, _owedDust;
        private float _bodyDirt = 0.30f, _wheelDirt = 0.20f;

        private void Start()
        {
            _clods = Make("Mud clods", clodMaterial, 1500, 1.15f, 1.4f);
            _dust = Make("Dust", dustMaterial, 260, -0.02f, 2.2f);
            ParticleSystem.SizeOverLifetimeModule grow = _dust.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule fade = _dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            _owedClods = new float[truck.WheelCount];
            _owedDust = new float[truck.WheelCount];
        }

        private ParticleSystem Make(string name, Material material, int max, float gravity, float life)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            var system = holder.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.startLifetime = life;
            main.playOnAwake = false;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        private void Update()
        {
            float dt = Time.deltaTime, worked = 0f;
            for (int i = 0; i < truck.WheelCount; i++)
            {
                ref readonly WheelState w = ref truck.WheelState(i);
                if (!truck.TryGetContact(i, out Vector3 point, out Vector3 forward, out bool mud)) continue;
                float tread = w.TreadSpeed, slip = Mathf.Abs(tread - w.GroundSpeed), roll = Mathf.Abs(tread);
                if (ByGround != null)
                {
                    Spray look = ByGround.Of(w.Ground);
                    float thrown = (slip * 60f + Mathf.Max(0f, roll - 1.5f) * 9f) * look.Clods, cloud = (Mathf.Max(0f, roll - 3f) * 1.3f + slip * 5f) * look.Dust;
                    if (look.Dirties) worked += thrown;
                    _owedClods[i] = Mathf.Min(_owedClods[i] + Mathf.Min(thrown, 240f) * dt, 20f);
                    for (; _owedClods[i] >= 1f; _owedClods[i]--) Clod(point, forward, tread, w.GroundSpeed, look.ClodColor);
                    _owedDust[i] = Mathf.Min(_owedDust[i] + Mathf.Min(cloud, 18f) * dt, 3f);
                    for (; _owedDust[i] >= 1f; _owedDust[i]--) Puff(point, forward, tread, look.DustColor, look.Cloud, look.Life);
                }
                else if (mud)
                {
                    float rate = slip * 60f + Mathf.Max(0f, roll - 1.5f) * 9f;
                    worked += rate;
                    _owedClods[i] = Mathf.Min(_owedClods[i] + Mathf.Min(rate, 240f) * dt, 20f);
                    for (; _owedClods[i] >= 1f; _owedClods[i]--) Clod(point, forward, tread, w.GroundSpeed, new Color(0.46f, 0.37f, 0.28f));
                }
                else
                {
                    float rate = Mathf.Max(0f, roll - 3f) * 1.3f + slip * 5f;
                    _owedDust[i] = Mathf.Min(_owedDust[i] + Mathf.Min(rate, 18f) * dt, 3f);
                    for (; _owedDust[i] >= 1f; _owedDust[i]--) Puff(point, forward, tread, new Color(0.70f, 0.62f, 0.51f, 0.28f), 1f, 1f);
                }
            }
            _bodyDirt = Mathf.Min(0.75f, _bodyDirt + worked * dt * 0.000024f);
            _wheelDirt = Mathf.Min(0.7f, _wheelDirt + worked * dt * 0.00015f);
            foreach (Material m in body) m.SetFloat(Dirt, _bodyDirt);
            foreach (Material m in wheels) m.SetFloat(Dirt, _wheelDirt);
        }

        private void Clod(Vector3 point, Vector3 forward, float tread, float speed, Color color)
        {
            Clods++;
            // Thrown off the back of the tyre, in the direction its tread is moving there.
            float back = -Mathf.Sign(tread);
            float power = Mathf.Abs(tread) * Random.Range(0.35f, 1.0f);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 velocity = forward * (speed * 0.5f + back * power * 0.75f) + Vector3.up * (0.6f + power * Random.Range(0.35f, 0.9f)) + right * Random.Range(-0.9f, 0.9f);
            float size = Mathf.Lerp(0.025f, 0.15f, Mathf.Pow(Random.value, 2.5f));
            float shade = Random.Range(0.55f, 1f);
            _clods.Emit(new ParticleSystem.EmitParams
            {
                position = point + forward * (back * truck.tyre.Radius * Random.Range(0.3f, 0.8f)) + right * Random.Range(-0.2f, 0.2f) + Vector3.up * Random.Range(0f, 0.25f),
                velocity = Vector3.ClampMagnitude(velocity, 11f),
                startSize = size,
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-400f, 400f),
                startLifetime = Random.Range(0.5f, 1.3f),
                startColor = new Color(color.r * shade, color.g * shade, color.b * shade, 1f),
            }, 1);
        }

        private void Puff(Vector3 point, Vector3 forward, float tread, Color color, float cloud, float life)
        {
            Puffs++;
            _dust.Emit(new ParticleSystem.EmitParams
            {
                position = point - forward * (Mathf.Sign(tread) * 0.5f) + Vector3.up * 0.15f + Random.insideUnitSphere * 0.15f,
                velocity = -forward * (tread * 0.10f) + Vector3.up * Random.Range(0.3f, 0.8f) + Random.insideUnitSphere * 0.3f,
                startSize = Random.Range(1.2f, 2.6f) * cloud,
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-20f, 20f),
                startLifetime = Random.Range(1.2f, 2.4f) * life,
                startColor = color,
            }, 1);
        }
    }
}
