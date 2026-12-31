using System;
using Offroad.Core;

/// <summary>
/// Milestone A7, switched off in the game: does a solid axle stand, swing and stop as calculation says? The tyres are plain springs here, so that it can be
/// calculated; the tyres of the game are tried in the game.
/// </summary>
internal static partial class Program
{
    /// <summary>The loaded truck that can heave, pitch and lean on three solid axles, 100 times a second, in the order of the game. Small angles.</summary>
    private class OnAxles
    {
        public const float Tyre = 600000f, HalfTrack = 1.05f;
        public static readonly float Share = VehicleTests.Heavy.DesignMass / 6f;
        public readonly SolidAxle[] Axles = { new SolidAxle(), new SolidAxle(), new SolidAxle() };
        public readonly SuspensionConfig Spring;
        public readonly float[] Ground = new float[6], Load = new float[6], At = new float[3];
        public readonly float Mass, LeanInertia, PitchInertia, Most;
        public float Height, Pitch, Lean, HeightSpeed, PitchSpeed, LeanSpeed;
        public float TyreDamper = TyreGive.Damping, Push, Nod; // Push leans the body to the right side up, Nod lifts its nose, N m
        public bool Held;                                 // the body stays where it is
        public bool Pair;                                 // the rear axles share their springs

        public OnAxles(SuspensionConfig spring = null, bool loaded = true)
        {
            Mass = (loaded ? VehicleTests.Heavy.DesignMass : VehicleTests.Heavy.KerbMass) - 3f * AxleBeam.Mass;
            Spring = spring ?? SuspensionPreset.All[0].Suspension;
            Most = Spring.Travel * 1.3f;
            // Judgement: the truck without axles as wide as 0.9 m and as long as 2.2 m around its middle.
            LeanInertia = Mass * 0.9f * 0.9f;
            PitchInertia = Mass * 2.2f * 2.2f;
            for (int a = 0; a < 3; a++) At[a] = VehicleTests.Heavy.Axles[a].Z - Balance.Centre(loaded).Along;
        }

        /// <summary>A body that is held, its springs pressed by this much, and its axle still.</summary>
        public static OnAxles Hold(SuspensionConfig spring, float pressed)
        {
            var truck = new OnAxles(spring) { Held = true };
            float carried = 2f * SuspensionModel.Force(truck.Spring, Share, pressed, 0f) + AxleBeam.Mass * Mathx.Gravity;
            truck.Height = -carried / (2f * Tyre) - pressed;
            foreach (SolidAxle axle in truck.Axles) axle.Place(pressed, 0f, 0f, 0f);
            return truck;
        }

        public (float Up, float Turn) OnAxle(int a, float compression, float lean, float speed, float leanSpeed)
        {
            float up = 0f, turn = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                int w = a * 2 + (s + 1) / 2;
                float into = Ground[w] - (Height + Pitch * At[a] + compression + s * HalfTrack * (Lean + lean));
                Load[w] = into <= 0f ? 0f : MathF.Max(0f, Tyre * into - TyreDamper * (speed + s * HalfTrack * leanSpeed));
                up += Load[w];
                turn += s * HalfTrack * Load[w];
            }
            return (up, turn);
        }

        public OnAxles Run(float seconds, float dt = 0.01f)
        {
            for (int n = (int)MathF.Round(seconds / dt); n > 0; n--)
            {
                float force = -Mass * Mathx.Gravity, turn = Push, nod = Nod;
                for (int a = 0; a < 3; a++) Axles[a].Move(HeightSpeed + PitchSpeed * At[a], LeanSpeed, Most, dt);
                for (int a = 0; a < 3; a++)
                {
                    SolidAxle x = Axles[a], y = Pair && a > 0 ? Axles[3 - a] : null;
                    (float up, float turns) = OnAxle(a, x.Compression, x.Lean, x.Speed, x.LeanSpeed);
                    float left = Takes(x, y, -AxleBeam.HalfSprings), right = Takes(x, y, AxleBeam.HalfSprings);
                    float bar = x.Drive(up, turns, ref left, ref right, Damps(x, -AxleBeam.HalfSprings), Damps(x, AxleBeam.HalfSprings), y == null ? AxleBeam.Bar(Spring, Share, HalfTrack) : AxlePair.OwnBar(Spring, Share, HalfTrack),
                        AxleBeam.BarDamper(Spring, Share, HalfTrack), y == null ? 0f : AxlePair.SharedBar(Spring, Share, HalfTrack, x.Lean, y.Lean), 1f, dt);
                    (left, right) = (left - x.StopLeft, right - x.StopRight);
                    force += left + right;
                    turn += AxleBeam.HalfSprings * (right - left) + bar - x.StopLean;
                    nod += (left + right) * At[a];
                }
                if (Held) continue;
                HeightSpeed += force / Mass * dt;
                LeanSpeed += turn / LeanInertia * dt;
                PitchSpeed += nod / PitchInertia * dt;
                Height += HeightSpeed * dt;
                Lean += LeanSpeed * dt;
                Pitch += PitchSpeed * dt;
            }
            return this;
        }

        private float Damps(SolidAxle x, float side) => SuspensionModel.DamperRate(Spring, Share, x.PressingAt(side));

        private float Takes(SolidAxle x, SolidAxle other, float side) => other == null ? SuspensionModel.Force(Spring, Share, x.At(side), x.PressingAt(side))
            : AxlePair.Spring(Spring, Share, x.At(side), other.At(side), x.PressingAt(side));

        /// <summary>What the first axle has in swing, springs, bar, tyres and height, J, under a held body and with springs that stay pressed.</summary>
        public float Energy()
        {
            SolidAxle x = Axles[0];
            float k = SuspensionModel.SpringRate(Spring, Share), e = 0.5f * AxleBeam.Mass * x.Speed * x.Speed + 0.5f * AxleBeam.Inertia * x.LeanSpeed * x.LeanSpeed;
            e += AxleBeam.Mass * Mathx.Gravity * x.Compression + 0.5f * AxleBeam.Bar(Spring, Share, HalfTrack) * x.Lean * x.Lean;
            for (int s = -1; s <= 1; s += 2)
            {
                float into = Ground[(s + 1) / 2] - (Height + x.Compression + s * HalfTrack * x.Lean), pressed = x.At(s * AxleBeam.HalfSprings);
                e += 0.5f * Tyre * into * into + 0.5f * k * pressed * pressed;
            }
            return e;
        }
    }

    /// <summary>The same truck at rest as nine linear equations. Shares nothing with <see cref="SolidAxle"/>.</summary>
    private static float[] NineEquations(OnAxles t, float[] ground, out float leans)
    {
        double k = SuspensionModel.SpringRate(t.Spring, OnAxles.Share), bar = AxleBeam.Bar(t.Spring, OnAxles.Share, OnAxles.HalfTrack);
        var m = new double[9, 10]; // height, pitch, lean, then height and lean of each axle; the last column is what pushes
        void Join(double rate, double push, params (int At, double Times)[] parts)
        {
            foreach ((int i, double p) in parts) { m[i, 9] += push * p; foreach ((int j, double q) in parts) m[i, j] += rate * p * q; }
        }
        m[0, 9] = -t.Mass * Mathx.Gravity;
        m[2, 9] = t.Push;
        for (int a = 0; a < 3; a++)
        {
            int h = 3 + a * 2;
            m[h, 9] = -AxleBeam.Mass * Mathx.Gravity;
            foreach (int side in new[] { -1, 1 })
            {
                Join(k, 0, (h, 1), (h + 1, side * AxleBeam.HalfSprings), (0, -1), (1, -t.At[a]), (2, -side * AxleBeam.HalfSprings));
                Join(OnAxles.Tyre, OnAxles.Tyre * ground[a * 2 + (side + 1) / 2], (h, 1), (h + 1, side * OnAxles.HalfTrack));
            }
            Join(bar, 0, (h + 1, 1), (2, -1));
        }
        for (int p = 0; p < 9; p++)
            for (int r = 0; r < 9; r++)
            {
                if (r == p) continue;
                double times = m[r, p] / m[p, p];
                for (int j = p; j < 10; j++) m[r, j] -= times * m[p, j];
            }
        double At(int i) => m[i, 9] / m[i, i];
        var load = new float[6];
        for (int w = 0; w < 6; w++) load[w] = (float)(OnAxles.Tyre * (ground[w] - At(3 + w / 2 * 2) - (w % 2 == 0 ? -1 : 1) * OnAxles.HalfTrack * At(4 + w / 2 * 2)));
        leans = (float)At(2);
        return load;
    }

    private static float Hertz(Func<float> next, float dt, float seconds)
    {
        float last = next(), first = -1f, latest = 0f;
        int count = 0;
        for (int i = 1; i < seconds / dt; i++)
        {
            float now = next();
            if (last < 0f && now >= 0f)
            {
                latest = (i - now / (now - last)) * dt;
                if (first < 0f) first = latest; else count++;
            }
            last = now;
        }
        return count / (latest - first);
    }

    private static void SolidAxleTests()
    {
        void check(string name, bool ok, string detail) => Check("A7 " + name, ok, detail);
        const float dt = 0.01f, turns = 2f * MathF.PI, usual = 0.09f;
        SuspensionConfig springs = SuspensionPreset.All[0].Suspension, loose = springs.Copy();
        loose.BumpDamping = loose.ReboundDamping = 0f;
        float k = SuspensionModel.SpringRate(springs, OnAxles.Share), bar = AxleBeam.Bar(springs, OnAxles.Share, OnAxles.HalfTrack), half = OnAxles.HalfTrack, inside = AxleBeam.HalfSprings;

        float off = 0f, whole = 0f;
        foreach ((float high, float push) in new[] { (0f, 0f), (0.05f, 0f), (0f, 15000f) })
        {
            var truck = new OnAxles { Push = push };
            truck.Ground[0] = high;
            truck.Run(40f);
            float[] right = NineEquations(truck, truck.Ground, out float leans);
            float sum = 0f;
            for (int w = 0; w < 6; w++) { off = MathF.Max(off, MathF.Abs(truck.Load[w] - right[w])); sum += truck.Load[w]; }
            whole = MathF.Max(whole, MathF.Abs(sum - VehicleTests.Heavy.DesignMass * Mathx.Gravity));
            off = MathF.Max(off, 1e5f * MathF.Abs(truck.Lean - leans));
        }
        check("the truck stands as nine equations say: level, one wheel 5 cm up, pushed to the side", off < 100f && whole < 60f, $"a wheel off by at most {off:0} N of about 20,300, the whole truck by {whole:0} N");

        // The other presets too: against leaning as stiff as the two wheels it replaces, springs and bar together.
        float apart = 0f;
        foreach (SuspensionPreset p in SuspensionPreset.All)
        {
            float rate = SuspensionModel.SpringRate(p.Suspension, OnAxles.Share), lean = 0.01f, up = lean * half;
            float today = half * (2f * rate * up + 2f * SuspensionModel.AntiRollForce(p.Suspension, OnAxles.Share, up, -up)), beam = (2f * rate * inside * inside + AxleBeam.Bar(p.Suspension, OnAxles.Share, half)) * lean;
            apart = MathF.Max(apart, MathF.Abs(beam / today - 1f));
        }
        check("against leaning it is as stiff as two wheels of today, with every setup", apart < 0.001f, $"at most {apart * 100f:0.00} % apart");

        float Hop(bool lean) => MathF.Sqrt(lean ? (2f * half * half * OnAxles.Tyre + 2f * inside * inside * k + bar) / AxleBeam.Inertia : 2f * (OnAxles.Tyre + k) / AxleBeam.Mass) / turns;
        float fine = 0f, coarse = 0f;
        foreach (bool lean in new[] { false, true })
            foreach (float step in new[] { 0.001f, dt })
            {
                OnAxles truck = OnAxles.Hold(loose, usual);
                truck.TyreDamper = 0f;
                SolidAxle x = truck.Axles[0];
                x.Place(usual + (lean ? 0f : 0.01f), lean ? 0.01f : 0f, 0f, 0f);
                float hertz = Hertz(() => { truck.Run(step, step); return lean ? x.Lean : x.Compression - usual; }, step, 20f), wrong = MathF.Abs(hertz / Hop(lean) - 1f);
                if (step < dt) fine = MathF.Max(fine, wrong); else coarse = MathF.Max(coarse, wrong);
            }
        check("it hops and leans as fast as sqrt(stiffness / mass) says", fine < 0.003f && coarse < 0.03f, $"{Hop(false):0.00} and {Hop(true):0.00} Hz; off by {fine * 100f:0.00} % at 1 ms and {coarse * 100f:0.0} % at 10 ms");

        {
            OnAxles truck = OnAxles.Hold(loose, usual);
            truck.TyreDamper = 0f;
            float rest = truck.Energy();
            truck.Axles[0].Place(usual + 0.01f, 0.01f, 0f, 0f);
            float start = truck.Energy() - rest, first = 0f, last = 0f, most = 0f;
            for (int i = 0; i < 6000; i++)
            {
                truck.Run(dt);
                float e = truck.Energy() - rest;
                if (i < 500) first += e / 500f;
                if (i >= 5500) last += e / 500f;
                most = MathF.Max(most, e);
            }
            check("without dampers its energy does not grow in a minute", last < first * 1.01f && last > first * 0.9f && most < start * 1.5f, $"the last 5 s against the first {last / first * 100f:0.0} %, highest {most / start * 100f:0} % of the start");
        }

        // The longest step that still holds, with every setup and the stiffest springs a player can choose.
        {
            SuspensionConfig hard = springs.Copy();
            hard.Frequency = SetupLimits.MostFrequency;
            hard.BumpDamping = SetupLimits.MostBump;
            hard.ReboundDamping = SetupLimits.MostRebound;
            hard.AntiRoll = SetupLimits.MostAntiRoll;
            float shortest = 1f;
            string line = "";
            foreach (SuspensionConfig c in new[] { springs, SuspensionPreset.All[4].Suspension, hard })
            {
                float good = 0f;
                for (float step = 0.004f; step < 0.06f; step += 0.0005f)
                {
                    OnAxles truck = OnAxles.Hold(c, usual);
                    SolidAxle x = truck.Axles[0];
                    x.Place(usual + 0.01f, 0.01f, 0f, 0f);
                    truck.Run(20f, step);
                    if (MathF.Abs(x.Compression - usual) > 0.001f || MathF.Abs(x.Lean) > 0.001f) break;
                    good = step;
                }
                shortest = MathF.Min(shortest, good);
                line += $"{(line == "" ? "" : ", ")}{good * 1000f:0.0} ms";
            }
            check("a step of 10 ms calms down with every setup, the hardest a player can choose too", shortest >= 0.0105f, $"longest that does: {line}");
        }

        // Thrown against the ends of its travel.
        {
            float out_ = 0f, gain = 0f, given = 0f;
            var random = new Random(5);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int n = 0; n < 2000; n++)
            {
                var x = new SolidAxle();
                float most = 0.585f;
                x.Place(R(0.1f, 0.4f), R(-0.1f, 0.1f), R(-20f, 20f), R(-20f, 20f));
                for (int i = 0; i < 20; i++)
                {
                    (float speed, float lean) = (x.Speed, x.LeanSpeed);
                    x.Move(0f, 0f, most, dt);
                    out_ = MathF.Max(out_, MathF.Max(MathF.Max(-x.At(-inside), -x.At(inside)), MathF.Max(x.At(-inside), x.At(inside)) - most));
                    float Swing(float v, float w) => 0.5f * AxleBeam.Mass * v * v + 0.5f * AxleBeam.Inertia * w * w;
                    gain = MathF.Max(gain, Swing(x.Speed, x.LeanSpeed) - Swing(speed, lean));
                    given = MathF.Max(given, MathF.Abs((x.StopLeft + x.StopRight) * dt - AxleBeam.Mass * (x.Speed - speed)));
                    given = MathF.Max(given, MathF.Abs(((x.StopRight - x.StopLeft) * inside + x.StopLean) * dt - AxleBeam.Inertia * (x.LeanSpeed - lean)));
                }
            }
            check("the ends of the travel hold it, take energy and give the body what they took", out_ < 0.02f && gain < 1f && given < 2f, $"2000 throws: at most {out_ * 1000f:0} mm over the end, {gain:0.0} J won, {given:0.0} N s missing");
        }

        // Found at once where it would come to rest by itself, or hangs.
        {
            float wrong = 0f, differs = 0f;
            int far = 0, close = 0;
            string where = "";
            foreach ((float height, float left, float right) in new[] { (-0.14f, 0f, 0f), (-0.14f, 0.12f, 0f), (-0.14f, 0f, 0.25f), (-0.25f, 0.05f, -0.4f), (0.3f, 0f, 0f), (0.02f, 0.1f, -0.1f), (-0.5f, 0.05f, 0f) })
            {
                var truck = new OnAxles { Held = true, Height = height };
                for (int w = 0; w < 6; w++) truck.Ground[w] = w % 2 == 0 ? left : right;
                truck.Run(20f);
                (float compression, float lean) = AxleRest.Find(springs, OnAxles.Share, half, truck.Most, AxleBeam.Mass * Mathx.Gravity, (at, leans) => truck.OnAxle(0, at, leans, 0f, 0f));
                float d = MathF.Abs(compression - truck.Axles[0].Compression) + half * MathF.Abs(lean - truck.Axles[0].Lean);
                // From any other place to begin it is the same one, and from close by it asks less often.
                foreach ((float, float) guess in new[] { (0.1f, 0.2f), (truck.Most, -0.2f), (compression + 0.003f, lean - 0.002f) })
                {
                    int asked = 0;
                    var from = AxleRest.Find(springs, OnAxles.Share, half, truck.Most, AxleBeam.Mass * Mathx.Gravity, (at, leans) => { asked++; return truck.OnAxle(0, at, leans, 0f, 0f); }, null, guess);
                    differs = MathF.Max(differs, MathF.Abs(from.Compression - compression) + half * MathF.Abs(from.Lean - lean));
                    if (guess.Item1 == 0.1f) far += asked; else if (guess.Item2 != -0.2f) close += asked;
                }
                if (d > wrong) (wrong, where) = (d, $"body at {height:0.00} m, ground {left:0.00} and {right:0.00} m");
            }
            check("the place to stand is found at once", wrong < 0.001f, $"at most {wrong * 1000f:0.00} mm from where it settles by itself, {where}");
            check("wherever the search for it begins, and from close by sooner", differs < 1e-4f && close < far, $"at most {differs * 1000f:0.000} mm apart; the ground was asked {close} times instead of {far}");
        }

        {
            var truck = new OnAxles();
            truck.Ground[0] = 0.1f;
            truck.Run(5f);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            truck.Run(100f);
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            double each = watch.Elapsed.TotalMilliseconds * 1000.0 / 10000.0;
            check("it makes no garbage and costs next to nothing", bytes == 0 && each < 20.0, $"three axles, their springs and plain tyres: {each:0.00} us a step on this computer");
        }
    }
}
