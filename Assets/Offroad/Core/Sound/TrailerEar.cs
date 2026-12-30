using System;

namespace Offroad.Core
{
    /// <summary>What the sound of a trailer is worked out from, after each physics step. All 0: silence.</summary>
    public struct TrailerSound
    {
        /// <summary>Its wheels on their ground, in the places the truck has for them. No engine, no gears.</summary>
        public TruckSound Wheels;
        /// <summary>The ring in the hook goes from one side of its play to the other, or is hung in or taken out.</summary>
        public Blow Hitch;
        /// <summary>How much boards and chains are shaken loose, 0 to 1.</summary>
        public float Rattle;
    }

    /// <summary>
    /// Turns what the simulation knows about the trailer into <see cref="TrailerSound"/>: the force in the coupling, the loads and springs of its wheels. It gives nothing back. The simulation has no play
    /// in the coupling, so a knock is told from the force changing its side, like that in the drivetrain. Belongs to the thread of the physics.
    /// </summary>
    public class TrailerEar
    {
        private const float Side = 0.012f; // share of the weight that has to pull or push before the ring lies on that side; judgement
        private const float Quick = 5f;    // share of the weight by which the force changes in a second, in the hardest blow; judgement
        private const float Loose = 0.12f, Wild = 0.70f; // how much lighter or heavier than at rest it becomes, share, from where boards begin to jump and where all of them do; judgement
        private readonly SpringEar _springs = new SpringEar();
        private TrailerSound _s;
        private Blow _hitch;
        private Play _along, _up;
        private float _dt, _share, _weight, _laden, _carried, _rest = -1f, _rattle, _since = 10f;
        private bool _coupled, _began;

        /// <summary>One direction of the coupling: where the ring lies, and how the force was in the last two steps.</summary>
        private struct Play
        {
            public int Lies;
            private float _before, _earlier;

            /// <returns>How hard it strikes, 0 when it stays where it lies.</returns>
            public float Feel(float share, float dt)
            {
                if (!(MathF.Abs(share) < 100f)) share = 0f;
                int lies = share > Side ? 1 : share < -Side ? -1 : Lies;
                float change = MathF.Abs(share - _earlier) / (2f * dt);
                (_earlier, _before) = (_before, share);
                bool turned = lies != Lies && Lies != 0;
                Lies = lies;
                return turned ? 0.12f + 0.88f * MathF.Min(1f, change / Quick) : 0f;
            }
        }

        /// <summary>First in each step. Then every wheel, and <see cref="End"/>.</summary>
        /// <param name="coupled">The ring lies in the hook.</param>
        /// <param name="along">N in the coupling along the drawbar, forward on the trailer.</param>
        /// <param name="up">N in the coupling, upwards on the trailer.</param>
        /// <param name="weight">Of the trailer with its load, N.</param>
        /// <param name="laden">Load as a share of the most it carries.</param>
        public void Begin(bool coupled, float along, float up, float weight, float laden, int wheels, float dt)
        {
            _s = default;
            _dt = dt;
            _share = 1f / Math.Max(1, wheels);
            _weight = weight > 1f ? weight : 1f;
            _laden = Mathx.Clamp01(laden > 0f ? laden : 0f);
            _carried = coupled && MathF.Abs(up) < 1e7f ? up : 0f;
            _springs.Begin();
            _since += dt;
            if (coupled)
            {
                float strike = MathF.Max(_along.Feel(along / _weight, dt), _up.Feel(up / _weight, dt));
                if (!_coupled) strike = _began ? 0.7f : 0f; // hung in; one that hangs there from the start does not knock
                if (strike > 0f && (_since > 0.15f || !_coupled))
                {
                    _hitch.Strike(strike * (0.3f + 0.7f * MathF.Min(1f, _since / 0.8f))); // what trembles never opens its play fully
                    _since = 0f;
                }
            }
            else
            {
                if (_coupled) _hitch.Strike(0.5f);
                _along = _up = default;
            }
            _coupled = coupled;
            _began = true;
        }

        /// <param name="wheel">With <see cref="WheelState.Compression"/> as the share its spring is pushed in.</param>
        public void Add(in WheelState wheel, SuspensionConfig springs)
        {
            _s.Wheels.Add(wheel, _share);
            _s.Wheels.Driving.Tread += MathF.Abs(wheel.TreadSpeed) * _share;
            TruckEar.Press(ref _s.Wheels.Driving, wheel, 1f / 6f); // each as loud as one of the truck's six
            _springs.Add(wheel, springs, _dt);
            if (wheel.Grounded && wheel.Load > 0f && wheel.Load < 1e7f) _carried += wheel.Load;
        }

        public TrailerSound End()
        {
            _springs.End();
            // What carries it against its weight: how much its floor is thrown up and falls away, in g. The slow part is a slope or a load that was just put on.
            float carried = MathF.Min(_carried / _weight, 5f);
            if (_rest < 0f) _rest = carried;
            float thrown = MathF.Abs(carried - _rest);
            _rest += (carried - _rest) * MathF.Min(1f, _dt / 0.6f);
            float goal = Mathx.Clamp01((thrown - Loose) / (Wild - Loose)) * (1f - 0.9f * _laden); // a load holds the boards down
            _rattle = goal > _rattle ? goal : _rattle + (goal - _rattle) * MathF.Min(1f, _dt / 0.07f);
            if (_rattle < 0.002f) _rattle = 0f;
            _s.Rattle = _rattle;
            _s.Wheels.Driving.Roll = _s.Wheels.Driving.Roll.Root();
            _s.Wheels.Driving.Slide = _s.Wheels.Driving.Slide.Root();
            _s.Wheels.Driving.Stop = _springs.Stop;
            _s.Wheels.Driving.Droop = _springs.Droop;
            _s.Wheels = _s.Wheels.Checked();
            _s.Hitch = _hitch;
            return _s;
        }
    }
}
