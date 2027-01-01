#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The wheels of the trailer on measured soils and on tyres that give way, both on trial: what the hook feels of them against the laws they follow. docs/plans/trailer-wheels.md.</summary>
    internal static class TrailerWheelsCheck
    {
        private const float G = 9.81f, X = -50f, High = 0.5f;
        private static TruckController _truck;
        private static TrailerController _trailer;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var track = Object.FindFirstObjectByType<TestTrack>();
            GroundList list = track.grounds.Copy();
            var grounds = new Grounds(list);
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            Time.timeScale = 5f;
            _trailer = TrailerBuilder.Build(TrailerSpec.Cargo(_truck.tyre), track.look, _truck.defaultSurface);
            check.Report("the trailer's wheels are as they were: both trials are switched off", !_trailer.GivingTyres && _trailer.SoilGrounds == null, "");
            bool before = _truck.GivingTyres;

            foreach (bool giving in new[] { false, true })
            {
                _truck.GivingTyres = giving;
                _trailer.Match(_truck);
                string tyres = giving ? "tyres that give way" : "today's tyres";
                foreach (float load in new[] { 0f, _trailer.spec.MostLoad })
                {
                    yield return Hitched(0f, load);
                    yield return Drive(new DriverInput { FreeRoll = true }, 6f);
                    float on = 0f, weight = (_truck.GetComponent<Rigidbody>().mass + _trailer.Body.mass) * G, hitch = 0f, wanted = _trailer.spec.HitchLoad(load), least = float.MaxValue, most = 0f;
                    for (int i = 0; i < 100; i++)
                    {
                        yield return Drive(new DriverInput { FreeRoll = true }, Time.fixedDeltaTime);
                        float now = _trailer.CouplingForce.y;
                        (least, most) = (Mathf.Min(least, now), Mathf.Max(most, now));
                        hitch += now / 100f;
                        foreach (Wheel w in _truck.Wheels) on += w.Load / 100f;
                        foreach (Wheel w in _trailer.Wheels) on += w.Load / 100f;
                    }
                    check.Report($"all wheels carry the whole weight and the hook its share, {tyres}, {load:0} kg", _trailer.Locked && Mathf.Abs(hitch / wanted - 1f) < 0.10f && Mathf.Abs(on / weight - 1f) < 0.01f && most - least < 0.05f * wanted,
                        $"{hitch:0} N, worked out {wanted:0}, {most - least:0} N up and down in a second; wheels {on / weight:P2}");
                }
            }

            foreach (bool giving in new[] { false, true })
                foreach ((string id, Soil soil) in new[] { ("sand", Soil.Sand), ("wet-earth", Soil.SandyLoam), ("mud", Soil.LeanClay), ("deep-mud", Soil.HeavyClay) })
                    foreach (float load in new[] { 0f, _trailer.spec.MostLoad })
                        foreach (bool keeps in new[] { true, false })
                            if (keeps || !giving) yield return Through(check, list, grounds, id, soil, load, giving, keeps, track.look.mud);

            // Both trials changed in the settings while it rolls.
            _truck.GivingTyres = false;
            _truck.SoilGrounds = null;
            _trailer.Match(_truck);
            yield return Hitched(-30f, _trailer.spec.MostLoad);
            for (int i = 0; i < 2000 && _truck.Speed < 6f; i++) yield return Drive(new DriverInput { Drive = 1f }, 0.01f);
            float hardest = 0f;
            for (int n = 0; n < 4; n++)
            {
                _trailer.SoilGrounds = n % 2 == 0 ? grounds : null;
                _trailer.GivingTyres = n % 2 == 0;
                Vector3 had = _trailer.Body.linearVelocity;
                for (int i = 0; i < 50; i++)
                {
                    yield return Drive(new DriverInput { FreeRoll = true }, Time.fixedDeltaTime);
                    hardest = Mathf.Max(hardest, (_trailer.Body.linearVelocity - had).magnitude / Time.fixedDeltaTime / G);
                    had = _trailer.Body.linearVelocity;
                }
            }
            check.Report("its wheels are changed while it rolls without a blow", _trailer.Locked && hardest < 1f, $"at most {hardest:0.00} g");

            _truck.GivingTyres = before;
            Object.Destroy(_trailer.gameObject);
            Time.timeScale = 1f;
        }

        /// <summary>Only the trailer stands in the soil and the truck on hard ground before it: then the hook feels the trailer's wheels and nothing else.</summary>
        private static IEnumerator Through(DriveCheck check, GroundList list, Grounds grounds, string id, Soil soil, float load, bool giving, bool keeps, Material look)
        {
            _truck.GivingTyres = giving;
            _truck.SoilGrounds = grounds;
            _trailer.Match(_truck);
            float eye = _trailer.spec.Eye.Z;
            // Mud in the game is a patch that keeps tracks; what is only a block keeps none, and every wheel treads untouched ground.
            GameObject soft = keeps ? MudField.Create("Soft", new Vector3(X, High - 0.02f, -2.25f), 10f, 7.5f, look, list.Get(id)).gameObject : Block(list, id, -6f, 1.5f), hard = Block(list, "gravel", 1.5f, 40f); // the front axle of the trailer begins at -3.3
            Physics.SyncTransforms();
            yield return Hitched(eye - 4f - TrailerBuilder.Hitch.z, load, High);
            var bed = new SoilBed(soil, _trailer.spec.Tyre);
            Rigidbody body = _trailer.Body;
            Transform r = _trailer.transform;
            float pulled = 0f, off = 0f, deep = 0f, first = 0f, last = 0f;
            var feel = new TowCheck.DragFeel(_trailer.spec.Tyre);
            int steps = 0;
            bool down = true;
            for (int i = 0; i < 1500; i++)
            {
                yield return Drive(new DriverInput { Drive = Mathf.Clamp01((1f - _truck.Speed) * 2f), Mode = GearMode.Low, AllWheelDrive = true, DiffLock = true }, Time.fixedDeltaTime);
                float front = r.TransformPoint(new Vector3(0f, 0f, _trailer.spec.Axles[0])).z;
                if (front > 1.2f - _trailer.spec.Tyre.Radius) break;
                if (front < -2f) continue;
                float speed = Vector3.Dot(body.linearVelocity, r.forward);
                if (steps++ == 0) first = speed;
                last = speed;
                pulled += Vector3.Dot(_trailer.CouplingForce, r.forward);
                feel.Add(_trailer, null);
                foreach (Wheel w in _trailer.Wheels)
                {
                    down &= w.Grounded && w.Soil != null && (keeps || w.RutAhead == 0f);
                    float wanted = Mathf.Min(bed.Sink(w.Load, w.RutAhead), TyreModel.MostSink(_trailer.spec.Tyre, w.Surface));
                    off += Mathf.Abs(w.Sink - wanted);
                    deep += w.Sink;
                }
            }
            steps = Mathf.Max(1, steps);
            float faster = body.mass * (last - first) / (steps * Time.fixedDeltaTime);
            pulled /= steps;
            float held = feel.Held;
            (off, deep) = (off / steps / 4f, deep / steps / 4f);
            check.Report($"the hook pulls the trailer through {id}{(keeps ? "" : " that keeps no track")} with what load, tyre and soil say, {(giving ? "tyres that give way" : "today's tyres")}, {load:0} kg",
                steps > 100 && down && _trailer.Locked && feel.OffLaw < 0.10f && Mathf.Abs((pulled - faster) / held - 1f) < 0.10f && off < 0.1f * deep + 0.002f,
                $"hook {pulled:0} N, {faster:0} of it to go faster; wheels hold {feel}; depth off by {off * 100f:0.0} cm");
            _truck.SoilGrounds = null;
            _trailer.Match(_truck);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 20f);
            Object.DestroyImmediate(soft);
            Object.DestroyImmediate(hard);
        }

        private static GameObject Block(GroundList list, string id, float from, float to)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = new Vector3(X, High - 0.5f, 0.5f * (from + to));
            block.transform.localScale = new Vector3(10f, 1f, to - from);
            block.AddComponent<SurfaceZone>().surface = list.Get(id);
            return block;
        }

        private static IEnumerator Hitched(float z, float load, float up = 0f)
        {
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 20f);
            _trailer.SetLoad(load);
            _truck.MoveTo(new Vector3(X, 0.3f + up, z), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
            _trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
        }

        private static IEnumerator Drive(DriverInput input, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = 0f;
                yield return step;
            }
        }
    }
}
#endif
