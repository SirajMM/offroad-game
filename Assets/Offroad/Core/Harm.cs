using System;

namespace Offroad.Core
{
    /// <summary>
    /// How far each part of a truck is broken, 0 whole to 1 broken. A new one is a whole truck, and so is one from a saved game that knows nothing of it: every field is 0 or missing then.
    /// This is what a saved game would keep, docs/plans/damage.md.
    /// </summary>
    [Serializable]
    public struct TruckHarm
    {
        public float Engine, Gearbox;
        /// <summary>For each wheel, in the order of the wheels. Null or empty: all whole.</summary>
        public float[] Springs, Tyres;

        /// <summary>The same for a truck with this many wheels, with what cannot be made harmless. Shares nothing with this one.</summary>
        public TruckHarm Checked(int wheels) => new TruckHarm { Engine = Share(Engine), Gearbox = Share(Gearbox), Springs = Shares(Springs, wheels), Tyres = Shares(Tyres, wheels) };

        public bool Whole
        {
            get
            {
                if (Engine > 0f || Gearbox > 0f) return false;
                if (Springs != null) foreach (float s in Springs) if (s > 0f) return false;
                if (Tyres != null) foreach (float t in Tyres) if (t > 0f) return false;
                return true;
            }
        }

        private static float Share(float v) => v > 0f ? MathF.Min(v, 1f) : 0f; // also when it is not a number

        private static float[] Shares(float[] from, int wheels)
        {
            var all = new float[wheels];
            if (from != null && from.Length == wheels) for (int i = 0; i < wheels; i++) all[i] = Share(from[i]);
            return all;
        }
    }

    /// <summary>Where on the truck something hit it.</summary>
    public enum KnockPlace { Front, Below, Elsewhere }

    /// <summary>
    /// What breaks a truck and what it does then, from values the simulation has: speed lost in a blow, load on the wheels, speed of the engine, heat of the clutch. On trial and switched off;
    /// sources and judgement in docs/plans/damage.md. As long as everything is whole it changes no bit of the drive. It knows nothing of money or cargo.
    /// </summary>
    public class DamageModel
    {
        /// <summary>m/s that the whole truck loses in a blow. Up to the first nothing happens: 2.5 miles an hour, at which a car's bumper has to protect it. At the second the part that is hit is broken: judgement.</summary>
        public const float SafeBlow = 1.1f, WorstBlow = 9f;
        /// <summary>s that count as one blow, for it may take several steps. So short that a truck which only lies on something, and is held up by it, stays below <see cref="SafeBlow"/>.</summary>
        public const float BlowTime = 0.05f;
        /// <summary>Times the load the springs are made for, on one wheel. Judgement, held against drives: humps of 15 cm at 22 km/h give 4.7, a fall of 1 m 4.6, one of 2 m 9.8.</summary>
        public const float SafeLoad = 6f, WorstLoad = 20f;
        /// <summary>m that a tyre can be pressed in until its rim touches: from our wheel on a rim of 21 inches, less 5 cm of rubber, which is judgement.</summary>
        public const float RimDepth = 0.23f;
        /// <summary>Times the load at which the rim touches, for a tyre that is torn at once. Judgement.</summary>
        public const float WorstPinch = 2f;
        /// <summary>Times the highest speed of the engine; and s at half as much again until it is broken. Judgement.</summary>
        public const float SafeSpeed = 1.1f, SpeedTime = 2f;
        /// <summary>J for each K, s to cool down to a third, K above the air it stands, and K more until it is burnt within a second. All judgement.</summary>
        public const float ClutchHeat = 20000f, ClutchCools = 300f, SafeHeat = 250f, WorstHeat = 250f;

        private readonly float _maxRpm, _usualLoad;
        private readonly float[] _worst; // load of the peak each wheel is in now, N
        private readonly float[] _pinch; // how hard the rim is on the ground in that peak, 0 while it is not
        private TruckHarm _harm;
        private readonly TyreConfig _tyre;
        private readonly TyreConfig[] _flat, _low;
        private readonly SuspensionConfig[] _weak;
        private float _rest, _blow, _blowLeft;

        /// <summary>
        /// False while the wheels are not today's: springs then take no harm, and what they had before does nothing, for only a part of the simulation would feel it. It is kept. Tyres that give way do break,
        /// by how far they are really pressed in: <see cref="Step"/>.
        /// </summary>
        public bool SpringsBreak { get; set; } = true;

        /// <summary>K above the air.</summary>
        public float ClutchTemperature { get; private set; }
        /// <summary>The largest load on a wheel, N, blow, m/s, and engine speed, turns a minute, that it has seen. For tests and for setting the limits.</summary>
        public float MostLoad, MostBlow, MostRpm, MostHeat;
        /// <summary>The largest load as a share of the one at which the rim touches; with tyres that give way, how far one was pressed in as a share of that.</summary>
        public float MostPinch;

        /// <summary>All that in one line.</summary>
        public string InWords()
        {
            float springs = 0f, tyres = 0f;
            foreach (float s in _harm.Springs) springs = MathF.Max(springs, s);
            foreach (float t in _harm.Tyres) tyres = MathF.Max(tyres, t);
            return FormattableString.Invariant($"load {MostLoad / _usualLoad:0.0} x, {MostPinch * 100f:0} % of what the rim needs, blow {MostBlow:0.0} m/s, engine {MostRpm / _maxRpm * 100f:0} %, clutch {MostHeat:0} K; broken: engine {Engine * 100f:0.0}, gearbox {Gearbox * 100f:0.0}, spring {springs * 100f:0.0}, tyre {tyres * 100f:0.0} %");
        }

        public float Engine => _harm.Engine;
        public float Gearbox => _harm.Gearbox;
        public float Spring(int wheel) => _harm.Springs[wheel];
        public float Tyre(int wheel) => _harm.Tyres[wheel];

        /// <param name="usualLoad">On a wheel of the loaded truck at rest, N.</param>
        public DamageModel(PowertrainConfig engine, TyreConfig tyre, int wheels, float usualLoad)
        {
            _maxRpm = engine.MaxRpm;
            _usualLoad = usualLoad;
            _tyre = tyre;
            _worst = new float[wheels];
            _pinch = new float[wheels];
            _flat = new TyreConfig[wheels];
            _low = new TyreConfig[wheels];
            _weak = new SuspensionConfig[wheels];
            Repair();
        }

        /// <summary>What a saved game keeps, and gives back.</summary>
        public TruckHarm Harm { get => _harm.Checked(_worst.Length); set => _harm = value.Checked(_worst.Length); }

        public void Repair()
        {
            _harm = default(TruckHarm).Checked(_worst.Length);
            ClutchTemperature = 0f;
        }

        /// <summary>It was set down by hand. What the drop does to its wheels does not count.</summary>
        public void SetDown() => _rest = 2f;

        /// <summary>The energy that bends something goes with the square of the speed, so harm does too.</summary>
        private static float Between(float value, float safe, float worst) => value > safe ? (value * value - safe * safe) / (worst * worst - safe * safe) : 0f;

        private static void Add(ref float harm, float more) { if (more > 0f) harm = MathF.Min(1f, harm + more); }

        /// <summary>Something hit the body.</summary>
        /// <param name="lost">Speed the whole truck lost by it within one step, m/s: push divided by weight.</param>
        /// <param name="wheel">The nearest wheel if one is close, or -1.</param>
        public void Knock(float lost, KnockPlace place, int wheel)
        {
            if (!(lost > 0f) || _rest > 0f) return;
            if (_blowLeft <= 0f) (_blow, _blowLeft) = (0f, BlowTime);
            float before = _blow;
            _blow += lost;
            MostBlow = MathF.Max(MostBlow, _blow);
            float harm = Between(_blow, SafeBlow, WorstBlow) - Between(before, SafeBlow, WorstBlow);
            if (place == KnockPlace.Front) Add(ref _harm.Engine, harm);
            if (place == KnockPlace.Below) Add(ref _harm.Gearbox, harm);
            if (SpringsBreak && wheel >= 0 && wheel < _worst.Length) Add(ref _harm.Springs[wheel], harm);
        }

        /// <summary>The engine breathed water while it ran: water cannot be pressed together, so its rods bend.</summary>
        /// <param name="rpm">Turning speed then.</param>
        public void Drown(float rpm) => Add(ref _harm.Engine, 0.8f * Mathx.Clamp01(rpm / _maxRpm));

        /// <summary>After each step of the truck.</summary>
        /// <param name="slip">Of the clutch, turns a minute.</param>
        /// <param name="torque">Through the clutch, N m.</param>
        /// <param name="pressed">How far each tyre is pressed in, m, <see cref="TyreTouch.Pressed"/>, where that is known: with tyres that give way. Null for today's wheels, for which only the load tells.</param>
        public void Step(Wheel[] wheels, float rpm, float slip, float torque, float dt, float[] pressed = null)
        {
            _rest -= dt;
            _blowLeft -= dt;
            if (_rest > 0f) return;
            MostRpm = MathF.Max(MostRpm, rpm);
            float over = rpm / _maxRpm;
            if (over > SafeSpeed) Add(ref _harm.Engine, (over - SafeSpeed) / (1.5f - SafeSpeed) * dt / SpeedTime);

            ClutchTemperature += MathF.Abs(slip * Mathx.RpmToRadPerSec * torque) * dt / ClutchHeat - ClutchTemperature * dt / ClutchCools;
            MostHeat = MathF.Max(MostHeat, ClutchTemperature);
            if (ClutchTemperature > SafeHeat) Add(ref _harm.Gearbox, (ClutchTemperature - SafeHeat) / WorstHeat * dt);

            for (int i = 0; i < wheels.Length; i++)
            {
                if (pressed != null) Pinch(i, wheels[i].Grounded ? pressed[i] : 0f);
                // One blow is one peak, however many steps it lasts: only what is worse than before within it adds something.
                float load = wheels[i].Grounded ? wheels[i].Load : 0f, before = _worst[i];
                MostLoad = MathF.Max(MostLoad, load);
                if (load < 1.5f * _usualLoad) { _worst[i] = 0f; continue; }
                if (load <= before) continue;
                _worst[i] = load;
                if (SpringsBreak) Add(ref _harm.Springs[i], Between(load / _usualLoad, SafeLoad, WorstLoad) - Between(before / _usualLoad, SafeLoad, WorstLoad));
                if (pressed != null) continue;
                float rim = RimLoad(_tyre.Pressure);
                MostPinch = MathF.Max(MostPinch, load / rim);
                Add(ref _harm.Tyres[i], Between(load / rim, 1f, WorstPinch) - Between(before / rim, 1f, WorstPinch));
            }
        }

        /// <summary>
        /// A tyre between rim and ground. Where it is known how far it is pressed in, that decides and not the load: a stone gets to the rim under a load that level ground carries easily. Beyond
        /// that the force grows as the tread's does on level ground, to the power of one and a half; so the same worst case counts as for a load.
        /// </summary>
        private void Pinch(int wheel, float pressed)
        {
            float share = pressed / RimDepth;
            MostPinch = MathF.Max(MostPinch, share);
            if (share <= 1f) { _pinch[wheel] = 0f; return; }
            float now = share * MathF.Sqrt(share), before = _pinch[wheel];
            if (now <= before) return;
            _pinch[wheel] = now;
            Add(ref _harm.Tyres[wheel], Between(now, 1f, WorstPinch) - Between(before, 1f, WorstPinch));
        }

        /// <summary>Load at which the rim touches the ground through the tyre, N. Less air, sooner.</summary>
        public float RimLoad(float pressure) => RimDepth * _usualLoad / TyreGive.Flattening(pressure);

        // What it does. All shares are judgement but for the half of a damper, which is what published tests of worn ones use.

        /// <summary>Of the torque the engine should give. A broken one gives none.</summary>
        public float EngineGives => _harm.Engine >= 1f ? 0f : 1f - 0.6f * _harm.Engine;
        /// <summary>Of what the clutch should carry. Below about a half it slips under full torque.</summary>
        public float ClutchHolds => 1f - 0.8f * _harm.Gearbox;

        /// <summary>The springs of one wheel now, or the ones given while they are whole.</summary>
        public SuspensionConfig Suspension(int wheel, SuspensionConfig whole)
        {
            float harm = _harm.Springs[wheel];
            if (harm <= 0f || !SpringsBreak) return whole;
            SuspensionConfig weak = _weak[wheel] ??= new SuspensionConfig();
            weak.Travel = whole.Travel;
            weak.AntiRoll = whole.AntiRoll;
            weak.BumpStopZone = whole.BumpStopZone;
            // Damping ratio is worked out from the spring; a softer spring would weaken the damper once more, so that is taken out again.
            float soft = 1f - 0.25f * harm, left = (1f - 0.9f * harm) / MathF.Sqrt(soft);
            weak.Frequency = whole.Frequency * MathF.Sqrt(soft);
            weak.BumpDamping = whole.BumpDamping * left;
            weak.ReboundDamping = whole.ReboundDamping * left;
            return weak;
        }

        /// <summary>How far a bent rod turns a steered wheel to its own side, degrees.</summary>
        public float Bent(int wheel) => !SpringsBreak ? 0f : (wheel % 2 == 0 ? -4f : 4f) * _harm.Springs[wheel];

        /// <summary>The tyre of one wheel with the air it has left, or null while it is whole. It turns as far for each metre as before, because its tread is as long.</summary>
        public TyreConfig Flat(int wheel)
        {
            float harm = _harm.Tyres[wheel];
            if (harm <= 0f) return null;
            TyreConfig flat = _flat[wheel] ??= _tyre.Copy();
            flat.Pressure = Mathx.Lerp(_tyre.Pressure, 0f, harm);
            flat.Stiffness = _tyre.Stiffness * (1f - 0.6f * harm);
            flat.Damping = _tyre.Damping;
            flat.LoadLoss = _tyre.LoadLoss;
            flat.ReferenceLoad = _tyre.ReferenceLoad;
            flat.Kneading = 0.10f * harm * harm;
            return flat;
        }

        /// <summary>The same tyre as the ground meets it: its middle is lower. Null while it is whole. For today's wheels; a tyre that gives way gets lower by itself, for less air lets it in further.</summary>
        public TyreConfig Low(int wheel)
        {
            float harm = _harm.Tyres[wheel];
            if (harm <= 0f) return null;
            TyreConfig low = _low[wheel] ??= _tyre.Copy();
            low.Radius = _tyre.Radius - 0.8f * RimDepth * harm * harm;
            return low;
        }
    }
}
