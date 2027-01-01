using System;
using Offroad;
using Offroad.Core;

/// <summary>What the winch panel says about the cable, held against the simulation: a loaded truck that helps with its own wheels while the drum turns.</summary>
internal static partial class Program
{
    private static void CableWords()
    {
        WinchConfig motor = VehicleTests.Heavy.Winch.Motor;
        int flips = 0, chance = 0, wrong = 0, ways = 0, alone = 0;
        float slackest = 0f, off = 0f;
        const int window = 20; // steps, a fifth of a second
        var last = new float[window];
        string worst = "";
        foreach (bool even in new[] { false, true })
        foreach (float pedal in new[] { 0f, 0.15f, 0.3f, 0.6f, 1f })
        foreach (float slope in new[] { 0f, 10f, 20f })
        {
            if (pedal == 0f && slope == 0f) continue; // rolls ahead and is caught again
            var rig = new Rig(On.Gravel, slope) { Mass = Rig.Kerb + 2905f, Input = new DriverInput { Handbrake = true } }.Run(0.5f).HookTo(35f);
            rig.Winch.Even = even;
            rig.Input = new DriverInput { Drive = pedal, Mode = GearMode.Low, AllWheelDrive = true };
            rig.Reel = 1f;
            var reading = new CableReading();
            reading.Begin(rig.Winch.Tension);
            float Slack() => rig.Winch.Length - (rig.AnchorX - rig.X);
            void Step() { rig.Run(Rig.Dt); reading.Step(rig.Winch.Tension, Slack(), rig.Reel, motor.MaxPull, Rig.Dt); }
            for (int i = 0; i < 300; i++) Step();

            float sum = 0f, away = 0f;
            CableState said = reading.State;
            bool pulled = rig.Winch.Tension > 500f;
            const int steps = 600;
            for (int i = 0; i < steps; i++)
            {
                Step();
                if (reading.State != said) flips++;
                said = reading.State;
                if (!even && rig.Winch.Tension > 500f != pulled) chance++;
                pulled = rig.Winch.Tension > 500f;
                sum += rig.Winch.Tension / steps;
                last[i % window] = rig.Winch.Tension;
                if (i >= window)
                {
                    float mean = 0f; // the pull itself falls while the engine gets faster, so not that of the whole drive
                    foreach (float one in last) mean += one / window;
                    away = MathF.Max(away, MathF.Abs(reading.Pull - mean));
                }
                slackest = MathF.Max(slackest, Slack());
            }
            ways++;
            bool pulls = sum > 500f;
            if (!pulls) alone++;
            if (said != (pulls ? CableState.Pulls : CableState.NoPull)) { wrong++; worst += $" {pedal}/{slope}/{even}: {said} at {sum:0} N"; }
            if (!pulls) continue;
            off = MathF.Max(off, away / sum);
        }
        Check("helping with its own wheels the truck never has a loose cable while the drum turns", slackest < CableReading.Hangs * 0.25f, $"at most {slackest * 100f:0.0} cm in {ways} drives, {alone} of them as fast as the drum and without a pull");
        Check("the panel says what is so: it pulls, or it is tight and does not", wrong == 0 && alone > 0 && alone < ways, $"{ways} drives{worst}");
        Check("and it stays with its word, though the pull of single steps comes and goes", flips == 0 && chance > 1000, $"{flips} changes; read step by step {chance}");
        Check("the pull it shows is the mean one", off < 0.05f, $"at most {off * 100f:0.0} % off the mean of the last {window} steps");

        // Just hooked, let out, and too heavy.
        var cable = new WinchModel(motor);
        var words = new CableReading();
        void Hold(float distance, float reel, float seconds)
        {
            for (float t = 0f; t < seconds; t += Rig.Dt) { cable.Step(distance, 0f, reel, Rig.Dt); words.Step(cable.Tension, cable.Length - distance, reel, motor.MaxPull, Rig.Dt); }
        }
        cable.Hook(20f);
        words.Begin(cable.Tension);
        Hold(20f, 0f, 0.5f);
        bool hangs = words.State == CableState.Loose;
        Hold(20f, 1f, 5f);
        bool heavy = words.State == CableState.Stalled;
        Hold(20f, 0f, 1f);
        bool holds = words.State == CableState.Pulls;
        Hold(20f, -1f, 3f);
        Check("just hooked it is loose, against a wall it stalls, held it pulls on, and let out it is loose again", hangs && heavy && holds && words.State == CableState.Loose, $"{hangs}, {heavy}, {holds}, {words.State}");
        words.Begin(30000f);
        Check("a cable from a saved game that held the truck pulls at once", words.State == CableState.Pulls && words.Pull == 30000f, "");
    }
}
