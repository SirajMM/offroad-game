using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Hands <see cref="GivingBody"/> to Unity, for truck and trailer alike while their tyres give way: weight, middle and how hard the body is to turn, and each step what acts on it. On today's tyres nobody makes one.
    /// </summary>
    public class GivingWeight
    {
        private const float Near = 0.00005f; // m; Unity's middle follows the wheels when it is further off. Judged: moved in every step a parked truck might creep by rounding, and a loaded game is compared to 0.1 mm

        private readonly Rigidbody _body;
        private readonly GivingBody _core = new GivingBody();
        private readonly Point3[] _wheels;
        private float _higher; // all wheels together, than where they stand when the truck is level, m
        private Vector3 _force, _turn;

        public GivingWeight(Rigidbody body, int wheels) => (_body, _wheels) = (body, new Point3[wheels]);

        /// <summary><see cref="GivingBody.Heavier"/>.</summary>
        public float Heavier => _core.Heavier;

        private static Point3 P(Vector3 v) => new Point3(v.x, v.y, v.z);
        private static Vector3 V(Point3 p) => new Vector3(p.X, p.Y, p.Z);
        private Point3 In(Vector3 v) => P(Quaternion.Inverse(_body.rotation) * v);
        private Vector3 Out(Point3 p) => _body.rotation * V(p);

        /// <summary>Where a wheel is when the truck stands level. First all of them, then <see cref="Set"/>.</summary>
        public void Wheel(int i, Vector3 hub) => _wheels[i] = P(hub);

        /// <summary>The body has its weight, and the middle of everything is known.</summary>
        public void Set(Vector3 middle)
        {
            Vector3 speed = _body.linearVelocity;
            _core.Set(_body.mass, P(middle), _wheels);
            _body.centerOfMass = V(_core.Alone);
            _body.ResetInertiaTensor();
            Quaternion q = _body.inertiaTensorRotation;
            _core.SetTurning(Inertia.Of(P(_body.inertiaTensor), new Point3(q.x, q.y, q.z), q.w), _wheels);
            (Point3 own, Point3 turn, float w) = _core.Turns.Axes();
            _body.centerOfMass = V(_core.Middle(_higher));
            _body.inertiaTensor = V(own);
            _body.inertiaTensorRotation = new Quaternion(turn.X, turn.Y, turn.Z, w);
            _body.linearVelocity = speed;
        }

        /// <summary>
        /// Somebody works out how it stands, and no step of physics has gone by: then it is where its transform says. Unity keeps the middle and works the place out from it, rounded, and the last bit of that hangs on where it was before.
        /// </summary>
        public bool Standing { get; set; }

        /// <summary>The middle of Unity's body, in the world.</summary>
        public Vector3 Centre => Standing ? _body.transform.TransformPoint(_body.centerOfMass) : _body.worldCenterOfMass;

        /// <summary>It is set down somewhere else: the middle as it is when it stands level, whatever it was before. Otherwise up to <see cref="Near"/> of that would stay.</summary>
        public void Forget()
        {
            _higher = 0f;
            _body.centerOfMass = V(_core.Middle(0f));
        }

        /// <summary>The wheels have moved: Unity's middle goes up and down with them and keeps its speed.</summary>
        public void Follow(float higher)
        {
            _higher = higher;
            Point3 middle = _core.Middle(higher);
            if (Mathf.Abs(middle.Y - _body.centerOfMass.y) < Near) return;
            Vector3 speed = _body.linearVelocity;
            _body.centerOfMass = V(middle);
            _body.linearVelocity = speed;
        }

        /// <summary>Something acts in this step: along the springs without what the wheels keep, across them all of it.</summary>
        /// <param name="turn">Round the middle of Unity's body, N m.</param>
        public void Push(Vector3 force, Vector3 turn)
        {
            _force += force;
            _turn += turn;
        }

        /// <summary>What all of it comes to for Unity's body. The next step begins with nothing.</summary>
        public (Vector3 Force, Vector3 Turn) Felt()
        {
            (Point3 force, Point3 turn) = _core.Feels(In(_force), In(_turn));
            _force = _turn = Vector3.zero;
            return (Out(force), Out(turn));
        }

        /// <summary>Gives it to Unity, with what it takes to keep body and wheels on their way while the body turns.</summary>
        /// <param name="pressing">How fast all wheels together go up against the body, m/s.</param>
        public void Give(float pressing)
        {
            (Vector3 force, Vector3 turn) = Felt();
            _body.AddForce(force + Out(_core.Keeps(In(_body.angularVelocity), _body.angularDamping, pressing, _higher)));
            _body.AddTorque(turn);
        }

        /// <summary>A pull from outside, N, as Unity's body has to be given it.</summary>
        public (Vector3 Force, Vector3 Turn) Pulls(Vector3 pull, Vector3 at)
        {
            (Point3 force, Point3 turn) = _core.Pulls(In(pull), In(at - Centre));
            return (Out(force), Out(turn));
        }

        /// <summary>Unity's body is pulled there already, by a cable or a joint. This adds what is missing.</summary>
        public void Add(Vector3 pull, Vector3 at)
        {
            (Vector3 force, Vector3 turn) = Pulls(pull, at);
            _body.AddForce(force - pull);
            _body.AddTorque(turn - Vector3.Cross(at - Centre, pull));
        }

        /// <summary>How easily that place gives way to a cable, with what <see cref="Add"/> does, 1/kg.</summary>
        public float Gives(Vector3 at, Vector3 along) => _core.Gives(In(at - Centre), In(along));

        /// <summary>The middle of body and wheels together, in the world.</summary>
        public Vector3 Whole => _body.position + Out(_core.Whole(_higher));
    }
}
