namespace Offroad.Core
{
    /// <summary>Which route was chosen, how far of it was driven and whether to its end.</summary>
    public class RouteProgress
    {
        /// <summary>The furthest it may go on from what was driven already, m. Set by judgement.</summary>
        public const float Jump = 25f;
        /// <summary>This close to the end counts as driven to the end, m. Set by judgement.</summary>
        public const float End = 12f;

        /// <summary>The chosen route or -1, how far of it was driven, m, and whether to its end.</summary>
        public int Chosen { get; private set; } = -1;
        public float Driven { get; private set; }
        public bool Finished { get; private set; }

        /// <summary>The route the truck is on or -1, and how far along it is, m.</summary>
        public int On { get; private set; } = -1;
        public float Along { get; private set; }

        public void Choose(int route) => Resume(route, 0f, false);

        /// <summary>Goes on with a route from an earlier session.</summary>
        public void Resume(int route, float driven, bool finished)
        {
            Chosen = route;
            Driven = driven;
            Finished = finished;
        }

        /// <summary>Takes note of where the truck is.</summary>
        public void Step(Place place, Route[] routes)
        {
            On = place.Road > 0f ? place.Route : -1;
            Along = place.Along;
            if (On < 0 || On != Chosen) return;
            // Progress only counts when it is driven, not when the far end is simply close by.
            if (Along > Driven && Along < Driven + Jump) Driven = Along;
            if (Driven > routes[Chosen].Length - End) Finished = true;
        }
    }
}
