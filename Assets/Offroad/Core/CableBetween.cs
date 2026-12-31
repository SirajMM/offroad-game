using System;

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
        /// Share of the speed of the empty drum below which it catches a trailer that rolls towards it. Judgement, tried out: at 0.95 the pull bounces, at 0.8 and 0.5 the catch is two and four times
        /// as hard, 11 and 25 kN instead of 6.
        /// </summary>
        private const float Slower = 0.9f;

        /// <summary>
        /// Times the speed of the empty drum above which what comes towards it on a loose cable is braked: it rolls downhill. The drum takes up loose cable so fast that it would never hang far enough to
        /// close the brakes. More than the first jerk gives on the flat, 1.3 times. Judgement.
        /// </summary>
        private const float Runs = 1.5f;

        /// <summary>
        /// The cable has the trailer, so its brakes are let go: on a tight cable, and while the drum lets out with no more than <see cref="Loose"/> hanging. Winding in with as little hanging keeps them
        /// open but does not open them: a trailer that rolls a little faster than the drum would be stopped by its brakes and torn off again, every other second; but one on a slope would roll off into a
        /// cable that was not tight yet. On a looser cable they close in any case, also when it comes much faster than the drum turns, and when the drum stands, also because the cable is all in, and the cable is not tight.
        /// </summary>
        public bool Holds { get; private set; }

        public void Hook(float distance)
        {
            Holds = false;
            Model.Hook(distance);
        }

        /// <summary>
        /// The same cable as in an earlier session, with both ends where they were and still. It pulls as it did, so nothing jerks, and what hangs on it is held by it or by its own brakes from
        /// the first step on.
        /// </summary>
        /// <param name="gives">As in <see cref="Step"/>: a steady pull stretches this cable a little more than the one to a tree.</param>
        /// <returns>False when it cannot be this long over this distance.</returns>
        public bool Restore(float length, float distance, float gives, float dt)
        {
            Feel(Share(_motor, gives, dt));
            if (!Model.Restore(length, distance)) return false;
            Holds = Model.Tension > 0f;
            return true;
        }

        /// <summary>
        /// The pull asks: force = stiffness * stretch + damping * speed, with the speed that is left after this force has worked for one step. That makes both smaller by the same share, and
        /// changes nothing about a steady pull, which is what the ground and the slopes ask for.
        /// </summary>
        public static float Share(WinchConfig motor, float gives, float dt) => 1f / (1f + (motor.Damping + motor.Stiffness * dt) * dt * gives);

        /// <summary>
        /// One step. The drum turns as the motor of <see cref="WinchModel"/> does: at most at its empty speed on a tight cable, at the speed for loose cable while it takes that up. Winding to where the
        /// hook will be only says where taking up ends: it is no pull of its own, the cable is just not loose at the end of that step. Behind a hook that comes on by itself the drum then turns as fast
        /// as the hook comes, which is slower than its empty speed.
        /// </summary>
        /// <param name="distance">From drum to hook, m.</param>
        /// <param name="separation">How fast it grows, with the motion of both, m/s.</param>
        /// <param name="gives">How easily both ends together give way along the cable: speed for each N s, 1/kg. For two that cannot turn it is 1/mass + 1/mass.</param>
        public void Step(float distance, float separation, float reel, float gives, float dt)
        {
            Feel(Share(_motor, gives, dt));
            (_felt.MaxPull, _felt.MaxHold, _felt.LineSpeed, _felt.SlackSpeed) = (_motor.MaxPull, _motor.MaxHold, _motor.LineSpeed, _motor.SlackSpeed); // another winch may have been fitted
            (_felt.LetOutSpeed, _felt.MaxLength, _felt.MinLength) = (_motor.LetOutSpeed, _motor.MaxLength, _motor.MinLength);
            bool lowers = reel < 0f;
            // Taking up loose cable the drum stops at the hook. A trailer that still rolls towards it is a little nearer after every step, so the cable would stay loose until the trailer has come to
            // rest, and tear it off again. So once it comes slower than the drum turns, the cable is wound to where the hook will be.
            float ahead = reel > 0f && Model.Length > distance && separation < 0f && separation > -Slower * _motor.LineSpeed * reel ? distance + separation * dt : distance;
            Model.Step(ahead, separation, lowers && Model.Length - distance > Loose ? 0f : reel, dt);
            bool loose = Model.Length - distance >= Loose + 0.05f; // a little more than where the drum waits, or the brakes would drag there
            bool winds = reel > 0f && Model.Length > _motor.MinLength && separation > -Runs * _motor.LineSpeed; // at its shortest the drum stands, whatever is asked of it
            Holds = Model.Tension > 0f || !loose && (lowers || winds && Holds);
        }

        private void Feel(float share) => (_felt.Stiffness, _felt.Damping) = (_motor.Stiffness * share, _motor.Damping * share);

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
