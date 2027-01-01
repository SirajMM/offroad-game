using System;
using Offroad.Core;

internal static partial class Program
{
    /// <summary>Setting a truck down in few tries: <see cref="Closing"/> for the body and <see cref="AxleRest.Near"/> for its axles, against small steps alone and the whole search.</summary>
    private static void SettlingTests()
    {
        Action<string, bool, string> check = (name, ok, details) => Check("SETTLE " + name, ok, details);
        SuspensionConfig springs = SuspensionPreset.All[0].Suspension;
        const float half = OnAxles.HalfTrack;
        float weight = AxleBeam.Mass * Mathx.Gravity;

        // A body on its axles on uneven ground, as the truck does it: from where it just touches, until what is left over is as little as there.
        {
            var random = new Random(3);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int most = 0, mostBefore = 0, failed = 0;
            long tries = 0, triesBefore = 0, asked = 0, askedBefore = 0;
            float apart = 0f;
            const int places = 400;
            for (int n = 0; n < places; n++)
            {
                var ground = new float[6];
                for (int w = 0; w < 6; w++) ground[w] = R(0f, n % 2 == 0 ? 0.05f : 0.2f);
                (int Tries, int Asked, float Height, float Pitch, float Lean) Down(bool quick)
                {
                    var truck = new OnAxles { Height = 0.2f };
                    ground.CopyTo(truck.Ground, 0);
                    var closing = new Closing();
                    var answers = new AxleRest.Answers[3];
                    float rate = 6f * SuspensionModel.SpringRate(springs, OnAxles.Share), pitch = 0f, roll = rate * half * half, ease = 0.6f, last = float.MaxValue, jump = 1f, gravity = truck.Mass * Mathx.Gravity;
                    for (int a = 0; a < 3; a++) pitch += rate / 3f * truck.At[a] * truck.At[a];
                    int count = 0, turn = 1;
                    for (; turn <= 150; turn++)
                    {
                        float near = !quick || jump < 0.003f ? 0.5f : Math.Clamp(0.01f * jump * gravity, 0.5f, 200f), force = -gravity, nods = 0f, leans = 0f;
                        for (int a = 0; a < 3; a++)
                        {
                            int axle = a;
                            (float Up, float Turn) Ground(float up, float lean) { count++; return truck.OnAxle(axle, up, lean, 0f, 0f); }
                            SolidAxle x = truck.Axles[a];
                            (float Compression, float Lean) at = (x.Compression, x.Lean);
                            if (!quick || !AxleRest.Near(springs, OnAxles.Share, half, truck.Most, weight, Ground, null, near, ref at, ref answers[a])) at = AxleRest.Find(springs, OnAxles.Share, half, truck.Most, weight, Ground, null, at, near);
                            x.Place(at.Compression, at.Lean, 0f, 0f);
                            (float push, float turns) = truck.OnAxle(a, at.Compression, at.Lean, 0f, 0f);
                            force += push - weight;
                            nods += (push - weight) * truck.At[a];
                            leans += turns;
                        }
                        jump = MathF.Max(MathF.Abs(force) / gravity, MathF.Max(MathF.Abs(nods) * 2.5f / (truck.PitchInertia * Mathx.Gravity), MathF.Abs(leans) * 2.5f / (truck.LeanInertia * Mathx.Gravity)));
                        if (jump < 0.003f) { if (near <= 0.5f) break; continue; }
                        if (jump > last) { closing.Forget(); ease = MathF.Max(0.05f, ease * 0.7f); }
                        last = jump;
                        (float A, float B, float C) rough = (force / rate, nods / pitch * 2.5f, leans / roll * 2.5f);
                        (float rise, float nod, float leaned) = quick ? closing.Next(rough, 0.6f) : (rough.A * ease, rough.B * ease, rough.C * ease);
                        (rise, nod, leaned) = (Math.Clamp(rise, -0.1f, 0.1f), Math.Clamp(nod, -0.125f, 0.125f), Math.Clamp(leaned, -0.125f, 0.125f));
                        truck.Height += rise;
                        truck.Pitch += nod / 2.5f;
                        truck.Lean += leaned / 2.5f;
                        closing.Went((rise, nod, leaned));
                    }
                    return (turn, count, truck.Height, truck.Pitch, truck.Lean);
                }
                var (now, before) = (Down(true), Down(false));
                if (now.Tries > 150) failed++;
                most = Math.Max(most, now.Tries);
                mostBefore = Math.Max(mostBefore, before.Tries);
                tries += now.Tries; triesBefore += before.Tries;
                asked += now.Asked; askedBefore += before.Asked;
                apart = MathF.Max(apart, MathF.Max(MathF.Abs(now.Height - before.Height), 2.5f * MathF.Max(MathF.Abs(now.Pitch - before.Pitch), MathF.Abs(now.Lean - before.Lean))));
            }
            check("a truck is set down in few tries, and in the same place", failed == 0 && most <= 20 && asked * 2 < askedBefore && apart < 0.005f,
                $"{places} places: tries {(float)tries / places:0.0}, at most {most}, instead of {(float)triesBefore / places:0.0} and {mostBefore}; an axle asks the ground {asked / places} times instead of {askedBefore / places}; at most {apart * 1000f:0.00} mm apart");
        }

        // One axle from close by, as after a small move of the body: the same place as the whole search, and at a stop it says that it is not for it.
        {
            var random = new Random(5);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float wrong = 0f;
            int between = 0, there = 0, near = 0, whole = 0;
            for (int n = 0; n < 2000; n++)
            {
                var truck = new OnAxles { Held = true, Height = R(-0.3f, 0f) };
                for (int w = 0; w < 2; w++) truck.Ground[w] = R(-0.05f, 0.1f);
                int count = 0;
                (float, float) Ground(float up, float lean) { count++; return truck.OnAxle(0, up, lean, 0f, 0f); }
                var right = AxleRest.Find(springs, OnAxles.Share, half, truck.Most, weight, Ground);
                float room = AxleBeam.HalfSprings * MathF.Abs(right.Lean) + 0.04f;
                if (right.Compression < room || right.Compression > truck.Most - room) continue;
                between++;
                (float Compression, float Lean) at = (right.Compression + R(-0.02f, 0.02f), right.Lean + R(-0.02f, 0.02f)), from = at;
                count = 0;
                var answers = new AxleRest.Answers();
                bool found = AxleRest.Near(springs, OnAxles.Share, half, truck.Most, weight, Ground, null, 0.5f, ref at, ref answers);
                int first = count;
                count = 0;
                AxleRest.Find(springs, OnAxles.Share, half, truck.Most, weight, Ground, null, from);
                if (!found) continue;
                there++;
                near += first;
                whole += count;
                wrong = MathF.Max(wrong, MathF.Abs(at.Compression - right.Compression) + half * MathF.Abs(at.Lean - right.Lean));
            }
            var high = new OnAxles { Held = true, Height = 1f };
            (float, float) hangs = (0f, 0f);
            var none = new AxleRest.Answers();
            bool hanging = AxleRest.Near(springs, OnAxles.Share, half, high.Most, weight, (up, lean) => high.OnAxle(0, up, lean, 0f, 0f), null, 0.5f, ref hangs, ref none);
            check("an axle is found where the whole search finds it, and not at a stop", between > 1000 && there == between && wrong < 1e-4f && near * 2 < whole && !hanging, $"{there} of {between} found, at most {wrong * 1000f:0.000} mm apart, asked {(float)near / there:0.0} times instead of {(float)whole / there:0.0}; hanging: {hanging}");
        }

        // Three things that pull at each other: as a secant must, in as many steps as there are things and a few.
        {
            var closing = new Closing();
            float[,] m = { { 1f, 0.5f, -0.2f }, { 0.4f, 0.3f, 0.1f }, { -0.3f, 0.2f, 0.6f } };
            (float A, float B, float C) at = (1f, -2f, 0.5f);
            int steps = 0;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            float left = 1f;
            while (steps < 50)
            {
                (float A, float B, float C) rough = (-(m[0, 0] * at.A + m[0, 1] * at.B + m[0, 2] * at.C), -(m[1, 0] * at.A + m[1, 1] * at.B + m[1, 2] * at.C), -(m[2, 0] * at.A + m[2, 1] * at.B + m[2, 2] * at.C));
                left = MathF.Abs(rough.A) + MathF.Abs(rough.B) + MathF.Abs(rough.C);
                if (left < 1e-4f) break;
                (float a, float b, float c) = closing.Next(rough, 0.6f);
                at = (at.A + a, at.B + b, at.C + c);
                closing.Went((a, b, c));
                steps++;
            }
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            check("three things that depend on each other come to nothing in a few steps, without garbage", steps <= 6 && bytes == 0, $"{steps} steps, {left:0.0000000} left, {bytes} bytes");
        }
    }
}
