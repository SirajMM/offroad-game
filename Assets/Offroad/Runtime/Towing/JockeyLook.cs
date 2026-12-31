using UnityEngine;

namespace Offroad
{
    /// <summary>Shows the small wheel under the drawbar: down or cranked up, turned to where it goes, rolling as far as it goes. A stand-in made of plain shapes, like the trailer.</summary>
    public class JockeyLook : MonoBehaviour
    {
        /// <summary>How far it is cranked up on the road, m, and how fast.</summary>
        public const float Lift = 0.35f;
        private const float Cranks = 0.35f, Trail = 0.07f; // m/s; m that the wheel runs behind the post it turns round

        public TrailerController trailer;
        /// <summary>The part that goes up and down and turns, and the wheel in it.</summary>
        public Transform fork, wheel;

        private Vector3 _was;
        private float _up = -1f, _turned, _rolled; // not shown yet

        /// <summary>The lowest point of the wheel as it is shown, in the world.</summary>
        public Vector3 Lowest => wheel.position - trailer.transform.up * JockeyWheel.Radius;

        public static void Build(TrailerController trailer, Vector3 foot, TrackLook look)
        {
            var root = new GameObject("Jockey wheel").transform;
            root.SetParent(trailer.transform, false);
            root.localPosition = foot;
            MeshBuilder still = new MeshBuilder(), steel = new MeshBuilder(), rubber = new MeshBuilder(), hub = new MeshBuilder();
            // The post stands between the arms of the drawbar, held by two plates; a crank on top.
            still.Tube(0.045f, new Vector3(0f, 0.80f, 0f), new Vector3(0f, 1.42f, 0f));
            still.Tube(0.012f, new Vector3(0f, 1.42f, 0f), new Vector3(0f, 1.46f, 0f), new Vector3(0.17f, 1.46f, 0f), new Vector3(0.17f, 1.56f, 0f));
            still.Place(0f, 1.05f, 0f).Box(0.50f, 0.06f, 0.14f); // last: what comes after it counts from there
            still.Show("Post", root, look.darkMetal);
            var part = root.gameObject.AddComponent<JockeyLook>();
            part.trailer = trailer;
            part.fork = new GameObject("Fork").transform;
            part.fork.SetParent(root, false);
            const float r = JockeyWheel.Radius;
            steel.Tube(0.034f, new Vector3(0f, 2f * r + 0.05f, 0f), new Vector3(0f, 1.00f, 0f));
            steel.Place(0f, 2f * r + 0.04f, -0.5f * Trail).Box(0.17f, 0.025f, 0.12f, 0.005f);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 from = new Vector3(s * 0.075f, 2f * r + 0.04f, -0.5f * Trail), to = new Vector3(s * 0.075f, r - 0.02f, -Trail);
                steel.Place((from + to) * 0.5f, Quaternion.LookRotation(to - from)).Box(0.012f, 0.07f, Vector3.Distance(from, to), 0.003f);
            }
            steel.Show("Arms", part.fork, look.darkMetal);
            part.wheel = new GameObject("Wheel").transform;
            part.wheel.SetParent(part.fork, false);
            part.wheel.localPosition = new Vector3(0f, r, -Trail);
            rubber.Lathe(new[] { new Vector2(0.125f, -0.05f), new Vector2(r - 0.02f, -0.05f), new Vector2(r, -0.03f), new Vector2(r, 0.03f), new Vector2(r - 0.02f, 0.05f), new Vector2(0.125f, 0.05f) }, 28);
            rubber.Show("Tyre", part.wheel, look.rubber);
            hub.Cylinder(0.127f, 0.07f, 24);
            for (int i = 0; i < 5; i++) hub.Place(Quaternion.Euler(i * 72f, 0f, 0f) * new Vector3(0f, 0.08f, 0f), Quaternion.identity).Cylinder(0.014f, 0.09f, 8, 0.004f); // so that one sees it turn
            hub.Show("Hub", part.wheel, look.darkMetal);
        }

        private void OnEnable() => _was = transform.position;

        private void LateUpdate()
        {
            Vector3 moved = trailer.transform.InverseTransformVector(transform.position - _was);
            _was = transform.position;
            bool down = trailer.OnJockey;
            _up = Mathf.MoveTowards(_up < 0f ? down ? 0f : Lift : _up, down ? 0f : Lift, Cranks * Time.deltaTime);
            moved.y = 0f;
            float far = moved.magnitude;
            if (down && far > 1e-5f && far < 1f) // further than that it was put somewhere else
            {
                float askew = Mathf.DeltaAngle(_turned, Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg);
                if (Mathf.Abs(askew) > 179f) askew = 179f; // exactly backwards it would never turn round
                _rolled = Mathf.Repeat(_rolled + far * Mathf.Cos(askew * Mathf.Deg2Rad) / JockeyWheel.Radius * Mathf.Rad2Deg, 360f);
                _turned += askew * (1f - Mathf.Exp(-far / Trail));
            }
            fork.localPosition = Vector3.up * _up;
            fork.localRotation = Quaternion.Euler(0f, _turned, 0f);
            wheel.localRotation = Quaternion.Euler(_rolled, 0f, 0f);
        }
    }
}
