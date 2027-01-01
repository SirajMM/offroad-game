using System;
using System.Linq;
using Offroad.Core;

/// <summary>On trial: what rock, forest and open country do to the sound, water at the wheels and mud against the mudguards. Figures only; whether it sounds good is for ears.</summary>
internal static class PlaceSoundTests
{
    private const int Rate = 48000;

    private static double Loud(float[] s, int from = Rate)
    {
        double sum = 0;
        for (int i = from; i < s.Length; i++) sum += s[i] * s[i];
        return 10 * Math.Log10(sum / Math.Max(1, s.Length - from) + 1e-14);
    }

    private static float Jump(float[] s, int from = 1)
    {
        float most = 0f;
        for (int i = from; i < s.Length; i++) most = MathF.Max(most, MathF.Abs(s[i] - s[i - 1]));
        return most;
    }

    /// <summary>One click after a second in this place, and what comes back.</summary>
    private static float[] Click(Surroundings place)
    {
        var echo = new EchoVoice(Rate);
        var back = new float[2 * Rate];
        for (int i = 0; i < back.Length; i++) back[i] = echo.Next(i == Rate ? 1f : 0f, place);
        return back;
    }

    private static int Peak(float[] s, int from, int to)
    {
        int at = from;
        for (int i = from; i < to; i++) if (MathF.Abs(s[i]) > MathF.Abs(s[at])) at = i;
        return at - Rate;
    }

    private static float[] Drive(Func<float, Surroundings> place, float seconds, bool alone = false)
    {
        var voice = new TruckVoice(new VoiceConfig(), Rate);
        var echo = new EchoVoice(Rate);
        var sound = new float[(int)(seconds * Rate)];
        var s = new TruckSound { EngineRpm = 1500f, GearboxRpm = 1500f, EngineLoad = 0.6f, Carried = 0.6f };
        for (int i = 0; i < sound.Length; i++)
        {
            float dry = voice.Next(s);
            sound[i] = alone ? dry : EchoVoice.Join(dry, echo.Next(dry, place(i / (float)Rate)));
        }
        return sound;
    }

    /// <summary>Only what comes back.</summary>
    private static float[] Back(Func<int, Surroundings> place, float seconds)
    {
        var voice = new TruckVoice(new VoiceConfig(), Rate);
        var echo = new EchoVoice(Rate);
        var sound = new float[(int)(seconds * Rate)];
        var s = new TruckSound { EngineRpm = 1500f, GearboxRpm = 1500f, EngineLoad = 0.6f, Carried = 0.6f };
        for (int i = 0; i < sound.Length; i++) sound[i] = echo.Next(voice.Next(s), place(i));
        return sound;
    }

    /// <summary>Knocks heard while seven logs of 500 kg come onto the bed, and one more step with nothing.</summary>
    private static int Loading(bool place)
    {
        var ear = new TruckEar(VehicleTests.Heavy.Powertrain, 1f) { Place = place };
        int first = 0, last = 0;
        for (int i = 0; i <= 400; i++)
        {
            ear.Begin(new TruckState { EngineRpm = 700f, EngineMaxRpm = 2400f }, 6, 0.01f);
            ear.Handled(i > 0 && i % 57 == 0 ? 500f : 0f);
            last = ear.End().Driving.Cargo.Count;
            if (i == 0) first = last;
        }
        return last - first;
    }

    public static void Run(Action<string, bool, string> check)
    {
        check("each piece that is loaded knocks once, on trial only", Loading(true) == 7 && Loading(false) == 0, $"{Loading(true)} for 7 pieces, {Loading(false)} without the trial");
        // Times: a wall answers after the way there and back.
        float[] far = Click(new Surroundings { Near = 34f, NearAnswers = 1f }), near = Click(new Surroundings { Near = 8f, NearAnswers = 1f });
        int late = Peak(far, Rate, 2 * Rate), soon = Peak(near, Rate, 2 * Rate);
        check("a wall answers after the way there and back", Math.Abs(late - 68f / 343f * Rate) < 30 && Math.Abs(soon - 16f / 343f * Rate) < 30, $"34 m: {late * 1000f / Rate:0.0} ms, calculated {68f / 0.343f:0.0}; 8 m: {soon * 1000f / Rate:0.0} ms, calculated {16f / 0.343f:0.0}");
        check("a near wall answers louder than a far one", near.Max(MathF.Abs) > 1.5f * far.Max(MathF.Abs), $"{near.Max(MathF.Abs):0.000} and {far.Max(MathF.Abs):0.000} of a click of 1");
        float[] gorge = Click(new Surroundings { Near = 12f, NearAnswers = 1f, Far = 17f, FarAnswers = 1f });
        double Part(float[] s, float a, float b) => Loud(s.Skip(Rate + (int)(a * Rate)).Take((int)((b - a) * Rate)).ToArray(), 0);
        check("between two walls it goes to and fro and dies away", Part(gorge, 0.15f, 0.25f) > -100 && Part(gorge, 0.15f, 0.25f) < Part(gorge, 0.05f, 0.15f) - 6 && Part(gorge, 0.7f, 0.95f) < Part(gorge, 0.05f, 0.15f) - 30, $"{Part(gorge, 0.05f, 0.15f):0.0} dB, then {Part(gorge, 0.15f, 0.25f):0.0}, after 0.7 s {Part(gorge, 0.7f, 0.95f):0.0}");

        float[] dry = Drive(t => default, 4f, true), open = Drive(t => default, 4f), rock = Drive(t => new Surroundings { Near = 8f, NearAnswers = 1f, Far = 12f, FarAnswers = 1f }, 4f), wood = Drive(t => new Surroundings { Forest = 1f }, 4f);
        check("open country gives nothing back, to the bit", dry.SequenceEqual(open), "");
        float[] Less(float[] a) => a.Zip(dry, (x, y) => x - y).ToArray();
        double rocks = Loud(Less(rock)) - Loud(dry), woods = Loud(Less(wood)) - Loud(dry);
        check("rock answers clearly, forest softly, and neither covers the truck", rocks > -14 && rocks < -3 && woods < rocks - 5 && woods > -32, $"the echo is {rocks:0.0} dB of the truck between rocks 8 and 12 m away, {woods:0.0} dB in a forest");
        check("and it does not get loud", Math.Abs(Loud(rock) - Loud(dry)) < 2.5 && Math.Abs(Loud(wood) - Loud(dry)) < 1 && rock.All(v => MathF.Abs(v) <= 1f), $"{Loud(rock) - Loud(dry):0.0} and {Loud(wood) - Loud(dry):0.0} dB");

        // Driving past: walls that come, go, jump and move.
        Surroundings Past(float t) => ((int)(t / 0.6f) % 5) switch
        {
            0 => new Surroundings { Near = 9f + t, NearAnswers = 0.9f }, 1 => new Surroundings { Near = 31f, NearAnswers = 0.5f, Far = 6f, FarAnswers = 1f },
            2 => default, 3 => new Surroundings { Forest = 1f }, _ => new Surroundings { Near = 7f, NearAnswers = 1f, Far = 9f + 2f * t, FarAnswers = 0.7f, Forest = 0.4f },
        };
        float[] past = Drive(Past, 12f);
        check("walls that come and go make no crack", Jump(past) < 1.35f * Jump(dry), $"largest step {Jump(past):0.000}, {Jump(dry):0.000} without echo");

        // The echo alone, without the engine, whose own steps differ by more than a small crack: switched every 0.4 s it makes no larger step than one that stays. Cut off hard it would.
        var stone = new Surroundings { Near = 5f, NearAnswers = 0.9f, Forest = 1f };
        bool Sounds(int i) => i / (Rate * 2 / 5) % 2 == 0;
        float[] stays = Back(i => stone, 8f), switched = Back(i => Sounds(i) ? stone : default, 8f), cut = stays.Select((v, i) => Sounds(i) ? v : 0f).ToArray();
        check("switching the echo makes no crack, and one would be seen", Jump(switched) < 1.1f * Jump(stays) && Jump(cut) > 1.5f * Jump(stays), $"largest step of the echo alone {Jump(switched):0.0000}, {Jump(stays):0.0000} when it stays, {Jump(cut):0.0000} cut off hard");

        var random = new Random(5);
        float R(float most) => random.Next(6) == 0 ? new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -5f }[random.Next(5)] : (float)random.NextDouble() * most;
        var echo = new EchoVoice(Rate);
        bool sane = true;
        for (int i = 0; i < 300; i++)
        {
            var place = new Surroundings { Near = R(60f), NearAnswers = R(1.5f), Far = R(60f), FarAnswers = R(1.5f), Forest = R(1.5f) };
            for (int k = 0; k < 480; k++) { float x = (float)random.NextDouble() * 2f - 1f, v = EchoVoice.Join(x, echo.Next(x, place)); sane &= MathF.Abs(v) <= 1f; }
        }
        check("nonsense from the place does no harm", sane, "3 s of it");
        int waited = 0;
        while (!echo.Silent && waited < 5 * Rate) { echo.Next(0f, default); waited++; }
        echo.Rest();
        float left = 0f;
        for (int i = 0; i < Rate; i++) left = MathF.Max(left, MathF.Abs(echo.Next(0f, new Surroundings { Near = 20f, NearAnswers = 1f, Forest = 1f })));
        check("leaving the rocks it stops, and nothing old comes back later", waited < 4 * Rate && left == 0f, $"after {waited / (float)Rate:0.0} s; later {left:0.000}");

        // The real land, looked at from its roads.
        var land = Land.CreateWide(On.List);
        var ear = new PlaceEar(land);
        int places = 0, walls = 0, both = 0;
        float nearest = 99f;
        foreach (Route route in land.Routes)
            for (int k = 0; k < route.Count; k += Math.Max(1, (int)(25f / Route.Step)))
            {
                for (int i = 0; i < PlaceEar.Directions; i++) ear.Look(route.X[k], route.Z[k]);
                Surroundings now = ear.Now(0f);
                places++;
                if (now.NearAnswers > 0f) { walls++; nearest = MathF.Min(nearest, now.Near); }
                if (now.FarAnswers > 0f) both++;
            }
        check("on the large map some places answer and most do not", walls > 0 && walls < places * 0.6f, $"{walls} of {places} places on its roads, {both} from two sides, the nearest wall {nearest:0} m away");
        var field = new PlaceEar(land);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 80; i++) field.Look(0f, 20f);
        Surroundings flat = field.Now(0f);
        check("looking makes no garbage, and the open field gives nothing back", GC.GetAllocatedBytesForCurrentThread() == before && !flat.Any, "");

        // Water and mud at the wheels.
        TruckSound Wheels(bool on, float depth, float speed, float slip, Surface ground)
        {
            var ears = new TruckEar(VehicleTests.Heavy.Powertrain, 1f) { Place = on };
            ears.Begin(new TruckState { EngineRpm = 800f }, 6, 0.01f);
            for (int i = 0; i < 6; i++) { ears.Add(new WheelState { Grounded = true, Ground = ground, Load = 20000f, TreadSpeed = speed + slip, GroundSpeed = speed, SlipSpeed = slip, Compression = 0.4f }, new SuspensionConfig()); ears.Water(depth, speed + slip); }
            return ears.End();
        }
        float[] Play(DrivingSound s) { var wet = new WetVoice(Rate); var v = new float[4 * Rate]; for (int i = 0; i < v.Length; i++) v[i] = wet.Next(s); return v; }
        TruckSound off = Wheels(false, 0.5f, 4f, 3f, On.Mud), dug = Wheels(true, 0f, 1f, 7f, On.Mud), creeps = Wheels(true, 0f, 1f, 0.1f, On.Mud), stands = Wheels(true, 0.6f, 0f, 0f, On.Gravel), wades = Wheels(true, 0.6f, 1.5f, 0f, On.Gravel), fast = Wheels(true, 0.6f, 5f, 0f, On.Gravel);
        check("off, nobody hears of water or clods", off.Driving.Water == 0f && off.Driving.Clods == 0f && Play(off.Driving).All(v => v == 0f), "exactly 0");
        check("clods fly when the wheels dig, not when they creep", dug.Driving.Clods > 0.4f && creeps.Driving.Clods == 0f, $"{dug.Driving.Clods:0.00} and {creeps.Driving.Clods:0.00}");
        double slowly = Loud(Play(wades.Driving)), quickly = Loud(Play(fast.Driving)), mud = Loud(Play(dug.Driving)), idle = Loud(Drive(t => default, 3f, true));
        check("water is quiet round wheels that stand and louder the faster they go", Play(stands.Driving).All(v => v == 0f) && quickly > slowly + 2 && quickly < idle - 4 && mud < idle - 4, $"0 standing, {slowly:0.0} dB at 1.5 m/s, {quickly:0.0} at 5; clods {mud:0.0}; the truck pulling {idle:0.0}");
        double[] water = DrivingSoundTests.Octaves(Play(fast.Driving)), clods = DrivingSoundTests.Octaves(Play(dug.Driving));
        int High(double[] o) => Array.IndexOf(o, o.Max());
        check("water is higher than clods of mud", High(water) > High(clods), $"most in octave {High(water)} and {High(clods)} of those from 31 Hz up");
        var voice = new WetVoice(Rate);
        var place2 = new EchoVoice(Rate);
        float keep = voice.Next(fast.Driving) + place2.Next(0f, default);
        long made = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < Rate; i++) keep += place2.Next(voice.Next(i < Rate / 2 ? fast.Driving : dug.Driving), new Surroundings { Near = 9f, NearAnswers = 1f, Far = 20f, FarAnswers = 1f, Forest = 1f });
        check("echo, water and clods make no garbage", GC.GetAllocatedBytesForCurrentThread() == made && !float.IsNaN(keep), "");
    }
}
