using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// Trial: falling rain round the camera. One mesh of thin streaks in a box that goes with the eye; where each drop is follows in the shader from the time and its place in the world, so nothing is moved
    /// by the processor. None falls through the truck.
    /// </summary>
    public class RainFall : MonoBehaviour
    {
        private const int Drops = 2400;
        private static readonly int TruckAt = Shader.PropertyToID("_RainTruck"), TruckWay = Shader.PropertyToID("_RainWay"), Much = Shader.PropertyToID("_RainMuch");

        public float Now;
        private TruckController _truck;
        private Mesh _mesh;
        private Material _look;
        private MeshRenderer _shown;

        public static RainFall Begin(TruckController truck)
        {
            var fall = new GameObject("Trial: rain").AddComponent<RainFall>();
            fall._truck = truck;
            return fall;
        }

        private void Awake()
        {
            var at = new Vector3[Drops * 4];
            var side = new Vector2[Drops * 4];
            var corners = new int[Drops * 6];
            var dice = new System.Random(5);
            for (int i = 0; i < Drops; i++)
            {
                var place = new Vector3((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble());
                for (int k = 0; k < 4; k++) (at[i * 4 + k], side[i * 4 + k]) = (place, new Vector2(k % 2 * 2 - 1, k / 2));
                int v = i * 4, c = i * 6;
                (corners[c], corners[c + 1], corners[c + 2], corners[c + 3], corners[c + 4], corners[c + 5]) = (v, v + 2, v + 1, v + 1, v + 2, v + 3);
            }
            _mesh = new Mesh { name = "Rain", vertices = at, uv = side, triangles = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 1000f) };
            _look = new Material(TrialParts.Find<Shader>("TrialRain"));
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _shown = gameObject.AddComponent<MeshRenderer>();
            _shown.sharedMaterial = _look;
            _shown.shadowCastingMode = ShadowCastingMode.Off;
            _shown.receiveShadows = false;
            _shown.lightProbeUsage = LightProbeUsage.Off;
            _shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void LateUpdate()
        {
            _shown.enabled = Now > 0f;
            _look.SetFloat(Much, Now);
            if (_truck == null) return;
            Transform t = _truck.transform;
            _look.SetVector(TruckAt, t.TransformPoint(new Vector3(0f, 0f, 1.9f)));
            _look.SetVector(TruckWay, t.forward);
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_look);
        }
    }
}
