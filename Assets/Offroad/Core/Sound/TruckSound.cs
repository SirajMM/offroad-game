using System;

namespace Offroad.Core
{
    /// <summary>What the sound of the truck is worked out from: a few numbers after each physics step, nothing else.</summary>
    public struct TruckSound
    {
        /// <summary>Turns a minute of the engine, and of the shaft behind the clutch.</summary>
        public float EngineRpm, GearboxRpm;
        /// <summary>How much of what it could give the engine gives, 0 to 1.</summary>
        public float EngineLoad;
        /// <summary>What the clutch carries as a share of the most the engine can give, 0 to 1.</summary>
        public float Carried;
        /// <summary>Turns a second of the driven wheels.</summary>
        public float WheelTurns;
        /// <summary>m/s over the ground, and how fast the treads slide on it, on average.</summary>
        public float Speed, Slip;
        /// <summary>How deep the wheels are in the ground, m, on average.</summary>
        public float Sink;
        /// <summary>Share of the load that stands on loose stones, and on soft ground.</summary>
        public float Loose, Soft;
        /// <summary>m/s of the cable, and its pull as a share of the most the winch can do.</summary>
        public float WinchSpeed, WinchPull;
        /// <summary>The brakes hold. When they let go, their air is heard.</summary>
        public bool Braked;
        /// <summary>
        /// Only of an engine that can stall, which is on trial; all 0 for one that cannot. 1: nothing burns in it. How much it is dragged below the speed it can hold, 0 to 1. The starter turns it.
        /// It has just come to life and does not run evenly yet, from 1 down to 0.
        /// </summary>
        public float Dead, Labour, Starter, Catch;
        /// <summary>Gears, wheels on their ground, what strikes.</summary>
        public DrivingSound Driving;

        /// <summary>From the copy of the truck's state that everybody may read. The winch is added by whoever knows it.</summary>
        public static TruckSound Of(in TruckState truck, float mostTorque)
        {
            return new TruckSound
            {
                EngineRpm = truck.EngineRpm,
                GearboxRpm = truck.Mode == GearMode.Neutral ? 0f : MathF.Max(0f, truck.EngineRpm - truck.ClutchSlip),
                EngineLoad = truck.Shifting ? 0f : truck.EngineLoad,
                Carried = Mathx.Clamp01(MathF.Abs(truck.ClutchTorque) / mostTorque),
                Speed = truck.Speed,
                Braked = truck.Brake > 0.5f || truck.Handbrake,
            };
        }

        /// <summary>Adds one wheel. Called for each of them; <paramref name="share"/> is one through their number.</summary>
        public void Add(in WheelState wheel, float share)
        {
            WheelTurns += MathF.Abs(wheel.TurnSpeed) / (2f * MathF.PI) * share;
            if (!wheel.Grounded) return;
            Slip += wheel.SlipSpeed * share;
            Sink += wheel.Sink * share;
            if (wheel.Ground.SinkDepth > 0.06f) Soft += share;
            if (GroundLevels.Kind(wheel.Ground) == GroundKind.Gravel) Loose += share;
        }

        /// <summary>Somewhere between two steps, so that nothing jumps a hundred times a second.</summary>
        public static TruckSound Between(in TruckSound a, in TruckSound b, float t)
        {
            TruckSound s = a;
            s.Braked = b.Braked;
            s.Driving = b.Driving;
            s.Follow(b, t);
            return s;
        }

        /// <summary>
        /// Goes part of the way to <paramref name="goal"/>, for every sample. Only what the engine is made of: the other parts glide by
        /// themselves, at a slower beat.
        /// </summary>
        public void Follow(in TruckSound goal, float t)
        {
            EngineRpm = Mathx.Lerp(EngineRpm, goal.EngineRpm, t);
            GearboxRpm = Mathx.Lerp(GearboxRpm, goal.GearboxRpm, t);
            EngineLoad = Mathx.Lerp(EngineLoad, goal.EngineLoad, t);
            Carried = Mathx.Lerp(Carried, goal.Carried, t);
            WheelTurns = Mathx.Lerp(WheelTurns, goal.WheelTurns, t);
            Speed = Mathx.Lerp(Speed, goal.Speed, t);
            Slip = Mathx.Lerp(Slip, goal.Slip, t);
            Sink = Mathx.Lerp(Sink, goal.Sink, t);
            Loose = Mathx.Lerp(Loose, goal.Loose, t);
            Soft = Mathx.Lerp(Soft, goal.Soft, t);
            WinchSpeed = Mathx.Lerp(WinchSpeed, goal.WinchSpeed, t);
            WinchPull = Mathx.Lerp(WinchPull, goal.WinchPull, t);
            if (Dead != goal.Dead) Near(ref Dead, goal.Dead, t);
            if (Labour != goal.Labour) Near(ref Labour, goal.Labour, t);
            if (Starter != goal.Starter) Near(ref Starter, goal.Starter, t);
            if (Catch != goal.Catch) Near(ref Catch, goal.Catch, t);
        }

        /// <summary>Arrives, unlike the others: a dead engine is quite silent, and one that runs again sounds as if nothing had been.</summary>
        private static void Near(ref float value, float goal, float t)
        {
            value += (goal - value) * t;
            if (MathF.Abs(goal - value) < 1e-3f) value = goal;
        }

        /// <summary>The same without anything that would hurt the voice: one value that is not a number would stay in its filters for ever.</summary>
        public TruckSound Checked()
        {
            TruckSound s = this;
            Keep(ref s.EngineRpm, 10000f);
            Keep(ref s.GearboxRpm, 10000f);
            Keep(ref s.EngineLoad, 1f);
            Keep(ref s.Carried, 1f);
            Keep(ref s.WheelTurns, 100f);
            s.Speed = s.Speed < 0f ? MathF.Max(s.Speed, -100f) : s.Speed;
            if (!(s.Speed < 0f)) Keep(ref s.Speed, 100f);
            Keep(ref s.Slip, 100f);
            Keep(ref s.Sink, 2f);
            Keep(ref s.Loose, 1f);
            Keep(ref s.Soft, 1f);
            Keep(ref s.WinchSpeed, 5f);
            Keep(ref s.WinchPull, 1f);
            Keep(ref s.Dead, 1f);
            Keep(ref s.Labour, 1f);
            Keep(ref s.Starter, 1f);
            Keep(ref s.Catch, 1f);
            Keep(ref s.Driving.InputTeeth, 20000f);
            Keep(ref s.Driving.PairTeeth, 20000f);
            Keep(ref s.Driving.TransferTeeth, 20000f);
            Keep(ref s.Driving.AxleTeeth, 20000f);
            Keep(ref s.Driving.GearboxLoad, 1.5f);
            Keep(ref s.Driving.AxleLoad, 1f);
            Keep(ref s.Driving.Tread, 100f);
            Keep(ref s.Driving.WinchReel, 1f);
            Keep(ref s.Driving.CableWork, 5f);
            Keep(ref s.Driving.Water, 1f);
            Keep(ref s.Driving.Clods, 1f);
            s.Driving.Haul.Check();
            return s;
        }

        private static void Keep(ref float value, float most) => value = value > 0f ? MathF.Min(value, most) : 0f;
    }
}
