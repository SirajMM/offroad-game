using System;
using Offroad.Core;

/// <summary>The steering wheel on the screen: what a finger that goes round it makes of the steering.</summary>
internal static class SteeringWheelTests
{
    private static (float x, float y) On(float degrees, float radius = 0.85f) => (radius * MathF.Sin(degrees * MathF.PI / 180f), radius * MathF.Cos(degrees * MathF.PI / 180f));

    private static void Go(SteeringWheel wheel, float from, float to, float step = 5f, float radius = 0.85f)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(to - from) / step));
        for (int i = 1; i <= steps; i++) { (float x, float y) = On(from + (to - from) * i / steps, radius); wheel.Move(x, y); }
    }

    private static SteeringWheel Held(float at, float radius = 0.85f)
    {
        var wheel = new SteeringWheel();
        (float x, float y) = On(at, radius);
        wheel.Take(x, y);
        return wheel;
    }

    private static bool Near(float a, float b, float by = 0.01f) => MathF.Abs(a - b) < by;

    public static void Run(Action<string, bool, string> check)
    {
        float worst = 0f;
        for (int at = -180; at < 180; at += 15) worst = MathF.Max(worst, MathF.Abs(Held(at).Angle));
        SteeringWheel turned = Held(30f);
        Go(turned, 30f, 90f);
        float before = turned.Angle;
        turned.Release();
        (float ox, float oy) = On(-140f);
        turned.Take(ox, oy);
        check("steering wheel: taking hold anywhere does not turn it", worst == 0f && Near(before, 60f) && turned.Angle == before, $"{worst} degrees; at {before:0.0} taken elsewhere {turned.Angle:0.0}");

        SteeringWheel right = Held(20f), left = Held(20f);
        Go(right, 20f, 20f + SteeringWheel.Lock * 0.5f);
        Go(left, 20f, 20f - SteeringWheel.Lock * 0.5f);
        check("steering wheel: as far as the finger goes round, right is positive", Near(right.Steer, 0.5f, 0.001f) && Near(left.Steer, -0.5f, 0.001f), $"{right.Steer:0.000}, {left.Steer:0.000}");

        // Over the place where the angle goes from 180 to -180, both ways, in fine and in coarse steps.
        float jump = 0f;
        foreach (float step in new[] { 0.7f, 5f, 40f, 90f })
            foreach (float way in new[] { 1f, -1f })
            {
                SteeringWheel wheel = Held(180f - 50f * way);
                Go(wheel, 180f - 50f * way, 180f + 50f * way, step);
                jump = MathF.Max(jump, MathF.Abs(wheel.Angle - 100f * way));
            }
        check("steering wheel: it does not jump where the angle begins anew", jump < 0.01f, $"{jump:0.0000} degrees off");

        SteeringWheel far = Held(0f);
        Go(far, 0f, 500f);
        float end = far.Steer;
        Go(far, 500f, 473f);
        float back = far.Angle;
        Go(far, 473f, 473f - 900f);
        check("steering wheel: it stops at both ends, and turns back from there at once", end == 1f && Near(back, SteeringWheel.Lock - 27f) && far.Steer == -1f, $"{end}, {back:0.0} degrees, {far.Steer}");

        // Close to the hub: a trembling finger, one that goes straight across, and one that comes out again elsewhere.
        SteeringWheel hub = Held(0f);
        Go(hub, 0f, 40f);
        float was = hub.Angle;
        for (int i = 0; i < 200; i++) hub.Move(0.02f * MathF.Sin(i * 2.4f), 0.02f * MathF.Cos(i * 1.7f));
        float trembled = hub.Angle;
        (float hx, float hy) = On(-120f);
        hub.Move(hx, hy);
        float elsewhere = hub.Angle;
        Go(hub, -120f, -110f);
        SteeringWheel across = Held(90f);
        (float ax, float ay) = On(-88f);
        across.Move(ax, ay);
        check("steering wheel: at the hub it is held and does not twitch", trembled == was && elsewhere == was && Near(hub.Angle, was + 10f) && across.Angle == 0f, $"{was:0.0}, {trembled:0.0}, {elsewhere:0.0}, then {hub.Angle:0.0}; across {across.Angle:0.0}");

        SteeringWheel wide = Held(0f);
        Go(wide, 0f, 60f, 5f, 4f);
        check("steering wheel: a finger beside it still turns it", Near(wide.Angle, 60f), $"{wide.Angle:0.0}");

        float After(float seconds, int pictures)
        {
            SteeringWheel wheel = Held(0f);
            Go(wheel, 0f, SteeringWheel.Lock);
            wheel.Release();
            for (int i = 0; i < pictures; i++) wheel.Step(seconds / pictures);
            return wheel.Angle;
        }
        float few = After(0.25f, 5), many = After(0.25f, 60), one = After(0.25f, 1);
        check("steering wheel: let go, it runs back by time and not by pictures", Near(few, many, 0.02f) && Near(one, many, 0.02f) && many > 10f && many < 60f, $"after 0.25 s {one:0.00}, {few:0.00} and {many:0.00} degrees in 1, 5 and 60 pictures");
        float least = float.MaxValue, last = SteeringWheel.Lock, longest = 0f;
        SteeringWheel home = Held(0f);
        Go(home, 0f, -SteeringWheel.Lock);
        home.Step(1f);
        bool stays = home.Steer == -1f;
        home.Release();
        for (int i = 0; i < 60 && home.Angle != 0f; i++)
        {
            home.Step(1f / 60f);
            least = MathF.Min(least, last - MathF.Abs(home.Angle));
            last = MathF.Abs(home.Angle);
            longest = (i + 1) / 60f;
            if (home.Angle > 0f) longest = 99f;
        }
        check("steering wheel: held it stays, let go it comes to the middle, not past it", stays && home.Angle == 0f && least > 0f && longest > 0.3f && longest < 0.7f, $"{longest:0.00} s");

        SteeringWheel caught = Held(0f);
        Go(caught, 0f, 100f);
        caught.Release();
        caught.Step(0.1f);
        float at2 = caught.Angle;
        (float cx, float cy) = On(170f);
        caught.Take(cx, cy);
        caught.Step(1f);
        check("steering wheel: caught while it runs back, it stays where it is", at2 > 20f && at2 < 90f && caught.Angle == at2, $"{at2:0.0}");

        SteeringWheel odd = Held(0f);
        Go(odd, 0f, 30f);
        float fine = odd.Angle;
        odd.Move(float.NaN, 1f);
        odd.Move(1f, float.PositiveInfinity);
        odd.Step(float.NaN);
        odd.Step(-1f);
        odd.Move(0f, 0f);
        bool same = odd.Angle == fine;
        odd.Release();
        odd.Move(1f, 0f);
        odd.Step(float.NaN);
        odd.Step(-5f);
        same &= odd.Angle == fine;
        odd.Reset();
        check("steering wheel: places and times that cannot be change nothing", same && odd.Angle == 0f && !odd.Held, $"{fine:0.0}");
    }
}
