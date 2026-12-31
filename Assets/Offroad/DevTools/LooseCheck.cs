#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Cargo that slides on the bed, on trial: braked, on hills, and what it does to the balance, against figures worked out by hand.</summary>
    internal static class LooseCheck
    {
        private static TruckController _truck;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var bed = _truck.GetComponent<CargoBed>();
            Cargo stone = System.Array.Find(Object.FindFirstObjectByType<DeliveryRun>().jobs.All, j => j.Cargo.Kind == CargoKind.Stone).Cargo;
            Transform t = _truck.transform;
            Time.timeScale = 5f;
            var park = new DriverInput { Handbrake = true };

            bed.slides = false;
            bed.Show(stone, 1f);
            check.Report("without the setting it is one with the truck", _truck.Loose == null && Mathf.Abs(_truck.load - stone.Mass) < 1f, $"{_truck.load:0} kg");
            bed.Clear();
            bed.slides = true;
            bed.Show(stone, 1f);
            LooseLoad load = _truck.Loose;
            check.Report("the room on the bed is what the pieces leave", load != null && Mathf.Abs(load.Front - 0.62f) < 0.06f && Mathf.Abs(load.Rear - 0.56f) < 0.06f && Mathf.Abs(load.Side - 0.12f) < 0.06f,
                load == null ? "" : $"front {load.Front:0.00}, rear {load.Rear:0.00}, side {load.Side:0.00} m");

            // Lashed: a full stop from 40 km/h does not move it.
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            yield return Drive(park, 2f);
            yield return Stop();
            check.Report("lashed it stays where it is in a full stop", load.X == 0f && load.Z == 0f && load.Lashing == 1f, $"tightest {_strain:0.00} of what holds it, {_metres:0.0} m");
            float lashed = _metres;

            // With the lashings off it goes to the front board, and the balance goes with it.
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            load.Restore(0f, 0f, 0f);
            yield return Drive(park, 3f);
            float before = Balance();
            yield return Stop();
            yield return Drive(new DriverInput { FreeRoll = true }, 4f);
            float moved = Balance() - before, wanted = _truck.load * load.Z / _truck.GetComponent<Rigidbody>().mass;
            check.Report("loose it slides to the front board", load.Z == load.Front && !load.Sliding, $"{load.Z:0.00} m, met it with {_knock:0.0} m/s, stopped in {_metres:0.0} m, lashed {lashed:0.0} m");
            check.Report("and the weight on the wheels goes with it", Mathf.Abs(moved - wanted) < 0.03f && wanted > 0.1f, $"{moved * 100f:0.0} cm to the front, worked out {wanted * 100f:0.0} cm");
            yield return null;
            Transform piece = t.Find("Stone block");
            check.TakePicture("loose-1-front", t.position + t.rotation * new Vector3(4.5f, 4.5f, -5f), t.position + t.rotation * new Vector3(0f, 1f, -1.8f));

            // On the hills: friction 0.45 holds up to 24.2 degrees.
            foreach ((float x, float degrees, bool slides) in new[] { (20f, 15f, false), (34f, 25f, true) })
            {
                _truck.MoveTo(new Vector3(x, 14f * Mathf.Tan(degrees * Mathf.Deg2Rad) + 0.6f, 34f), 0f);
                _truck.LetSlide(null);
                yield return Drive(park, 5f);
                _truck.LetSlide(load);
                load.Restore(0f, 0f, 0f);
                yield return Drive(park, 10f);
                float lean = Mathf.Asin(-t.forward.y) * Mathf.Rad2Deg;
                check.Report($"loose on the {degrees:0} degree hill it {(slides ? "slides to the tailgate" : "stays")}", slides ? load.Z == -load.Rear : load.Z == 0f, $"bed at {-lean:0.0} degrees, {load.Z:0.00} m");
            }

            // Over the bumps with loose cargo: nothing breaks out.
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            load.Restore(0f, 0f, 0f);
            yield return Drive(park, 2f);
            float most = 0f;
            for (float clock = 0f; clock < 14f; clock += 0.1f)
            {
                yield return Drive(new DriverInput { Drive = Mathf.Repeat(clock, 3f) < 2f ? 1f : -1f }, 0.1f, Mathf.Sin(clock * 2f));
                most = Mathf.Max(most, Mathf.Abs(Mathf.DeltaAngle(0f, t.eulerAngles.z)));
            }
            check.Report("thrown about for 14 s the truck stays on its wheels", t.up.y > 0.95f && !float.IsNaN(t.position.x) && Mathf.Abs(load.X) <= load.Side && load.Z <= load.Front && load.Z >= -load.Rear, $"leaned {most:0.0} degrees at most");
            // The same full stop on a job: what the knock against the front board costs.
            bed.Clear();
            var run = Object.FindFirstObjectByType<DeliveryRun>();
            Job job = System.Array.Find(run.jobs.All, j => j.Cargo.Kind == CargoKind.Stone);
            foreach (float lashing in new[] { 1f, 0f })
            {
                _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
                run.Resume(job, true, 1f, 0f, 0);
                run.Moved(); // set down from above, as in the game
                bed.Lay(0f, 0f, lashing);
                yield return Drive(park, 3f);
                yield return Stop();
                float whole = run.Delivery.State.Condition, wants = lashing == 1f ? 1f : 1f - Mathf.Max(0f, _knock - CargoState.SafeKnock) / Mathx.Gravity * 0.9f * job.Cargo.Fragility;
                check.Report(lashing == 1f ? "on a job, lashed stone comes through a full stop whole" : "loose, the knock against the board costs what it should", Mathf.Abs(whole - wants) < 0.0015f && (lashing == 1f || wants < 0.99f), $"{whole * 100f:0.0} % whole, worked out {wants * 100f:0.0} %, met the board with {_knock:0.0} m/s");
                run.GiveUp();
            }
            bed.Clear();
            check.Report("an empty bed has nothing that slides", _truck.Loose == null && _truck.load == 0f && (piece == null || Mathf.Abs(piece.localPosition.x + 0.55f) < 1e-3f), piece == null ? "no piece" : $"{piece.localPosition:0.000}");
        }

        private static float _strain, _metres, _knock;

        /// <summary>To 40 km/h and a full stop.</summary>
        private static IEnumerator Stop()
        {
            for (float clock = 0f; _truck.Speed * 3.6f < 40f && clock < 40f; clock += 0.1f) yield return Drive(new DriverInput { Drive = 1f }, 0.1f);
            _strain = _knock = 0f;
            Vector3 from = _truck.transform.position;
            for (float clock = 0f; _truck.Speed > 0.2f && clock < 12f; clock += 0.01f)
            {
                yield return Drive(new DriverInput { Drive = -1f }, 0.01f);
                _strain = Mathf.Max(_strain, _truck.Loose.Strain);
                _knock = Mathf.Max(_knock, _truck.Loose.Knock);
            }
            _metres = Vector3.Distance(from, _truck.transform.position);
        }

        /// <summary>Where along the truck its weight is, from what the wheels carry, m.</summary>
        private static float Balance()
        {
            float sum = 0f, moment = 0f;
            for (int i = 0; i < _truck.Wheels.Count; i++) { sum += _truck.Wheels[i].Load; moment += _truck.Wheels[i].Load * _truck.axles[i / 2].z; }
            return moment / sum;
        }

        private static IEnumerator Drive(DriverInput input, float seconds, float steer = 0f)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                yield return step;
            }
        }
    }
}
#endif
