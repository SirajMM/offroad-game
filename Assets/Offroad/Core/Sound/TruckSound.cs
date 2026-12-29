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
            float soft = wheel.Ground.SinkDepth > 0.06f ? 1f : 0f;
            Soft += soft * share;
            Loose += (1f - soft) * share;
        }

        /// <summary>Somewhere between two steps, so that nothing jumps a hundred times a second.</summary>
        public static TruckSound Between(in TruckSound a, in TruckSound b, float t)
        {
            TruckSound s = b;
            s.EngineRpm = Mathx.Lerp(a.EngineRpm, b.EngineRpm, t);
            s.GearboxRpm = Mathx.Lerp(a.GearboxRpm, b.GearboxRpm, t);
            s.EngineLoad = Mathx.Lerp(a.EngineLoad, b.EngineLoad, t);
            s.Carried = Mathx.Lerp(a.Carried, b.Carried, t);
            s.WheelTurns = Mathx.Lerp(a.WheelTurns, b.WheelTurns, t);
            s.Speed = Mathx.Lerp(a.Speed, b.Speed, t);
            s.Slip = Mathx.Lerp(a.Slip, b.Slip, t);
            s.Sink = Mathx.Lerp(a.Sink, b.Sink, t);
            s.Loose = Mathx.Lerp(a.Loose, b.Loose, t);
            s.Soft = Mathx.Lerp(a.Soft, b.Soft, t);
            s.WinchSpeed = Mathx.Lerp(a.WinchSpeed, b.WinchSpeed, t);
            s.WinchPull = Mathx.Lerp(a.WinchPull, b.WinchPull, t);
            return s;
        }
    }
}
