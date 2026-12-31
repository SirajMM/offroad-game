using System;

namespace Offroad.Core
{
    [Serializable]
    public class WinchConfig
    {
        /// <summary>Strongest pull of the motor, N. It slows down towards this and stalls there.</summary>
        public float MaxPull;
        /// <summary>Load at which the drum brake slips and lets cable out, N.</summary>
        public float MaxHold;
        /// <summary>Reeling speed without load, m/s.</summary>
        public float LineSpeed;
        /// <summary>Speed for taking up loose cable, m/s.</summary>
        public float SlackSpeed;
        public float LetOutSpeed;
        public float MaxLength;
        /// <summary>Reeling stops here, so the truck does not hit what it is hooked to, metres.</summary>
        public float MinLength;
        /// <summary>Cable stiffness, N/m, and damping, N·s/m.</summary>
        public float Stiffness, Damping;

        public WinchConfig Copy() => (WinchConfig)MemberwiseClone();
    }

    /// <summary>A cable on a motor-driven drum. It can only pull.</summary>
    public class WinchModel
    {
        private readonly WinchConfig _config;
        private float _slack, _closing;

        public WinchModel(WinchConfig config) => _config = config;

        /// <summary>Cable between the truck and the hook, metres.</summary>
        public float Length { get; private set; }
        /// <summary>Pull on the truck, N.</summary>
        public float Tension { get; private set; }
        /// <summary>Speed of the cable leaving the drum, m/s. Negative when reeling in.</summary>
        public float LineRate { get; private set; }
        /// <summary>
        /// On trial, off in the game: motor and pull are worked out together. Without it the motor answers the pull of the step before, a little too strongly,
        /// and the pull goes up and down between two steps. docs/plans/winch-path.md.
        /// </summary>
        public bool Even { get; set; }
        /// <summary>The load pulled the last of the cable off the drum.</summary>
        public bool RanOut { get; private set; }

        /// <summary>
        /// Lets the wheels roll while the drum turns and the cable is tight, so the winch controls the truck and
        /// it cannot run away downhill. Brakes when the cable goes loose or is all in.
        /// </summary>
        public DriverInput Assist(DriverInput input, float reel)
        {
            if (reel == 0f || MathF.Abs(input.Drive) > 0.02f) return input; // the driver is in charge
            bool done = reel > 0f && Length <= _config.MinLength;
            if (done || _slack > 0.3f || _closing > _config.LineSpeed * 1.1f) input.Handbrake = true;
            else input.FreeRoll = true;
            return input;
        }

        public void Hook(float distance)
        {
            Length = MathF.Min(distance + 0.3f, _config.MaxLength);
            Tension = LineRate = 0f;
            _slack = Length - distance;
            _closing = 0f;
            RanOut = false;
        }

        /// <summary>Goes on with a cable from a saved game. One that held the truck holds it again, without a jerk.</summary>
        /// <returns>False when this length cannot hold at this distance; the winch is then not hooked.</returns>
        public bool Restore(float length, float distance)
        {
            float stretch = distance - length;
            // The drum lets cable out above MaxHold, so more stretch than that cannot come from a real cable.
            if (!(length >= _config.MinLength - 0.01f && length <= _config.MaxLength && stretch <= _config.MaxHold / _config.Stiffness + 0.02f)) return false;
            Hook(distance);
            Length = length;
            Tension = MathF.Min(MathF.Max(0f, _config.Stiffness * stretch), _config.MaxHold);
            _slack = -stretch;
            return true;
        }

        /// <param name="distance">From the truck to the hook, metres.</param>
        /// <param name="separation">How fast that distance grows, m/s.</param>
        /// <param name="reel">1 reels in, -1 lets out, 0 holds.</param>
        public void Step(float distance, float separation, float reel, float dt)
        {
            float before = Length;
            if (reel > 0f && Length > _config.MinLength)
            {
                bool slack = Length > distance;
                float speed = slack ? _config.SlackSpeed : _config.LineSpeed * (Even ? 1f : Mathx.Clamp01(1f - Tension / _config.MaxPull));
                speed *= Mathx.Clamp((Length - _config.MinLength) / 2f, 0.15f, 1f); // ease up to the hook
                if (Even && !slack)
                {
                    // Motor: speed = free * (1 - pull / most). Cable: pull = held + more * speed. Both at once.
                    float held = _config.Stiffness * (distance - Length) + _config.Damping * separation, more = _config.Stiffness * dt + _config.Damping, free = speed * Mathx.Clamp01(reel);
                    speed *= Mathx.Clamp01((1f - held / _config.MaxPull) / (1f + more * free / _config.MaxPull));
                }
                Length -= speed * Mathx.Clamp01(reel) * dt;
                if (slack) Length = MathF.Max(Length, distance);
                Length = MathF.Max(Length, _config.MinLength);
            }
            else if (reel < 0f)
            {
                Length = MathF.Min(Length + _config.LetOutSpeed * Mathx.Clamp01(-reel) * dt, _config.MaxLength);
            }
            float rate = (Length - before) / dt, stretch = distance - Length;
            Tension = stretch > 0f ? MathF.Max(0f, _config.Stiffness * stretch + _config.Damping * (separation - rate)) : 0f;

            if (Tension > _config.MaxHold)
            {
                Tension = _config.MaxHold;
                float held = distance - _config.MaxHold / _config.Stiffness;
                if (held > Length) Length = held;
                RanOut = Length > _config.MaxLength;
            }
            LineRate = (Length - before) / dt;
            _slack = Length - distance;
            _closing = -separation;
        }
    }
}
