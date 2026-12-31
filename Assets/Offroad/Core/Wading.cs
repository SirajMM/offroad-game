using System;

namespace Offroad.Core
{
    /// <summary>A part of a truck that water lifts and holds back: a box, or a wheel as the box around it.</summary>
    public class WetPart
    {
        public string Name;
        /// <summary>In the truck's own axes, m. A wheel's centre goes with its springs.</summary>
        public Point3 Centre, Size;
        /// <summary>The share of the box that pushes water away: all of a closed tank, little of an open bed. Water has run into the rest.</summary>
        public float Tight;
        /// <summary>s until water has run in as high as it stands outside. 0: it never does, or did at once and is not in <see cref="Tight"/>.</summary>
        public float FillTime;
        /// <summary>How much of it has water inside now, 0 to 1.</summary>
        public float Filled;
    }

    /// <summary>What water does to a truck: it lifts by the weight of the water pushed away and holds back with the square of the speed. docs/plans/water.md.</summary>
    public static class Wading
    {
        public const float Density = 1000f; // kg/m³
        /// <summary>Drag coefficient of a blunt box in a stream.</summary>
        public const float Blunt = 1.05f;
        /// <summary>Water that has to be set moving with a part, as a share of the water it pushes away. A half is the exact figure for a ball; a box takes somewhat more.</summary>
        public const float Carried = 0.5f;
        /// <summary>m/s within one step beyond which a part was set down somewhere else, or hit something, and did not move through the water.</summary>
        public const float Jump = 1f;
        /// <summary>Seats and sheet metal still push water away in a cab that is full. Judged.</summary>
        private const float FullShare = 0.9f;
        /// <summary>Where the engine takes in its air, local m: under the bonnet, about 1.6 m above the ground. Judged. A raised one ends beside the roof of the cab.</summary>
        public static readonly Point3 UsualIntake = new Point3(0.6f, 0.7f, 2.6f), RaisedIntake = new Point3(1.0f, 2.0f, 1.9f);

        /// <summary>How much of a part is under water, 0 to 1.</summary>
        /// <param name="depth">How far its middle is under the surface, m; negative above it.</param>
        /// <param name="half">Half its height as it stands now, m.</param>
        public static float Under(float depth, float half) => half > 0f ? Mathx.Clamp01((depth + half) / (2f * half)) : depth > 0f ? 1f : 0f;

        /// <summary>Half the height of a box in the world, from how its three axes point upwards.</summary>
        public static float HalfHeight(Point3 size, float rightUp, float upUp, float forwardUp)
            => 0.5f * (MathF.Abs(rightUp) * size.X + MathF.Abs(upUp) * size.Y + MathF.Abs(forwardUp) * size.Z);

        /// <summary>N, straight up. Below 0 when it comes out of the water with some still inside.</summary>
        public static float Lift(WetPart part, float under) => Density * Mathx.Gravity * part.Size.X * part.Size.Y * part.Size.Z * part.Tight * (under - FullShare * part.Filled);

        /// <summary>Water runs in or out for one step.</summary>
        public static void Fill(WetPart part, float under, float dt)
        {
            if (part.FillTime > 0f) part.Filled = Mathx.MoveTowards(part.Filled, under, dt / part.FillTime);
        }

        /// <summary>kg of water that move along with a part.</summary>
        public static float CarriedMass(WetPart part, float under) => Carried * Density * part.Size.X * part.Size.Y * part.Size.Z * part.Tight * under;

        /// <summary>
        /// What is left of the drag of a wheel that stands in the wake of one before it, 0 to 1. Close behind it is in the dead water. From about 3.25 times the width on the stream closes again
        /// between them, and further back the wake is slower water that spreads with the root of the distance. How slow it is there, is judged.
        /// </summary>
        /// <param name="distance">From the middle of the one to the middle of the other, along the stream, m.</param>
        /// <param name="aside">How far the stream passes beside it, m.</param>
        /// <param name="width">Of the wheel as the stream meets it, m.</param>
        public static float InWake(float distance, float aside, float width)
        {
            const float closes = 3.25f, slower = 0.6f;
            if (distance <= 0f || width <= 0f) return 1f;
            float left = 1f - slower * MathF.Min(1f, MathF.Sqrt(closes * width / distance));
            return Mathx.Lerp(left * left, 1f, Mathx.Clamp01(MathF.Abs(aside) / width));
        }

        /// <summary>
        /// N along the part's own axes. Kept so small that one step can slow the part down in the water but never push it back.
        /// </summary>
        /// <param name="speed">Of the part against the water, m/s, in its own axes.</param>
        /// <param name="mass">The share of the truck that this part has to stop, kg.</param>
        public static Point3 Drag(WetPart part, float under, Point3 speed, float mass, float dt)
        {
            float v = MathF.Sqrt(speed.X * speed.X + speed.Y * speed.Y + speed.Z * speed.Z), k = 0.5f * Density * Blunt * under * v;
            float Along(float along, float area) => -k * area * along / (1f + k * area * dt / mass);
            Point3 s = part.Size;
            return new Point3(Along(speed.X, s.Y * s.Z), Along(speed.Y, s.X * s.Z), Along(speed.Z, s.X * s.Y));
        }

        /// <summary>
        /// The parts of a truck from its description. The boxes are what can hit something, in the order frame, bonnet, bumper, cab and bed; how
        /// tight each of them is, is judged. Wheels come last, in the order of the wheels, with their middle at the place of the axle.
        /// </summary>
        public static WetPart[] Parts(VehicleSpec truck)
        {
            var tight = new[] { ("Frame", 0.35f), ("Bonnet", 0.25f), ("Bumper", 0.30f), ("Cab", 0.50f), ("Bed", 0.08f) };
            var parts = new WetPart[truck.Boxes.Length + truck.WheelCount];
            for (int i = 0; i < truck.Boxes.Length; i++)
                parts[i] = new WetPart { Name = i < tight.Length ? tight[i].Item1 : "Box", Centre = truck.Boxes[i].Centre, Size = truck.Boxes[i].Size, Tight = i < tight.Length ? tight[i].Item2 : 0.3f, FillTime = i == 3 ? 90f : 0f }; // the cab; its doors are no hatches. Judged
            for (int w = 0; w < truck.WheelCount; w++)
            {
                AxleSpec axle = truck.Axles[w / 2];
                parts[truck.Boxes.Length + w] = Wheel(truck.Tyre, new Point3(axle.TrackWidth * (w % 2 == 0 ? -0.5f : 0.5f), axle.MountHeight, axle.Z));
            }
            return parts;
        }

        /// <summary>The same for a trailer: frame, bed and drawbar, then the wheels. Its bed is as open as that of the truck.</summary>
        public static WetPart[] Parts(TrailerSpec trailer)
        {
            var tight = new[] { ("Frame", 0.35f), ("Bed", 0.08f), ("Drawbar", 0.35f) };
            int boxes = trailer.Boxes.Length, wheels = trailer.Axles.Length * 2;
            var parts = new WetPart[boxes + wheels];
            for (int i = 0; i < boxes; i++) parts[i] = new WetPart { Name = i < tight.Length ? tight[i].Item1 : "Box", Centre = trailer.Boxes[i].Centre, Size = trailer.Boxes[i].Size, Tight = i < tight.Length ? tight[i].Item2 : 0.3f };
            for (int w = 0; w < wheels; w++) parts[boxes + w] = Wheel(trailer.Tyre, new Point3(trailer.TrackWidth * (w % 2 == 0 ? -0.5f : 0.5f), trailer.MountHeight, trailer.Axles[w / 2]));
            return parts;
        }

        private static WetPart Wheel(TyreConfig tyre, Point3 centre) => new WetPart
        {
            Name = "Wheel", Centre = centre, Size = new Point3(tyre.Width, tyre.Radius * 2f, tyre.Radius * 2f), Tight = MathF.PI / 4f, // round, and full of air
        };
    }

    /// <summary>An engine that breathes water stops, and does not start again by itself.</summary>
    public class DrownedEngine
    {
        private const float Breath = 0.5f; // s under water until it stops; a wave over the bonnet does no harm. Judged.
        private float _under;

        public bool Dead { get; private set; }

        public void Step(bool intakeUnder, float dt)
        {
            _under = intakeUnder ? _under + dt : 0f;
            if (_under > Breath) Dead = true;
        }

        /// <summary>The truck was brought out and dried.</summary>
        public void Dry() { Dead = false; _under = 0f; }
    }
}
