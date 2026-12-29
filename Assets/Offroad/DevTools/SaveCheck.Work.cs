#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// A cargo, a place and a job that exist only here. The job has to be taken, carried, saved and paid although no line of the game
    /// knows it. The file it leaves behind is then opened by the game as players have it, without that job.
    /// </summary>
    internal partial class SaveCheck
    {
        private IEnumerator Work()
        {
            var track = Object.FindFirstObjectByType<TestTrack>();
            CargoTypes cargos = track.cargo;
            Work work = track.work;
            string usualCargo = JsonUtility.ToJson(cargos), usualWork = JsonUtility.ToJson(work);
            foreach ((CargoKind kind, int pieces) in new[] { (CargoKind.Logs, 7), (CargoKind.Crates, 8), (CargoKind.Barrels, 10), (CargoKind.Stone, 5), (CargoKind.RadioParts, 3) })
                if (_truck.GetComponent<CargoBed>().Pieces(kind) != pieces) _check.Report("pieces of " + kind, false, $"{_truck.GetComponent<CargoBed>().Pieces(kind)}, not {pieces}");
            int quarry = Parts("Quarry"), usualJobs = _run.jobs.All.Length;

            // As in Two: the assets in memory get other values for a while, the files on the disk are not touched.
            CargoList list = cargos.Copy();
            Array.Resize(ref list.All, list.All.Length + 1);
            list.All[list.All.Length - 1] = new Cargo { Id = "test-honey", Name = "Test honey", Kind = CargoKind.Barrels, Mass = 1234f, Height = 1.2f, Fragility = 1.5f };
            WorkList more = work.Copy();
            Array.Find(more.Places, p => p.Id == "quarry").Name = "Stone works";
            Array.Resize(ref more.Places, more.Places.Length + 1);
            more.Places[more.Places.Length - 1] = new PlaceSpec { Id = "test-yard", Name = "Test yard", Kind = PlaceKind.DrillSite, Route = "", X = 40f, Z = 130f };
            Array.Resize(ref more.Jobs, more.Jobs.Length + 1);
            more.Jobs[more.Jobs.Length - 1] = new JobSpec { Id = "test-job", Name = "Honey for the depot", Cargo = "test-honey", From = "test-yard", To = "depot" };
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(list) + "}", cargos);
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(more) + "}", work);
            string lentCargo = JsonUtility.ToJson(cargos), lentWork = JsonUtility.ToJson(work);
            yield return Restart();

            Job job = Array.Find(_run.jobs.All, j => j.Id == "test-job");
            _check.Report("a new job, cargo and place are there", _run.jobs.All.Length == usualJobs + 1 && job != null && job.Cargo.Mass == 1234f && job.From.X == 40f && job.Distance > 80f && job.Pay > 100 && Parts("Test yard") > 5, job == null ? "no job" : $"{job.Distance:0} m, par {job.Par:0} s, pays {job.Pay} + {job.Bonus}; {Parts("Test yard")} parts at the place");
            _check.Report("a place with another name keeps its buildings", Parts("Stone works") == quarry && quarry > 5 && Parts("Quarry") == 0, $"{quarry} parts");
            if (job == null) yield break;

            _run.SetProgress(300, 2, _ => 0);
            yield return Load(usualJobs);
            for (int i = 0; i < 12; i++) _run.Delivery.State.Step(0f, 0f, 3.4f, 0.01f);
            yield return Put(-60f, -40f, 0f);
            float whole = _run.Delivery.State.Condition, mass = _body.mass;
            _save.SaveNow();
            yield return Restart();
            job = _run.Delivery.Job;
            _check.Report("the new job goes on after a restart", job != null && job.Id == "test-job" && _run.Delivery.Stage == Stage.Carrying && _run.Delivery.State.Condition == whole && whole < 0.99f && _body.mass == mass && _run.Delivery.Money == 300, $"{whole * 100f:0.0} % whole, {_body.mass:0} kg");
            if (job == null) yield break;

            _truck.MoveTo(new Vector3(job.To.X, 0f, job.To.Z), 90f);
            _run.Moved();
            yield return Settle(4f);
            _run.Handle();
            yield return Settle(5f);
            int paid = _run.Delivery.Money - 300, fair = Mathf.RoundToInt(job.Pay * whole) + job.Bonus;
            _check.Report("the new job is paid", Mathf.Abs(paid - fair) <= 1 && _run.Delivery.Done == 3 && _truck.load < 1f, $"{paid}, for {whole * 100f:0} % of {job.Pay} and {job.Bonus}");
            _check.Report("play never changes the lists", JsonUtility.ToJson(cargos) == lentCargo && JsonUtility.ToJson(work) == lentWork, "");

            // Saved in the middle of it, then opened by the game without that job.
            yield return Load(usualJobs);
            _save.SaveNow();
            JsonUtility.FromJsonOverwrite(usualCargo, cargos);
            JsonUtility.FromJsonOverwrite(usualWork, work);
            yield return Restart();
            _save.SaveNow();
            int best = -1;
            Edit(d => best = d.Player.Best.Find(b => b.Job == "test-job")?.Pay ?? -1);
            _check.Report("a job the game no longer has: money and all results stay, the bed is empty", _run.Delivery.Money == 300 + paid && _run.Delivery.Done == 3 && _run.Delivery.Job == null && _truck.load < 1f && best == paid && _run.jobs.All.Length == usualJobs, $"{_run.Delivery.Money}, best {best}");
        }

        /// <summary>
        /// Saved with a damaged cargo on the way, then opened by a game whose lists stand in another order and whose names on the screen
        /// are all different. Only the IDs are the same.
        /// </summary>
        private IEnumerator Shuffled()
        {
            var track = Object.FindFirstObjectByType<TestTrack>();
            CargoTypes cargos = track.cargo;
            Work work = track.work;
            string usualCargo = JsonUtility.ToJson(cargos), usualWork = JsonUtility.ToJson(work);
            const string mine = "samples-radio";
            Fresh();
            yield return Restart();
            _run.SetProgress(500, 4, id => id == "supplies-camp" ? 440 : id == "stone-depot" ? 590 : 0);
            yield return Load(Array.FindIndex(_run.jobs.All, j => j.Id == mine));
            for (int i = 0; i < 12; i++) _run.Delivery.State.Step(0f, 0f, 3.4f, 0.01f);
            yield return Put(-60f, -40f, 0f);
            _save.SaveNow();
            Job was = _run.Delivery.Job;
            float whole = _run.Delivery.State.Condition, clock = _run.Delivery.Clock, mass = _body.mass, load = _truck.load;
            int place = Array.IndexOf(_run.jobs.All, was);

            CargoList list = cargos.Copy();
            Array.Reverse(list.All);
            foreach (Cargo c in list.All) c.Name = "Other " + c.Id;
            WorkList other = work.Copy();
            Array.Reverse(other.Places);
            Array.Reverse(other.Jobs);
            foreach (PlaceSpec p in other.Places) p.Name = "Other " + p.Id;
            foreach (JobSpec j in other.Jobs) j.Name = "Other " + j.Id;
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(list) + "}", cargos);
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(other) + "}", work);
            yield return Restart();

            Delivery now = _run.Delivery;
            Job job = now.Job;
            int Best(string id) => _run.Best(Array.FindIndex(_run.jobs.All, j => j.Id == id));
            bool same = job != null && job.Id == mine && job.Name == "Other " + mine && Array.IndexOf(_run.jobs.All, job) != place && job.Cargo.Id == was.Cargo.Id && job.From.Id == was.From.Id && job.To.Id == was.To.Id
                && job.Distance == was.Distance && job.Par == was.Par && job.Pay == was.Pay && job.Bonus == was.Bonus;
            _check.Report("other order, other names: the same job goes on", same && now.Stage == Stage.Carrying, job == null ? "no job" : $"{job.Id}, was number {place + 1}, is {Array.IndexOf(_run.jobs.All, job) + 1}");
            if (job == null) yield break;
            _check.Report("other order, other names: weight, damage and clock", _truck.load == load && load == was.Cargo.Mass && _body.mass == mass && now.State.Condition == whole && whole < 0.99f && now.Clock == clock, $"{_truck.load:0} kg, {whole * 100f:0.0} % whole, {now.Clock:0.0} s");
            _check.Report("other order, other names: money and best results by job", now.Money == 500 && now.Done == 4 && Best("supplies-camp") == 440 && Best("stone-depot") == 590 && Best(mine) == 0, $"{now.Money}, {now.Done} jobs");

            yield return Put(job.To.X, job.To.Z, 90f);
            whole = now.State.Condition;
            _run.Handle();
            yield return Settle(5f);
            int paid = now.Money - 500, fair = Mathf.RoundToInt(job.Pay * whole) + job.Bonus;
            bool once = Mathf.Abs(paid - fair) <= 1 && now.Done == 5 && _truck.load < 1f;
            _run.Handle();
            yield return Settle(5f);
            once &= now.Money == 500 + paid && now.Done == 5;
            // Back to the usual lists, still standing where it was paid.
            _save.SaveNow();
            JsonUtility.FromJsonOverwrite(usualCargo, cargos);
            JsonUtility.FromJsonOverwrite(usualWork, work);
            yield return Restart();
            _run.Handle();
            yield return Settle(5f);
            now = _run.Delivery;
            _check.Report("paid exactly once, also over a restart", once && now.Job == null && now.Money == 500 + paid && now.Done == 5, $"{paid}, for {whole * 100f:0.0} % of {job.Pay} and {job.Bonus}");
            _check.Report("back in the usual order: best results by job", Best("supplies-camp") == 440 && Best("stone-depot") == 590 && Best(mine) == paid && Best("logs-radio") == 0, $"{mine} {Best(mine)}");
        }

        private static int Parts(string place)
        {
            GameObject found = GameObject.Find(place);
            return found == null ? 0 : found.GetComponentsInChildren<Transform>().Length - 1;
        }
    }
}
#endif
