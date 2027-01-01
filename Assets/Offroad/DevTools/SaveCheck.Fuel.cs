#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>Fuel that weighs, on trial: a half empty truck stands after a restart as it stood, a dry one stays dry, and a file from before there was a tank means a full one.</summary>
    internal partial class SaveCheck
    {
        private IEnumerator Fuelled()
        {
            Options.Set(Option.FuelTank, 2);
            Fresh();
            yield return Restart();
            float full = _body.mass;
            _setup.SetLogs(0);
            float kerb = _body.mass;
            _input.Restore(false, false, false, GearMode.Auto);
            _save.trials.Burned = 183.3f;
            yield return Put(-60f, -40f, 30f);
            yield return Same("with 183 l burned, on flat ground");
            _input.Restore(false, false, true, GearMode.Auto);
            yield return Put(34f, 30f, 0f, 6f);
            yield return Same("with 183 l burned, on the 25 degree hill");
            _save.SaveNow();
            (float mass, float used) = (_body.mass, _save.trials.Tank.Used);
            yield return Restart();
            _check.Report("the truck weighs the same to the bit after a restart, without its fuel", _body.mass == mass && mass < kerb - 150f && Mathf.Abs(_save.trials.Tank.Used - used) <= 0.0501f, $"{mass:0.000} kg of {kerb:0} and before {full:0}, {used:0.000} l burned, now {_save.trials.Tank.Used:0.000}");

            _save.trials.Burned = FuelTank.Usual;
            yield return Put(-60f, -40f, 30f);
            _save.SaveNow();
            yield return Restart();
            yield return Settle(4f);
            _check.Report("who left with an empty tank finds it empty", _truck.State.Stalled && _save.trials.Tank.Empty, $"{_save.trials.Tank.Left:0.0} l");

            // The version stays; a file that does not know the tank, and one read without the trial.
            _save.SaveNow();
            Edit(d => d.Vehicles[0].FuelUsed = 0f);
            yield return Restart();
            yield return Settle(2f);
            _check.Report("a file without the figure means a full tank", !_truck.State.Stalled && _save.trials.Tank.Used < 0.1f && Mathf.Abs(_body.mass - kerb) < 0.1f, $"{_body.mass:0.0} kg");
            _save.trials.Burned = 100f;
            _save.SaveNow();
            Options.Set(Option.FuelTank, 0);
            yield return Restart();
            _check.Report("without the trial it weighs as ever, and the figure is kept", _body.mass == kerb && _truck.Fuel == null, $"{_body.mass:0.0} kg");
            _save.SaveNow();
            Options.Set(Option.FuelTank, 2);
            yield return Restart();
            _check.Report("for when it is switched on again", Mathf.Abs(_save.trials.Tank.Used - 100f) < 0.06f && _body.mass < kerb - 80f, $"{_save.trials.Tank.Used:0.0} l, {_body.mass:0.0} kg");
            Options.Set(Option.FuelTank, 0);
        }
    }
}
#endif
