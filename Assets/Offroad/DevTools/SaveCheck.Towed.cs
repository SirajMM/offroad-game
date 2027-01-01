#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial: the logs for the depot on the trailer. Driven by pedals and wheel from the camp to the depot, with a new start half way and one while unloading.</summary>
    internal partial class SaveCheck
    {
        private TrailerController _behind;

        private void FindBehind() => _behind = Object.FindFirstObjectByType<TrailerUse>().Trailer;

        private int LogsOnTruck() => _setup.logs.Count(l => l.activeSelf);
        private int LogsOnTrailer() => _behind.TryGetComponent(out TrailerBed bed) ? bed.Shown : 0;
        private string Where() => $"truck {_truck.load:0} kg and {LogsOnTruck()} logs, trailer {_behind.Load:0} kg and {LogsOnTrailer()} logs, {_run.Delivery.Stage}";
        private bool OnlyTrailer(Job job) => _truck.load == 0f && LogsOnTruck() == 0 && Mathf.Abs(_behind.Load - job.Cargo.Mass) < 1f && Mathf.Abs(_behind.Body.mass - _behind.spec.KerbMass - job.Cargo.Mass) < 1f && LogsOnTrailer() == 7;
        private bool Empty() => _truck.load == 0f && LogsOnTruck() == 0 && _behind.Load == 0f && LogsOnTrailer() == 0;

        private void Picture(string name)
        {
            Transform r = _behind.transform;
            _check.TakePicture(name, r.position + r.TransformVector(new Vector3(7f, 3.2f, 5f)), r.position + new Vector3(0f, 0.8f, 0f));
        }

        private IEnumerator Towed()
        {
            Options.Set(Option.Trailer, 1);
            Fresh();
            yield return Restart();
            yield return Settle(1f);
            FindBehind();
            Job job = _run.jobs.All.First(j => j.Id == "logs-depot");
            _check.Report("stone of 4.6 t is too heavy for this trailer, the logs are not", _run.jobs.All.First(j => j.Id == "stone-depot").Cargo.Mass > _behind.spec.MostLoad && job.Cargo.Mass < _behind.spec.MostLoad, "");

            // On the forest road before the camp, looking the way that leads on to the depot.
            Route road = _guide.land.Routes[job.From.Route];
            var way = _run.jobs.Path(job.From.X, job.From.Z, job.From.Route, job.From.Along, job.To);
            road.Sample(job.From.Along + 1f, out float ax, out _, out float az, out _, out _);
            float along = Mathf.Sign((ax - job.From.X) * (way[1].X - way[0].X) + (az - job.From.Z) * (way[1].Z - way[0].Z)), begin = job.From.Along - along * 32f;
            road.Sample(begin, out float x, out _, out float z, out _, out _);
            road.Sample(begin + along, out ax, out _, out az, out _, out _);
            _run.Take(job);
            _input.Restore(true, false, true, GearMode.Auto);
            yield return Put(x, z, Mathf.Atan2(ax - x, az - z) * Mathf.Rad2Deg, 3f);
            _behind.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Settle(2f);
            bool hooked = _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(3f);
            _check.Report("the trailer hangs on the hook on the forest road", hooked && _behind.Locked, $"{_behind.Gap * 1000f:0} mm");
            yield return Tow(job.From, 1f, true);

            // As it is without the trial: the logs go onto the truck.
            DeliveryRun.ToTrailer = false;
            _run.Handle();
            yield return Settle(4.6f);
            _check.Report("switched off, the logs go onto the truck", _run.Delivery.Stage == Stage.Carrying && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f && _behind.Load == 0f && LogsOnTruck() == 7 && LogsOnTrailer() == 0, Where());
            _run.GiveUp();
            DeliveryRun.ToTrailer = true;

            // Begun and broken off, by driving off and by letting go.
            _run.Take(job);
            _run.Handle();
            yield return Settle(2f);
            float half = _behind.Load;
            _save.SaveNow();
            SaveData disk = OnDisk();
            _check.Report("half loaded, the file says there is nothing on it yet", half > 500f && half < job.Cargo.Mass - 100f && !disk.Job.Loaded && !disk.Job.OnTrailer && disk.Trailer.Load == 0f, $"{Where()}, in the file {disk.Trailer.Load:0} kg");
            _behind.Uncouple();
            yield return Settle(0.5f);
            _check.Report("let go while loading, it is empty again", _run.Delivery.Stage == Stage.ToPickup && Empty() && !_run.OnTrailer, Where());
            yield return Settle(1f);
            _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(3f);

            _run.Handle();
            yield return Settle(4.6f);
            _check.Report("the logs lie on the trailer, all of them once", _run.Delivery.Stage == Stage.Carrying && OnlyTrailer(job) && _run.OnTrailer, Where());
            Picture("towed-1-camp");

            yield return Tow(job.To, 0.5f, false);
            _check.Report("half way, the logs still lie on it", OnlyTrailer(job) && _run.Delivery.State != null, $"{Where()}, {_run.Delivery.State?.Condition * 100f:0.0} % whole after {_run.Delivery.Clock:0} s");
            if (_run.Delivery.State == null) yield break;
            Picture("towed-2-half-way");
            yield return Settle(3f);
            yield return Again(job, "half way");

            yield return Tow(job.To, 1f, true);
            float arrived = _run.Delivery.State != null ? _run.Delivery.State.Condition : 0f, took = _run.Delivery.Clock;
            _check.Report("at the depot with the logs", OnlyTrailer(job) && arrived > 0.85f, $"{Where()}, {arrived * 100f:0.0} % whole after {took:0} s, on time is {job.Par:0} s");
            if (_run.Delivery.State == null) yield break;

            // Weight and balance, on flat ground and off the brakes.
            yield return Drive(new DriverInput { FreeRoll = true }, 6f);
            float on = _behind.Wheels.Sum(w => w.Load), all = on + _truck.Wheels.Sum(w => w.Load), weight = (_body.mass + _behind.Body.mass) * 9.81f;
            float hitch = -_behind.PullOnTruck.y, wanted = _behind.spec.HitchLoad(job.Cargo.Mass);
            _check.Report("hook and axles carry the logs as worked out", Mathf.Abs(hitch / wanted - 1f) < 0.10f && Mathf.Abs(all / weight - 1f) < 0.01f && Mathf.Abs((on + hitch) / (_behind.Body.mass * 9.81f) - 1f) < 0.02f,
                $"hook {hitch:0} N, worked out {wanted:0} N; axles {on:0} N; all wheels carry {all / weight:P1} of the weight");
            Picture("towed-3-depot");
            yield return TyresInTheMenu();

            // Without the hook there is nothing to unload.
            _behind.Uncouple();
            yield return Settle(0.5f);
            bool can = _run.CanHandle;
            _run.Handle();
            _check.Report("let go at the depot, it cannot be unloaded, and keeps its logs", !can && _run.Delivery.Stage == Stage.Carrying && OnlyTrailer(job), Where());
            yield return Settle(1f);
            _behind.Couple(_truck, TrailerBuilder.Hitch);
            yield return Settle(3f);

            // The game ends while it unloads. Then it is paid once.
            _run.Handle();
            yield return Settle(2f);
            bool begun = _run.Delivery.Stage == Stage.Unloading && _behind.Load < job.Cargo.Mass - 100f;
            _save.SaveNow();
            disk = OnDisk();
            _check.Report("half unloaded, the file still has all of it and no pay", begun && disk.Job.Loaded && disk.Job.OnTrailer && Mathf.Abs(disk.Trailer.Load - job.Cargo.Mass) < 1f && disk.Player.Money == 0, $"{Where()}, in the file {disk.Trailer.Load:0} kg, {disk.Player.Money}");
            yield return Restart();
            yield return Settle(3f);
            FindBehind();
            _check.Report("after that start it is loaded again and nothing is paid", _run.Delivery.Stage == Stage.Carrying && OnlyTrailer(job) && _behind.Locked && _run.Delivery.Money == 0, $"{Where()}, {_run.Delivery.Money}");
            _run.Handle();
            yield return Settle(4.6f);
            Delivery.Receipt slip = _run.Delivery.Last;
            _check.Report("unloaded and paid as the job says", slip != null && !slip.Lost && slip.Pay == Mathf.RoundToInt(job.Pay * slip.Condition) && _run.Delivery.Money == slip.Total && _run.Delivery.Done == 1 && Empty() && !_run.OnTrailer,
                slip == null ? Where() : $"{slip.Total} of {job.Pay} and {job.Bonus}, {slip.Condition * 100f:0.0} % whole; {Where()}");
            int money = _run.Delivery.Money;
            _run.Handle();
            yield return Settle(5f);
            bool once = _run.Delivery.Money == money && _run.Delivery.Done == 1;
            for (int i = 0; i < 2; i++) { _save.SaveNow(); yield return Restart(); yield return Settle(2f); FindBehind(); once &= _run.Delivery.Money == money && _run.Delivery.Done == 1 && _run.Delivery.Job == null && Empty() && _behind.Locked; }
            _check.Report("it is paid once, also after two more starts", once && money > 0, $"{_run.Delivery.Money}, {_run.Delivery.Done} done, {Where()}");

            yield return Feels(_run.jobs.All.First(j => j.Id == job.Id)); // of this start
            yield return Without(_run.jobs.All.First(j => j.Id == job.Id)); // of this start
            DeliveryRun.ToTrailer = false;
            Options.Set(Option.Trailer, 0);
            Fresh();
            yield return Restart();
        }

        /// <summary>Drives truck and trailer to a place, or a part of the way there, and stops.</summary>
        /// <param name="stops">Until the trailer stands there too.</param>
        private IEnumerator Tow(Stop to, float share, bool stops)
        {
            Vector3 p = _truck.transform.position;
            Place on = _guide.land.At(p.x, p.z);
            var pilot = new JobPilot(_truck, _run, p.x, p.z, on.Road > 0f ? on.Route : -1, on.Along, to);
            var step = new WaitForFixedUpdate();
            bool Trailer() => to.Near(_behind.transform.position.x, _behind.transform.position.z, 0.97f);
            _input.enabled = false;
            float fold = 0f, tilt = 0f;
            while (!(stops ? pilot.There && Trailer() : pilot.At >= pilot.Points * share) && pilot.Clock < 500f && pilot.Stuck < 25f)
            {
                pilot.Steer();
                yield return step;
                fold = Mathf.Max(fold, Mathf.Abs(Mathf.DeltaAngle(_truck.transform.eulerAngles.y, _behind.transform.eulerAngles.y)));
                tilt = Mathf.Max(tilt, Vector3.Angle(Vector3.up, _behind.transform.up));
            }
            for (float t = 0f; t < 4f; t += Time.fixedDeltaTime) { _truck.Input = new DriverInput { Handbrake = true }; _truck.SteerInput = 0f; yield return step; }
            _input.enabled = true;
            _input.Restore(true, false, true, GearMode.Auto);
            p = _behind.transform.position;
            _check.Report($"tows it {(stops ? "" : "half way ")}to {to.Name}", _behind.Locked && (stops ? Trailer() : pilot.At >= pilot.Points * share),
                $"{pilot.At * 0.5f:0} of {pilot.Points * 0.5f:0} m in {pilot.Clock:0} s, trailer {new Vector2(p.x - to.X, p.z - to.Z).magnitude:0.0} m from it, folded up to {fold:0} and leaning up to {tilt:0} degrees");
        }

        /// <summary>Saves, starts again, and compares job, cargo, truck and trailer.</summary>
        private IEnumerator Again(Job job, string where)
        {
            _save.SaveNow();
            CargoState state = _run.Delivery.State;
            (float whole, float clock, Vector3 truck, Vector3 trailer) = (state.Condition, _run.Delivery.Clock, _body.position, _behind.Body.position);
            // Opened and closed again without driving: nothing has moved, so what is saved then may not differ. What the trailer does to the hook is not known before the first step.
            TrailerSave left = OnDisk().Trailer;
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return Restart();
            _save.SaveNow();
            TrailerSave seen = OnDisk().Trailer;
            var pull = new Vector3(left.PullX, left.PullY, left.PullZ);
            float off = Vector3.Distance(pull, new Vector3(seen.PullX, seen.PullY, seen.PullZ));
            _check.Report($"opened and closed without driving {where}, the pull of the trailer on the hook is still in the file", left.Coupled && seen.Coupled && pull.magnitude > 1000f && off < 1f, $"{pull.magnitude:0} N, {off:0.0} N off");
            yield return Restart();
            Time.timeScale = speed;
            bool same = _run.Delivery.Job?.Id == job.Id && _run.Delivery.Stage == Stage.Carrying && _run.OnTrailer && Mathf.Abs(_run.Delivery.State.Condition - whole) < 1e-4f && Mathf.Abs(_run.Delivery.Clock - clock) < 0.1f && _truck.load == 0f;
            yield return Settle(4f);
            FindBehind();
            float moved = Vector3.Distance(truck, _body.position), by = Vector3.Distance(trailer, _behind.Body.position);
            _check.Report($"after a new start {where} job, logs, truck and trailer are as they were", same && OnlyTrailer(job) && _behind.Locked && moved < MostMove && by < MostMove && Mathf.Abs(_run.Delivery.State.Condition - whole) < 1e-3f,
                $"truck moved {moved * 1000f:0.0} mm, trailer {by * 1000f:0.0} mm, {whole * 100f:0.0} and {_run.Delivery.State?.Condition * 100f:0.0} % whole; {Where()}");
        }

        /// <summary>
        /// The tyres are changed in the pause menu, there and back. No step follows, so nobody knows what the hook would carry on the new ones, and the game may be saved there: the file holds what it carried before. The truck
        /// changes first and its trailer at the end of that frame; both moments are looked at.
        /// </summary>
        private IEnumerator TyresInTheMenu()
        {
            Vector3 Of(TrailerSave s) => new Vector3(s.PullX, s.PullY, s.PullZ);
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            yield return null; // the last steps of this frame are done
            _save.SaveNow();
            Vector3 before = Of(_behind.Collect(_truck));
            float file = Vector3.Distance(Of(OnDisk().Trailer), before); // less than 100 N is no reason to write
            float most = 0f;
            string seen = "";
            void Look(string when)
            {
                _save.SaveNow();
                float off = Vector3.Distance(Of(_behind.Collect(_truck)), before), written = Vector3.Distance(Of(OnDisk().Trailer), before);
                most = Mathf.Max(most, off, written - file);
                seen += $"; {when} {off:0.0} N off, in the file {written:0.0}";
            }
            for (int i = 0; i < 2; i++)
            {
                _truck.GivingTyres = !_truck.GivingTyres;
                Look(_truck.GivingTyres ? "to tyres that give way" : "to today's");
                yield return null;
                yield return null;
                Look(_behind.GivingTyres == _truck.GivingTyres ? "and the trailer" : "THE TRAILER DID NOT FOLLOW");
            }
            _check.Report("the tyres changed while time stands still, the file holds what the hook carried before", _behind.Locked && _behind.GivingTyres == _truck.GivingTyres && before.magnitude > 1000f && most < 1f, $"{before.magnitude:0} N, in the file {file:0.0} N off before{seen}");
            Time.timeScale = speed;
            yield return Settle(1f);
        }

        /// <summary>The cargo feels the trailer, not the truck; and it falls off when the trailer lies on its side.</summary>
        private IEnumerator Feels(Job job)
        {
            _behind.Uncouple();
            yield return Put(-50f, 100f, 0f);
            _behind.PutDown(new Vector3(-40f, 0f, 100f), 0f);
            _run.Resume(job, true, 1f, 0f, 0, true);
            yield return Settle(4f);
            float before = _run.Delivery.State.Condition;
            _body.linearVelocity += 6f * Vector3.up; // the truck hops
            yield return Settle(3f);
            float truck = before - _run.Delivery.State.Condition;
            _behind.Body.linearVelocity += 6f * Vector3.up; // the trailer hops
            yield return Settle(3f);
            float trailer = before - truck - _run.Delivery.State.Condition;
            _check.Report("the logs suffer when the trailer hops, not when the truck does", before == 1f && truck == 0f && trailer > 0.002f, $"truck {truck * 100f:0.00} %, trailer {trailer * 100f:0.00} %");
            int money = _run.Delivery.Money, done = _run.Delivery.Done;
            _behind.Stand(new Vector3(-40f, 1.6f, 100f), Quaternion.Euler(0f, 0f, 90f));
            yield return Settle(6f);
            int fell = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Count(b => Mathf.Abs(b.mass - job.Cargo.Mass / 7f) < 0.1f);
            _check.Report("on its side it loses them: no pay, and the logs lie about", _run.Delivery.Job == null && _run.Delivery.Last != null && _run.Delivery.Last.Lost && _run.Delivery.Money == money && _run.Delivery.Done == done && Empty() && fell == 7, $"{fell} logs on the ground, {Where()}");
        }

        /// <summary>A game without the trailer finds its cargo on the truck, and once.</summary>
        private IEnumerator Without(Job job)
        {
            _behind.PutDown(new Vector3(-40f, 0f, 130f), 0f); // not onto the logs it has just lost: they would throw it up, and the new ones off
            _run.Resume(job, true, 0.9f, 20f, 0, true);
            yield return Settle(3f);
            _save.SaveNow();
            bool written = OnDisk().Job.OnTrailer;
            Options.Set(Option.Trailer, 0);
            yield return Restart();
            yield return Settle(3f);
            bool truck = _run.Delivery.Stage == Stage.Carrying && !_run.OnTrailer && Mathf.Abs(_truck.load - job.Cargo.Mass) < 1f && LogsOnTruck() == 7;
            Options.Set(Option.Trailer, 1);
            yield return Settle(1f);
            FindBehind();
            _check.Report("with the trailer switched off the logs are on the truck, and only there", written && truck && _behind.Load == 0f && LogsOnTrailer() == 0, Where());
            _run.GiveUp();
        }
    }
}
#endif
