#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-slice": the first whole delivery as a player sees it. The line for all new looks is pressed, then the logs go to the depot, with a picture of every step to be looked at by a person.
    /// The simulation is today's all the way.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator Slice()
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
            yield return Shot("slice-01-menu-today");
            string before = Drives();
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Picture);
            yield return Tap(Texts.NewLooks + " " + Texts.OffOn[1]);
            yield return Shot("slice-02-settings");
            yield return Tap(Texts.TrialSound);
            yield return Shot("slice-02-sound");
            yield return Tap(Texts.Picture);
            bool on = NewLooks.On && Button(Texts.NewLooks + " " + Texts.OffOn[1]).Lit;
            yield return Tap("Back");
            yield return Wait(1f);
            string after = Drives();
            Report("one line switches all looks of the slice on", on && _screens.truck.GetComponentInChildren<Trial.TruckRig>() != null && Find<Trial.GroundLook>()?.Shown == Trial.GroundPart.All, "");
            Report("and nothing of how the truck drives", before == after, before == after ? after : $"{before} | {after}");
            yield return Shot("slice-03-menu");
            yield return Tap(Texts.NewGame);
            yield return Drive(2f);
            yield return Shot("slice-04-start");

            Job job = Work.jobs.All.First(j => j.Id == "logs-depot");
            yield return Tap("Job");
            yield return Pick(Map.List, job.Name);
            yield return Shot("slice-05-job");
            yield return Tap(Texts.TakeJob);
            yield return Drive(0.7f);
            yield return Shot("slice-06-taken");
            yield return Go(job.From, 1f);
            yield return Shot("slice-07-camp");
            yield return Tap("Load");
            yield return Drive(1.5f);
            yield return Shot("slice-08-loading");
            yield return Drive(4f);
            Report("the logs are loaded", Work.Delivery.Stage == Stage.Carrying, $"{Work.Delivery.Stage}");
            yield return Shot("slice-09-loaded");
            if (Work.Delivery.State == null) yield break; // said above
            for (int part = 1; part <= 3; part++)
            {
                yield return Go(job.To, 1f / (5 - part)); // a quarter, half and three quarters of all of it, each from where it stands
                yield return Shot($"slice-1{part - 1}-road");
                if (part != 2) continue;
                Options.Set(Option.View, (int)View.Cab);
                yield return Drive(1f);
                yield return Shot("slice-11-road-cab");
                Options.Set(Option.View, 0);
                yield return Drive(1f);
            }
            yield return Go(job.To, 1f);
            yield return Shot("slice-13-depot");
            yield return Tap("Load");
            yield return Drive(1.5f);
            yield return Shot("slice-14-unloading");
            yield return Drive(3.2f);
            yield return Shot("slice-15-receipt");
            Delivery.Receipt slip = Work.Delivery.Last;
            Report("the receipt lies there", _screens.Now == Shown.Receipt && slip != null && !slip.Lost, slip == null ? $"{Work.Delivery.Stage}" : $"{slip.Total} for {slip.Condition * 100f:0} % whole");
            if (_screens.Now == Shown.Receipt) yield return Tap(Texts.DriveOn);
            yield return Drive(1f);
            yield return Shot("slice-16-after");
            Report("today's simulation all the way", Drives() == after, Drives());
            Application.logMessageReceived -= Listen;
            Report("no error in all of it", errors == 0, errors == 0 ? "" : $"{errors}, the first: {first}");
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <summary>All that decides how the truck drives and could be changed by a trial. The load is left out: it is part of the game.</summary>
        private string Drives()
        {
            TruckController t = _screens.truck;
            return $"giving {t.GivingTyres}, solid {t.SolidAxles}, ruts {t.Ruts != null}, soil {t.SoilGrounds != null}, loose {t.Loose != null}, steady {t.SteadySinking}, stalls {t.CanStall}, trailer {Find<TrailerUse>().Trailer != null}, "
                + $"{t.WheelCount} wheels, radius {t.tyre.Radius}, pressure {t.tyre.Pressure}, travel {t.suspension.Travel}, {t.GetComponentsInChildren<Collider>().Count(c => c.enabled && !c.isTrigger && c.GetComponentInParent<CargoBed>() == null)} colliders, {t.GetComponent<Rigidbody>().mass - t.load:0} kg empty";
        }
    }
}
#endif
