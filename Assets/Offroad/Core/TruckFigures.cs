using System;
using System.Linq;

namespace Offroad.Core
{
    /// <summary>What the garage shows of a truck. Each is a value the simulation drives with; there are no marks or points.</summary>
    public enum TruckFigure { Weight, Torque, Clutch, EngineSpeed, AxleRatio, LowRange, TyreDiameter, TyreWidth, TyreInertia, WinchPull, WinchHold, WinchSpeed, Cable }

    public static class TruckFigures
    {
        /// <summary>What belongs to one place on the truck, the most important first. The weight belongs to all.</summary>
        public static TruckFigure[] Of(PartSlot slot)
        {
            switch (slot)
            {
                case PartSlot.Engine: return new[] { TruckFigure.Torque, TruckFigure.EngineSpeed, TruckFigure.Clutch, TruckFigure.Weight };
                case PartSlot.Gears: return new[] { TruckFigure.AxleRatio, TruckFigure.LowRange, TruckFigure.Weight };
                case PartSlot.Tyres: return new[] { TruckFigure.TyreDiameter, TruckFigure.TyreWidth, TruckFigure.TyreInertia, TruckFigure.Weight };
                case PartSlot.Winch: return new[] { TruckFigure.WinchPull, TruckFigure.WinchHold, TruckFigure.WinchSpeed, TruckFigure.Cable, TruckFigure.Weight };
                default: throw new ArgumentOutOfRangeException(nameof(slot), slot, "a place the garage does not know");
            }
        }

        /// <summary>In the units of the description: kg, N m, turns a minute, m, kg m², N, m/s.</summary>
        public static float Get(VehicleSpec v, TruckFigure figure)
        {
            switch (figure)
            {
                case TruckFigure.Weight: return v.KerbMass;
                case TruckFigure.Torque: return v.Powertrain.TorqueCurve.Max();
                case TruckFigure.Clutch: return v.Powertrain.ClutchTorque;
                case TruckFigure.EngineSpeed: return v.Powertrain.MaxRpm;
                case TruckFigure.AxleRatio: return v.Powertrain.FinalDrive;
                case TruckFigure.LowRange: return v.Powertrain.LowRange;
                case TruckFigure.TyreDiameter: return v.Tyre.Radius * 2f;
                case TruckFigure.TyreWidth: return v.Tyre.Width;
                case TruckFigure.TyreInertia: return v.Tyre.Inertia;
                case TruckFigure.WinchPull: return v.Winch.Motor.MaxPull;
                case TruckFigure.WinchHold: return v.Winch.Motor.MaxHold;
                case TruckFigure.WinchSpeed: return v.Winch.Motor.LineSpeed;
                case TruckFigure.Cable: return v.Winch.Motor.MaxLength;
                default: throw new ArgumentOutOfRangeException(nameof(figure), figure, "a value the garage does not know");
            }
        }

        /// <summary>The value a change of a part is seen in, or null: then the garage would keep quiet about it, and the part must not be offered.</summary>
        public static TruckFigure? Shows(PartValue value)
        {
            switch (value)
            {
                case PartValue.Torque: return TruckFigure.Torque;
                case PartValue.Clutch: return TruckFigure.Clutch;
                case PartValue.FinalDrive: return TruckFigure.AxleRatio;
                case PartValue.LowRange: return TruckFigure.LowRange;
                case PartValue.TyreRadius: return TruckFigure.TyreDiameter;
                case PartValue.TyreWidth: return TruckFigure.TyreWidth;
                case PartValue.TyreInertia: return TruckFigure.TyreInertia;
                case PartValue.WinchPull: return TruckFigure.WinchPull;
                case PartValue.WinchSpeed: return TruckFigure.WinchSpeed;
                default: return null;
            }
        }
    }
}
