using System;
using Offroad.Core;

/// <summary>Easing off before a phone gets hot, with made-up afternoons: docs/plans/picture-and-heat.md, G2.</summary>
internal static class EasingTests
{
    // Asked once a second, though the phone answers only every ten: the same answer again must not count as a new one.
    private static (int Most, int Changes, int Last) Through(Easing easing, float seconds, Func<float, float> headroom, Func<float, int> status)
    {
        int most = easing.Step, changes = 0;
        for (float t = 0f; t < seconds; t++)
        {
            float asked = MathF.Floor(t / 10f) * 10f;
            if (easing.Look(t, headroom(asked), status(asked))) changes++;
            most = Math.Max(most, easing.Step);
        }
        return (most, changes, easing.Step);
    }

    public static void Run(Action<string, bool, string> check)
    {
        var cool = Through(new Easing(), 3600f, _ => 0.6f, _ => 0);
        check("easing off: a cool phone is left alone", cool == (0, 0, 0), $"{cool}");

        // No answer, or the 0 with which a phone says that it cannot: as if there were no easing off.
        var silent = Through(new Easing(), 3600f, _ => float.NaN, _ => -1);
        var zero = Through(new Easing(), 3600f, _ => 0f, _ => 0);
        check("easing off: a phone that says nothing is left alone", silent == (0, 0, 0) && zero == (0, 0, 0), $"{silent}, {zero}");

        var easing = new Easing();
        string steps = "";
        foreach (float h in new[] { 0.84f, 0.85f, 0.94f, 0.95f, 0.99f, 1f, 1.4f }) { easing.Look(0f, h, 0); steps += easing.Step; }
        check("easing off: down at once, further the hotter it is", steps == "0112233", steps);
        steps = "";
        foreach (int s in new[] { -1, 0, 1, 2, 3, 6 }) { var one = new Easing(); one.Look(0f, float.NaN, s); steps += one.Step; }
        check("easing off: a phone that knows only its status is heard as well", steps == "000233", steps);

        // It heats up in the sun, is eased off, and gets cool.
        easing = new Easing();
        var sun = Through(easing, 600f, t => 0.7f + t / 1800f, _ => 0);
        easing.Look(600f, 0.8f, 0);
        int between = easing.Step;
        float first = 0f, last = 0f;
        for (float t = 601f; t < 1200f && easing.Step > 0; t++)
            if (easing.Look(t, 0.7f, 0)) { if (first == 0f) first = t; last = t; }
        check("easing off: up again one step at a time, each after a cool minute", sun.Most == 3 && between == 3 && first >= 660f && last - first >= 119f && easing.Step == 0, $"up to {sun.Most}, then {between}, first {first - 601f} s, last {last - 601f} s");

        // To and fro around each of the borders, and a phone that is cooled by the easing itself.
        int flutter = 0;
        foreach (float border in new[] { Easing.Cool, Easing.Warm, Easing.Hot, Easing.Severe })
            foreach (float before in new[] { 0.5f, 1.1f }) // from cool, and eased off already
            {
                easing = new Easing();
                easing.Look(0f, before, 0);
                flutter = Math.Max(flutter, Through(easing, 1800f, t => border + (t / 10f % 2f < 1f ? 0.03f : -0.03f), _ => 0).Changes);
            }
        check("easing off: heat that comes and goes makes no flutter", flutter <= 2, $"at most {flutter} changes in half an hour");

        // Once hot, the phone stops answering: after some minutes it is as today.
        easing = new Easing();
        easing.Look(0f, 1.1f, 3);
        for (float t = 1f; t < 200f; t++) easing.Look(t, float.NaN, -1);
        check("easing off: when the answers stop, it lets go", easing.Step == 0, $"{easing.Step}");
        easing = new Easing();
        easing.Look(0f, 1.1f, 3);
        for (float t = 1f; t < 3600f; t++) easing.Look(t, float.NaN, 1);
        check("easing off: but not while the phone still says it is warm", easing.Step == 3, $"{easing.Step}");
    }
}
