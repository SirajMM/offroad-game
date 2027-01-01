#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// What holds the trailer back behind the truck, in mud that keeps tracks and on the soft roads with ruts on and off: what a player meets. docs/plans/trailer-wheels.md. In <see cref="TrailerWheelsCheck"/> the trailer is alone in the soil.
    /// </summary>
    internal static partial class TowCheck
    {
        /// <summary>Means over the steps in which all wheels of a trailer roll free on one ground.</summary>
        internal class DragFeel
        {
            private readonly TyreConfig _tyre;
            private readonly float[] _sink = new float[6], _rut = new float[6], _load = new float[6];
            private double _held, _law, _carried;
            public int Steps { get; private set; }
            public DragFeel(TyreConfig tyre) => _tyre = tyre;

            public float Share => _carried > 0 ? (float)(_held / _carried) : 0f;
            public float Held => Steps > 0 ? (float)(_held / Steps) : 0f;
            public float OffLaw => _law > 0 ? Mathf.Abs((float)(_held / _law) - 1f) : 1f;
            public float Rut(int axle) => _rut[axle] / Mathf.Max(1, Steps);
            public float Sink(int axle) => _sink[axle] / Mathf.Max(1, Steps);

            public void Add(TrailerController trailer, TruckController truck)
            {
                Steps++;
                foreach (Wheel w in trailer.Wheels)
                {
                    _held -= w.ForceLong;
                    _carried += w.Load;
                    float bank = w.Soil != null ? w.Soil.Bank(w.Load, w.Sink, w.RutAhead) : _tyre.SinkResistance * (w.Sink - _tyre.RutRelief * Mathf.Min(w.RutAhead, w.Sink)) / _tyre.Radius * w.Load;
                    _law += bank + TyreModel.RollingTorque(_tyre, w) / _tyre.Radius;
                }
                for (int i = 0; i < 4; i++) Put(3 + i / 2, trailer.Wheels[i]);
                for (int i = 0; i < 6 && truck != null; i++) PutTruck(i / 2, truck.Wheels[i]);
            }

            private readonly float[] _its = new float[6];
            private void Put(int axle, Wheel w) { _sink[axle] += 0.5f * w.Sink; _rut[axle] += 0.5f * w.RutAhead; _load[axle] += 0.5f * w.Load; }
            private void PutTruck(int axle, Wheel w) { _its[axle] += 0.5f * w.Sink; _its[3 + axle] += 0.5f * w.RutAhead; }

            public override string ToString()
            {
                float n = Mathf.Max(1, Steps);
                string Two(float sink, float rut) => $"{sink / n * 100f:0.0} in {rut / n * 100f:0.0}";
                string truck = _its.Any(v => v > 0f) ? $"; truck {Two(_its[0], _its[3])}, {Two(_its[1], _its[4])}, {Two(_its[2], _its[5])}" : "";
                return $"{Share:0.000} of its load, {Held / 1000f:0.0} kN, law off by {OffLaw * 100f:0.0} %; depth in a track already so deep, cm: trailer {Two(_sink[3], _rut[3])}, {Two(_sink[4], _rut[4])}{truck}; {Steps} steps";
            }
        }

        /// <summary>All wheels of the trailer are on this ground, and nobody brakes.</summary>
        private static bool AllOn(Surface ground)
        {
            foreach (Wheel w in Trailer.Wheels) if (!w.Grounded || w.Surface.SinkDepth != ground.SinkDepth || w.Surface.Grip != ground.Grip) return false;
            return _truck.State.Brake <= 0f && !_truck.State.Handbrake && _truck.Speed > 0.5f;
        }

        private static IEnumerator WheelsInTracks()
        {
            bool giving = _truck.GivingTyres;
            Grounds soils = _truck.SoilGrounds;
            RutStore ruts = _truck.Ruts;
            var look = Object.FindFirstObjectByType<TestTrack>().look;
            var step = new WaitForFixedUpdate();
            Prepare(Ground.Gravel);
            foreach ((string name, Surface ground) in new[] { ("mud", _land.Grounds.Mud), ("deep mud", _land.Grounds.DeepMud) })
                foreach (float load in new[] { 0f, Trailer.spec.MostLoad })
                    foreach ((bool soil, bool gives) in new[] { (false, false), (true, false), (true, true) })
                    {
                        // A fresh patch each time, such as the ones on the field and on the roads.
                        _truck.GivingTyres = gives;
                        _truck.SoilGrounds = soil ? _land.Grounds : null;
                        yield return null; // the trailer follows
                        MudField mud = MudField.Create("Fresh", new Vector3(-50f, 0f, 25f), 12f, 40f, look.mud, ground);
                        Physics.SyncTransforms();
                        yield return Stand(-50f, -8f, 0f);
                        Trailer.SetLoad(load);
                        yield return Hold(2f);
                        var feel = new DragFeel(Trailer.spec.Tyre);
                        float clock = 0f, still = 0f;
                        while (clock < 60f && still < 6f && _truck.transform.position.z < 44f)
                        {
                            _truck.Input = new DriverInput { Drive = Mathf.Clamp01(0.3f + (3f - _truck.Speed)), AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
                            _truck.SteerInput = 0f;
                            yield return step;
                            clock += Time.fixedDeltaTime;
                            still = _truck.Speed < 0.1f ? still + Time.fixedDeltaTime : 0f;
                            if (AllOn(ground) && Trailer.Wheels.All(w => w.Surface.SinkDepth > 0f) && _truck.transform.position.z > 17f) feel.Add(Trailer, _truck);
                        }
                        float came = _truck.transform.position.z;
                        Say($"behind the truck through {name}", soil, gives, null, load, feel, came >= 44f ? $"gets through in {clock:0} s" : $"STUCK {came - 5f:0} m into 40");
                        Object.DestroyImmediate(mud.gameObject);
                    }

            foreach ((string id, Ground kind) in new[] { ("sand-pit", Ground.Sand), ("forest-track", Ground.WetEarth) })
                foreach (float load in new[] { 0f, Trailer.spec.MostLoad })
                    foreach ((bool soil, bool gives, bool keeps) in new[] { (false, false, false), (false, false, true), (true, false, true), (true, true, true), (true, false, false) })
                    {
                        Route road = Array.Find(_land.Routes, r => r.Id == id);
                        Surface ground = _land.Grounds.Of(kind);
                        float from = kind == Ground.Sand ? road.Stops[0].At : 26f; // down the sand
                        road.Sample(from, out float x, out _, out float z, out float dx, out float dz);
                        _truck.Ruts = null;
                        _truck.GivingTyres = gives;
                        _truck.SoilGrounds = soil ? _land.Grounds : null;
                        Prepare(kind);
                        yield return Stand(x, z, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                        Trailer.SetLoad(load);
                        _truck.Ruts = keeps ? new RutStore(0) : null;
                        yield return Hold(2f);
                        JobPilot pilot = Pilot(_run.jobs.Stops.First(s => s.Route < 0), 1);
                        var feel = new DragFeel(Trailer.spec.Tyre);
                        while (pilot.Clock < 30f && pilot.Stuck < 8f && Trailer.Locked)
                        {
                            pilot.Steer();
                            yield return step;
                            if (AllOn(ground)) feel.Add(Trailer, _truck);
                        }
                        Say($"behind the truck on {road.Name}", soil, gives, keeps, load, feel, pilot.Stuck >= 8f ? "STUCK" : "");
                    }
            Trailer.SetLoad(0f);
            (_truck.GivingTyres, _truck.SoilGrounds, _truck.Ruts) = (giving, soils, ruts);
            yield return null;
        }

        /// <param name="keeps">Ruts on the land are on; null in mud, which always keeps them.</param>
        private static void Say(string where, bool soil, bool gives, bool? keeps, float load, DragFeel feel, string end)
        {
            string with = $"{(soil ? "measured soil" : "today's sinking")}{(gives ? ", tyres that give way" : "")}{(keeps == null ? "" : keeps.Value ? ", ruts on" : soil ? ", ruts off, which no setting gives" : ", ruts off")}";
            bool follows = keeps == false ? feel.Rut(3) == 0f && feel.Rut(4) == 0f : feel.Rut(4) > 0.5f * feel.Sink(3);
            _check.Report($"{where}, {with}, {load:0} kg: wheels hold as the law says, {(keeps == false ? "each on untouched ground" : "the rear ones in the track")}", feel.Steps > 100 && feel.OffLaw < 0.10f && follows, $"{feel}; {end}");
        }
    }
}
#endif
