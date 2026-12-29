using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>All shapes of the truck on one step of detail. What a step does not have is null.</summary>
    public sealed class Assembly
    {
        public Sculpt Body, Gear, Wheel, Cabin, Hook, SteeringWheel, Needle;

        public Assembly(int level)
        {
            Body = new Sculpt(level) { LeastEdge = 0.0035f };
            Cab.Build(Body);
            Nose.Build(Body);
            Chassis.Build(Body);
            Bed.Build(Body);
            Wheel = new Sculpt(level);
            WheelShape.Build(Wheel);
            if (level > 2)
            {
                // More than 145 m away nobody sees an axle move: three plain beams belong to the body, and nothing hangs on moving parts.
                Trial.Gear.Still(Body);
                return;
            }
            Gear = new Sculpt(level) { LeastEdge = 0.0045f };
            Trial.Gear.Build(Gear);
            Hook = new Sculpt(level);
            Nose.StowedHook(Hook);
            // Inside there are two steps: the full one, and what is seen through the glass from outside.
            if (level > 1) return;
            Cabin = new Sculpt(level);
            Inside.Build(Cabin);
            SteeringWheel = new Sculpt(level);
            Inside.SteeringWheel(SteeringWheel);
            Needle = new Sculpt(0);
            Inside.Needle(Needle);
        }

        public static readonly Vector3 SpareAt = new Vector3(0f, 1.170f, 0.205f);
        public static readonly Quaternion SpareTurn = Quaternion.Euler(0f, 90f, 0f);
    }
}
