using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>A place on the map, found from its description.</summary>
    public class Stop
    {
        public readonly string Id, Name;
        public readonly PlaceKind Kind;
        /// <summary>The number of its route, -1 on the flat field.</summary>
        public readonly int Route;
        public readonly float Along, X, Z;
        /// <summary>How close the middle of the truck has to be, m.</summary>
        public const float Reach = 9f;

        public Stop(PlaceSpec place, Land land)
        {
            Id = place.Id;
            Name = place.Name;
            Kind = place.Kind;
            Route = string.IsNullOrEmpty(place.Route) ? -1 : Array.FindIndex(land.Routes, r => r.Id == place.Route);
            if (Route < 0) { X = place.X; Z = place.Z; return; }
            Along = land.Routes[Route].Stops[0].At;
            land.Routes[Route].Sample(Along, out X, out _, out Z, out _, out _);
        }

        /// <summary>Something that stands anywhere on the land and is no place of a job, such as a trailer that was let go.</summary>
        public Stop(string name, float x, float z, Land land)
        {
            Id = "";
            Name = name;
            Alone = true;
            X = x;
            Z = z;
            Place at = land.At(x, z);
            bool field = x > land.FlatMinX && x < land.FlatMaxX && z > land.FlatMinZ && z < land.FlatMaxZ;
            Route = field ? -1 : at.Route; // beside a road counts as at it: that is how one gets there
            Along = Route < 0 ? 0f : at.Along;
        }

        /// <summary>It is no place of a job. On the field one drives straight to it.</summary>
        public readonly bool Alone;

        public bool Near(float x, float z, float times = 1f) => (x - X) * (x - X) + (z - Z) * (z - Z) < Reach * Reach * times * times;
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

        /// <summary>Whether a trailer can do it, else why not.</summary>
        /// <param name="most">What it may carry, kg.</param>
        public Towing With(Land land, float most)
            => Cargo.Mass > most ? Towing.TooHeavy : To.Route >= 0 && !land.Routes[To.Route].UpWithTrailer ? Towing.TooSteep : Towing.Can;
    }

    /// <summary>Whether a job can be done with the trailer: yes; its cargo is too heavy for it; or the truck does not pull it up to the goal. From up there it goes down.</summary>
    public enum Towing { Can, TooHeavy, TooSteep }

    /// <summary>The places, the roads between them and the jobs.</summary>
    public class Jobs
    {
        // Past the test obstacles, round the field.
        private const float West = -62f, East = 62f, South = -38f, North = 192f;
        /// <summary>So far behind, m, one backs up instead of driving round; and so near on the field one drives straight to something. Set by judgement.</summary>
        private const float Back = 25f, Straight = 60f;
        /// <summary>For the way shown to a truck without a trailer: so many times as long a way counts on which it has to back up. By judgement: at a walk, against <see cref="Pace"/>.</summary>
        public const float Backwards = 3f;

        public readonly Land Land;
        public readonly Stop[] Stops;
        public readonly Job[] All;

        /// <param name="work">Checked before, together with the cargo: everything it names exists.</param>
        public Jobs(Land land, CargoList cargo, WorkList work)
        {
            Land = land;
            Stops = Array.ConvertAll(work.Places, p => new Stop(p, land));
            Stop At(string id) => Array.Find(Stops, s => s.Id == id);
            All = Array.ConvertAll(work.Jobs, j => Make(j.Id, j.Name, cargo.Find(j.Cargo), At(j.From), At(j.To)));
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

        private List<Way> _way = new List<Way>(), _best = new List<Way>();
        private readonly List<Way> _end = new List<Way>();

        /// <summary>The shortest way by road: out along the route, round the field, in along the other route.</summary>
        /// <param name="route">The route the truck is on now, or -1.</param>
        public List<Way> Path(float x, float z, int route, float along, Stop to)
        {
            var way = new List<Way>();
            Path(x, z, route, along, to, way);
            return way;
        }

        /// <summary>The same into a list that is used again and again: makes no garbage once the lists are long enough. One thread at a time.</summary>
        /// <param name="ahead">For who cannot turn round on a road: 1 leaves it only at its end, -1 only at its beginning, 0 where it is shorter.</param>
        /// <param name="backing">For who can still back up on it: how many times as long that part of the way counts. 0: nobody backs up further than a little.</param>
        public void Path(float x, float z, int route, float along, Stop to, List<Way> into, int ahead = 0, float backing = 0f)
        {
            into.Clear();
            bool same = route >= 0 && route == to.Route;
            float behind = (along - to.Along) * ahead;
            if (same && behind < Back) { Follow(into, route, along, to.Along); return; }
            if (to.Alone && route < 0 && to.Route < 0 && (to.X - x) * (to.X - x) + (to.Z - z) * (to.Z - z) < Straight * Straight)
            {
                into.Add(new Way { X = x, Z = z, Route = -1 });
                into.Add(new Way { X = to.X, Z = to.Z, Route = -1 });
                return;
            }
            float shortest = float.MaxValue;
            if (same && backing > 0f)
            {
                _best.Clear();
                Follow(_best, route, along, to.Along);
                shortest = behind * backing;
            }
            int only = backing > 0f ? 0 : ahead;
            for (int a = route >= 0 && only > 0 ? 1 : 0; a < (route < 0 || only < 0 ? 1 : 2); a++)
            for (int b = 0; b < (to.Route < 0 ? 1 : 2); b++)
            for (int turn = -1; turn <= 1; turn += 2)
            {
                _way.Clear();
                if (route < 0) _way.Add(new Way { X = x, Z = z, Route = -1 });
                else Follow(_way, route, along, a == 0 ? 0f : Land.Routes[route].Length);
                _end.Clear();
                if (to.Route < 0) _end.Add(new Way { X = to.X, Z = to.Z, Route = -1 });
                else Follow(_end, to.Route, b == 0 ? 0f : Land.Routes[to.Route].Length, to.Along);
                Way last = _way[_way.Count - 1];
                Round(_way, last.X, last.Z, _end[0].X, _end[0].Z, turn);
                foreach (Way point in _end) _way.Add(point);
                float length = Length(_way);
                if (route >= 0 && backing > 0f && (a == 0 ? ahead > 0 : ahead < 0)) length += (backing - 1f) * (a == 0 ? along : Land.Routes[route].Length - along);
                if (length >= shortest) continue;
                shortest = length;
                (_way, _best) = (_best, _way);
            }
            foreach (Way point in _best) into.Add(point);
        }

        public static float Length(List<Way> way)
        {
            float length = 0f;
            for (int i = 1; i < way.Count; i++) length += MathF.Sqrt((way[i].X - way[i - 1].X) * (way[i].X - way[i - 1].X) + (way[i].Z - way[i - 1].Z) * (way[i].Z - way[i - 1].Z));
            return length;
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
            // The corners it passes, the nearest first.
            Span<float> passed = stackalloc float[] { 0f, East - West, East - West + North - South, 2f * (East - West) + North - South };
            int count = 0;
            foreach (float corner in passed)
            {
                float there = turn > 0 ? corner - a : a - corner;
                if (there < 0f) there += round;
                if (there <= 0f || there >= length) continue;
                int at = count++;
                for (; at > 0 && passed[at - 1] > there; at--) passed[at] = passed[at - 1];
                passed[at] = there;
            }
            for (int i = 0; i < count; i++) Add(a + turn * passed[i]);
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
        /// <summary>How fast it may meet a board of the bed without harm, m/s: docs/plans/loose-cargo.md.</summary>
        public const float SafeKnock = 1.1f;

        private readonly float _fragility;
        private float _forward, _side, _down = 1f, _lean;

        public float Condition { get; private set; } = 1f;
        public bool Lost { get; private set; }
        /// <summary>0 when lying still, 1 when about to shift.</summary>
        public float Strain { get; private set; }
        /// <summary>What it feels, in g: pushed to the front, to the right and onto the bed. Evened out over 0.06 s, as it counts here. For whoever shows it or lets it be heard.</summary>
        public float Ahead => _forward;
        public float Aside => _side;
        public float Pressed => _down;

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
        /// <param name="slides">It slides just now: friction is all that pushes it along the bed, so only up and down can harm it.</param>
        public void Step(float forward, float side, float down, float dt, bool slides = false)
        {
            if (Lost) return;
            float quick = MathF.Min(1f, dt / 0.06f), slow = MathF.Min(1f, dt / 0.4f);
            _forward += (forward - _forward) * quick;
            _side += (side - _side) * quick;
            _down += (down - _down) * quick;
            _lean += (MathF.Abs(side) - _lean) * slow;

            float along = _forward > 0f ? _forward / Front : -_forward / SideRear, across = MathF.Abs(_side) / SideRear;
            Strain = MathF.Max(MathF.Max(along, across), _down / Down);
            float over = MathF.Max(0f, _down - Down) + MathF.Max(0f, Up - _down);
            if (!slides) over += MathF.Max(0f, _forward > 0f ? _forward - Front : -_forward - SideRear) + MathF.Max(0f, MathF.Abs(_side) - SideRear);
            Condition = MathF.Max(0f, Condition - over * Rate * _fragility * dt);
            if (_lean > 0.82f || Condition <= 0f) Lost = true; // on its side
        }

        /// <summary>
        /// Loose, it met a board of the bed. A push of 1 g for one second takes away 9.81 m/s, so what is too fast counts by the same
        /// measure as a push that is too hard.
        /// </summary>
        /// <param name="speed">m/s.</param>
        public void Knock(float speed)
        {
            if (Lost || !(speed > SafeKnock)) return;
            Condition = MathF.Max(0f, Condition - (speed - SafeKnock) / Mathx.Gravity * Rate * _fragility);
            if (Condition <= 0f) Lost = true;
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
