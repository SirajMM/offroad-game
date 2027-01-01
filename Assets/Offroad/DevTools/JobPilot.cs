#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Drives a job as anyone would: along the roads, round the corners of the field, slower before bends, in low gear where it gets no further. Only by pedals and wheel.</summary>
    internal class JobPilot
    {
        private readonly TruckController _truck;
        private readonly DeliveryRun _run;
        private readonly Stop _to;
        private readonly List<Vector2> _line = new List<Vector2>(); // points every half metre
        private float _low;
        private int _turning; // 1 forwards, -1 backwards, 0 the way lies ahead
        private float _turned, _still, _side;
        private Vector2 _from;

        public int At { get; private set; }
        public int Points => _line.Count;
        public float Clock { get; private set; }
        /// <summary>Seconds without getting on.</summary>
        public float Stuck { get; private set; }
        public bool There => At > _line.Count - 14 && _to.Near(_truck.transform.position.x, _truck.transform.position.z);

        /// <summary>With a trailer it never backs up: where the way lies behind, it drives a circle towards the middle of the field.</summary>
        public bool Tows;

        /// <param name="route">The one the truck is on, or -1.</param>
        /// <param name="ahead">See <see cref="Jobs.Path(float, float, int, float, Stop, List{Jobs.Way}, int)"/>.</param>
        public JobPilot(TruckController truck, DeliveryRun run, float x, float z, int route, float along, Stop to, int ahead = 0)
        {
            (_truck, _run, _to) = (truck, run, to);
            var way = new List<Jobs.Way>();
            run.jobs.Path(x, z, route, along, to, way, ahead);
            for (int i = 1; i < way.Count; i++)
            {
                Vector2 a = new Vector2(way[i - 1].X, way[i - 1].Z), b = new Vector2(way[i].X, way[i].Z);
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
                for (int k = 0; k < steps; k++) _line.Add(Vector2.Lerp(a, b, k / (float)steps));
            }
            _line.Add(new Vector2(way[way.Count - 1].X, way[way.Count - 1].Z));
        }

        /// <summary>Which way the road leaves, degrees.</summary>
        public float Yaw { get { Vector2 start = _line[Mathf.Min(6, _line.Count - 1)] - _line[0]; return Mathf.Atan2(start.x, start.y) * Mathf.Rad2Deg; } }

        /// <summary>The way lies behind: turns round in several moves, with nose and tail over the road and its lay-by, towards the side that has more room. True while it does.</summary>
        private bool Turn(Vector2 at, float angle, float v)
        {
            const float most = 150f; // s
            Transform t = _truck.transform;
            float Off(float right, float ahead) { Vector3 p = t.TransformPoint(right, 0f, ahead); return _run.land.FromRoad(p.x, p.z); }
            if (_turning == 0)
            {
                if (Mathf.Abs(angle) < 80f || _turned > most) return false;
                (_turning, _from, _still) = (1, at, 0f);
                float right = Off(6f, 2f), left = Off(-6f, 2f);
                _side = Mathf.Abs(right - left) < 0.5f ? Mathf.Sign(angle) : right < left ? 1f : -1f;
            }
            if (Mathf.Abs(angle) < 35f || _turned > most) { _turning = 0; return false; }
            _turned += Time.fixedDeltaTime;
            Clock += Time.fixedDeltaTime;
            Stuck = 0f;
            _still = Mathf.Abs(v) < 0.15f ? _still + Time.fixedDeltaTime : 0f;
            float gone = (at - _from).magnitude;
            bool edge = Off(0f, _turning > 0 ? 3.4f : -4.4f) > 0.9f && gone > 0.4f;
            if (v * _turning > 0f && (edge || gone > 7f) || _still > 1.5f) (_turning, _from, _still) = (-_turning, at, 0f);
            _truck.SteerInput = _side * _turning;
            float gap = 1.1f * _turning - v;
            _truck.Input = new DriverInput { Drive = Mathf.Clamp(gap * 0.9f, -0.8f, 0.8f), AllWheelDrive = true, Mode = GearMode.Low };
            return true;
        }

        /// <summary>The way lies behind, with a trailer: full lock at walking pace until it lies ahead. Only the field has room for that.</summary>
        private bool Circle(float angle, float v)
        {
            if (_turning == 0)
            {
                if (Mathf.Abs(angle) < 70f) return false;
                _turning = 1;
                Vector3 middle = _truck.transform.InverseTransformPoint(new Vector3(0f, 0f, 80f));
                _side = Mathf.Abs(middle.x) > 20f ? Mathf.Sign(middle.x) : Mathf.Sign(angle);
            }
            if (Mathf.Abs(angle) < 25f) { _turning = 0; return false; }
            Clock += Time.fixedDeltaTime;
            Stuck = Mathf.Abs(v) < 0.15f ? Stuck + Time.fixedDeltaTime : 0f;
            _truck.SteerInput = _side;
            _truck.Input = new DriverInput { Drive = Mathf.Clamp((2.2f - v) * 0.9f, -0.6f, 0.9f), Mode = GearMode.Auto };
            return true;
        }

        private bool _told;

        /// <summary>Once before each physics step.</summary>
        public void Steer()
        {
            Transform t = _truck.transform;
            Vector2 p = new Vector2(t.position.x, t.position.z);
            if (!_told && t.up.y < 0.75f) // once it fell over and nobody had written down where: docs/plans/bending-tyres.md
            {
                _told = true;
                Place at = _run.land.At(p.x, p.y);
                Debug.Log($"DRIVECHECK the driver of the test tips over at {p.x:0.0} {p.y:0.0}: route {at.Route}, {at.Along:0} m along, {at.Offset:0.0} m beside its middle, {_truck.Speed:0.0} m/s, steering {_truck.SteerInput:0.00}, {Clock:0.0} s after it began");
            }
            int best = At;
            float nearest = float.MaxValue;
            for (int i = At; i < Mathf.Min(_line.Count, At + 24); i++)
                if ((_line[i] - p).sqrMagnitude < nearest) { nearest = (_line[i] - p).sqrMagnitude; best = i; }
            Stuck = best > At ? 0f : Stuck + Time.fixedDeltaTime;
            At = best;
            float v = _truck.Speed;
            Vector2 goal = _line[Mathf.Min(_line.Count - 1, At + Mathf.RoundToInt((5.5f + v * 0.7f) * 2f))];
            Vector3 rear = t.TransformPoint(0f, 0f, -1.95f), aim = t.InverseTransformDirection(new Vector3(goal.x - rear.x, 0f, goal.y - rear.z));
            float wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(Mathf.Atan2(aim.x, aim.z)) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            float off = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            if (Tows ? Circle(off, v) : Turn(p, off, v)) return;
            Place place = _run.land.At(t.position.x, t.position.z);
            bool field = place.Road <= 0f;
            float cruise = field ? 7f : _run.land.Routes[place.Route].Ground == Ground.Rock ? 2.6f : 4.5f;
            float speed = Mathf.Lerp(cruise, 2f, Mathf.Abs(wanted) / 25f);
            // Slows down in time for a bend or the goal.
            Vector2 later = _line[Mathf.Min(_line.Count - 1, At + 36)] - _line[Mathf.Min(_line.Count - 1, At + 30)], here = _line[Mathf.Min(_line.Count - 1, At + 4)] - _line[Mathf.Max(0, At - 2)];
            if (later.sqrMagnitude > 0.1f && Vector2.Angle(later, here) > 40f) speed = Mathf.Min(speed, 3f);
            speed = Mathf.Min(speed, 1f + (_line.Count - At) * 0.5f * 0.25f);
            float gap = speed - v;
            _low = gap > speed * 0.7f && Clock > 4f ? 6f : _low - Time.fixedDeltaTime;
            bool slow = _low > 0f;
            _truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
            _truck.Input = new DriverInput { Drive = Mathf.Clamp(gap * 0.9f, v > 1.5f ? -0.6f : 0f, 1f), AllWheelDrive = !field, DiffLock = slow && !field, Mode = slow ? GearMode.Low : GearMode.Auto };
            Clock += Time.fixedDeltaTime;
        }
    }
}
#endif
