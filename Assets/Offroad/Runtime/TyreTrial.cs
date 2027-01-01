using System.Collections;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the owner drive with the tyres that give way, <see cref="TruckController.GivingTyres"/>, with <see cref="TruckController.SolidAxles"/> and <see cref="TruckController.PairedAxles"/>, by lines in the settings of development
    /// builds.
    /// Goes when they are agreed or dropped.
    /// </summary>
    public class TyreTrial : MonoBehaviour
    {
        /// <summary>False when somebody else chooses the tyres, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;
        public TrackLook look;
        /// <summary>Under this name it is kept that the new forest is being made. A self-driving test has a name of its own, as for its settings: one that is cut off must not take the forest from the player.</summary>
        public static string Starting => Options.Keys == Options.Players ? "Trial.ForestStarting" : Options.Keys + "ForestStarting";
        private Trial.GroundLook _ground;
        private Trial.Daylight _day;
        private Trial.ClearView _clear;
        private TruckCamera _view;
        private MenuCamera _menu;
        private TruckSoundSource _voice;
        private AirSoundSource _air;
        private bool _inCab, _marked, _whole = true;
        private bool _shown; // the trial of the truck model, in this test app only

        /// <summary>
        /// The tyres are chosen here and not in Start: behind the loading page the saved game can be given back before this part starts, and a truck that
        /// was saved on one kind of tyre does not stand on the other.
        /// </summary>
        /// <param name="whole">All of the land is there. Else the new forest, which grows on all of it at once, stays off.</param>
        public static TyreTrial Add(GameObject game, TruckController truck, TrackLook look, bool whole = true)
        {
            var trial = game.AddComponent<TyreTrial>();
            trial.truck = truck;
            trial.look = look;
            trial._whole = whole;
            truck.PairedAxles = Options.Is(Option.RearPair); // does nothing without the solid axles
            truck.BendingTyres = Options.Is(Option.BendingTyres); // does nothing without tyres that give way
            truck.SolidAxles = Options.Get(Option.NewTyres) == 2;
            truck.GivingTyres = Options.Is(Option.NewTyres);
            return trial;
        }

        // One hears from where one sees.
        private void Update()
        {
            if (_view == null) return;
            if (_clear == null && _menu != null && _menu.GiveWay) Clear();
            bool cab = _view.Now == View.Cab && _view.isActiveAndEnabled;
            if (cab == _inCab) return;
            _inCab = cab;
            if (_voice != null) _voice.Inside = cab;
            if (_air != null) _air.Inside = cab;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable()
        {
            Options.Changed -= Follow;
            if (_marked) Mark(0); // left in the ordinary way
        }

        private void OnApplicationPause(bool away)
        {
            if (away && _marked) Mark(0); // a phone may end a game that is in the background without a word
        }

        private IEnumerator Start()
        {
            // The last start with the new forest did not live long: today's look again, so that it cannot stop the game at every start.
            if (PlayerPrefs.GetInt(Starting, 0) == 1 && Options.Is(Option.NewForest))
            {
                Mark(0); // once; whoever switches it on again gets it
                Options.Set(Option.NewForest, 0);
            }
            _view = Camera.main != null ? Camera.main.GetComponent<TruckCamera>() : null;
            _voice = truck.GetComponentInChildren<TruckSoundSource>();
            _air = FindFirstObjectByType<AirSoundSource>();
            Follow();
            yield return null; // the pages make their camera when they start, which is after this part
            if (_view != null && _view.TryGetComponent(out _menu)) _menu.ThroughTrees = true;
            if (_clear != null) _clear.Menu = _menu;
        }

        private void Clear()
        {
            _clear = Trial.ClearView.Begin(_view != null ? _view : Camera.main.GetComponent<TruckCamera>(), look);
            _clear.Menu = _menu;
        }

        private void Mark(int starting)
        {
            _marked = starting == 1;
            PlayerPrefs.SetInt(Starting, starting);
            PlayerPrefs.Save();
        }

        private IEnumerator Lived()
        {
            yield return new WaitForSecondsRealtime(5f); // the game may stand still behind a page
            Mark(0);
        }

        private void Follow()
        {
            if (truck == null) return;
            truck.PairedAxles = Options.Is(Option.RearPair); // does nothing without the solid axles
            truck.BendingTyres = Options.Is(Option.BendingTyres); // does nothing without tyres that give way
            truck.SolidAxles = Options.Get(Option.NewTyres) == 2;
            truck.GivingTyres = Options.Is(Option.NewTyres);
            bool shown = Options.Is(Option.NewTruck);
            if (shown != _shown) Trial.TruckPrototype.Show(truck, shown);
            _shown = shown;
            var view = Camera.main != null ? Camera.main.GetComponent<TruckCamera>() : null;
            if (view != null && shown == (view.Eyes == null)) view.Eyes = shown ? new Vector3(-0.52f, 1.80f, 0.84f) : (Vector3?)null; // the seat of the new truck; today's has none
            if (_clear != null) _clear.Show(false); // before the forest changes what the firs wear
            bool forest = Options.Is(Option.NewForest) && _whole;
            var effects = truck.GetComponent<WheelEffects>(); // its own: there may be a second truck
            if (effects != null) effects.ByGround = forest ? effects.ByGround ?? new GroundSpray(FindFirstObjectByType<RouteMap>().land.Grounds) : null;
            if (forest && _ground == null)
            {
                Mark(1);
                StartCoroutine(Lived());
                _ground = Trial.GroundLook.Begin(truck, FindFirstObjectByType<RouteMap>().land, FindFirstObjectByType<DeliveryRun>().jobs, look);
            }
            if (_ground != null && forest != (_ground.Shown != Trial.GroundPart.None)) _ground.Show(forest ? Trial.GroundPart.All : Trial.GroundPart.None);
            if (view != null && Options.Is(Option.ClearView))
            {
                if (_clear == null) Clear();
                _clear.Show(true);
            }
            // After the ground, which sets the haze anew.
            var time = (Trial.DayTime)Options.Get(Option.DayTime);
            bool rain = Options.Is(Option.Rain);
            if (_day == null && (rain || time != Trial.DayTime.Day)) _day = Trial.Daylight.Begin(truck);
            if (_day != null) _day.Show(time, time != Trial.DayTime.Day, rain ? 1f : 0f);
            if (_air != null) _air.Rain = rain ? 1f : 0f;
        }
    }
}
