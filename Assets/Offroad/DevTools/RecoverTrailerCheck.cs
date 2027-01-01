#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Step R1 of the plan for recovery, on trial: the winch of the truck pulls the trailer. docs/plans/winch-moving.md. What two bodies on a cable must do is worked out without Unity in
    /// TwoOnACableTests; here with springs, wheels, ground and the solver of Unity.
    /// </summary>
    internal static class RecoverTrailerCheck
    {
        private const float X = -50f, Full = 4536f, High = 6f;

        private static DriveCheck _check;
        private static TruckController _truck;
        private static Winch _winch;
        private static TrailerUse _use;
        private static Rigidbody _body;
        private static GroundList _grounds;
        private static readonly List<GameObject> Things = new List<GameObject>();
        private static float _most, _flutter, _before, _last, _earlier;

        private static TrailerController Trailer => _use.Trailer;

        public static IEnumerator Run(DriveCheck check)
        {
            _check = check;
            _truck = Object.FindFirstObjectByType<TruckController>();
            _winch = _truck.GetComponent<Winch>();
            _body = _truck.GetComponent<Rigidbody>();
            _use = Object.FindFirstObjectByType<TrailerUse>();
            _grounds = Object.FindFirstObjectByType<TestTrack>().grounds.Copy();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;

            bool none = WinchAnchor.Moving.Count == 0;
            Options.Set(Option.Trailer, 1);
            yield return null;
            yield return Found(none);
            if (_truck.GivingTyres) yield return Falling();
            else yield return Weightless();
            foreach (float load in new[] { 0f, Full }) yield return Flat(load);
            foreach (float load in new[] { 0f, Full }) yield return OutOfMud(load);
            yield return Up("gravel", 20f, 0f);
            yield return Up("gravel", 20f, Full);
            yield return Up("gravel", 12f, 0f);
            yield return Up("gravel", 5f, 0f);
            yield return Up("ice", 20f, 0f);
            yield return Up("ice", 20f, Full);
            yield return LetGo();
            Options.Set(Option.Trailer, 0);
            Time.timeScale = 1f;
        }

        /// <summary>Which hook is offered from where, and that nothing is there without the trailer or while the truck tows it.</summary>
        private static IEnumerator Found(bool none)
        {
            var offered = new string[3];
            for (int k = 0; k < 2; k++)
            {
                yield return Place(0.3f, 0f);
                yield return Stand(new Vector3(X, 0f, 18f), k == 0 ? 180f : 0f, 0f, 2f);
                _winch.Search();
                foreach (WinchAnchor anchor in _winch.InReach) if (anchor.carrier != null) offered[k] += anchor.transform.localPosition.z > 0f ? "ring" : "tail";
            }
            Trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(0f, 2f);
            bool towed = Trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(0f, 3f);
            offered[2] = WinchAnchor.Moving.Count.ToString();
            Trailer.Uncouple();
            bool trees = true;
            foreach (WinchAnchor anchor in WinchAnchor.All) trees &= anchor.carrier == null;
            _check.Report("the hook that looks at the truck is offered, none on what it tows, and none without a trailer", none && offered[0] == "ring" && offered[1] == "tail" && towed && offered[2] == "0" && WinchAnchor.Moving.Count == 2 && trees,
                $"in front of it {offered[0]}, behind it {offered[1]}, towed {offered[2]}, let go again {WinchAnchor.Moving.Count}");
        }

        /// <summary>Both in the air without weight, so that nothing but the cable acts: the middle of both stays where it is, and the pull is even, also from the side.</summary>
        private static IEnumerator Weightless()
        {
            var ends = new List<string>();
            bool good = true;
            foreach (float load in new[] { 0f, Full })
            foreach (float yaw in new[] { 180f, 250f })
            {
                yield return Place(0.3f, 0f);
                Trailer.SetLoad(load);
                Trailer.Stand(new Vector3(X, 60f, 20f), Quaternion.Euler(0f, yaw, 0f));
                _body.useGravity = Trailer.Body.useGravity = false;
                _body.position = _truck.transform.position = new Vector3(X, 60f, 0f);
                _body.rotation = _truck.transform.rotation = Quaternion.identity;
                _body.linearVelocity = _body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
                bool hooked = Hook();
                Vector3 middle = Middle();
                float lightest = float.MaxValue;
                Begin();
                for (int i = 0; i < 300; i++)
                {
                    yield return Drive(1f, 0.01f);
                    Vector3 along = _winch.Pull.normalized;
                    if (_winch.Tension > 0f) lightest = Mathf.Min(lightest, 1f / (Winch.Gives(_body, _winch.PullPoint, along) + Winch.Gives(Trailer.Body, _winch.HookPoint, along)));
                }
                float drift = Vector3.Distance(Middle(), middle);
                good &= hooked && drift < 0.002f && _flutter < 1500f && _most > 10000f;
                ends.Add($"{Trailer.Body.mass / 1000f:0.0} t at {yaw - 180f:0} degrees: {drift * 1000f:0.00} mm, pull up to {_most / 1000f:0} kN and {_flutter:0} N up and down, gives way like {lightest:0} kg");
                _winch.Unhook();
                _body.useGravity = Trailer.Body.useGravity = true;
            }
            _check.Report("without weight and ground the middle of truck and trailer stays where it is, and the pull does not flutter", good, string.Join("; ", ends));
        }

        /// <summary>
        /// The same on tyres that give way. Their wheels have a weight of their own, which no switch of Unity's takes away, so everything falls, without air: the middle of both has to be where the same steps of free fall bring it. Also with a cable that
        /// pulls far up or down: what the winch adds along the springs is made good by the wheels only, which hang on them.
        /// </summary>
        private static IEnumerator Falling()
        {
            var ends = new List<string>();
            bool good = true;
            float air = _truck.dragArea;
            foreach (float load in new[] { 0f, Full })
            foreach ((float yaw, float higher) in new[] { (180f, 99f), (180f, 0f), (250f, 0f), (180f, 12f), (180f, -12f), (250f, 12f), (250f, -12f) })
            {
                bool pulls = higher < 50f; // once without a cable: what the check itself is off by
                TouchNote settles = _body.gameObject.AddComponent<TouchNote>();
                float placed = Time.fixedTime;
                yield return Place(0.3f, 0f);
                Object.Destroy(settles);
                string stood = $"placed at {placed:0.00} s, touched {settles.What}, then moved {_body.linearVelocity.y * 1000f:0.0} mm/s up and turned {_body.angularVelocity.x * 1000f:0.0} {_body.angularVelocity.y * 1000f:0.0} {_body.angularVelocity.z * 1000f:0.0} mrad/s";
                _truck.dragArea = 0f;
                Trailer.SetLoad(load);
                Trailer.Stand(new Vector3(X, 100f + (pulls ? higher : 0f), 20f), Quaternion.Euler(0f, yaw, 0f));
                _body.position = _truck.transform.position = new Vector3(X, 100f, 0f);
                _body.rotation = _truck.transform.rotation = Quaternion.identity;
                _body.linearVelocity = _body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
                // The body rests now; the truck's wheels may not. The trailer gets new ones in its first step.
                var lifted = new FallTrace(_truck, _truck.Weight);
                string liftedWith = $"lifted off the ground the truck {lifted.Stands(0f)}; {stood}";
                // So fast both go together from the beginning on. Anything that comes on top of it or is lost, from here on, is an error.
                Vector3 had = lifted.Began(0f) / (_body.mass + Trailer.Body.mass);
                lifted.End();
                // First the springs let go and the wheels come to hang, which shakes the cable and is not what is asked here.
                const int Lets = 50;
                FallTrace truckFalls = null, trailerFalls = null;
                for (int i = 0; i < Lets; i++)
                {
                    yield return Drive(0f, 0.01f);
                    // From the first step on they have their wheels.
                    if (i == 0) (truckFalls, trailerFalls) = (new FallTrace(_truck, _truck.Weight), new FallTrace(Trailer, Trailer.Weight));
                    truckFalls.Step(Vector3.zero);
                    trailerFalls.Step(Vector3.zero);
                }
                string truckStood = $"when hooked the truck {truckFalls.Stands(Lets * Time.fixedDeltaTime)}", trailerStood = $"when hooked the trailer {trailerFalls.Stands(Lets * Time.fixedDeltaTime)}";
                // The same when the cable comes, only told: it has to be what they had.
                Vector3 began = (truckFalls.Began(Lets * Time.fixedDeltaTime) + trailerFalls.Began(Lets * Time.fixedDeltaTime)) / (_body.mass + Trailer.Body.mass);
                bool hooked = !pulls || Hook();
                Vector3 middle = MiddleWithWheels(), falls = Physics.gravity * (Lets * Time.fixedDeltaTime), part = Vector3.zero;
                float steep = 0f, pulled = 0f;
                var way = new List<string>(); // where it goes wrong, if it does
                bool ground = false;
                TouchNote truckTouches = _body.gameObject.AddComponent<TouchNote>(), trailerTouches = Trailer.gameObject.AddComponent<TouchNote>();
                Begin();
                for (int i = 0; i < 300; i++)
                {
                    yield return Drive(1f, 0.01f);
                    falls += Physics.gravity * Time.fixedDeltaTime;
                    part += (falls + had) * Time.fixedDeltaTime;
                    if (_winch.Tension > 0f) steep = Mathf.Max(steep, Mathf.Abs(Vector3.Dot(_winch.Pull, _body.rotation * Vector3.up)) / 1000f);
                    pulled += _winch.Tension * Time.fixedDeltaTime;
                    truckFalls.Step(_winch.Pull);
                    trailerFalls.Step(-_winch.Pull);
                    foreach (Wheel w in _truck.Wheels) ground |= w.Grounded;
                    foreach (Wheel w in Trailer.Wheels) ground |= w.Grounded;
                    if (i % 25 != 24) continue;
                    Vector3 off = (MiddleWithWheels() - middle - part) * 1000f, a = Quaternion.Inverse(_body.rotation) * _body.angularVelocity, b = Quaternion.Inverse(Trailer.Body.rotation) * Trailer.Body.angularVelocity;
                    way.Add($"{(i + 1) * 0.01f:0.00} s {off.x:0.00} {off.y:0.00} {off.z:0.00} mm, pulled {pulled:0} N s, truck turns {a.x:0.000} {a.y:0.000} {a.z:0.000}, trailer {b.x:0.000} {b.y:0.000} {b.z:0.000}, up gained out of nothing: truck {truckFalls.Left.y:0.0} N s, of it by Unity itself {truckFalls.Unity.y:0.0}, trailer {trailerFalls.Left.y:0.0} and {trailerFalls.Unity.y:0.0}");
                }
                float drift = Vector3.Distance(MiddleWithWheels(), middle + part), fromRest = Vector3.Distance(MiddleWithWheels(), middle + part - had * (300 * Time.fixedDeltaTime));
                string start = $" (counted from rest {fromRest * 1000f:0.00}; the truck's wheels had {had.y * (_body.mass + Trailer.Body.mass):0.0} N s when it was lifted, {had.y * 1000f:0.00} mm/s for both, when hooked {began.y * 1000f:0.00})";
                Debug.Log($"DRIVECHECK TRACE {Trailer.Body.mass / 1000f:0.0} t at {yaw - 180f:0} degrees, {higher:0} m higher, start: {liftedWith}");
                if (drift >= 0.002f)
                {
                    way.InsertRange(0, new[] { truckStood, trailerStood });
                    foreach (string step in truckFalls.Told()) way.Add("truck: " + step);
                    foreach (string step in trailerFalls.Told()) way.Add("trailer: " + step);
                    way.Add($"the truck touched {truckTouches.What}, the trailer {trailerTouches.What}, a wheel felt ground: {ground}");
                    // A line each: whoever collects the lines of a run may cut long ones.
                    for (int i = 0; i < way.Count; i++) Debug.Log($"DRIVECHECK TRACE {Trailer.Body.mass / 1000f:0.0} t at {yaw - 180f:0} degrees, {higher:0} m higher, {i:00}: {way[i]}");
                }
                truckFalls.End();
                trailerFalls.End();
                Object.Destroy(truckTouches);
                Object.Destroy(trailerTouches);
                good &= hooked && drift < 0.002f && _flutter < 1500f && (_most > 10000f || !pulls);
                ends.Add(!pulls ? $"{Trailer.Body.mass / 1000f:0.0} t without a cable: {drift * 1000f:0.00} mm{start}" : $"{Trailer.Body.mass / 1000f:0.0} t at {yaw - 180f:0} degrees, {higher:0} m higher: {drift * 1000f:0.00} mm{start}, pull up to {_most / 1000f:0} kN, along the truck's springs {steep:0}, and {_flutter:0} N up and down");
                _winch.Unhook();
                _truck.dragArea = air;
            }
            _check.Report("in free fall the middle of truck and trailer falls as if there were no cable, and the pull does not flutter", good, string.Join("; ", ends));
        }

        /// <summary>What a body bumped into while this was on it.</summary>
        private class TouchNote : MonoBehaviour
        {
            public string What { get; private set; } = "nothing";
            private void OnCollisionEnter(Collision hit) => What = $"{hit.collider.name} at {Time.fixedTime:0.00} s";
        }

        /// <summary>Of the bodies and of each wheel where it is. Unity's middle is not that, <see cref="GivingBody"/>.</summary>
        private static Vector3 MiddleWithWheels() => (_truck.Weight.Whole * _body.mass + Trailer.Weight.Whole * Trailer.Body.mass) / (_body.mass + Trailer.Body.mass);

        private static Vector3 Middle() => (_body.worldCenterOfMass * _body.mass + Trailer.Body.worldCenterOfMass * Trailer.Body.mass) / (_body.mass + Trailer.Body.mass);

        private static IEnumerator Flat(float load)
        {
            yield return Place(0.3f, 0f);
            yield return Stand(new Vector3(X, 0f, 24f), 180f, load, 3f);
            Vector3 truck = _body.position, trailer = Trailer.Body.position;
            bool hooked = Hook();
            Begin();
            yield return Drive(1f, 6f);
            if (load > 0f) { _winch.DrawCable(); _check.TakePicture("recover-1-flat", new Vector3(X - 8f, 3.5f, 9f), new Vector3(X, 1f, 9f)); }
            yield return Drive(1f, 16f);
            float left = Vector3.Distance(_winch.PullPoint, _winch.HookPoint), moved = Vector3.Distance(_body.position, truck);
            _winch.Unhook();
            Vector3 at = Trailer.Body.position;
            yield return Drive(0f, 4f);
            float rolls = Vector3.Distance(at, Trailer.Body.position);
            _check.Report($"on the flat the trailer of {Trailer.Body.mass / 1000f:0.0} t comes to the truck and not the truck to it", hooked && moved < 0.05f && trailer.z - at.z > 8f && left > 2f && left < 3.2f && rolls < 0.1f && _flutter < 3000f,
                $"trailer {trailer.z - at.z:0.0} m, truck {moved * 100f:0.0} cm, {left:0.0} m left, {rolls * 100f:0.0} cm after it was let go; {Told()}");
        }

        private static IEnumerator OutOfMud(float load)
        {
            Block(new Vector3(X, -0.4f, 26f), new Vector3(10f, 1f, 14f), Quaternion.identity, "deep-mud");
            yield return Place(0.3f, 0f);
            yield return Stand(new Vector3(X, 0.1f, 27f), 180f, load, 8f);
            float sunk = 0f, needs = 0f;
            foreach (Wheel w in Trailer.Wheels) { sunk = Mathf.Max(sunk, w.Sink); needs += w.Surface.RollingResistance * w.Load; }
            Vector3 truck = _body.position, trailer = Trailer.Body.position;
            bool hooked = Hook();
            Begin();
            yield return Drive(1f, 5f);
            if (load > 0f) { _winch.DrawCable(); _check.TakePicture("recover-2-mud", new Vector3(X - 8f, 3.5f, 14f), new Vector3(X, 1f, 17f)); }
            yield return Drive(1f, 25f);
            float came = trailer.z - Trailer.Body.position.z, moved = Vector3.Distance(_body.position, truck);
            _winch.Unhook();
            _check.Report($"it comes out of deep mud, {Trailer.Body.mass / 1000f:0.0} t", hooked && sunk > 0.1f && came > 8f && moved < 0.3f, $"was {sunk * 100f:0} cm deep, came {came:0.0} m, truck {moved * 100f:0.0} cm; rolling alone asks for {needs / 1000f:0} kN; {Told()}");
            Clear();
        }

        /// <summary>The truck stands on a level place above a slope, the trailer on the slope. Whether the truck holds is worked out beforehand.</summary>
        private static IEnumerator Up(string under, float slope, float load)
        {
            float steep = slope * Mathf.Deg2Rad, length = High / Mathf.Sin(steep) + 4f;
            Quaternion down = Quaternion.Euler(slope, 0f, 0f);
            Vector3 edge = new Vector3(X, High, 0f), along = down * Vector3.forward, up = down * Vector3.up;
            Block(new Vector3(X, High * 0.5f, -12f), new Vector3(12f, High, 24f), Quaternion.identity, under);
            Block(edge + along * (length * 0.5f) - up * 0.5f, new Vector3(12f, 1f, length), down, "gravel");
            // Weight along the slope and what rolling takes, against what all six locked wheels can hold.
            float mass = 4594f + load, asks = mass * Mathx.Gravity * (Mathf.Sin(steep) + _grounds.Get("gravel").RollingResistance * Mathf.Cos(steep)), grip = _grounds.Get(under).Grip * _body.mass * Mathx.Gravity;
            bool slides = asks > grip;
            yield return Place(High + 0.3f, -5f);
            yield return Stand(edge + along * 14.5f, 180f, load, 4f);
            Vector3 truck = _body.position, trailer = Trailer.Body.position;
            yield return Drive(0f, 3f);
            float before = Vector3.Distance(Trailer.Body.position, trailer);
            bool hooked = Hook();
            yield return Drive(0f, 2f);
            float loose = Vector3.Distance(Trailer.Body.position, trailer);
            Begin();
            float farthest = 0f, start = _body.position.z, steady = 0f;
            for (int i = 0; i < 400 && farthest < 3f; i++)
            {
                yield return Drive(1f, 0.01f);
                farthest = Mathf.Max(farthest, _body.position.z - start);
                if (i >= 200) steady = _winch.Tension;
            }
            _winch.DrawCable();
            _check.TakePicture($"recover-3-{under}-{load:0}", new Vector3(X - 13f, High + 3f, 8f), new Vector3(X, High - 1.5f, 4f));
            float came = Vector3.Dot(trailer - Trailer.Body.position, along), small = Trailer.JockeyResistance;
            string what = $"the calculation: {asks / 1000f:0.0} kN asked, {grip / 1000f:0.0} kN of grip; truck {farthest:0.00} m, trailer {came:0.00} m up; before it was hooked it moved {before * 100f:0.0} cm, on the loose cable {loose * 100f:0.0}; {Told()}, {steady / 1000f:0.0} kN steady; the small wheel takes {small:P0} of what is on it";
            string name = $"up {slope:0} degrees, {mass / 1000f:0.0} t, the truck on {under}";
            if (slides)
            {
                _check.Report($"{name}: the truck slides, and nothing else holds it", hooked && farthest > 0.5f && loose < 0.1f, what);
                _winch.Unhook();
                Clear();
                yield break;
            }
            // Held, let down a little, held again, and let go: then its own brakes have it.
            Vector3 at = Trailer.Body.position;
            yield return Drive(0f, 4f);
            float held = Vector3.Distance(at, Trailer.Body.position);
            at = Trailer.Body.position;
            Vector3 stood = _body.position;
            Begin();
            float lets = slope < 10f ? 6f : slope < 15f ? 4f : 2f; // s; on a gentle slope it takes longer to get going
            yield return Drive(-1f, lets);
            float lowered = Vector3.Dot(Trailer.Body.position - at, along);
            yield return Drive(0f, 1f);
            float dragged = Vector3.Distance(stood, _body.position);
            string caught = Told();
            at = Trailer.Body.position;
            _winch.Unhook();
            yield return Drive(0f, 2f); // its brakes need 0.3 s to close, and then have to stop it
            float rolled = Vector3.Distance(at, Trailer.Body.position);
            at = Trailer.Body.position;
            float trod = 0f;
            for (int i = 0; i < 400; i++)
            {
                yield return Drive(0f, 0.01f);
                trod += Trailer.Wheels[2].VelLong * Time.fixedDeltaTime;
            }
            float brakes = Vector3.Distance(at, Trailer.Body.position);
            _check.Report($"{name}: the truck holds and the trailer comes, is held, let down and left standing", hooked && farthest < 0.1f && came > 1f && before < 0.1f && loose < 0.1f && held < 0.15f && lowered > 1f && lowered < lets * 1.3f && dragged < 0.3f && rolled < 0.6f && brakes < 0.02f && steady < asks + 2000f, // a leg that drags took 6 kN more
                $"{what}; held {held * 100f:0.0} cm, let down {lowered:0.0} m in {lets:0} s, the truck {dragged * 100f:0.0} cm, {caught}; let go it rolled {rolled * 100f:0.0} cm, then in 4 s {brakes * 100f:0.0} cm, on its rear wheel {Mathf.Abs(trod) * 100f:0.00}; its nose is {Trailer.NoseUp:0.0} degrees up");
            Clear();
        }

        /// <summary>Set down elsewhere, coupled or switched off, the cable is gone and pulls nothing.</summary>
        private static IEnumerator LetGo()
        {
            yield return Place(0.3f, 0f);
            yield return Stand(new Vector3(X, 0f, 18f), 180f, 0f, 2f);
            bool hooked = Hook();
            yield return Drive(1f, 2f);
            // For a second: on the flat it rolls a little faster than the drum now and then, and the cable does not pull at that moment. Held it is all the time.
            bool pulls = false, held = true;
            for (int i = 0; i < 100; i++)
            {
                yield return Drive(1f, 0.01f);
                pulls |= _winch.Tension > 0f;
                held &= Trailer.OnCable;
            }
            pulls &= held;
            Trailer.PutDown(new Vector3(X + 10f, 0f, 30f), 0f);
            bool free = !_winch.Hooked && _winch.Tension == 0f && !Trailer.OnCable;
            yield return Drive(1f, 2f);
            Trailer.PutDown(new Vector3(X, 0f, 18f), 180f);
            yield return Drive(0f, 2f);
            hooked &= Hook();
            yield return Drive(1f, 2f);
            Vector3 hook = _winch.HookPoint;
            string word = _winch.Restore(_winch.Anchor.transform.position, hook, _winch.Length, new float[0]);
            Options.Set(Option.Trailer, 0);
            yield return null;
            yield return Drive(1f, 1f);
            _check.Report("set down elsewhere or switched off, the trailer is off the cable", hooked && pulls && free && !_winch.Hooked && _winch.Pull == Vector3.zero && WinchAnchor.Moving.Count == 0 && _body.linearVelocity.magnitude < 0.05f, $"pulled {pulls}, free {free}");
            _check.Report("a saved game does not find it again, and says so", word != null, word ?? "it was hooked");
        }

        private static bool Hook()
        {
            foreach (WinchAnchor anchor in WinchAnchor.Moving)
                if (Vector3.Dot(anchor.transform.forward, _winch.PullPoint - anchor.transform.position) > 0f) return _winch.Hook(anchor) && _winch.Moves;
            return false;
        }

        private static void Begin() => _most = _flutter = _before = _last = _earlier = 0f;

        private static string Told() => $"pull up to {_most / 1000f:0} kN, {_flutter:0} N up and down between steps";

        private static IEnumerator Place(float height, float z)
        {
            _winch.Unhook();
            _truck.MoveTo(new Vector3(X, height, z), 0f);
            yield return Drive(0f, 3f);
        }

        private static IEnumerator Stand(Vector3 at, float yaw, float load, float seconds)
        {
            Trailer.SetLoad(load);
            Trailer.PutDown(at, yaw);
            yield return Drive(0f, seconds);
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        /// <summary>Nobody drives; the player holds only the button of the winch, or none.</summary>
        private static IEnumerator Drive(float reel, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = _winch.Assist(new DriverInput { Handbrake = !_winch.Hooked });
                yield return Next;
                float pull = _winch.Tension, step = pull - _before;
                if (step * _last < 0f && pull > 0f && _before > 0f && _earlier > 0f) _flutter = Mathf.Max(_flutter, Mathf.Min(Mathf.Abs(step), Mathf.Abs(_last)));
                (_earlier, _before, _last) = (_before, pull, step);
                _most = Mathf.Max(_most, pull);
            }
        }

        private static void Block(Vector3 at, Vector3 size, Quaternion turn, string ground)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetPositionAndRotation(at, turn);
            block.transform.localScale = size;
            block.AddComponent<SurfaceZone>().surface = _grounds.Get(ground);
            Things.Add(block);
        }

        private static void Clear()
        {
            foreach (GameObject thing in Things) { thing.SetActive(false); Object.Destroy(thing); }
            Things.Clear();
        }
    }
}
#endif
