#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-slice-calm": the whole delivery with the calm driving display, chosen in the settings: menu, job, camp, stuck in the mud on the way, out of it with the winch, depot, receipt. Everything the player does
    /// is done by fingers on the screen, but for the steering along the road; with a picture of every step.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator SliceCalm()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            PlayerPrefs.DeleteKey(TyreTrial.Starting); // left by a run that was cut off
            SavedProgress.On = true;
            int errors = 0;
            string first = "";
            void Listen(string text, string trace, LogType type) { if (type == LogType.Log || type == LogType.Warning) return; if (errors++ == 0) first = text; }
            Application.logMessageReceived += Listen;

            yield return Load();
            yield return Use(_width, _height, _edge);
            string before = Drives();
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Picture);
            yield return Tap(Texts.NewLooks + " " + Texts.OffOn[1]);
            yield return Tap(Texts.Reading);
            yield return Tap(Texts.Calm + " " + Texts.CalmChoices[1]);
            yield return Shot("calm-01-settings");
            yield return Tap("Back");
            yield return Wait(1f);
            Report("calm slice: chosen in the settings, and the truck drives as before", WhatMatters.On && NewLooks.On && Drives() == before, before == Drives() ? "" : $"{before} | {Drives()}");
            yield return Shot("calm-02-menu");
            yield return Tap(Texts.NewGame);
            yield return Drive(2f);
            yield return Shot("calm-03-start");

            Job job = Work.jobs.All.First(j => j.Id == "logs-depot");
            yield return Tap("Job");
            yield return Pick(Map.List, job.Name);
            yield return Tap(Texts.TakeJob);
            yield return Drive(1f);
            Report("calm slice: the job is taken", Work.Delivery.Job == job && _screens.Now == Shown.Driving, $"{_screens.Now}");
            yield return Go(job.From, 1f);
            yield return Shot("calm-04-camp");
            yield return Tap("Load");
            yield return Drive(6f);
            Report("calm slice: loaded", Work.Delivery.Stage == Stage.Carrying, $"{Work.Delivery.Stage}");
            if (Work.Delivery.State == null) yield break; // said above
            // On ahead, as the truck stands: that way out of the forest is shorter to begin, and goes through the deep hole.
            Route route = Work.land.Routes[job.From.Route];
            MudHole hole = route.Mud.First(m => m.Deep);
            route.Sample(hole.At, out float holeX, out _, out float holeZ, out _, out _);
            var mud = new Stop("Deep mud", holeX, holeZ, Work.land);
            yield return Rolling(mud, 0.2f);
            yield return Shot("calm-05-road");
            Options.Set(Option.View, (int)View.Cab);
            yield return Drive(0.5f);
            Report("calm slice: the cab is seen from the cab", SitsInCab, "");
            yield return Shot("calm-06-road-cab");
            Options.Set(Option.View, 0);
            _screens.input.enabled = true;

            // Off the pedal in the middle of the hole, and on again with the rear axles alone.
            yield return IntoMud(mud);
            TruckController truck = _screens.truck;
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.95f));
            for (float t = 0f; t < 40f && !(t > 6f && Mathf.Abs(truck.Speed) < 0.05f); t += Time.deltaTime) { Time.timeScale = 3f; yield return null; }
            Time.timeScale = 1f;
            Vector3 place = truck.transform.position;
            yield return Drive(4f);
            float deep = Enumerable.Range(0, truck.WheelCount).Max(i => truck.WheelState(i).Sink), crept = (truck.transform.position - place).magnitude;
            yield return Shot("calm-07-stuck");
            gas.Up();
            Report("calm slice: stuck in the mud, and the display says so", crept < 0.3f && Calm.Trouble && WheelsShown && WaysOut, $"{crept * 100f:0} cm in 4 s with the pedal down, {deep * 100f:0} cm deep, wheels {WheelsShown}, ways out {WaysOut}");
            yield return Drive(1f);

            yield return Tap(Texts.UseWinch);
            bool asks = Display.Marks.Choosing;
            yield return Shot("calm-08-choose");
            yield return Tap(Display.Marks.HookButton(0).Rect);
            bool hooked = _screens.input.winch.Hooked;
            yield return Shot("calm-09-hooked");
            Report("calm slice: the winch is hooked by two taps", asks && hooked, $"asked {asks}, {_screens.input.winch.InReach.Count} in reach");
            var pull = new MadeUpFinger(3).Down(At(Display.Cable.PullIn.Rect));
            gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.6f));
            bool taken = false;
            float took = 0f;
            for (; took < 90f && Out(route) < 1f && _screens.input.winch.Length > _screens.input.winch.config.MinLength + 0.5f; took += Time.deltaTime)
            {
                if (!taken && took > 4f) { taken = true; yield return Shot("calm-10-pulls"); }
                Time.timeScale = 3f;
                yield return null;
            }
            Time.timeScale = 1f;
            pull.Up();
            gas.Up();
            yield return Shot("calm-11-out");
            Report("calm slice: out of the mud with the winch", Out(route) >= 1f, $"{(truck.transform.position - place).magnitude:0.0} m in {took:0} s, {Out(route):0.0} m from its edge");
            if (_screens.input.winch.Hooked) yield return Tap("Unhook");
            yield return Drive(1f);
            Report("calm slice: unhooked by a tap", !_screens.input.winch.Hooked, "");

            // On ahead out of the forest: behind it lies the hole, and there is no room to turn round. That is what the way shown says too.
            Vector3 stands = truck.transform.position, nose = truck.transform.forward;
            float Along(float metres) => Work.land.At(stands.x + nose.x * metres, stands.z + nose.z * metres).Along;
            int ahead = Along(3f) > Along(-3f) ? 1 : -1;
            float past = ahead * (Along(0f) - hole.At);
            bool back = Work.Way.Exists(w => w.Route == job.From.Route && new Vector2(w.X - mud.X, w.Z - mud.Z).magnitude < 2f);
            Report("calm slice: the way shown leads on, not back through the mud", past > 0f && !back, $"{past:0} m past the middle of the mud, {Work.WayLength:0} m to go");
            yield return Go(job.To, 1f, ahead);
            yield return Shot("calm-12-depot");
            yield return Tap("Load");
            yield return Drive(1.5f);
            yield return Shot("calm-13-unloading");
            yield return Drive(4f);
            yield return Shot("calm-14-receipt");
            Delivery.Receipt slip = Work.Delivery.Last;
            Report("calm slice: the receipt lies there", _screens.Now == Shown.Receipt && slip != null && !slip.Lost, slip == null ? $"{Work.Delivery.Stage}" : $"{slip.Total} for {slip.Condition * 100f:0} % whole");
            if (_screens.Now == Shown.Receipt) yield return Tap(Texts.DriveOn);
            yield return Drive(1f);
            yield return Shot("calm-15-after");
            Report("calm slice: today's simulation all the way", Drives() == before, Drives());
            Application.logMessageReceived -= Listen;
            Report("calm slice: no error in all of it", errors == 0, errors == 0 ? "" : $"{errors}, the first: {first}");
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <summary>How far the truck stands from the nearest hole of mud on this road, m; below 0 a part of it is in there.</summary>
        private float Out(Route route)
        {
            Vector3 p = _screens.truck.transform.position;
            Place on = Work.land.At(p.x, p.z);
            const float half = 3.5f; // m, half a truck
            return route.Mud.Min(hole => Mathf.Abs(on.Along - hole.At) - hole.Length * 0.5f - half);
        }

        /// <summary>Drives on until the middle of the truck is over the middle of the hole, and stops there.</summary>
        private IEnumerator IntoMud(Stop to)
        {
            TruckController truck = _screens.truck;
            Vector3 p = truck.transform.position;
            Place on = Work.land.At(p.x, p.z);
            var pilot = new JobPilot(truck, Work, p.x, p.z, on.Route, on.Along, to);
            _screens.input.enabled = false;
            var step = new WaitForFixedUpdate();
            Time.timeScale = 8f;
            float Middle() => new Vector2(truck.transform.position.x - to.X, truck.transform.position.z - to.Z).magnitude;
            while (Middle() > 1.5f && pilot.Clock < 300f && pilot.Stuck < 25f) { pilot.Steer(); yield return step; }
            for (float t = 0f; t < 4f && Mathf.Abs(truck.Speed) > 0.05f; t += Time.fixedDeltaTime) { truck.SteerInput = 0f; truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            Time.timeScale = 1f;
            _screens.input.enabled = true;
            yield return Drive(0.5f);
            Report("calm slice: in the deep hole on the way", Middle() < 5f, $"{Middle():0.0} m from its middle");
        }
    }
}
#endif
