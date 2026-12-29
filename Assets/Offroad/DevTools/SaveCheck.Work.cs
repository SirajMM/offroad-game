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

        private static int Parts(string place)
        {
            GameObject found = GameObject.Find(place);
            return found == null ? 0 : found.GetComponentsInChildren<Transform>().Length - 1;
        }
    }
}
#endif
