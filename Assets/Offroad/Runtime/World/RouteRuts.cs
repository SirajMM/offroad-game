using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Lets the wheels leave ruts wherever the land is soft, not only in the patches of <see cref="MudField"/>, and roll in them. Switched on by a line in the settings
    /// of development builds. Kept between two sessions by <see cref="GroundFile"/>. docs/plans/route-ruts.md.
    /// </summary>
    public class RouteRuts : MonoBehaviour
    {
        /// <summary>Which form of the land they belong to. Raise it when the routes move.</summary>
        private const int LandForm = 1;
        /// <summary>Bytes the file may hold before it is written as text, which takes a third more. Beyond, the ruts are left out that no wheel has used for longest.</summary>
        public const int MostBytes = 1500000;
        /// <summary>False when a test chooses, whatever the player set.</summary>
        public static bool Wanted = true;

        public TruckController truck;
        private string _name = "ruts";
        public RutStore Store { get; private set; }
        /// <summary>Pieces that are copied for a save in one picture. Of the 1365 that may lie open the last one is copied after 43 pictures.</summary>
        public const int AtOnce = 32;
        /// <summary>For the tests. Took is the picture that was held up longest.</summary>
        public GroundFile.Figures LastSave
        {
            get
            {
                GroundFile.Figures last = _file != null ? _file.Last : default;
                last.Took = System.Math.Max(last.Took, _held);
                return last;
            }
        }

        private readonly RutStore.Copy _copy = new RutStore.Copy();
        private GroundFile _file;
        private float _next;
        private int _taken; // Changes of the store when it was last copied
        private Vector3 _at;
        private int _from = -1; // where copying goes on in the next picture; -1: nothing is being copied
        private bool _copied;
        private double _held;

        /// <summary>Chosen here and not in Start: behind the loading page the saved game can be given back before this part starts.</summary>
        /// <param name="land">Each has a file of its own. Null: the usual one.</param>
        public static RouteRuts Add(GameObject game, TruckController truck, Land land = null)
        {
            var ruts = game.AddComponent<RouteRuts>();
            if (land != null) ruts._name = SavedProgress.File("ruts", land);
            ruts.truck = truck;
            ruts.Follow();
            return ruts;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (truck == null || !Wanted) return;
            Use(Options.Is(Option.Ruts));
            UseSoil(Options.Get(Option.Ruts) == 2);
        }

        /// <summary>Off, the truck knows nothing of them and drives as before. The ruts stay for when they are on again.</summary>
        public void Use(bool on)
        {
            if (on && Store == null) Load();
            truck.Ruts = on ? Store : null;
            var picture = GetComponent<RutPicture>();
            if (on && picture == null) picture = gameObject.AddComponent<RutPicture>();
            if (picture == null) return;
            picture.truck = truck;
            picture.ruts = Store;
            picture.enabled = on;
        }

        /// <summary>First step of milestone A14: wheels sink into measured soils, docs/plans/soil-pressure.md.</summary>
        public void UseSoil(bool on) => truck.SoilGrounds = on ? FindFirstObjectByType<RouteGuide>().land.Grounds : null;

        private void Load()
        {
            Store = new RutStore(LandForm);
            _next = Time.unscaledTime + GroundFile.Every;
            _file = GroundFile.Open(_name, Read, Take, () => RutStore.Write(_copy, MostBytes, _at.x, _at.z), () => Store.Give(_copy));
            _taken = Store.Changes;
        }

        private RutStore.Found Read(byte[] bytes, bool lay)
        {
            RutStore.Found found = RutStore.Read(bytes, LandForm, RutStore.Usual, out RutStore kept);
            if (lay && kept != null) Store = kept;
            return found;
        }

        private bool Take()
        {
            if (_copied) { _copied = false; return true; }
            if (Store.Changes == _taken) return false;
            Begin();
            Store.Take(_copy);
            return true;
        }

        private void Begin()
        {
            _taken = Store.Changes;
            _held = 0;
            if (truck != null) _at = truck.transform.position;
        }

        private void GoOn()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _from = Store.Take(_copy, _from, AtOnce);
            _held = System.Math.Max(_held, clock.Elapsed.TotalMilliseconds);
            if (_from >= 0) return;
            _copied = true;
            _file.Save(false);
        }

        private void LateUpdate()
        {
            if (_file == null) return;
            _file.Step();
            if (_from >= 0) GoOn();
            else if (Time.unscaledTime >= _next) Save(false);
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(true); }
        private void OnApplicationFocus(bool focused) { if (!focused) Save(false); }
        private void OnApplicationQuit() => Save(true);
        private void OnDestroy() => Save(true);

        /// <param name="wait">Until it is on the disk. Otherwise the ruts are copied over the next pictures, and other threads pack and write them.</param>
        public void Save(bool wait)
        {
            if (_file == null) return;
            _next = Time.unscaledTime + GroundFile.Every;
            if (wait)
            {
                if (_from >= 0) _taken = -1; // half a copy counts for nothing
                _from = -1;
                _file.Save(true);
            }
            else if (_from >= 0 || _file.Busy) return; // it is on its way
            else if (Store.Changes == _taken) _file.Save(false); // nothing new; but the disk may have refused the last one
            else
            {
                Begin();
                _from = 0;
            }
        }

        /// <summary>For a new game: the ground is whole again. The ruts of the old one stay as a copy, like its progress. After this nothing is saved until the scene starts anew.</summary>
        public void StartOver()
        {
            Save(true);
            _file = null;
            GroundFile.PutAside(_name);
        }
    }
}
