using System;

namespace Offroad.Core
{
    /// <summary>
    /// How many teeth meet in a second. Speeds and ratios are those of the simulation. The numbers of teeth are <b>judgement</b>: chosen like
    /// those of usual truck gearboxes, so that they give the ratios as closely as whole teeth can.
    /// </summary>
    public class GearTeeth
    {
        // A shaft below the main one is always driven by the first pair; the pair of the gear that is in leads back up from it. The shafts
        // are equally far apart everywhere, so all pairs have about the same number of teeth together.
        public const int InputPinion = 23, InputWheel = 41, PairSum = 64, Transfer = 31, AxlePinion = 6;
        private const float SyncTime = 0.07f; // s, until the lower shaft turns as the new gear needs it

        private readonly PowertrainConfig _c;
        private readonly int[] _pair;
        private readonly int _reverse;
        private float _input;

        /// <summary>Teeth of the big wheel in the axle.</summary>
        public int Crown { get; }

        public GearTeeth(PowertrainConfig config)
        {
            _c = config;
            _pair = Array.ConvertAll(config.Gears, Lower);
            _reverse = Lower(config.ReverseGear);
            Crown = (int)MathF.Round(AxlePinion * config.FinalDrive);
        }

        /// <summary>Teeth of the lower wheel for this gear. 0: the gear goes straight through, and no teeth carry anything.</summary>
        private static int Lower(float ratio) => MathF.Abs(ratio - 1f) < 0.02f ? 0 : (int)MathF.Round(PairSum / (1f + ratio * InputPinion / InputWheel));

        /// <param name="gear">1 is the lowest.</param>
        public int Pair(int gear) => _pair[gear - 1];

        /// <summary>Call it when all wheels are in <paramref name="s"/>.</summary>
        public void Hear(in TruckState truck, ref TruckSound s, float dt)
        {
            bool low = truck.Mode == GearMode.Low;
            int gear = low ? 0 : truck.Mode == GearMode.High ? _pair.Length - 1 : Math.Max(0, Math.Min(truck.Gear - 1, _pair.Length - 1));
            float ratio = truck.Reversing ? _c.ReverseGear : _c.Gears[gear], behind = _c.FinalDrive * (low ? _c.LowRange : 1f);
            int pair = truck.Reversing ? _reverse : _pair[gear];

            float axle = s.WheelTurns;
            if (truck.Mode == GearMode.Neutral) _input = 0f;
            else if (truck.Shifting) _input += (axle * behind * ratio - _input) * MathF.Min(1f, dt / SyncTime);
            else
            {
                _input = s.GearboxRpm / 60f;
                axle = _input / (ratio * behind); // the driven wheels only, others may turn at another speed
            }
            if (!(_input >= 0f && _input < 1000f)) _input = 0f; // not a number would stay for ever

            s.Driving.InputTeeth = _input * InputPinion;
            s.Driving.PairTeeth = _input * InputPinion / InputWheel * pair;
            s.Driving.TransferTeeth = axle * _c.FinalDrive * Transfer;
            s.Driving.AxleTeeth = axle * Crown;
            float carried = truck.Shifting ? 0f : s.Carried;
            s.Driving.GearboxLoad = pair == 0 ? 0f : truck.Reversing ? carried * 1.5f : carried; // straight teeth sing louder
            s.Driving.AxleLoad = carried * MathF.Sqrt(ratio * behind / (_c.Gears[0] * _c.FinalDrive * _c.LowRange)); // a low gear loads the axles more
        }
    }
}
