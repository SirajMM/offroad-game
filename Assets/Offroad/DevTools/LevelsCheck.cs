#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Part "levels": what each way to draw the picture costs a phone. The truck stands at three places, and at each eight ways are drawn by turns, three rounds, so that
    /// they are compared within seconds and at the same heat. The resolution never adapts meanwhile. Each line says from when to when by the clock of the phone;
    /// tools/phone-check.sh puts the clock and load of the graphics chip beside it. On a computer it only shows that the part works: its times say nothing about a phone.
    /// </summary>
    internal static class LevelsCheck
    {
        public const int Rounds = 3;
        private const float Settle = 1f, Measure = 5f;

        /// <summary>The usual level at 85 % is there twice, once by its name: the difference between the two is what chance does.</summary>
        public static readonly FixedPicture.PictureWay[] Ways =
        {
            new FixedPicture.PictureWay("SAVING", 0, PictureLevel.All[0].Highest),
            new FixedPicture.PictureWay("USUAL", 1, PictureLevel.All[1].Highest),
            new FixedPicture.PictureWay("FINE", 2, PictureLevel.All[2].Highest),
            new FixedPicture.PictureWay("65 %", 1, 0.65f),
            new FixedPicture.PictureWay("75 %", 1, 0.75f),
            new FixedPicture.PictureWay("85 %", 1, 0.85f),
            new FixedPicture.PictureWay("75 % with FSR", 1, 0.75f, filter: UpscalingFilterSelection.FSR),
            new FixedPicture.PictureWay("85 % with 4 samples", 1, 0.85f, smoothing: 4),
        };

        /// <summary>Which way comes at this turn. Each round begins with another one, or the first would always be drawn by a chip that has just rested.</summary>
        public static int Turn(int round, int turn) => (round * 3 + turn) % Ways.Length;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            while (!WarmUp.Done) yield return null;
            bool phone = Application.isMobilePlatform;
            float settle = phone ? Settle : 0.1f, measure = phone ? Measure : 0.4f;
            var truck = Object.FindFirstObjectByType<TruckController>();
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Debug.Log($"DRIVECHECK levels {SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, screen {Screen.width}x{Screen.height}, FSR {(FSRUtils.IsSupported() ? "can be drawn" : "CANNOT be drawn here, its line is the plain way")}");
            var picture = new FixedPicture();
            FrameMeter meter = FrameMeter.Begin();
            int drawn = 0, wrong = 0;
            float moved = 0f;
            var places = new (string Name, int Route, float Share)[] { ("Field", -1, 0f), ("Forest Track", 0, 0.45f), ("Ridge Ledge", 2, 0.5f) };
            foreach ((string name, int number, float share) in places)
            {
                float x = 0f, z = -40f, dx = 0f, dz = 1f;
                if (number >= 0) land.Routes[number].Sample(land.Routes[number].Length * share, out x, out _, out z, out dx, out dz);
                truck.MoveTo(new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                truck.Input = new DriverInput { Handbrake = true };
                yield return new WaitForSecondsRealtime(4f);
                Vector3 at = truck.transform.position;
                for (int round = 0; round < Rounds; round++)
                    for (int turn = 0; turn < Ways.Length; turn++)
                    {
                        FixedPicture.PictureWay way = Ways[Turn(round, turn)];
                        picture.Use(way);
                        yield return new WaitForSecondsRealtime(settle);
                        meter.Restart();
                        yield return new WaitForSecondsRealtime(measure);
                        if (!picture.Is(way) || meter.Times.Count == 0) wrong++;
                        meter.Tell($"level {name}; {way.Name}; round {round + 1}", true);
                        drawn++;
                    }
                moved = Mathf.Max(moved, Vector3.Distance(at, truck.transform.position));
                if (number != 0) continue;
                // For the eye, at the place with the most needles. Not among the measured ones: writing a picture takes longer than drawing it.
                for (int i = 0; i < Ways.Length; i++)
                {
                    picture.Use(Ways[i]);
                    yield return new WaitForSecondsRealtime(0.3f);
                    string file = $"level-{i + 1}.png";
                    if (phone) { ScreenCapture.CaptureScreenshot(file); yield return new WaitForSecondsRealtime(1f); } // Unity adds the folder by itself
                    else QualityCheck.Look(folder, Path.GetFileNameWithoutExtension(file));
                    Debug.Log($"DRIVECHECK picture {file}: {Ways[i].Name}");
                }
            }
            picture.Back();
            Object.Destroy(meter.gameObject);
            int all = places.Length * Rounds * Ways.Length;
            check.Report("eight ways to draw were measured by turns, and none adapted meanwhile", drawn == all && wrong == 0, $"{drawn} of {all}, {wrong} not as asked");
            check.Report("the truck stood still", moved < 0.05f, $"{(moved * 100f).ToString("0.0", CultureInfo.InvariantCulture)} cm");
        }
    }
}
#endif
