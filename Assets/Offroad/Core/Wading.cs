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
    }

    /// <summary>What water does to a truck: it lifts by the weight of the water pushed away and holds back with the square of the speed. docs/plans/water.md.</summary>
    public static class Wading
    {
        public const float Density = 1000f; // kg/m³
        /// <summary>Drag coefficient of a blunt box in a stream.</summary>
        public const float Blunt = 1.05f;

        /// <summary>How much of a part is under water, 0 to 1.</summary>
        /// <param name="depth">How far its middle is under the surface, m; negative above it.</param>
        /// <param name="half">Half its height as it stands now, m.</param>
        public static float Under(float depth, float half) => half > 0f ? Mathx.Clamp01((depth + half) / (2f * half)) : depth > 0f ? 1f : 0f;

        /// <summary>Half the height of a box in the world, from how its three axes point upwards.</summary>
        public static float HalfHeight(Point3 size, float rightUp, float upUp, float forwardUp)
            => 0.5f * (MathF.Abs(rightUp) * size.X + MathF.Abs(upUp) * size.Y + MathF.Abs(forwardUp) * size.Z);

        /// <summary>N, straight up.</summary>
        public static float Lift(WetPart part, float under) => Density * Mathx.Gravity * part.Size.X * part.Size.Y * part.Size.Z * part.Tight * under;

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
                parts[i] = new WetPart { Name = i < tight.Length ? tight[i].Item1 : "Box", Centre = truck.Boxes[i].Centre, Size = truck.Boxes[i].Size, Tight = i < tight.Length ? tight[i].Item2 : 0.3f };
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
