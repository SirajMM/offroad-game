#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The pictures of map, jobs, routes, truck setup and receipt.</summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator PagePictures()
        {
            SavedProgress.On = true;
            _screen.Leave();
            Options.Forget();
            yield return Load();
            Options.Set(Option.LessMovement, 1);
            yield return Use(_width, _height, _edge);
            yield return Tap(Button(Texts.Continue) != null ? Texts.Continue : Texts.NewGame); // the pictures before these leave a saved game
            for (int text = 0; text < 3; text += 2)
            {
                Options.Set(Option.TextSize, text);
                string large = text == 2 ? "-largest-text" : "";
                Work.GiveUp();
                _screens.setup.Use(SuspensionPreset.All[0]);
                Work.SetProgress(1240, 5, id => id == All[0].Id ? 440 : id == All[1].Id ? 385 : 0);
                Put(_screens.map.land.Routes[0], 60f, 1f);
                yield return Drive(3f, 3f);
                _screens.map.Jobs = true;
                _screens.map.Toggle();
                yield return Pick(Map.List, All[4].Name);
                yield return Snap("20-jobs" + large, true);
                yield return Tap(Texts.Routes);
                yield return Pick(Map.List, _screens.map.land.Routes[2].Name);
                yield return Tap(Texts.Choose);
                yield return Snap("21-routes" + large, true);
                yield return Tap("Back");

                Work.Take(All[4]);
                Work.Resume(All[4], true, 0.94f, 61f, 1);
                yield return Drive(1f);
                _screens.map.OpenJobs();
                yield return Snap("22-job-under-way" + large, text == 0);
                yield return Tap(Texts.GiveUp);
                yield return Snap("23-question" + large, text == 0);
                yield return Tap(Texts.KeepJob);
                yield return Pick(Map.List, All[0].Name);
                yield return Tap(Texts.Larger);
                yield return Snap("24-closed" + large, false);
                yield return Tap("Back");

                _screens.setup.Toggle();
                yield return Snap("25-setup-cargo" + large, false);
                yield return Tap("Back");
                Work.GiveUp();
                _screens.setup.SetLogs(3);
                yield return Drive(1f);
                _screens.setup.Toggle();
                yield return Settled();
                yield return Tap("Mud");
                yield return Snap("25-setup" + large, true);
                _screens.setup.Turn(SetupValue.Pressure, 1.6f);
                _screens.setup.Turn(SetupValue.Springs, 1.3f);
                yield return Tap("Back");
                _screens.setup.Toggle();
                yield return Settled();
                yield return Scroll(_screens.SetupPage.List, 1e6f);
                yield return Snap("26-setup-own" + large, false);
                yield return Tap("Back");
                _screens.setup.SetLogs(0);

                Job job = All[1];
                Work.Take(job);
                yield return Unload(job, 0.97f, 40f, 1);
                yield return Snap("27-receipt" + large, true);
                yield return Tap(Texts.DriveOn);
                Work.Take(job);
                yield return Unload(job, 1f, 40f, 0);
                yield return Snap("28-receipt-best" + large, false);
                yield return Tap(Texts.DriveOn);
                Work.Take(job);
                Work.Resume(job, true, 0.9f, 20f, 0);
                Stand(0f, 20f);
                yield return Drive(2f, 3f);
                Break();
                yield return Drive(6f);
                yield return Snap("29-cargo-lost" + large, false);
                yield return Tap(Texts.DriveOn);
            }
        }
    }
}
#endif
