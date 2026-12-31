using System;
using System.Collections.Generic;
using Offroad.Core;

namespace Offroad.Saving
{
    /// <summary>
    /// Brings data that was read to a state the game can use: nothing empty that must not be, every number inside its limits.
    /// Says what it changed. It never invents progress.
    /// </summary>
    public static class SaveRepair
    {
        public static List<string> Run(SaveData data)
        {
            var changed = new List<string>();
            data.Player ??= new PlayerSave();
            data.Player.Best ??= new List<BestSave>();
            data.Vehicles ??= new List<VehicleSave>();
            data.Job ??= new JobSave();
            data.Route ??= new RouteSave();
            data.Driving ??= "";
            data.Route.Id ??= "";

            data.Player.Money = AtLeast0(data.Player.Money, "money", changed);
            data.Player.JobsDone = AtLeast0(data.Player.JobsDone, "jobs done", changed);
            data.Player.Best.RemoveAll(b => b == null || string.IsNullOrEmpty(b.Job));
            foreach (BestSave best in data.Player.Best) best.Pay = AtLeast0(best.Pay, "best result of " + best.Job, changed);

            data.Vehicles.RemoveAll(v => v == null || string.IsNullOrEmpty(v.Id));
            foreach (VehicleSave vehicle in data.Vehicles) Repair(vehicle, changed);

            JobSave job = data.Job;
            job.Condition = Within(job.Condition, 0f, 1f, 1f, "cargo condition", changed);
            job.Clock = Within(job.Clock, 0f, 1e6f, 0f, "job time", changed);
            job.Tows = AtLeast0(job.Tows, "tows", changed);
            job.SlidX = Within(job.SlidX, -20f, 20f, 0f, "place of the cargo", changed); // the bed it lies on knows its own limits
            job.SlidZ = Within(job.SlidZ, -20f, 20f, 0f, "place of the cargo", changed);
            job.Lashing = Within(job.Lashing, 0f, 1f, 1f, "lashings", changed);
            if (string.IsNullOrEmpty(job.Id)) data.Job = new JobSave();
            else if (job.Loaded && job.Condition <= 0f)
            {
                changed.Add("job without cargo left");
                data.Job = new JobSave();
            }
            if (!TrailerSave.Usable(data.Trailer))
            {
                if (data.Trailer != null && data.Trailer.Placed) changed.Add("trailer");
                data.Trailer = new TrailerSave();
            }
            data.Route.Driven = Within(data.Route.Driven, 0f, 1e6f, 0f, "distance on the route", changed);
            return changed;
        }

        private static void Repair(VehicleSave v, List<string> changed)
        {
            v.Type ??= "";
            v.Map ??= "";
            float length = MathF.Sqrt(v.TurnX * v.TurnX + v.TurnY * v.TurnY + v.TurnZ * v.TurnZ + v.TurnW * v.TurnW);
            if (v.Placed && !(Real(v.X) && Real(v.Y) && Real(v.Z) && length > 0.9f && length < 1.1f))
            {
                changed.Add("place of " + v.Id);
                v.Placed = false;
            }
            WinchSave w = v.Winch ??= new WinchSave();
            w.Around ??= Array.Empty<float>();
            bool around = w.Around.Length % 4 == 0 && w.Around.Length <= 400;
            foreach (float value in w.Around) around &= Real(value);
            if (w.Hooked && !(Real(w.AnchorX) && Real(w.AnchorY) && Real(w.AnchorZ) && Real(w.HookX) && Real(w.HookY) && Real(w.HookZ) && Real(w.Length) && w.Length > 0f && around))
            {
                changed.Add("winch of " + v.Id);
                v.Winch = new WinchSave();
            }
            v.Parts = Array.FindAll(v.Parts ?? Array.Empty<string>(), id => !string.IsNullOrEmpty(id)); // whether there is such a part is asked in the garage
            v.Sink = Wheels(v.Sink, 0f, 1f);
            v.Load = Wheels(v.Load, 0f, 1e6f);
            if (!Real(v.Mass)) v.Mass = 0f;
            v.FuelUsed = Within(v.FuelUsed, 0f, 10000f, 0f, "fuel", changed);
            v.Stretch = Wheels(v.Stretch, -0.2f, 0.2f); // the best grip under the heaviest wheel stretches a tread by 0.16 m
            if (v.Gears < 0 || v.Gears > (int)GearMode.Neutral) v.Gears = (int)GearMode.Auto;

            SuspensionPreset standard = SuspensionPreset.All[0];
            SetupSave s = v.Setup ??= Setup(0, standard.Suspension, standard.Pressure, 0);
            if (s.Preset < 0 || s.Preset >= SuspensionPreset.All.Length) s.Preset = 0;
            SuspensionConfig usual = standard.Suspension;
            s.Travel = Within(s.Travel, SetupLimits.LeastTravel, SetupLimits.MostTravel, usual.Travel, "wheel travel", changed);
            s.Frequency = Within(s.Frequency, SetupLimits.LeastFrequency, SetupLimits.MostFrequency, usual.Frequency, "springs", changed);
            s.Bump = Within(s.Bump, SetupLimits.LeastDamping, SetupLimits.MostBump, usual.BumpDamping, "damping up", changed);
            s.Rebound = Within(s.Rebound, SetupLimits.LeastDamping, SetupLimits.MostRebound, usual.ReboundDamping, "damping down", changed);
            s.AntiRoll = Within(s.AntiRoll, 0f, SetupLimits.MostAntiRoll, usual.AntiRoll, "anti-roll bar", changed);
            s.Pressure = Within(s.Pressure, TyreConfig.LowestPressure, TyreConfig.RoadPressure, standard.Pressure, "tyre pressure", changed);
            s.Logs = AtLeast0(s.Logs, "logs", changed);
        }

        public static SetupSave Setup(int preset, SuspensionConfig s, float pressure, int logs) => new SetupSave
        {
            Preset = preset, Travel = s.Travel, Frequency = s.Frequency, Bump = s.BumpDamping, Rebound = s.ReboundDamping, AntiRoll = s.AntiRoll,
            Pressure = pressure, Logs = logs,
        };

        private static float[] Wheels(float[] values, float least, float most)
        {
            if (values == null) return Array.Empty<float>();
            foreach (float value in values) if (!Real(value) || value < least || value > most) return Array.Empty<float>();
            return values;
        }

        private static bool Real(float value) => !float.IsNaN(value) && MathF.Abs(value) < 1e6f;

        private static int AtLeast0(int value, string name, List<string> changed)
        {
            if (value >= 0) return value;
            changed.Add(name);
            return 0;
        }

        /// <summary>Not a number becomes the usual value; a little outside becomes the limit.</summary>
        private static float Within(float value, float least, float most, float usual, string name, List<string> changed)
        {
            if (value >= least && value <= most) return value;
            // A slider's end can come back a hair outside; that is not worth a word.
            if (float.IsNaN(value) || value < least - 0.001f || value > most + 0.001f) changed.Add(name);
            return float.IsNaN(value) || float.IsInfinity(value) ? usual : value < least ? least : most;
        }
    }
}
