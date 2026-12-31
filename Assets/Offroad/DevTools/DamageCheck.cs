#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Damage on trial, docs/plans/damage.md, in the driven game: what walls, falls and ordinary driving do to the truck, and how it drives then. The rules by themselves are tested without
    /// Unity, in DamageTests.
    /// </summary>
    internal static class DamageCheck
    {
        private static TruckController _truck;
        private static Rigidbody _body;
        private static readonly List<GameObject> Things = new List<GameObject>();

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            Surface asphalt = Object.FindFirstObjectByType<TestTrack>().grounds.Copy().Get("asphalt");

            bool off = _truck.Damage == null && _truck.GetComponent<TruckDamage>() == null;
            Options.Set(Option.Damage, 1);
            off &= _truck.Damage != null && _truck.Damage.Harm.Whole && _truck.GetComponent<TruckDamage>() != null;
            Options.Set(Option.Damage, 0);
            yield return null;
            check.Report("damage is off until asked for, follows its setting, and goes again", off && _truck.Damage == null && _truck.GetComponent<TruckDamage>() == null, "");
            Options.Set(Option.Damage, 1);

            // Driving that a careful player does: flat out, over humps at 10 and 20 km/h, brakes.
            yield return Place(new Vector3(-50f, 0.3f, -20f));
            yield return Go(new DriverInput { Drive = 1f }, 0f, 8f);
            yield return Go(new DriverInput { Drive = -1f }, 0f, 4f);
            string told = Seen("flat out and braking");
            bool whole = _truck.Damage.Harm.Whole;
            for (int i = 0; i < 4; i++) Block(new Vector3(-50f, -0.35f, 20f + i * 7f), new Vector3(6f, 1f, 1.2f), Quaternion.identity, asphalt);
            foreach (float speed in new[] { 3f, 6f })
            {
                yield return Place(new Vector3(-50f, 0.3f, -10f));
                yield return Reach(speed, 62f);
                told += Seen($"humps of 15 cm at {speed * 3.6f:0} km/h");
                whole &= _truck.Damage.Harm.Whole;
            }
            Clear();
            check.Report("ordinary driving breaks nothing", whole, told);

            // Against a wall.
            told = "";
            var harms = new List<float>();
            bool touched = true;
            foreach (float speed in new[] { 1f, 3f, 6f, 10f })
            {
                Block(new Vector3(-50f, 1.5f, 30.6f), new Vector3(8f, 3f, 2f), Quaternion.identity, asphalt);
                _truck.Damage.Repair();
                yield return Place(new Vector3(-50f, 0.3f, 25f));
                yield return Go(new DriverInput { Handbrake = true }, 0f, 0.5f);
                _body.linearVelocity = new Vector3(0f, 0f, speed);
                yield return Go(new DriverInput { FreeRoll = true }, 0f, 6f);
                harms.Add(_truck.Damage.Engine);
                touched &= _truck.Damage.MostBlow > 0.3f * speed;
                told += Seen($"at {speed * 3.6f:0} km/h");
                Clear();
            }
            check.Report("a wall breaks more the faster the truck is, and nothing at walking pace", touched && harms[0] == 0f && harms[1] > 0f && harms[2] > harms[1] && harms[3] > harms[2], told);

            // Dropped flat on its wheels.
            told = "";
            harms.Clear();
            foreach (float height in new[] { 0.3f, 1f, 2f, 4f })
            {
                _truck.Damage.Repair();
                yield return Place(new Vector3(-50f, 0.3f, 25f));
                _body.position += Vector3.up * height;
                Physics.SyncTransforms();
                yield return Go(new DriverInput { Handbrake = true }, 0f, 4f);
                float sum = 0f;
                for (int i = 0; i < 6; i++) sum += _truck.Damage.Spring(i) + _truck.Damage.Tyre(i);
                harms.Add(sum + _truck.Damage.Gearbox);
                told += Seen($"from {height:0.0} m");
            }
            check.Report("a fall breaks more the higher it is, and a small one nothing", harms[0] == 0f && harms[2] > 0f && harms[2] >= harms[1] && harms[3] > harms[2], told);

            // What each does, 12 s flat out on level gravel without steering.
            told = "";
            var speeds = new Dictionary<string, float>();
            var aside = new Dictionary<string, float>();
            foreach ((string name, TruckHarm harm) in new[]
            {
                ("whole", default(TruckHarm)), ("engine half broken", new TruckHarm { Engine = 0.5f }), ("clutch burnt", new TruckHarm { Gearbox = 1f }),
                ("rod bent left", new TruckHarm { Springs = One(0) }), ("tyre flat left", new TruckHarm { Tyres = One(0) }), ("tyre flat right", new TruckHarm { Tyres = One(1) }), ("engine broken", new TruckHarm { Engine = 1f }),
            })
            {
                _truck.Damage.Repair(); // or it is set down askew
                yield return Place(new Vector3(-50f, 0.3f, -20f));
                _truck.Damage.Harm = harm;
                yield return Go(new DriverInput { Drive = 1f }, 0f, 9f);
                speeds[name] = _truck.Speed;
                aside[name] = _body.position.x + 50f;
                told += $"{name} {_truck.Speed * 3.6f:0} km/h, {aside[name]:0.0} m aside; ";
                if (name == "tyre flat left") check.TakePicture("damage-1-flat-tyre", _truck.transform.position + new Vector3(-6f, 1.2f, 6f), _truck.transform.position);
            }
            bool slower = speeds["engine half broken"] < 0.95f * speeds["whole"] && speeds["clutch burnt"] < 0.95f * speeds["whole"] && speeds["tyre flat left"] < 0.98f * speeds["whole"] && speeds["engine broken"] < 0.5f;
            bool pulls = aside["rod bent left"] < -1f && aside["tyre flat left"] < -0.3f && aside["tyre flat right"] > 0.3f && Mathf.Abs(aside["tyre flat left"] + aside["tyre flat right"]) < 0.2f && Mathf.Abs(aside["whole"]) < 0.3f;
            check.Report("broken parts make it slower and pull it to their side", slower && pulls, told);

            // A broken damper lets it swing on.
            told = "";
            var swings = new float[2];
            for (int k = 0; k < 2; k++)
            {
                _truck.Damage.Repair();
                yield return Place(new Vector3(-50f, 0.3f, 25f));
                _truck.Damage.Harm = k == 0 ? default : new TruckHarm { Springs = new[] { 1f, 1f, 1f, 1f, 1f, 1f } };
                yield return Go(new DriverInput { Handbrake = true }, 0f, 5f);
                float rest = _body.position.y;
                _truck.Damage.SetDown();
                _body.position += Vector3.up * 0.10f;
                Physics.SyncTransforms();
                yield return Go(new DriverInput { Handbrake = true }, 0f, 0.8f);
                for (int i = 0; i < 100; i++) { swings[k] = Mathf.Max(swings[k], Mathf.Abs(_body.position.y - rest)); yield return Go(new DriverInput { Handbrake = true }, 0f, 0.01f); }
                told += $"{(k == 0 ? "whole" : "broken")} {swings[k] * 1000f:0} mm; ";
            }
            check.Report("without its dampers the truck goes on swinging", swings[1] > 3f * swings[0], told + "between 0.8 and 1.8 s after 10 cm were let go");

            // Tyres that give way, and solid axles: neither knows of broken springs, so these must do nothing there and not break either. Tyres do break there, by how far they are pressed in.
            foreach (bool beams in new[] { false, true })
            {
                string wheels = beams ? "solid axles" : "tyres that give way";
                _truck.Damage.Repair();
                _truck.GivingTyres = true;
                _truck.SolidAxles = beams;
                var places = new Vector3[4];
                var hubs = new float[4];
                bool calm = true;
                string stands = "each wheel, height of its middle, cm, load, kN, pressed in, cm³: ";
                var hurt = new[] { default(TruckHarm), new TruckHarm { Springs = One(0) }, new TruckHarm { Tyres = One(0) }, new TruckHarm { Tyres = One(1) } };
                for (int k = 0; k < 4; k++)
                {
                    _truck.Damage.Repair();
                    _truck.Damage.Harm = hurt[k];
                    yield return Place(new Vector3(-50f, 0.3f, -20f));
                    // It fell 1.8 m onto uneven tyres and swings longer than on whole ones: how much the load of the first wheel still goes up and down, for one second at a time, beginning 3 s after.
                    stands += $"{new[] { "whole", "spring", "flat left", "flat right" }[k]} swings, kN:";
                    float swing = 0f;
                    for (int second = 0; second < 12; second++)
                    {
                        float low = float.MaxValue, high = 0f;
                        for (int n = 0; n < 100; n++)
                        {
                            yield return Go(new DriverInput { Handbrake = true }, 0f, 0.01f);
                            low = Mathf.Min(low, _truck.WheelState(0).Load);
                            high = Mathf.Max(high, _truck.WheelState(0).Load);
                        }
                        swing = (high - low) / 1000f;
                        stands += $" {swing:0.00}";
                    }
                    calm &= swing < 0.1f;
                    hubs[k] = _truck.Hub(k == 3 ? 1 : 0).y;
                    stands += ", then";
                    for (int i = 0; i < 6; i++) stands += $" {_truck.Hub(i).y * 100f:0.0}/{_truck.WheelState(i).Load / 1000f:0.0}/{_truck.Felt(i).Volume * 1e6f:0}";
                    stands += "; ";
                    yield return Go(new DriverInput { Drive = 1f }, 0f, 9f);
                    places[k] = _body.position;
                }
                float apart = Vector3.Distance(places[0], places[1]) * 1000f, left = places[2].x - places[0].x, right = places[3].x - places[0].x;
                float lower = hubs[0] - hubs[2], lowerRight = hubs[0] - hubs[3];
                check.Report($"{wheels}: a broken spring does nothing", apart < 5f, $"{apart:0.000} mm apart after 9 s");
                check.Report($"{wheels}: with a flat tyre too the truck comes to rest", calm, "swings of the load of one wheel 14 s after it was set down, for 1 s, at most 0.1 kN");
                check.Report($"{wheels}: a flat tyre stands lower and pulls to its side", left < -0.1f && right > 0.1f && lower > 0.01f && lowerRight > 0.01f && lower < DamageModel.RimDepth && lowerRight < DamageModel.RimDepth,
                    $"left {left:0.00} m aside and {lower * 100f:0.0} cm lower, right {right:0.00} m and {lowerRight * 100f:0.0} cm, {(places[0].z - places[2].z):0.0} m less far in 9 s; {stands}");

                // Over humps as a careful player does it, then one stone, higher than the way to the rim, under the left wheels.
                told = "";
                _truck.Damage.Repair();
                Seen("");
                for (int i = 0; i < 4; i++) Block(new Vector3(-50f, -0.35f, 20f + i * 7f), new Vector3(6f, 1f, 1.2f), Quaternion.identity, asphalt);
                yield return Place(new Vector3(-50f, 0.3f, -10f));
                yield return Reach(3f, 62f);
                bool careful = _truck.Damage.Harm.Whole;
                told += Seen("humps of 15 cm at 11 km/h");
                Clear();
                Block(new Vector3(-50f - 1.05f, 0f, 10f), new Vector3(0.15f, 0.5f, 0.15f), Quaternion.identity, asphalt);
                yield return Place(new Vector3(-50f, 0.3f, 0f));
                yield return Reach(3f, 12f);
                float stone = _truck.Damage.Tyre(0), other = _truck.Damage.Tyre(1) + _truck.Damage.Tyre(3) + _truck.Damage.Tyre(5);
                told += Seen("a stone 25 cm high under the left wheels at 11 km/h");
                Clear();
                check.Report($"{wheels}: humps cut no tyre, a stone higher than the way to the rim does, on its side only", careful && stone > 0f && other == 0f, told);

                // From 4 m, as above, where today's springs break. What the tyres take is written down and not judged: on level ground they carry far more than the springs.
                _truck.Damage.Repair();
                yield return Place(new Vector3(-50f, 0.3f, 25f));
                _body.position += Vector3.up * 4f;
                Physics.SyncTransforms();
                yield return Go(new DriverInput { Handbrake = true }, 0f, 4f);
                float springs = 0f, tyres = 0f;
                for (int i = 0; i < 6; i++) { springs += _truck.Damage.Spring(i); tyres += _truck.Damage.Tyre(i); }
                check.Report($"{wheels}: springs do not break in a fall of 4 m", springs == 0f, $"tyres {tyres / 6f * 100f:0} %; " + Seen("fall"));
                _truck.Damage.Repair();
                _truck.SolidAxles = _truck.GivingTyres = false;
            }

            // Kept and given back, as a saved game would, and repaired.
            var was = new TruckHarm { Engine = 0.25f, Tyres = One(3) };
            _truck.Damage.Harm = JsonUtility.FromJson<TruckHarm>(JsonUtility.ToJson(was));
            bool kept = _truck.Damage.Engine == 0.25f && _truck.Damage.Tyre(3) == 1f && _truck.Damage.Spring(3) == 0f;
            _truck.Damage.Harm = JsonUtility.FromJson<TruckHarm>("{}");
            kept &= _truck.Damage.Harm.Whole;
            _truck.Damage.Harm = was;
            _truck.Damage.Repair();
            yield return Place(new Vector3(-50f, 0.3f, -20f));
            yield return Go(new DriverInput { Drive = 1f }, 0f, 9f);
            check.Report("written down and read again it is the same, and repaired it drives as new", kept && _truck.Damage.Harm.Whole && Mathf.Abs(_truck.Speed - speeds["whole"]) < 0.01f && Mathf.Abs(_body.position.x + 50f - aside["whole"]) < 0.01f, $"{_truck.Speed * 3.6f:0.00} km/h, new {speeds["whole"] * 3.6f:0.00}");
            Options.Set(Option.Damage, 0);
            Time.timeScale = 1f;
        }

        private static float[] One(int wheel) { var all = new float[6]; all[wheel] = 1f; return all; }

        /// <summary>The largest load, blow and engine speed since the last time, and what is broken.</summary>
        private static string Seen(string name)
        {
            DamageModel d = _truck.Damage;
            string text = $"{name}: {d.InWords()}. ";
            d.MostLoad = d.MostBlow = d.MostRpm = d.MostHeat = d.MostPinch = 0f;
            return text;
        }

        private static IEnumerator Place(Vector3 at)
        {
            _truck.MoveTo(at, 0f);
            yield return Go(new DriverInput { Handbrake = true }, 0f, 3f);
        }

        private static IEnumerator Reach(float speed, float until)
        {
            for (int i = 0; i < 4000 && _truck.transform.position.z < until; i++) yield return Go(new DriverInput { Drive = Mathf.Clamp01(speed - _truck.Speed) }, 0f, 0.01f);
        }

        private static void Block(Vector3 at, Vector3 size, Quaternion turn, Surface surface)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetPositionAndRotation(at, turn);
            block.transform.localScale = size;
            block.AddComponent<SurfaceZone>().surface = surface;
            Things.Add(block);
        }

        private static void Clear()
        {
            foreach (GameObject thing in Things) { thing.SetActive(false); Object.Destroy(thing); }
            Things.Clear();
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        private static IEnumerator Go(DriverInput input, float steer, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                yield return Next;
            }
        }
    }
}
#endif
