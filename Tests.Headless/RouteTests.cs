using System;
using Offroad.Core;

/// <summary>When a route counts as driven.</summary>
internal static class RouteTests
{
    public static void Run(Action<string, bool, string> check)
    {
        Land land = Land.Create(On.List);
        Route[] routes = land.Routes;
        Place Place(int route, float along, float road = 1f) => new Place { Route = route, Along = along, Road = road };

        var p = new RouteProgress();
        p.Step(Place(1, 40f), routes);
        check("without a chosen route only the place is known", p.Chosen == -1 && p.On == 1 && p.Along == 40f && p.Driven == 0f && !p.Finished, "");

        for (int i = 0; i < routes.Length; i++)
        {
            p.Choose(i);
            bool early = false;
            float most = 0f;
            // Along the real road, asked for the place as the game does.
            for (float at = 0f; at <= routes[i].Length; at += 1f)
            {
                routes[i].Sample(at, out float x, out _, out float z, out _, out _);
                p.Step(land.At(x, z), routes);
                if (p.Finished && most == 0f) most = at;
                early |= p.Finished && p.Driven <= routes[i].Length - RouteProgress.End;
            }
            check($"{routes[i].Name} is finished when driven to its end", p.Finished && !early && most > routes[i].Length - 16f && p.Driven <= routes[i].Length, $"after {most:0} of {routes[i].Length:0} m");
        }

        p.Choose(0);
        p.Step(Place(0, routes[0].Length - 1f), routes);
        check("the far end close by does not count", p.Driven == 0f && !p.Finished, "");
        p.Step(Place(0, RouteProgress.Jump), routes);
        bool far = p.Driven == 0f;
        p.Step(Place(0, RouteProgress.Jump - 0.1f), routes);
        check("only what follows on what was driven counts", far && p.Driven == RouteProgress.Jump - 0.1f, $"{p.Driven:0.0} m");
        p.Step(Place(0, 5f), routes);
        check("driving back takes nothing away", p.Driven == RouteProgress.Jump - 0.1f && p.Along == 5f, "");
        p.Step(Place(0, 30f, 0f), routes);
        bool beside = p.On == -1 && p.Driven == RouteProgress.Jump - 0.1f;
        p.Step(Place(1, 30f), routes);
        check("beside the road or on another route nothing counts", beside && p.On == 1 && p.Driven == RouteProgress.Jump - 0.1f, "");

        float end = routes[0].Length - RouteProgress.End;
        p.Resume(0, end - 5f, false);
        p.Step(Place(0, end), routes);
        bool before = p.Finished;
        p.Step(Place(0, end + 0.5f), routes);
        check("the last metres are given", !before && p.Finished, "");
        p.Step(Place(0, 3f), routes);
        check("finished stays finished", p.Finished && p.Driven == end + 0.5f, "");
        p.Resume(2, 37.5f, true);
        check("an earlier session goes on", p.Chosen == 2 && p.Driven == 37.5f && p.Finished, "");
        p.Choose(2);
        check("choosing it again starts anew", p.Chosen == 2 && p.Driven == 0f && !p.Finished, "");
        p.Resume(-1, 0f, false);
        p.Step(Place(0, 10f), routes);
        check("no route is chosen after a session without one", p.Chosen == -1 && p.Driven == 0f && !p.Finished, "");
    }
}
