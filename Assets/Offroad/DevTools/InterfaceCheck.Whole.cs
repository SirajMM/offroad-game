#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-whole": the logs for the depot from the main menu to the receipt, with everything on trial switched on by the settings, and the game left and started again half way. Pages are used with
    /// made-up fingers, the truck with pedals and wheel; nothing is set down anywhere.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private static readonly (Option Which, int Value)[] OnTrial = { (Option.NewTyres, 2), (Option.RearPair, 1), (Option.NewTruck, 1), (Option.NewForest, 1), (Option.Ruts, 2), (Option.KeepMud, 1), (Option.Trailer, 1), (Option.LooseCargo, 1), (Option.BentCable, 1), (Option.ClearView, 1) };

        private IEnumerator Whole()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            foreach ((Option which, int value) in OnTrial) Options.Set(which, value);
            PlayerPrefs.DeleteKey(TyreTrial.Starting); // left by a run that was cut off
            SavedProgress.On = true;
            int errors = 0;
            string first = "";
            void Listen(string text, string trace, LogType type) { if (type == LogType.Log || type == LogType.Warning) return; if (errors++ == 0) first = text; }
            Application.logMessageReceived += Listen;

            yield return Load();
            yield return Use(_width, _height, _edge);
            Report("whole delivery: it begins at the menu, with nothing to go on with", _screens.Now == Shown.Menu && Button(Texts.Continue) == null, $"{_screens.Now}");
            yield return Tap(Texts.NewGame);
            Report("whole delivery: all that is on trial is on", AllOn(out string what), what);
            Job job = Work.jobs.All.First(j => j.Id == "logs-depot");
            yield return Tap("Job");
            yield return Pick(Map.List, job.Name);
            yield return Tap(Texts.TakeJob);
            Report("whole delivery: the job is taken from the list", _screens.Now == Shown.Driving && Work.Delivery.Job == job && Work.Delivery.Money == 0, $"{_screens.Now}, {Work.Delivery.Job?.Name}");

            yield return Go(job.From, 1f);
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            Report("whole delivery: loaded at the camp", Work.Delivery.Stage == Stage.Carrying && Mathf.Abs(_screens.truck.load - job.Cargo.Mass) < 1f, $"{Work.Delivery.Stage}, {_screens.truck.load:0} kg");
            yield return Shot("whole-1-camp");
            if (Work.Delivery.State == null) yield break; // said above

            yield return Go(job.To, 0.5f);
            yield return Shot("whole-2-half-way");
            Vector3 place = _screens.truck.transform.position;
            float cargo = Work.Delivery.State.Condition;
            yield return Tap("Pause");
            byte[] tracks = Find<RouteRuts>().Store.Write(); // not before: the truck may still roll a little and press them
            yield return Tap(Texts.Leave);
            yield return Load();
            yield return Use(_width, _height, _edge);
            byte[] kept = Find<RouteRuts>().Store.Write();
            Report("whole delivery: after leaving, the tracks are there again", kept.Length > 5000 && System.MemoryExtensions.SequenceEqual<byte>(kept, tracks), $"{tracks.Length} bytes before, {kept.Length} after");
            yield return Tap(Texts.Continue);
            yield return Drive(2f, 4f);
            float moved = (_screens.truck.transform.position - place).magnitude;
            Report("whole delivery: truck, job and logs are as they were left", AllOn(out what) && moved < 0.05f && Work.Delivery.Job?.Id == job.Id && Work.Delivery.Stage == Stage.Carrying && Mathf.Abs(Work.Delivery.State.Condition - cargo) < 0.02f,
                $"{moved * 100f:0.0} cm moved, {Work.Delivery.Stage}, cargo {cargo * 100f:0} and {Work.Delivery.State?.Condition * 100f:0} % whole{what}");
            job = Work.Delivery.Job ?? job;

            yield return Go(job.To, 1f);
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            for (int i = 0; i < 3; i++) yield return null;
            Delivery.Receipt slip = Work.Delivery.Last;
            string says = Says(_screens.ReceiptPage);
            Report("whole delivery: the receipt says what was earned", _screens.Now == Shown.Receipt && slip != null && !slip.Lost && slip.Condition > 0.85f && slip.Total == slip.Pay + slip.Bonus - slip.Tow && Has(says, Say.Money(slip.Total)),
                slip == null ? $"no receipt, {Work.Delivery.Stage}" : $"{slip.Total} for {slip.Condition * 100f:0} % whole");
            yield return Shot("whole-3-receipt");
            if (_screens.Now == Shown.Receipt) yield return Tap(Texts.DriveOn);
            int money = Work.Delivery.Money;
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            yield return Load();
            yield return Use(_width, _height, _edge);
            Report("whole delivery: the money is there after a restart", money > 0 && slip != null && money == slip.Total && Work.Delivery.Money == money && Work.Delivery.Job == null, $"{money}, then {Work.Delivery.Money}");
            Application.logMessageReceived -= Listen;
            Report("whole delivery: no error in all of it", errors == 0, errors == 0 ? "" : $"{errors}, the first: {first}");
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        private bool AllOn(out string missing)
        {
            TruckController truck = _screens.truck;
            missing = "";
            if (!truck.GivingTyres || !truck.SolidAxles) missing += ", no new axles";
            if (truck.Ruts == null || truck.SoilGrounds == null) missing += ", no ruts in new soil";
            if (truck.GetComponentInChildren<Trial.TruckRig>() == null) missing += ", no new truck";
            var ground = Find<Trial.GroundLook>();
            if (ground == null || ground.Shown != Trial.GroundPart.All) missing += ", no new forest";
            if (Find<TrailerUse>().Trailer == null) missing += ", no trailer";
            if (Work.Delivery.Stage == Stage.Carrying && truck.Loose == null) missing += ", the cargo cannot slide";
            return missing == "";
        }

        /// <summary>Drives to a place, or a part of the way there, and stops.</summary>
        private IEnumerator Go(Stop to, float share, int ahead = 0)
        {
            TruckController truck = _screens.truck;
            Vector3 p = truck.transform.position;
            Place on = Work.land.At(p.x, p.z);
            var pilot = new JobPilot(truck, Work, p.x, p.z, on.Road > 0f ? on.Route : -1, on.Along, to, ahead);
            _screens.input.enabled = false; // it would read the pedals of the screen, which nobody holds
            var step = new WaitForFixedUpdate();
            Time.timeScale = 8f;
            while (!pilot.There && pilot.At < pilot.Points * share && pilot.Clock < 500f && pilot.Stuck < 25f && Time.timeScale > 0f) { pilot.Steer(); yield return step; }
            for (float t = 0f; t < 6f && Mathf.Abs(truck.Speed) > 0.05f && Time.timeScale > 0f; t += Time.fixedDeltaTime) { truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            _screens.input.enabled = true;
            yield return Drive(1f);
            Report($"whole delivery: drives {(share < 1f ? "half way " : "")}to {to.Name}", pilot.There || share < 1f && pilot.At >= pilot.Points * share, $"{pilot.At * 0.5f:0} of {pilot.Points * 0.5f:0} m in {pilot.Clock:0} s, from {p.x:0} {p.z:0} to {truck.transform.position.x:0} {truck.transform.position.z:0}");
        }

        private IEnumerator Shot(string name)
        {
            float time = Time.timeScale;
            Time.timeScale = 0f;
            yield return Wait(0.5f);
            // Trees, plants and stones on trial are there only for the picture they are ordered for.
            Trial.GroundLook ground = Find<Trial.GroundLook>();
            if (ground != null) ground.Draw();
            _screen.Snap(name);
            Time.timeScale = time;
        }
    }
}
#endif
