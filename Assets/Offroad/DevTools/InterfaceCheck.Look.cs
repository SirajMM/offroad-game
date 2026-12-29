#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The pictures of every page.</summary>
    internal partial class InterfaceCheck
    {
        private static readonly (int w, int h, int edge)[] Phones = { (2316, 1080, 84), (1920, 1080, 0), (2048, 1536, 0) };

        /// <summary>One moment on each of the three screens.</summary>
        private IEnumerator Snap(string name, bool all)
        {
            float time = Time.timeScale;
            Time.timeScale = 0f;
            foreach ((int w, int h, int edge) in Phones)
            {
                yield return Use(w, h, edge);
                yield return Wait(0.35f);
                _screen.Snap(name);
                if (!all) break;
            }
            yield return Use(Phones[0].w, Phones[0].h, Phones[0].edge);
            Time.timeScale = time;
        }

        private IEnumerator Pictures()
        {
            SavedProgress.On = true;
            bool taken = false;
            int seen = 0;
            yield return Load(page =>
            {
                if (taken || ++seen < 6) return;
                taken = true;
                _screen.Use(page.Area, 2316, 1080, 84);
                page.LayOut();
                _screen.Snap("04-loading");
                _screen.Leave();
                page.Area.ShowThrough(null, default);
            });
            yield return Use(_width, _height, _edge);
            yield return Snap("01-menu-first-start", false);

            // A job with cargo and some money, earned by moving things about, so that the pages have something real to show.
            var run = _screens.run;
            TruckController truck = _screens.truck;
            yield return Tap(Texts.NewGame);
            run.SetProgress(1240, 3, id => 0);
            Job job = run.jobs.All[1];
            run.Take(job);
            truck.MoveTo(new Vector3(job.From.X, run.land.Height(job.From.X, job.From.Z), job.From.Z), 0f);
            run.Moved();
            yield return Drive(3f, 3f);
            yield return Snap("05-load", false);
            yield return Tap("Load");
            yield return Drive(6f, 3f);
            int road = job.From.Route;
            Route route = run.land.Routes[road];
            Put(route, job.From.Along - 30f, -1f);
            yield return Drive(3f, 3f);
            var input = _screens.input;
            input.SwitchAllWheel();
            var gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.62f));
            var turn = new MadeUpFinger(2).Down(At(_screens.Display.Controls.Steering.Left.Rect));
            yield return Drive(0.35f);
            turn.Up();
            yield return Drive(2.2f);
            yield return Snap("06-driving", true);
            gas.Up();

            yield return Tap("Pause");
            yield return Snap("10-pause", true);
            yield return Tap(Texts.Leave);
            yield return Snap("01-menu", true);
            yield return Tap(Texts.NewGame);
            var hold = new MadeUpFinger(1).Down(At(_screens.NewGame.Hold.Area.Rect));
            yield return Wait(0.5f);
            yield return Snap("02-new-game", false);
            hold.Up();
            yield return Tap(Texts.KeepOn);
            yield return Tap(Texts.Settings);
            yield return Snap("03-settings-controls", false);
            yield return Tap(Texts.Picture);
            yield return Snap("03-settings-picture", false);
            yield return Tap(Texts.Reading);
            yield return Snap("03-settings-reading", false);
            yield return Tap("Back");
            yield return Tap(Texts.Continue);

            // Up the hill, stuck in the mud, and out of it with the winch.
            Put(run.land.Routes[3], 118f, 1f);
            yield return Drive(3f, 3f);
            input.SwitchLock();
            input.NextMode();
            gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.75f));
            yield return Drive(4f);
            yield return Snap("07-hill", true);
            gas.Up();
            input.SwitchLock();
            input.SwitchAllWheel();
            input.NextMode(); input.NextMode(); input.NextMode();
            truck.MoveTo(new Vector3(0f, 0f, 57f), 0f);
            run.Moved();
            yield return Drive(2f, 3f);
            gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.9f));
            yield return Drive(9f, 3f);
            yield return Drive(0.5f);
            yield return Snap("08-mud", true);
            gas.Up();
            yield return Drive(1.5f);
            yield return Tap(_screens.Display.Cable.Stowed.Press.Rect);
            yield return Snap("09-winch-choose", false);
            yield return Tap(_screens.Display.Marks.HookButton(0).Rect);
            var pull = new MadeUpFinger(3).Down(At(_screens.Display.Cable.PullIn.Rect));
            yield return Drive(6f, 2f);
            yield return Drive(0.5f);
            yield return Snap("09-winch", true);
            pull.Up();

            Options.Set(Option.TextSize, 2);
            Options.Set(Option.LeftHanded, 1);
            Options.Set(Option.SteerBySlider, 1);
            Options.Set(Option.FrameRate, 1);
            yield return Drive(1f); // the frame rate counts first
            yield return Snap("11-largest-text", true);
        }

        /// <summary>Stands the truck on a road, m from its start.</summary>
        private void Put(Route route, float along, float way)
        {
            route.Sample(along, out float x, out _, out float z, out float dx, out float dz);
            _screens.truck.MoveTo(new Vector3(x, _screens.run.land.Height(x, z), z), Mathf.Atan2(dx * way, dz * way) * Mathf.Rad2Deg);
            _screens.run.Moved();
        }
    }
}
#endif
