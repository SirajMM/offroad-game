using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    public enum CargoKind { Logs, Crates, Barrels, Stone, RadioParts }

    public class Cargo
    {
        public string Name;
        public CargoKind Kind;
        public float Mass;      // kg
        public float Height;    // m, its middle above the truck's origin
        public float Fragility; // how fast it breaks once it shifts; 1 is a normal crate
        public int Pieces;

        public static readonly Cargo Logs = new Cargo { Name = "Logs", Kind = CargoKind.Logs, Mass = 2905f, Height = 1.25f, Fragility = 0.35f, Pieces = 7 };
        public static readonly Cargo Crates = new Cargo { Name = "Supplies", Kind = CargoKind.Crates, Mass = 1800f, Height = 1.29f, Fragility = 1f, Pieces = 8 };
        public static readonly Cargo Samples = new Cargo { Name = "Rock samples", Kind = CargoKind.Crates, Mass = 3200f, Height = 1.29f, Fragility = 0.6f, Pieces = 8 };
        public static readonly Cargo Barrels = new Cargo { Name = "Fuel drums", Kind = CargoKind.Barrels, Mass = 1850f, Height = 1.28f, Fragility = 0.8f, Pieces = 10 };
        public static readonly Cargo Stone = new Cargo { Name = "Stone blocks", Kind = CargoKind.Stone, Mass = 4600f, Height = 1.09f, Fragility = 0.2f, Pieces = 5 };
        public static readonly Cargo RadioParts = new Cargo { Name = "Radio parts", Kind = CargoKind.RadioParts, Mass = 650f, Height = 1.25f, Fragility = 2.2f, Pieces = 3 };
    }

    /// <summary>A place where cargo is loaded and unloaded. Route is -1 on the flat field.</summary>
    public class Stop
    {
        public string Name;
        public int Route = -1;
        public float Along, X, Z;
        /// <summary>How close the middle of the truck has to be, m.</summary>
        public const float Reach = 9f;

        public bool Near(float x, float z) => (x - X) * (x - X) + (z - Z) * (z - Z) < Reach * Reach;
    }

    public class Job
    {
        /// <summary>Written in saved games and never shown. Do not change it, or use it for another job.</summary>
        public string Id;
        public string Name;
        public Cargo Cargo;
        public Stop From, To;
        public float Distance; // m, by road with the cargo
        public float Par;      // s, on time
        public int Pay, Bonus; // the bonus is for being on time
    }

    /// <summary>The places, the roads between them and the jobs.</summary>
    public class Jobs
    {
        // Past the test obstacles, round the field.
        private const float West = -62f, East = 62f, South = -38f, North = 192f;

        public readonly Land Land;
        public readonly Stop[] Stops;
        public readonly Job[] All;

        public Jobs(Land land)
        {
            Land = land;
            Stop depot = new Stop { Name = "Depot", X = -34f, Z = South };
            Stop loggers = OnRoute("Logging camp", 0), quarry = OnRoute("Quarry", 1), radio = OnRoute("Radio station", 2), drill = OnRoute("Drill site", 3);
            Stops = new[] { depot, loggers, quarry, radio, drill };
            All = new[]
            {
                Make("supplies-camp", "Food and tools for the loggers", Cargo.Crates, depot, loggers),
                Make("logs-depot", "Logs for the depot", Cargo.Logs, loggers, depot),
                Make("fuel-drill", "Fuel for the drill site", Cargo.Barrels, depot, drill),
                Make("stone-depot", "Stone from the quarry", Cargo.Stone, quarry, depot),
                Make("radio-ridge", "Radio parts for the ridge", Cargo.RadioParts, depot, radio),
                Make("fuel-quarry", "Fuel for the quarry", Cargo.Barrels, depot, quarry),
                Make("samples-radio", "Rock samples from the drill site", Cargo.Samples, drill, radio),
                Make("logs-radio", "Logs for the radio cabin", Cargo.Logs, loggers, radio),
            };
        }

        private Stop OnRoute(string name, int route)
        {
            LayBy bay = Land.Routes[route].Stops[0];
            Land.Routes[route].Sample(bay.At, out float x, out _, out float z, out _, out _);
            return new Stop { Name = name, Route = route, Along = bay.At, X = x, Z = z };
        }

        private Job Make(string id, string name, Cargo cargo, Stop from, Stop to)
        {
            var job = new Job { Id = id, Name = name, Cargo = cargo, From = from, To = to };
            List<Way> way = Path(from.X, from.Z, from.Route, from.Along, to);
            float seconds = 0f;
            for (int i = 1; i < way.Count; i++)
            {
                float part = MathF.Sqrt((way[i].X - way[i - 1].X) * (way[i].X - way[i - 1].X) + (way[i].Z - way[i - 1].Z) * (way[i].Z - way[i - 1].Z));
                job.Distance += part;
                seconds += part / Pace(way[i].Route);
            }
            job.Par = MathF.Ceiling((seconds + 15f) / 10f) * 10f;
            job.Pay = (int)MathF.Round((100f + seconds * 1.5f + cargo.Mass * 0.05f + cargo.Fragility * 60f) / 10f) * 10;
            job.Bonus = (int)MathF.Round(job.Pay * 0.025f) * 10;
            return job;
        }

        /// <summary>A steady driver's average speed, m/s.</summary>
        private float Pace(int route)
        {
            if (route < 0) return 5.5f;
            switch (Land.Routes[route].Ground)
            {
                case Ground.Rock: return 2.2f;
                case Ground.Sand: return 1.1f; // uphill, loaded
                default: return 3.2f;
            }
        }

        public struct Way { public float X, Z; public int Route; }

        /// <summary>The shortest way by road: out along the route, round the field, in along the other route.</summary>
        /// <param name="route">The route the truck is on now, or -1.</param>
        public List<Way> Path(float x, float z, int route, float along, Stop to)
        {
            List<Way> best = null;
            float shortest = float.MaxValue;
            void Try(List<Way> way)
            {
                float length = 0f;
                for (int i = 1; i < way.Count; i++) length += MathF.Sqrt((way[i].X - way[i - 1].X) * (way[i].X - way[i - 1].X) + (way[i].Z - way[i - 1].Z) * (way[i].Z - way[i - 1].Z));
                if (length < shortest) { shortest = length; best = way; }
            }
            if (route >= 0 && route == to.Route) { var way = new List<Way>(); Follow(way, route, along, to.Along); return way; }
            for (int a = 0; a < (route < 0 ? 1 : 2); a++)
            for (int b = 0; b < (to.Route < 0 ? 1 : 2); b++)
            for (int turn = -1; turn <= 1; turn += 2)
            {
                var way = new List<Way>();
                if (route < 0) way.Add(new Way { X = x, Z = z, Route = -1 });
                else Follow(way, route, along, a == 0 ? 0f : Land.Routes[route].Length);
                var end = new List<Way>();
                if (to.Route < 0) end.Add(new Way { X = to.X, Z = to.Z, Route = -1 });
                else Follow(end, to.Route, b == 0 ? 0f : Land.Routes[to.Route].Length, to.Along);
                Way last = way[way.Count - 1];
                Round(way, last.X, last.Z, end[0].X, end[0].Z, turn);
                way.AddRange(end);
                Try(way);
            }
            return best;
        }

        private void Follow(List<Way> way, int number, float from, float to)
        {
            Route route = Land.Routes[number];
            int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(to - from) / Route.Step));
            for (int i = 0; i <= steps; i++)
            {
                route.Sample(from + (to - from) * i / steps, out float x, out _, out float z, out _, out _);
                way.Add(new Way { X = x, Z = z, Route = number });
            }
        }

        /// <summary>Along the ring round the field, from the nearest point on it to the nearest point to the goal.</summary>
        private static void Round(List<Way> way, float x, float z, float gx, float gz, int turn)
        {
            float a = OnRing(x, z), b = OnRing(gx, gz), round = 2f * (East - West + North - South);
            float length = turn > 0 ? b - a : a - b;
            if (length < 0f) length += round;
            float[] corners = { 0f, East - West, East - West + North - South, 2f * (East - West) + North - South };
            void Add(float at)
            {
                at = (at % round + round) % round;
                float w = East - West, h = North - South;
                Way p = at < w ? new Way { X = West + at, Z = South } : at < w + h ? new Way { X = East, Z = South + at - w }
                    : at < 2f * w + h ? new Way { X = East - (at - w - h), Z = North } : new Way { X = West, Z = North - (at - 2f * w - h) };
                p.Route = -1;
                way.Add(p);
            }
            Add(a);
            var passed = new List<float>();
            foreach (float corner in corners)
            {
                float there = turn > 0 ? corner - a : a - corner;
                if (there < 0f) there += round;
                if (there > 0f && there < length) passed.Add(there);
            }
            passed.Sort();
            foreach (float there in passed) Add(a + turn * there);
            Add(b);
        }

        private static float OnRing(float x, float z)
        {
            float w = East - West, h = North - South;
            float cx = Mathx.Clamp(x, West, East), cz = Mathx.Clamp(z, South, North);
            float s = cz - South, n = North - cz, e = East - cx, o = cx - West, least = MathF.Min(MathF.Min(s, n), MathF.Min(e, o));
            if (least == s) return cx - West;
            if (least == e) return w + cz - South;
            if (least == n) return w + h + East - cx;
            return 2f * w + h + North - cz;
        }
    }

    /// <summary>
    /// How cargo takes the drive. It is lashed for the pushes EN 12195-1 plans for on the road: 0.8 g towards the
    /// front, 0.5 g to the sides and rear. Within that nothing happens; beyond it the load shifts and gets damaged.
    /// Pushes are what the load feels, so leaning counts too: 30 degrees sideways is 0.5 g.
    /// </summary>
    public class CargoState
    {
        public const float Front = 0.8f, SideRear = 0.5f, Down = 2.2f, Up = 0.1f; // g
        private const float Rate = 0.9f; // part broken per second, per g too much

        private readonly float _fragility;
        private float _forward, _side, _down = 1f, _lean;

        public float Condition { get; private set; } = 1f;
        public bool Lost { get; private set; }
        /// <summary>0 when lying still, 1 when about to shift.</summary>
        public float Strain { get; private set; }

        public CargoState(Cargo cargo, float condition = 1f)
        {
            _fragility = cargo.Fragility;
            Condition = condition;
        }

        /// <summary>Call after the truck was moved by hand, so the jump is not felt.</summary>
        public void Settle()
        {
            _forward = _side = _lean = 0f;
            _down = 1f;
        }

        /// <param name="forward">What the load feels, in g: pushed to the front, to the right and onto the bed.</param>
        public void Step(float forward, float side, float down, float dt)
        {
            if (Lost) return;
            float quick = MathF.Min(1f, dt / 0.06f), slow = MathF.Min(1f, dt / 0.4f);
            _forward += (forward - _forward) * quick;
            _side += (side - _side) * quick;
            _down += (down - _down) * quick;
            _lean += (MathF.Abs(side) - _lean) * slow;

            float along = _forward > 0f ? _forward / Front : -_forward / SideRear, across = MathF.Abs(_side) / SideRear;
            Strain = MathF.Max(MathF.Max(along, across), _down / Down);
            float over = MathF.Max(0f, _forward > 0f ? _forward - Front : -_forward - SideRear) + MathF.Max(0f, MathF.Abs(_side) - SideRear)
                + MathF.Max(0f, _down - Down) + MathF.Max(0f, Up - _down);
            Condition = MathF.Max(0f, Condition - over * Rate * _fragility * dt);
            if (_lean > 0.82f || Condition <= 0f) Lost = true; // on its side
        }
    }

    public enum Stage { Free, ToPickup, Loading, Carrying, Unloading }

    /// <summary>One job from taking it to being paid, and the money earned.</summary>
    public class Delivery
    {
        public const float Handling = 4f; // s to load or unload
        public const float TowShare = 0.1f; // of the pay, each time the truck is put back on its wheels

        public Job Job { get; private set; }
        public Stage Stage { get; private set; }
        public CargoState State { get; private set; }
        public float Progress { get; private set; } // of loading or unloading
        public float Clock { get; private set; }    // s since the cargo was loaded
        public int Tows { get; private set; }
        public int Money;
        public int Done;

        public class Receipt { public Job Job; public int Pay, Bonus, Tow, Total; public float Condition; public bool Lost; }
        /// <summary>How the last job ended.</summary>
        public Receipt Last { get; private set; }

        public Stop Goal => Stage == Stage.Free ? null : Stage == Stage.ToPickup || Stage == Stage.Loading ? Job.From : Job.To;
        public bool HasCargo => Stage == Stage.Carrying || Stage == Stage.Unloading;
        public float TimeLeft => Job == null ? 0f : Job.Par - Clock;

        public bool Take(Job job)
        {
            if (HasCargo || Stage == Stage.Loading) return false;
            Job = job;
            Stage = Stage.ToPickup;
            State = null;
            Clock = Progress = 0f;
            Tows = 0;
            Last = null;
            return true;
        }

        /// <summary>Goes on with a job from a saved game. Loading or unloading that was not finished starts again.</summary>
        /// <param name="loaded">The cargo is on the bed; the rest is only known then.</param>
        public void Resume(Job job, bool loaded, float condition, float clock, int tows)
        {
            GiveUp();
            if (!Take(job) || !loaded) return;
            Stage = Stage.Carrying;
            State = new CargoState(job.Cargo, condition);
            Clock = clock;
            Tows = tows;
        }

        public void GiveUp()
        {
            Job = null;
            State = null;
            Stage = Stage.Free;
            Progress = 0f;
        }

        public void Towed() { if (HasCargo) Tows++; }

        public bool CanHandle(float x, float z, float speed) => (Stage == Stage.ToPickup || Stage == Stage.Carrying) && Goal.Near(x, z) && MathF.Abs(speed) < 0.4f;

        /// <summary>Starts loading or unloading.</summary>
        public void Handle(float x, float z, float speed)
        {
            if (!CanHandle(x, z, speed)) return;
            Stage = Stage == Stage.ToPickup ? Stage.Loading : Stage.Unloading;
            Progress = 0f;
        }

        public void Step(float x, float z, float speed, float dt)
        {
            if (Stage == Stage.Carrying)
            {
                Clock += dt;
                if (State.Lost) Finish(true);
                return;
            }
            if (Stage != Stage.Loading && Stage != Stage.Unloading) return;
            if (MathF.Abs(speed) > 0.8f || !Goal.Near(x, z)) // drove off
            {
                Stage = Stage == Stage.Loading ? Stage.ToPickup : Stage.Carrying;
                Progress = 0f;
                return;
            }
            Progress = MathF.Min(1f, Progress + dt / Handling);
            if (Progress < 1f) return;
            if (Stage == Stage.Unloading) { Finish(State.Lost); return; } // tipped over meanwhile: nothing left to pay for
            Stage = Stage.Carrying;
            State = new CargoState(Job.Cargo);
            Progress = Clock = 0f;
        }

        private void Finish(bool lost)
        {
            var receipt = new Receipt { Job = Job, Lost = lost, Condition = lost ? 0f : State.Condition };
            if (!lost)
            {
                receipt.Pay = (int)MathF.Round(Job.Pay * State.Condition);
                receipt.Bonus = Clock <= Job.Par ? Job.Bonus : 0;
                receipt.Tow = Math.Min(receipt.Pay + receipt.Bonus, (int)MathF.Round(Job.Pay * TowShare * Tows));
                receipt.Total = receipt.Pay + receipt.Bonus - receipt.Tow;
                Money += receipt.Total;
                Done++;
            }
            GiveUp();
            Last = receipt;
        }

        public void Dismiss() => Last = null;
    }
}
