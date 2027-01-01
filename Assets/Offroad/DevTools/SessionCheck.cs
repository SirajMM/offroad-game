#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Part "session": what a measurement on a phone rests on, as far as a computer can tell. That settings given with the start are read whole or not at all, that Android is
    /// never asked for the heat too often, that the ways to draw go round evenly, and that afterwards the picture is as it was.
    /// </summary>
    internal static class SessionCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            // On a phone the two share one list: a test that is cut off in the first seconds must not switch off the forest the player chose.
            check.Report("the mark of the new forest's start is not the player's", Options.Keys != Options.Players && TyreTrial.Starting != "Trial.ForestStarting" && PlayerPrefs.GetInt(TyreTrial.Starting, 0) == 0, TyreTrial.Starting);
            Wishes(check);
            Heat(check);
            var counts = new int[LevelsCheck.Ways.Length];
            bool all = true, first = true;
            for (int round = 0; round < LevelsCheck.Rounds; round++)
            {
                int[] order = Enumerable.Range(0, counts.Length).Select(turn => LevelsCheck.Turn(round, turn)).ToArray();
                all &= order.Distinct().Count() == counts.Length;
                first &= ++counts[order[0]] == 1;
            }
            check.Report("each round draws every way once and begins with another", all && first && counts.Length == 8, "");

            var picture = new FixedPicture();
            string before = Now();
            var seen = new List<string>();
            foreach (FixedPicture.PictureWay way in LevelsCheck.Ways)
            {
                picture.Use(way);
                yield return null;
                if (picture.Is(way)) seen.Add(Now());
            }
            picture.Back();
            // USUAL and 85 % are the same picture on purpose.
            check.Report("every way is really set, and the picture is as before at the end", seen.Count == 8 && seen.Distinct().Count() == 7 && Now() == before, $"{seen.Distinct().Count()} different ones of {seen.Count}, now {Now()}");
        }

        private static string Now()
        {
            var p = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            return $"{p.renderScale} {p.msaaSampleCount} {p.upscalingFilter} {p.shadowDistance} {p.mainLightShadowmapResolution} {QualitySettings.lodBias} {PhoneQuality.On}";
        }

        private static void Wishes(DriveCheck check)
        {
            string wrong = "";
            void Bad(string text) { if (WishedSettings.Read(text, out string why) != null || string.IsNullOrEmpty(why)) wrong += $" '{text}'"; }
            foreach (string text in new[] { "", "Rain", "Rain=", "Rain=2", "Rain=-1", "Rain=1,", "rain=1", "3=1", "Rain=1,Rain=0", "Rain=1;Ruts=2", "NewTyres=2, Rain=1", "Usual" }) Bad(text);
            check.Report("a wish that cannot be read is refused whole", wrong == "", wrong);
            var list = WishedSettings.Read("NewTyres=2,Rain=1", out _);
            check.Report("a wish is read", list != null && list.Count == 2 && list[0] == (Option.NewTyres, 2) && list[1] == (Option.Rain, 1) && WishedSettings.Read(WishedSettings.Usual, out _)?.Count == 0, "");
            Options.Set(Option.Rain, 1);
            bool kept = WishedSettings.Kept("Rain=1", out _);
            Options.Set(Option.Rain, 0);
            check.Report("a setting that went off by itself is noticed", kept && !WishedSettings.Kept("Rain=1", out _), "");
            check.Report("a resolution is a share of the screen or refused", WishedSettings.Resolution(null) == 0f && WishedSettings.Resolution("0.75") == 0.75f && WishedSettings.Resolution("75") < 0f && WishedSettings.Resolution("0") < 0f && WishedSettings.Resolution("0,75") < 0f, "");
        }

        // A phone that answers as Android says: not a number to whoever asks a second time within 10 s, whatever they ask.
        private static void Heat(DriveCheck check)
        {
            double now = 0.0, last = -100.0;
            int asked = 0, refused = 0, status = 0;
            var watch = new HeatWatch(ahead =>
            {
                asked++;
                bool early = now - last < 10.0;
                last = now;
                if (early) refused++;
                return early ? float.NaN : ahead == 0 ? 0.5f : 0.75f;
            }, () => status);
            string empty = watch.Text(-1);
            for (int frame = 0; frame < 60 * 60; frame++) watch.Look(now = frame / 60.0);
            check.Report("the heat is asked for at most every 10 s, now and ahead by turns", refused == 0 && asked >= 5 && watch.Now == 0.5f && watch.Soon == 0.75f, $"{asked} times in a minute, {refused} refused");
            status = 2;
            watch.Look(now += 11.0);
            check.Report("the line says what is known and what is not", empty == "heat: status not known, headroom no answer now, no answer in 10 s" && watch.Text(2) == "heat: status 2, headroom 0.50 now, 0.75 in 10 s" && watch.Status == 2, watch.Text(2));
        }
    }
}
#endif
