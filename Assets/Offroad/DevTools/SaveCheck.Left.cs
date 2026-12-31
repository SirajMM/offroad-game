#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial: the trailer on the large map, step M3 of docs/plans/map-cells.md. Left at a road while the truck is far away it keeps the ground under it, also after a new start, and can be fetched.
    /// So does anything else that asks for ground, wherever it rolls; and without asking it falls, or this test would prove nothing.
    /// </summary>
    internal partial class SaveCheck
    {
        private IEnumerator Left()
        {
            Options.Set(Option.LargeMap, 1);
            Options.Set(Option.Trailer, 1);
            yield return Restart();
            yield return Settle(2f);
            FindBehind();
            WorldStream stream = _guide.stream;
            _check.Report("there is a trailer on the large map, and ground is kept for it", stream != null && _behind != null && stream.Holds == 1 && Stands(_behind.Body), _behind == null ? "none" : $"{_behind.transform.position:0.0}");

            // Two places on the longest road, as far apart as it goes.
            Route road = _guide.land.Routes[0];
            foreach (Route r in _guide.land.Routes) if (r.Length > road.Length) road = r;
            const float near = 300f;
            road.Sample(near, out float ax, out _, out float az, out float adx, out float adz);
            float far = near, apart = 0f;
            for (float along = 0f; along < road.Length - 100f; along += 25f)
            {
                road.Sample(along, out float x, out _, out float z, out _, out _);
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(ax, az));
                if (d > apart) (far, apart) = (along, d);
            }
            road.Sample(far, out float bx, out _, out float bz, out float bdx, out float bdz);

            yield return PutOn(ax, az, adx, adz);
            _behind.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Settle(2f);
            bool hooked = _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(3f);
            Vector3 before = _behind.Body.position;
            yield return Drive(new DriverInput { Drive = 0.5f, AllWheelDrive = true, Mode = GearMode.Low }, 8f);
            yield return Drive(new DriverInput { Handbrake = true, AllWheelDrive = true, Mode = GearMode.Low }, 3f);
            float towed = Vector3.Distance(before, _behind.Body.position);
            _check.Report("it is towed there", hooked && _behind.Locked && towed > 8f && Stands(_behind.Body), $"{towed:0.0} m");

            Seen("left-1-towed", _behind.Body.position);

            _behind.Uncouple();
            yield return Settle(4f);
            Vector3 left = _behind.Body.position;
            Quaternion turned = _behind.Body.rotation;
            int with = stream.Pieces;
            yield return PutOn(bx, bz, bdx, bdz);
            for (int i = 0; i < 300 && !stream.Whole; i++) yield return null;
            yield return Settle(20f);
            float away = Vector3.Distance(_truck.transform.position, _behind.Body.position);
            _check.Report("left behind it stays where it is while the truck is far away", away > 700f && Vector3.Distance(left, _behind.Body.position) < MostMove && Quaternion.Angle(turned, _behind.Body.rotation) < MostTurn && Stands(_behind.Body),
                $"{Vector3.Distance(left, _behind.Body.position) * 1000f:0.0} mm in 20 s, the truck {away:0} m away, {stream.Pieces} squares, {with} beside it");

            Seen("left-2-alone", _behind.Body.position);
            left = _behind.Body.position;
            Vector3 truck = _body.position;
            _save.SaveNow();
            yield return Restart();
            yield return Settle(4f);
            FindBehind();
            stream = _guide.stream;
            _check.Report("after a new start both stand there", stream.Holds == 1 && !_behind.Coupled && Vector3.Distance(left, _behind.Body.position) < MostMove && Vector3.Distance(truck, _body.position) < MostMove && Stands(_behind.Body),
                $"trailer {Vector3.Distance(left, _behind.Body.position) * 1000f:0.0} mm, truck {Vector3.Distance(truck, _body.position) * 1000f:0.0} mm");

            yield return Rolls(stream);

            // Fetched: the truck stands before it again, a little further on, and the trailer is drawn to the hook by hand.
            Vector3 way = _behind.transform.forward, eye = _behind.Eye;
            float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            Vector3 stand = eye - Quaternion.Euler(0f, yaw, 0f) * TrailerBuilder.Hitch;
            yield return PutOn(stand.x, stand.z, way.x, way.z);
            float gap = Vector3.Distance(_truck.transform.TransformPoint(TrailerBuilder.Hitch), _behind.Eye);
            hooked = _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(4f);
            _check.Report("it can be fetched", hooked && _behind.Locked && Stands(_behind.Body), $"{gap * 100f:0} cm from ring to hook, now {_behind.Gap * 1000f:0} mm");

            Options.Set(Option.Trailer, 0);
            yield return null;
            yield return Settle(0.5f);
            _check.Report("switched off, no ground is kept", stream.Holds == 0, "");
            Options.Set(Option.LargeMap, 0);
            Fresh();
            yield return Restart();
        }

        /// <summary>A picture to look at, from the side and a little above. For this one picture only; the camera of the truck takes itself back.</summary>
        private void Seen(string name, Vector3 what)
        {
            Transform eye = Camera.main.transform;
            eye.position = what + Quaternion.Euler(0f, _behind.transform.eulerAngles.y + 50f, 0f) * Vector3.forward * 14f + Vector3.up * 4f;
            eye.LookAt(what + Vector3.up * 0.5f);
            QualityCheck.Look(Path.GetDirectoryName(_folder), name);
        }

        /// <summary>Anything that rolls away far from the truck, here a ball of one tonne on the steepest of some places: with ground kept, and without.</summary>
        private IEnumerator Rolls(WorldStream stream)
        {
            Land land = _guide.land;
            Vector3 at = Vector3.zero, truck = _body.position;
            float steepest = 0f;
            var random = new System.Random(8);
            for (int i = 0; i < 4000; i++)
            {
                float x = (float)random.NextDouble() * 1600f - 800f, z = (float)random.NextDouble() * 1600f - 700f;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(truck.x, truck.z)) < 500f) continue;
                float fall = Mathf.Abs(land.Height(x + 60f, z) - land.Height(x - 60f, z)) / 120f + Mathf.Abs(land.Height(x, z + 60f) - land.Height(x, z - 60f)) / 120f;
                if (fall > steepest) (steepest, at) = (fall, new Vector3(x, land.Height(x, z) + 1.2f, z));
            }
            foreach (bool kept in new[] { true, false })
            {
                GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.transform.localScale = Vector3.one * 2f;
                ball.transform.position = at;
                var body = ball.AddComponent<Rigidbody>();
                body.mass = 1000f;
                body.maxAngularVelocity = 60f;
                body.collisionDetectionMode = CollisionDetectionMode.Continuous;
                stream.Hold(body, at);
                if (!kept) stream.LetGo(body);
                float deepest = 0f, fastest = 0f, way = 0f;
                Vector3 last = at;
                stream.ForgetWorst();
                var step = new WaitForFixedUpdate();
                for (float t = 0f; t < 25f; t += Time.fixedDeltaTime)
                {
                    yield return step;
                    Vector3 p = body.position;
                    deepest = Mathf.Max(deepest, land.Height(p.x, p.z) - p.y);
                    fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
                    way += Vector3.Distance(p, last);
                    last = p;
                }
                // The squares there are 4 m wide where no road is, so the ground may lie some way from the land worked out.
                if (kept) _check.Report("a ball that rolls down a hill far from the truck has ground all the way", way > 60f && deepest < 2f && stream.Holds == 2, $"{way:0} m, up to {fastest * 3.6f:0} km/h, {stream.Late} squares made at once");
                else _check.Report("without asking for ground it falls through", deepest > 50f, $"{deepest:0} m deep");
                Object.Destroy(ball);
                yield return step;
                yield return step;
            }
            _check.Report("a body that is gone keeps no ground", stream.Holds == 1, $"{stream.Holds}");
        }

        /// <summary>There is ground close below its middle.</summary>
        private static bool Stands(Rigidbody body)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(body.position + Vector3.up, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)) if (hit.rigidbody == null) return true;
            return false;
        }

        private IEnumerator PutOn(float x, float z, float dx, float dz)
        {
            _guide.Ground(new Vector3(x, 0f, z));
            yield return Put(x, z, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 3f);
        }
    }
}
#endif
