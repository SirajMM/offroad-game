#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-moments": pictures of the driving display in the moments of a delivery, for a person to look at: standing, on the road, in mud, at the winch, with the trailer, from behind and from the cab,
    /// with the three ways to steer, on a phone and on a tablet, each with the display of today and the calm one. The simulation stands still for every picture, so that two of them show the same moment.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private static readonly (int w, int h, int edge)[] PhoneAndTablet = { (2316, 1080, 84), (2048, 1536, 0) };

        private IEnumerator Moments()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            PlayerPrefs.DeleteKey(TyreTrial.Starting); // left by a run that was cut off
            NewLooks.Set(true); // the cab belongs to the new truck
            Options.Set(Option.CalmDisplay, 1);
            yield return Again(Texts.NewGame);
            yield return Drive(1f);
            Job job = Work.jobs.All.First(j => j.Id == "logs-depot");
            Work.Resume(job, true, 0.98f, 95f, 0);
            Stand(job.From.X, job.From.Z);
            yield return Drive(3f, 3f);
            for (int by = 0; by < 3; by++)
            {
                Options.Set(Option.SteerBySlider, by);
                yield return Moment("standing-" + ((SteerBy)by).ToString().ToLowerInvariant());
            }
            Options.Set(Option.SteerBySlider, 0);

            yield return Rolling(job.To, 0.3f);
            yield return Moment("road");
            yield return FromCab("road-cab", true);
            Report("moments: on the road the truck rolls", Mathf.Abs(_screens.truck.Speed) > 1f, $"{_screens.truck.Speed * 3.6f:0} km/h");
            _screens.input.enabled = true;

            // Into the deep mud of the field until it does not get any further.
            Stand(0f, 57f);
            yield return Drive(2f, 3f);
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.9f));
            yield return Drive(9f, 3f);
            yield return Drive(0.5f);
            yield return Moment("mud");
            yield return FromCab("mud-cab", false);
            gas.Up();
            yield return Drive(1.5f);
            _screens.input.winch.Search();
            _screens.Display.Marks.Choosing = true;
            yield return Moment("winch-choose");
            _screens.input.winch.HookBest();
            Report("moments: stuck in the mud the winch finds something", _screens.input.winch.Hooked, $"{_screens.truck.Speed:0.0} m/s");
            yield return Drive(0.5f); // the panel comes with the next picture; a finger before that meets nothing
            var pull = new MadeUpFinger(3).Down(At(_screens.Display.Cable.PullIn.Rect));
            yield return Drive(5f, 2f);
            yield return Drive(0.5f);
            Report("moments: the winch pulls while the button is held", _screens.input.winch.Cable == CableState.Pulls, $"{_screens.input.winch.Cable}, {_screens.input.winch.ShownPull / 1000f:0.0} kN");
            yield return Moment("winch");
            yield return FromCab("winch-cab", false);
            pull.Up();
            _screens.input.winch.Unhook();

            // With the trailer: before it, and on the way.
            Options.Set(Option.Trailer, 1);
            yield return Drive(1f);
            _use = Find<TrailerUse>();
            _use.Trailer.PutDown(new Vector3(-50f, 0f, 100f), 0f);
            yield return Drive(1f);
            yield return Before(0.6f);
            yield return Moment("trailer-before");
            yield return Tap(Texts.HookUp);
            yield return Drive(5f, 2f);
            Report("moments: the trailer is on the hook", _use.Trailer.Locked, $"{_use.Away:0.00} m");
            if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.85f));
            yield return Drive(6f);
            yield return Moment("trailer");
            gas.Up();
            Options.Set(Option.Trailer, 0);
            Options.Set(Option.CalmDisplay, 0);
            NewLooks.Set(false);
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <summary>The same moment with the display of today and the calm one, on phone and tablet.</summary>
        private IEnumerator Moment(string name)
        {
            float time = Time.timeScale;
            Time.timeScale = 0f;
            foreach ((int w, int h, int edge) in PhoneAndTablet)
            {
                yield return Use(w, h, edge);
                foreach (int calm in new[] { 0, 1 }) // ends as it goes on
                {
                    Options.Set(Option.CalmDisplay, calm);
                    yield return null;
                    yield return Shot($"moment-{name}-{(calm == 0 ? "today" : "calm")}");
                    GC.Collect(); // the pictures are large
                }
            }
            yield return Use(_width, _height, _edge);
            Time.timeScale = time;
        }

        /// <summary>The camera is at the eyes of the driver now, whatever the settings ask for.</summary>
        private bool SitsInCab
        {
            get
            {
                TruckCamera view = Camera.main.GetComponent<TruckCamera>();
                return view.Now == View.Cab && view.Eyes.HasValue && (view.transform.position - _screens.truck.transform.TransformPoint(view.Eyes.Value)).magnitude < 0.3f;
            }
        }

        private IEnumerator FromCab(string name, bool rolls)
        {
            Options.Set(Option.View, (int)View.Cab);
            yield return Drive(rolls ? 0.6f : 1f);
            bool sat = SitsInCab;
            yield return Moment(name);
            Report($"moments: {name} is seen from the cab", sat && SitsInCab, $"before the picture {sat}, after it {SitsInCab}");
            Options.Set(Option.View, 0);
            yield return Drive(rolls ? 0.2f : 1f);
        }

        /// <summary>Drives a part of the way to a place and stays on the way. The input of the player sleeps until it is woken.</summary>
        private IEnumerator Rolling(Stop to, float share)
        {
            TruckController truck = _screens.truck;
            Vector3 p = truck.transform.position;
            Place on = Work.land.At(p.x, p.z);
            var pilot = new JobPilot(truck, Work, p.x, p.z, on.Road > 0f ? on.Route : -1, on.Along, to);
            _screens.input.enabled = false;
            var step = new WaitForFixedUpdate();
            Time.timeScale = 8f;
            while (!pilot.There && (pilot.At < pilot.Points * share || truck.Speed < 1.5f) && pilot.Clock < 300f && pilot.Stuck < 25f) { pilot.Steer(); yield return step; }
            Time.timeScale = 1f;
            for (int i = 0; i < 100; i++) { pilot.Steer(); yield return step; }
        }
    }
}
#endif
