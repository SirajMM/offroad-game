using Offroad.Core;

namespace Offroad
{
    /// <summary>Step R2 of the plan for recovery, for tests only until something in the game uses it: a truck that nobody sits in. docs/plans/driverless-truck.md.</summary>
    public partial class TruckController
    {
        /// <summary>
        /// Engine off, gears open, brakes off, wheels straight. It keeps its weight, springs, tyres, load and damage, rolls and sinks like every truck, and takes no commands.
        /// </summary>
        public bool Driverless
        {
            get => _driverless;
            set
            {
                _driverless = value;
                _steerInput = 0f;
            }
        }
        private bool _driverless;

        /// <summary>The parking brake of a truck without a driver, on the axles that have one and as strong as with one. Off unless somebody asks for it.</summary>
        public bool Parked { get; set; }
        private Wheel[] _braked, _rolling;

        /// <summary>
        /// At rest and with nobody near: its own steps stop, and its body sleeps in Unity's physics, so that it costs nothing. Whatever touches or pulls the body wakes it there; <see cref="LoneTruck"/>
        /// sees that and calls <see cref="WakeUp"/>. Springs, tyres and wheels then go on from where they stopped.
        /// </summary>
        public void FallAsleep()
        {
            enabled = false;
            _body.linearVelocity = _body.angularVelocity = UnityEngine.Vector3.zero; // it hardly had any, or it would not be let sleep
            _body.Sleep();
        }

        /// <summary>
        /// The body is not woken here: Unity runs this component from the next step on, and until then the truck would fall without its springs. Their push wakes it, in the same step as its weight.
        /// </summary>
        public void WakeUp() => enabled = true;

        /// <summary>The wheels alone, with nothing on them but the ground, their own rolling and that brake: the same as under the trailer.</summary>
        private void RollAlone(float dt)
        {
            if (!Parked) { FreeWheels.Step(tyre, _wheels, 0f, dt, powertrain.Substeps); return; }
            if (_braked == null)
            {
                _braked = System.Array.FindAll(_wheels, w => axles[System.Array.IndexOf(_wheels, w) / 2].drive.Handbrake);
                _rolling = System.Array.FindAll(_wheels, w => !axles[System.Array.IndexOf(_wheels, w) / 2].drive.Handbrake);
            }
            FreeWheels.Step(tyre, _braked, powertrain.HandbrakeTorque, dt, powertrain.Substeps);
            FreeWheels.Step(tyre, _rolling, 0f, dt, powertrain.Substeps);
        }

        /// <summary>What a truck looks like from outside when nothing in it runs.</summary>
        private void SwitchOff()
        {
            _state.EngineRpm = _state.EngineLoad = _state.FuelRate = _state.Throttle = _state.Brake = _state.ClutchSlip = _state.ClutchTorque = 0f;
            _state.Mode = GearMode.Neutral;
            _state.Gear = 0;
            _state.Stalled = _state.Starting = _state.Reversing = _state.Shifting = _state.AllWheelDrive = _state.DiffLock = false;
            _state.Handbrake = Parked;
        }
    }
}
