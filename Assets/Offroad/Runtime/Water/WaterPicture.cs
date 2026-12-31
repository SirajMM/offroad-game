using System;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// How water looks, on trial: its surface at the height the physics use, waves where the truck pushes water aside, foam and spray at the wheels. It reads the
    /// truck and the water and changes neither.
    /// </summary>
    public class WaterPicture : MonoBehaviour
    {
        public Waters water;
        public TruckInWater truck;
        public Material drops;

        public readonly Ripples Ripples = new Ripples();
        public int Thrown { get; private set; }
        /// <summary>For the test: ticks spent on pushing the water, on the waves and on the picture of them, and how often.</summary>
        public long Pushing, Waving, Sending;
        public int Waved, Sent;

        private const float Grid = 1f; // m, of the surface
        /// <summary>How much of the water it pushes aside is seen as a wave. All of it would be waves of half a metre, which break in real water. Judged.</summary>
        private const float ShareSeen = 0.22f;
        private static readonly int Square = Shader.PropertyToID("_Square"), Current = Shader.PropertyToID("_Current");
        private Material _look;
        private Texture2D _ripples, _waves;
        private Mesh _surface;
        private readonly Color32[] _pixels = new Color32[Ripples.Size * Ripples.Size];
        private (float x, float z, float volume)[] _before;
        private ParticleSystem _spray;
        private TruckController _drive;
        private Rigidbody _body;
        private float[] _owed;
        private float _clock, _left;
        private bool _shown;

        /// <param name="ground">Height of the ground at a place, m.</param>
        public static WaterPicture Show(Waters water, TruckInWater truck, Func<float, float, float> ground, Shader shader, Material drops)
        {
            var holder = new GameObject("Water surface", typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(water.transform, false);
            var picture = holder.AddComponent<WaterPicture>();
            picture.water = water;
            picture.truck = truck;
            picture.drops = drops;
            picture.Build(ground, shader);
            return picture;
        }

        private void Build(Func<float, float, float> ground, Shader shader)
        {
            Rect area = water.area;
            int nx = Mathf.CeilToInt(area.width / Grid), nz = Mathf.CeilToInt(area.height / Grid);
            var index = new int[(nx + 1) * (nz + 1)];
            var depths = new float[index.Length];
            for (int i = 0; i < index.Length; i++) depths[i] = water.level - ground(area.xMin + i % (nx + 1) * Grid, area.yMin + i / (nx + 1) * Grid);
            var points = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color>();
            var triangles = new System.Collections.Generic.List<int>();
            int Point(int i)
            {
                if (index[i] > 0) return index[i] - 1;
                points.Add(new Vector3(area.xMin + i % (nx + 1) * Grid, water.level, area.yMin + i / (nx + 1) * Grid));
                colors.Add(new Color(depths[i] / 2f, 0f, 0f, 1f)); // below 0 on land, so that the edge of the water lies between the points
                return (index[i] = points.Count) - 1;
            }
            for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                int i = z * (nx + 1) + x;
                if (Mathf.Max(Mathf.Max(depths[i], depths[i + 1]), Mathf.Max(depths[i + nx + 1], depths[i + nx + 2])) <= 0f) continue;
                int a = Point(i), b = Point(i + 1), c = Point(i + nx + 1), d = Point(i + nx + 2);
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
            _surface = new Mesh { name = "Water", vertices = points.ToArray(), colors = colors.ToArray(), triangles = triangles.ToArray(), indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
            var up = new Vector3[points.Count];
            for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
            _surface.normals = up;
            GetComponent<MeshFilter>().sharedMesh = _surface;

            _waves = Waves();
            _ripples = new Texture2D(Ripples.Size, Ripples.Size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "Ripples" };
            _look = new Material(shader) { name = "Water" };
            _look.SetTexture("_Waves", _waves);
            _look.SetTexture("_Ripples", _ripples);
            var shown = GetComponent<MeshRenderer>();
            shown.sharedMaterial = _look;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _drive = truck.GetComponent<TruckController>();
            _body = truck.GetComponent<Rigidbody>();
            _before = new (float, float, float)[truck.parts.Length];
            _owed = new float[_drive.WheelCount];
            _spray = Spray();
            Upload();
        }

        /// <summary>Slopes of small waves in red and green and specks for foam in blue. It repeats without a seam.</summary>
        private static Texture2D Waves()
        {
            const int n = 256;
            var height = new float[n * n];
            var speck = new float[n * n];
            var random = new System.Random(7);
            for (int w = 0; w < 46; w++)
            {
                double angle = random.NextDouble() * Math.PI * 2, k = 2 + random.NextDouble() * random.NextDouble() * 26;
                int kx = (int)Math.Round(Math.Cos(angle) * k), kz = (int)Math.Round(Math.Sin(angle) * k); // whole waves: that is why it repeats
                if (kx == 0 && kz == 0) continue;
                float phase = (float)(random.NextDouble() * Math.PI * 2), high = 1f / Mathf.Pow(kx * kx + kz * kz, 0.62f);
                for (int i = 0; i < height.Length; i++) height[i] += high * Mathf.Sin((i % n * kx + i / n * kz) * (2f * Mathf.PI / n) + phase);
            }
            for (int s = 0; s < 2600; s++)
            {
                int cx = random.Next(n), cz = random.Next(n), r = 1 + random.Next(5);
                for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++) if (x * x + z * z <= r * r) speck[(cz + z + n) % n * n + (cx + x + n) % n] += 0.22f;
            }
            var pixels = new Color[n * n];
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % n, z = i / n;
                float dx = height[z * n + (x + 1) % n] - height[z * n + (x + n - 1) % n], dz = height[(z + 1) % n * n + x] - height[(z + n - 1) % n * n + x];
                pixels[i] = new Color(Mathf.Clamp01(0.5f + dx * 2.2f), Mathf.Clamp01(0.5f + dz * 2.2f), Mathf.Clamp01(speck[i]), 1f);
            }
            var picture = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Small waves", anisoLevel = 4 };
            picture.SetPixels(pixels);
            picture.Apply(true, true);
            return picture;
        }

        private ParticleSystem Spray()
        {
            var holder = new GameObject("Spray");
            holder.transform.SetParent(transform, false);
            var system = holder.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 700;
            main.gravityModifier = 1f;
            main.playOnAwake = false;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = drops;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 1f;
            return system;
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            Vector3 p = truck.transform.position;
            Ripples.Follow(p.x - water.current.x * _clock, p.z - water.current.z * _clock);
            _left = Mathf.Min(_left + Time.deltaTime, Ripples.Step * 5f); // after a long picture it does not try to catch up with everything
            bool any = _left >= Ripples.Step;
            for (; _left >= Ripples.Step; _left -= Ripples.Step)
            {
                long begin = Now;
                Push();
                long pushed = Now;
                Ripples.Advance();
                Waving += Now - pushed;
                Pushing += pushed - begin;
                Waved++;
            }
            if (any && (_shown || !Ripples.Calm))
            {
                long begin = Now;
                Upload();
                _shown = !Ripples.Calm; // smooth water is sent once
                Sending += Now - begin;
                Sent++;
            }
            Throw(Time.deltaTime);
            _look.SetVector(Square, new Vector4((Ripples.X + 0.5f) * Ripples.Cell, (Ripples.Z + 0.5f) * Ripples.Cell, 1f / (Ripples.Size * Ripples.Cell), 0f));
            _look.SetVector(Current, new Vector4(water.current.x, water.current.z, _clock, 0f));
        }

        private static long Now => System.Diagnostics.Stopwatch.GetTimestamp();

        /// <summary>Each part of the truck takes up water where it is now and gives back what it took up before.</summary>
        private void Push()
        {
            float flowX = water.current.x * _clock, flowZ = water.current.z * _clock;
            int first = truck.parts.Length - _drive.WheelCount;
            for (int i = 0; i < truck.parts.Length; i++)
            {
                (float x, float z, float volume) = _before[i];
                WetPart part = truck.parts[i];
                Vector3 at = Where(i, first);
                float under = water.area.Contains(new Vector2(at.x, at.z)) ? Under(part, at) : 0f, radius = Mathf.Clamp(Mathf.Sqrt(part.Size.X * part.Size.Z) * 0.6f, 0.5f, 1.4f);
                float now = i < first && part.Tight < 0.1f ? 0f : part.Size.X * part.Size.Y * part.Size.Z * part.Tight * under * ShareSeen;
                // A part that keeps its place, within a millimetre and a tenth of a litre, makes no wave. Counted from where it last gave and took, so that nothing is lost by it.
                if (Mathf.Abs(now - volume) < 1e-4f && Mathf.Abs(at.x - flowX - x) < 0.001f && Mathf.Abs(at.z - flowZ - z) < 0.001f) continue;
                if (volume > 0f) Ripples.Give(x, z, radius, volume);
                if (now > 0f) Ripples.Give(at.x - flowX, at.z - flowZ, radius, -now);
                _before[i] = (at.x - flowX, at.z - flowZ, now);
                if (i < first || under <= 0f) continue;
                float speed = (_body.GetPointVelocity(at) - water.current).magnitude;
                Ripples.Froth(at.x - flowX, at.z - flowZ, 0.5f, Mathf.Clamp01((speed - 0.8f) * 0.028f));
            }
        }

        private Vector3 Where(int i, int first)
        {
            WetPart part = truck.parts[i];
            var local = new Vector3(part.Centre.X, part.Centre.Y, part.Centre.Z);
            if (i >= first) local.y -= _drive.suspension.Travel * (1f - Mathf.Min(1f, _drive.WheelState(i - first).Compression));
            return truck.transform.TransformPoint(local);
        }

        private float Under(WetPart part, Vector3 at)
        {
            Transform t = truck.transform;
            return Wading.Under(water.level - at.y, Wading.HalfHeight(part.Size, t.right.y, t.up.y, t.forward.y));
        }

        /// <summary>Drops fly from a wheel that goes through the water: to the front and side by its speed, up its back by the turning of the tyre.</summary>
        private void Throw(float dt)
        {
            int first = truck.parts.Length - _drive.WheelCount;
            Transform t = truck.transform;
            for (int w = 0; w < _drive.WheelCount; w++)
            {
                WetPart part = truck.parts[first + w];
                Vector3 at = Where(first + w, first);
                if (!water.area.Contains(new Vector2(at.x, at.z))) continue;
                float under = Under(part, at);
                if (under <= 0.02f || under >= 1f) { _owed[w] = 0f; continue; }
                Vector3 through = _body.GetPointVelocity(at) - water.current;
                through.y = 0f;
                float speed = through.magnitude, tread = Mathf.Abs(_drive.WheelState(w).TreadSpeed);
                float rate = Mathf.Max(0f, speed - 1.2f) * 26f + Mathf.Max(0f, tread - speed - 1f) * 18f;
                _owed[w] = Mathf.Min(_owed[w] + Mathf.Min(rate, 170f) * dt, 12f);
                Vector3 side = t.right * (w % 2 == 0 ? -1f : 1f);
                for (; _owed[w] >= 1f; _owed[w]--)
                {
                    bool bow = UnityEngine.Random.value < 0.65f;
                    float power = Mathf.Max(speed, tread * 0.7f) * UnityEngine.Random.Range(0.25f, 0.75f);
                    Vector3 way = (bow ? through.normalized * (part.Size.Z * 0.42f) : -t.forward * (part.Size.Z * 0.42f)) + side * UnityEngine.Random.Range(-0.1f, 0.3f);
                    var velocity = (bow ? through * 0.75f + side * power * UnityEngine.Random.Range(0.2f, 1f) : through * 0.35f + side * UnityEngine.Random.Range(-0.4f, 0.8f)) + Vector3.up * (0.6f + power * 0.55f);
                    float size = Mathf.Lerp(0.05f, 0.5f, Mathf.Pow(UnityEngine.Random.value, 2f));
                    _spray.Emit(new ParticleSystem.EmitParams
                    {
                        position = new Vector3(at.x + way.x, water.level + 0.03f, at.z + way.z),
                        velocity = Vector3.ClampMagnitude(velocity, 9f),
                        startSize = size,
                        startLifetime = UnityEngine.Random.Range(0.35f, 0.85f),
                        startColor = new Color(0.86f, 0.88f, 0.86f, Mathf.Lerp(0.75f, 0.22f, size * 2f)),
                    }, 1);
                    Thrown++;
                }
            }
        }

        private void Upload()
        {
            float[] h = Ripples.Height, foam = Ripples.Foam;
            const int n = Ripples.Size;
            const float scale = 127.5f / (2f * Ripples.Cell * 0.8f); // slopes up to 0.8
            for (int z = 1; z < n - 1; z++)
            {
                (int from, int to) = Ripples.Shown(z);
                Array.Copy(Flat, 1, _pixels, z * n + 1, n - 2);
                for (int i = z * n + from; i <= z * n + to; i++)
                    _pixels[i] = new Color32(Byte(127.5f + (h[i + 1] - h[i - 1]) * scale), Byte(127.5f + (h[i + n] - h[i - n]) * scale), Byte(foam[i] * 255f), 255);
            }
            _ripples.SetPixels32(_pixels);
            _ripples.Apply(false);
        }

        private static readonly Color32[] Flat = Array.ConvertAll(new int[Ripples.Size], _ => new Color32(127, 127, 0, 255)); // a row of smooth water

        private static byte Byte(float v) => (byte)(v < 0f ? 0f : v > 255f ? 255f : v);

        private void OnDestroy()
        {
            Destroy(_look);
            Destroy(_ripples);
            Destroy(_waves);
            Destroy(_surface);
        }
    }
}
