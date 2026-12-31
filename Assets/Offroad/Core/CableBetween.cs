namespace Offroad.Core
{
    /// <summary>
    /// The winch cable when what it is hooked to moves as well: a trailer. The same drum, motor and cable as <see cref="WinchModel"/> against a tree, with motor and pull worked out together, and with
    /// one thing more. A hook that gives way easily, such as the end of a drawbar pulled from the side, moves so far within one step that the damping of the cable pushes it past where it would
    /// come to rest: pull and speed then swing up from step to step. So the pull is the one that fits the speed at the end of the step, not at its beginning. On trial; docs/plans/winch-moving.md.
    /// </summary>
    public class CableBetween
    {
        private readonly WinchConfig _motor, _felt;

        /// <summary>Length, pull and drum, as for a tree.</summary>
        public WinchModel Model { get; }

        public CableBetween(WinchConfig motor)
        {
            _motor = motor;
            _felt = motor.Copy();
            Model = new WinchModel(_felt) { Even = true };
        }

        /// <summary>
        /// m. While it lets something down the drum waits as soon as more than this hangs loose, as somebody who watches the cable would: what hangs on it needs a while to get as fast as the drum, and
        /// on a gentle slope a long one. Judgement; from 0.1 to 0.5 it makes next to no difference.
        /// </summary>
        private const float Loose = 0.3f;

        /// <summary>
        /// The cable has the trailer, so its brakes are let go: on a tight cable, and while the drum lets out with no more than <see cref="Loose"/> hanging. Not on a looser one: on a slope the trailer
        /// would roll off into it, and tear at both.
        /// </summary>
        public bool Holds { get; private set; }

        public void Hook(float distance)
        {
            Holds = false;
            Model.Hook(distance);
        }

        /// <summary>
        /// The pull asks: force = stiffness * stretch + damping * speed, with the speed that is left after this force has worked for one step. That makes both smaller by the same share, and
        /// changes nothing about a steady pull, which is what the ground and the slopes ask for.
        /// </summary>
        public static float Share(WinchConfig motor, float gives, float dt) => 1f / (1f + (motor.Damping + motor.Stiffness * dt) * dt * gives);

        /// <param name="distance">From drum to hook, m.</param>
        /// <param name="separation">How fast it grows, with the motion of both, m/s.</param>
        /// <param name="gives">How easily both ends together give way along the cable: speed for each N s, 1/kg. For two that cannot turn it is 1/mass + 1/mass.</param>
        public void Step(float distance, float separation, float reel, float gives, float dt)
        {
            float share = Share(_motor, gives, dt);
            (_felt.MaxPull, _felt.MaxHold, _felt.LineSpeed, _felt.SlackSpeed) = (_motor.MaxPull, _motor.MaxHold, _motor.LineSpeed, _motor.SlackSpeed); // another winch may have been fitted
            (_felt.LetOutSpeed, _felt.MaxLength, _felt.MinLength) = (_motor.LetOutSpeed, _motor.MaxLength, _motor.MinLength);
            (_felt.Stiffness, _felt.Damping) = (_motor.Stiffness * share, _motor.Damping * share);
            bool lowers = reel < 0f;
            Model.Step(distance, separation, lowers && Model.Length - distance > Loose ? 0f : reel, dt);
            Holds = Model.Tension > 0f || lowers && Model.Length - distance < Loose + 0.05f; // a little more than where the drum waits, or the brakes would drag there
        }

        /// <summary>
        /// While the drum turns and nobody drives, the truck holds itself with every brake it has. Against a tree its wheels are let go, so that it comes to the tree; here it would come to what it
        /// is to pull. Whether the ground holds it is for the ground to say.
        /// </summary>
        public DriverInput Assist(DriverInput input, float reel)
        {
            if (reel == 0f || input.Drive > 0.02f || input.Drive < -0.02f) return input; // the driver is in charge
            input.Handbrake = true;
            return input;
        }
    }
}
