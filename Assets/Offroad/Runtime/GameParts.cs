using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Makes the parts of the game and connects them; the only place that knows them all. A part knows those it calls. The other
    /// way it raises an event. Their order is the order in which they get a tap and see a frame: input, map, job.
    /// </summary>
    public static class GameParts
    {
        /// <param name="game">Gets the parts that belong to the whole game.</param>
        /// <param name="loading">The page the player sees meanwhile, or null.</param>
        /// <param name="stream">The ground of the large map, on trial, or null.</param>
        public static void Build(GameObject game, TruckController truck, Land land, Jobs jobs, TrackLook look, LoadingPage loading, WorldStream stream = null)
        {
            var winch = truck.GetComponent<Winch>();
            var setup = truck.GetComponent<TruckSetup>();
            var input = game.AddComponent<TruckInput>();
            var controls = game.AddComponent<OldTouchControls>();
            var guide = game.AddComponent<RouteGuide>();
            var map = game.AddComponent<RouteMap>();
            var run = game.AddComponent<DeliveryRun>();
            var delivery = game.AddComponent<DeliveryScreen>();
            var save = game.AddComponent<GameSave>();

            run.truck = truck;
            run.bed = truck.GetComponent<CargoBed>();
            run.land = land;
            run.jobs = jobs;

            guide.truck = truck;
            guide.winch = winch;
            guide.run = run;
            guide.land = land;
            guide.stream = stream;

            map.truck = truck;
            map.guide = guide;
            map.land = land;
            map.run = run;

            delivery.truck = truck;
            delivery.run = run;
            delivery.map = map;

            input.truck = truck;
            input.winch = winch;
            input.setup = setup;
            input.map = map;
            input.run = run;
            input.delivery = delivery;
            input.Controls = controls;
            controls.input = input;

            save.truck = truck;
            save.setup = setup;
            save.winch = winch;
            save.input = input;
            save.guide = guide;
            save.run = run;

            if (NewInterface.CanChange) save.trailer = input.trailer = run.trailer = TrailerUse.Add(game, truck, look, stream);

            View(truck, input, land, look);
            if (stream != null) stream.forest.view = Camera.main;
            if (NewInterface.CanChange && TyreTrial.Wanted) TyreTrial.Add(game, truck, look, stream == null);
            if (NewInterface.CanChange) save.trials = DriveTrials.Add(game, truck);
            if (NewInterface.CanChange && RouteRuts.Wanted) save.StartedOver += RouteRuts.Add(game, truck, land).StartOver;
            if (NewInterface.CanChange) save.StartedOver += MudRuts.Add(game, land).StartOver;
            if (NewInterface.CanChange) PhoneTouch.Add(truck, winch);
            if (NewInterface.CanChange) // sound: until its cost is measured on a phone
            {
                TruckSoundSource voice = AirSoundSource.Add(Camera.main).truck = TruckSoundSource.Add(truck, winch, run);
                voice.land = land;
                TrailerSoundSource.Add(input.trailer, voice);
                game.AddComponent<PressSound>();
            }

            if (!NewInterface.On && !NewInterface.CanChange) return;
            var screens = game.AddComponent<Screens>();
            screens.truck = truck;
            screens.input = input;
            screens.oldControls = controls;
            screens.map = map;
            screens.guide = guide;
            screens.run = run;
            screens.receipt = delivery;
            screens.setup = setup;
            screens.save = save;
            screens.loading = loading;
        }

        /// <summary>The garage on trial, for development builds.</summary>
        public static void Add(Garage garage, GameObject game, TruckController truck)
        {
            garage.truck = truck;
            garage.winch = truck.GetComponent<Winch>();
            garage.save = game.GetComponent<GameSave>();
            game.GetComponent<Screens>().garage = garage;
            if (game.TryGetComponent(out TrailerUse trailer)) trailer.tyre = garage.Factory.Tyre; // parts for the truck are not for the trailer
        }

        /// <summary>The truck to pull out, on trial, for development builds. The maps show it, and it is saved.</summary>
        public static void Add(StuckTruck stuck, GameObject game)
        {
            game.GetComponent<GameSave>().stuck = game.GetComponent<RouteMap>().stuck = stuck;
            if (game.TryGetComponent(out Screens screens)) screens.stuck = stuck;
        }

        private static void View(TruckController truck, TruckInput input, Land land, TrackLook look)
        {
            Camera view = Camera.main;
            if (view == null) view = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            var follow = view.gameObject.AddComponent<TruckCamera>();
            follow.target = truck.transform;
            follow.input = input;
            follow.truck = truck;
            view.farClipPlane = 900f;
            view.allowHDR = true;
            var grading = new GameObject("Grading").AddComponent<UnityEngine.Rendering.Volume>();
            grading.isGlobal = true;
            grading.sharedProfile = look.grading;
            WarmUp.Begin(view, land);
        }
    }
}
