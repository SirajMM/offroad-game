#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial: the trailer let go with the cargo of a job on it. It stays, on the flat and on every road, also after a new start, and can be fetched again.</summary>
    internal partial class SaveCheck
    {
        private IEnumerator Parked()
        {
            Options.Set(Option.Trailer, 2);
            Fresh();
            yield return Restart();
            yield return Settle(1f);
            FindBehind();
            _setup.SetLogs(0); // the ones to practise with
            string told = "";
            void Listen() => Object.FindFirstObjectByType<TrailerUse>().Tell += text => told = text;
            Listen();

            foreach ((string where, int road, float nose) in new[] { ("on the flat", -1, 0f), ("on the forest road, nose up", 0, 1f), ("on the ridge, nose up", 2, 1f), ("on the ridge, nose down", 2, -1f), ("on the climb of sand, nose down", 3, -1f), ("on the climb of sand, nose up", 3, 1f) })
            {
                Job job = _run.jobs.All.First(j => j.Cargo.Id == (road == 3 ? "rock-samples" : "logs"));
                Find(road, nose, road == 3 ? 99f : 10.5f, out float x, out float z, out float yaw, out float steep);
                _run.GiveUp();
                yield return Behind(x, z, yaw);
                _run.Resume(job, true, 1f, 20f, 0, true);
                yield return Settle(3f);
                var use = Object.FindFirstObjectByType<TrailerUse>();
                float up = _behind.NoseUp, tips = _behind.TipsAt;
                told = "";
                use.Press();
                yield return Settle(6f);
                if (road == 3 && nose > 0f)
                {
                    _check.Report($"{where} it would tip over, so it is not let go, and the player is told", _behind.Locked && told == Texts.TooSteep && up > tips - 2f, $"nose {up:0} degrees up, tips at {tips:0}: {told}");
                    yield return Fallen(job, use);
                    continue;
                }
                Vector3 place = _behind.Body.position;
                Quaternion turn = _behind.Body.rotation;
                yield return Settle(10f);
                float crept = Vector3.Distance(place, _behind.Body.position);
                _check.Report($"let go {where} it stays, with its cargo", !_behind.Coupled && told == Texts.TrailerOff && crept < 0.01f && !_behind.OnItsTail && _run.LeftBehind && OnlyOn(job), $"road {steep * 100f:0} % steep, nose {up:0} degrees up, tips at {tips:0}, moved {crept * 1000f:0.0} mm in 10 s, {Where()}, {told}");

                // The truck drives off, the game ends, and it is all still there.
                place = _behind.Body.position;
                turn = _behind.Body.rotation;
                yield return Put(-50f, 100f, 0f, 3f);
                float whole = Whole;
                _save.SaveNow();
                yield return Restart();
                Listen();
                yield return Settle(4f);
                FindBehind();
                float away = Vector3.Distance(place, _behind.Body.position), turned = Quaternion.Angle(turn, _behind.Body.rotation);
                float ends = 99f;
                if (_run.Way != null) { Jobs.Way last = _run.Way[_run.Way.Count - 1]; ends = Vector2.Distance(new Vector2(last.X, last.Z), new Vector2(place.x, place.z)); }
                _check.Report($"after a new start it stands there {where}, with its cargo, and the way leads to it", !_behind.Coupled && away < MostMove && turned < MostTurn && _run.LeftBehind && _run.Delivery.Job?.Id == job.Id && OnlyOn(job) && Mathf.Abs(Whole - whole) < 1e-3f && whole > 0.98f && ends < 3f,
                    $"{away * 1000f:0.0} mm and {turned:0.00} degrees away, {Whole * 100f:0.0} % whole, {Where()}, the way ends {ends:0.0} m from it");
            }
            _run.GiveUp();
            yield return Brought();
            Options.Set(Option.Trailer, 0);
            Fresh();
            yield return Restart();
        }

        /// <summary>
        /// Lying on its side behind the truck, its ring this far from the hook once it is upright. One press sets it upright and onto the hook, up to TrailerController.Brings; further away, or with
        /// something in its way, it stands where it lay. So it does not hang on where it happened to slide to.
        /// </summary>
        private IEnumerator Brought()
        {
            var use = Object.FindFirstObjectByType<TrailerUse>();
            string told = "";
            use.Tell += text => told = text;
            Job job = _run.jobs.All.First(j => j.Cargo.Id == "rock-samples");
            foreach ((string where, int road) in new[] { ("on the flat", -1), ("on the climb of sand", 3) })
            foreach ((float far, bool blocked) in new[] { (-0.6f, false) /* its drawbar under the truck */, (0.5f, false), (1.0f, false), (1.8f, false), (2.4f, false), (3f, false), (1.8f, true) })
            {
                Find(road, 1f, 99f, out float x, out float z, out float yaw, out _);
                yield return Behind(x, z, yaw);
                _run.Resume(job, true, 1f, 20f, 0, true);
                yield return Settle(1f);
                _behind.Uncouple();
                Transform t = _behind.transform;
                float heading = t.eulerAngles.y;
                Vector3 back = Quaternion.Euler(0f, heading, 0f) * Vector3.back;
                Vector3 lay = t.position, truck = _body.position; // set upright from there it stands a little further down a slope, as it always did
                for (int i = 0; i < 20; i++)
                {
                    lay += back * (far - (far > 0f ? use.Away : Vector3.Dot(_behind.Eye - _truck.transform.TransformPoint(TrailerBuilder.Hitch), back)));
                    _behind.PutDown(lay, heading);
                }
                float ring = far > 0f ? use.Away : far;
                Vector3 stood = t.position;
                GameObject rock = null;
                if (blocked)
                {
                    // Beside the drawbar, in front of the deck: free where it lies, in the way 1.7 m further on.
                    rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rock.transform.SetPositionAndRotation(t.TransformPoint(new Vector3(0.9f, 0.9f, 3.5f)), t.rotation);
                    rock.transform.localScale = Vector3.one * 0.3f;
                    Physics.SyncTransforms();
                }
                _behind.Stand(lay, t.rotation * Quaternion.Euler(0f, 0f, 100f));
                TrailerUse.Offer offer = use.Now;
                told = "";
                use.Press();
                bool brings = far < 2.5f && !blocked, on = _behind.Coupled, stands = t.up.y > 0.8f;
                float gap = use.Away, turned = Mathf.Abs(Mathf.DeltaAngle(heading, t.eulerAngles.y)), shifted = Vector3.Distance(stood, t.position), pushed = Vector3.Distance(truck, _body.position);
                if (rock != null) Object.DestroyImmediate(rock);
                yield return Settle(brings ? 8f : 0.5f);
                float whole = Whole;
                _check.Report($"on its side {where}, ring {far:0.0} m from the hook{(blocked ? ", a rock in the way" : "")}: {(brings ? "upright and hooked up" : "upright there, and told to back up")}",
                    Mathf.Abs(ring - far) < 0.02f && offer == TrailerUse.Offer.StandUp && stands && on == brings && _behind.Locked == brings && turned < 1f && pushed < 0.001f
                    && (brings ? gap < 0.6f && whole > 0.95f && told == Texts.TrailerOn : shifted < 0.01f && told == string.Format(Texts.TrailerUpAway, gap.ToString("0.0"))),
                    $"ring {ring:0.00} m, then {gap:0.00}; moved {shifted:0.00} m, turned {turned:0.0} degrees, the truck moved {pushed * 1000f:0.0} mm; hooked {on}, held {_behind.Locked}, cargo {whole * 100f:0} % whole: {told}");
                if (road < 0 || blocked || brings) continue;

                // Up there it falls onto its tail again. However often one presses, that does not bring it down the slope.
                float most = 0f, slid = 0f;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 wheels = Wheels();
                    yield return Settle(4f);
                    slid += Vector3.Distance(wheels, Wheels());
                    wheels = Wheels();
                    use.Press();
                    yield return Settle(0.02f);
                    most = Mathf.Max(most, Vector3.Distance(wheels, Wheels()));
                }
                _check.Report("too far to be hooked up, it falls again; setting it upright does not move its wheels", most < 0.05f && !_behind.Coupled, $"up to {most * 100f:0.0} cm each of four times; between them it slid {slid:0.00} m by itself");
            }
            _run.GiveUp();
        }

        /// <summary>The middle of where its wheels stand, seen from above: upright they stand on the sand, before they were in it.</summary>
        private Vector3 Wheels()
        {
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < 4; i++) middle += _behind.Under(i) * 0.25f;
            middle.y = 0f;
            return middle;
        }

        private float Whole => _run.Delivery.State == null ? 0f : _run.Delivery.State.Condition;

        private bool OnlyOn(Job job) => _run.OnTrailer && _truck.load == 0f && Mathf.Abs(_behind.Load - job.Cargo.Mass) < 1f;

        /// <summary>The steepest piece of a road where truck and trailer stand on one slope, no steeper than this, degrees.</summary>
        private void Find(int road, float nose, float most, out float x, out float z, out float yaw, out float steep)
        {
            (x, z, yaw, steep) = (-50f, 60f, 0f, 0f);
            if (road < 0) return;
            Route r = _guide.land.Routes[road];
            float best = -1f, at = 0f;
            for (float along = 24f; along < r.Length - 24f; along += 1f)
            {
                float Grade(float a, float b) { r.Sample(a, out _, out float y0, out _, out _, out _); r.Sample(b, out _, out float y1, out _, out _, out _); return (y1 - y0) / (b - a); }
                float a0 = Grade(along - 7f, along), a1 = Grade(along, along + 7f), least = Mathf.Min(Mathf.Abs(a0), Mathf.Abs(a1));
                r.Sample(along - 9f, out _, out _, out _, out float bx, out float bz);
                r.Sample(along + 9f, out _, out _, out _, out float cx, out float cz);
                if (bx * cx + bz * cz < 0.985f) continue; // truck and trailer would not both be on the road
                if (a0 * a1 <= 0f || least <= best || Mathf.Atan(Mathf.Max(Mathf.Abs(a0), Mathf.Abs(a1))) * Mathf.Rad2Deg > most) continue;
                (best, at) = (least, a1 > 0f ? along : -along);
            }
            r.Sample(Mathf.Abs(at), out x, out _, out z, out float dx, out float dz);
            float way = Mathf.Sign(at) * nose; // along the road, or against it
            (yaw, steep) = (Mathf.Atan2(dx * way, dz * way) * Mathf.Rad2Deg, best);
        }

        /// <summary>Truck with the trailer on its hook, the middle of both here.</summary>
        private IEnumerator Behind(float x, float z, float yaw)
        {
            _behind.Uncouple();
            _behind.PutDown(new Vector3(-40f, 0f, 150f), 0f);
            Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 4.2f;
            yield return Put(x + ahead.x, z + ahead.z, yaw, 4f, true);
            _behind.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(4f);
            if (!_behind.Locked) _check.Report("the trailer hangs on the hook", false, $"at {x:0} {z:0}, {_behind.Gap:0.00} m");
        }

        /// <summary>RECOVER on a slope: the truck comes off the loaded trailer, which falls onto its tail. One press puts it upright and onto the hook.</summary>
        private IEnumerator Fallen(Job job, TrailerUse use)
        {
            foreach (bool recovers in new[] { true, false })
            {
                if (recovers) _input.Recover();
                else _behind.Uncouple(); // the truck stays: the ring goes up out of its reach
                yield return Settle(5f);
                bool tail = _behind.OnItsTail;
                float before = Whole, up = _behind.NoseUp;
                if (recovers) Picture("parked-on-its-tail");
                TrailerUse.Offer offer = use.Now;
                float away = use.Away;
                Vector3 truck = _body.position;
                use.Press();
                yield return Settle(6f);
                _check.Report(recovers ? "recovered on the steepest climb the truck comes off, the trailer falls onto its tail, and one press brings it back onto the hook with its cargo" : "come off there with the truck still in front of it, one press sets it upright and hooks it up", tail && _behind.Locked && OnlyOn(job) && before > 0.5f && Whole > before - 0.05f,
                    $"on its tail {tail}, nose {up:0} degrees up, ring {away:0.00} m from the hook, offered {offer}, {before * 100f:0} % whole, then {Whole * 100f:0}, hooked up {_behind.Locked}; parking brake {(_input.Switches.Handbrake ? "on" : "off")}, the truck went {Vector3.Distance(truck, _body.position):0.00} m in 6 s, at last {_body.linearVelocity.magnitude:0.00} m/s");
            }
        }
    }
}
#endif
