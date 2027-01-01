#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-today": pictures of today's driving display alone, over a plain ground, in states that are the same each time. To be compared point by point between two states of the code, when something
    /// under the display was built anew and nothing of it may be seen. It judges nothing itself.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator Today()
        {
            yield return Again(Texts.NewGame);
            yield return Drive(1f);
            Camera view = Camera.main;
            (int seen, CameraClearFlags clear, Color ground) = (view.cullingMask, view.clearFlags, view.backgroundColor);
            int taken = 0;
            IEnumerator Take(string name)
            {
                Time.timeScale = 0f;
                yield return Wait(0.4f);
                (view.cullingMask, view.clearFlags, view.backgroundColor) = (0, CameraClearFlags.SolidColor, new Color(0.3f, 0.45f, 0.35f));
                _screen.Snap("today-" + name);
                (view.cullingMask, view.clearFlags, view.backgroundColor) = (seen, clear, ground);
                taken++;
                System.GC.Collect(); // the pictures are large
            }
            IEnumerator Steps(int steps, DriverInput input) // by steps and not by pictures, so that it comes out the same
            {
                var step = new WaitForFixedUpdate();
                Time.timeScale = 1f;
                for (int i = 0; i < steps; i++) { _screens.truck.Input = input; yield return step; }
                Time.timeScale = 0f;
            }

            Work.Resume(Work.jobs.All[4], true, 0.94f, 61f, 0);
            foreach ((string place, float z, DriverInput input, int steps) in new[]
            {
                ("firm", 150f, new DriverInput { Handbrake = true }, 400), ("rolling", 150f, new DriverInput { Drive = 0.8f, AllWheelDrive = true, DiffLock = true }, 500), ("mud", 57f, new DriverInput { Drive = 0.9f }, 900),
            })
            {
                Stand(0f, z);
                _screens.input.enabled = false;
                yield return Steps(steps, input);
                yield return Take(place);
                // One shape after another, all of the same moment.
                foreach ((int w, int h, int edge) in new[] { (1920, 1080, 0), (2048, 1536, 0) })
                {
                    yield return Use(w, h, edge);
                    for (int by = 0; by < 3; by++)
                    {
                        Options.Set(Option.SteerBySlider, by);
                        Options.Set(Option.LeftHanded, by % 2);
                        Options.Set(Option.TextSize, by);
                        Options.Set(Option.GearsByHand, by / 2);
                        yield return Take($"{place}-{by}");
                    }
                    foreach (Option one in new[] { Option.SteerBySlider, Option.LeftHanded, Option.TextSize, Option.GearsByHand }) Options.Set(one, 0);
                }
                yield return Use(_width, _height, _edge);
            }
            _screens.input.winch.HookBest();
            yield return Take("winch");
            Report("today's display: the pictures are taken", taken == 22 && _screens.input.winch.Hooked, $"{taken}, {_screens.truck.State.EngineRpm:0.000} rpm at the end");
            _screens.input.enabled = true;
            Time.timeScale = 1f;
        }
    }
}
#endif
