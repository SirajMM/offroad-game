using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial: the ruts in the patches of mud are there again after the game was closed. Switched on by a line in the settings of development builds. Only heights are
    /// kept and given back, by <see cref="GroundFile"/>; how a wheel presses mud and rolls in it is the same. docs/plans/route-ruts.md.
    /// </summary>
    public class MudRuts : MonoBehaviour
    {
        /// <summary>Which form of the land they belong to. A patch that moves or changes its size loses its ruts anyway.</summary>
        private const int LandForm = 1;

        /// <summary>For the tests.</summary>
        public GroundFile.Figures LastSave => _file != null ? _file.Last : default;

        private string _name;
        private MudField[] _fields;
        private MudTracks _tracks;
        private GroundFile _file;
        private float _next;
        private bool _on;

        /// <summary>Before the first step, when all of the ground is there.</summary>
        public static MudRuts Add(GameObject game, Land land)
        {
            var ruts = game.AddComponent<MudRuts>();
            ruts._name = SavedProgress.File("mud", land);
            ruts.Follow();
            return ruts;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Follow()
        {
            if (_name == null) return; // Add comes right after this
            bool on = Options.Is(Option.KeepMud);
            if (on && _tracks == null) Load();
            _on = on;
        }

        private void Load()
        {
            _fields = FindObjectsByType<MudField>(FindObjectsSortMode.None);
            _tracks = new MudTracks(LandForm);
            foreach (MudField mud in _fields) _tracks.Add(mud.transform.position.x, mud.transform.position.z, mud.Field);
            _next = Time.unscaledTime + GroundFile.Every * 0.5f; // not in the same picture as the other ruts
            _file = GroundFile.Open(_name, (bytes, lay) => _tracks.Read(bytes, lay ? Laid : (System.Action<RutField, CellRange>)null), () => _tracks.Take(), () => _tracks.Write());
        }

        private void Laid(RutField field, CellRange range)
        {
            foreach (MudField mud in _fields) if (mud.Field == field) mud.Laid(range);
        }

        private void LateUpdate()
        {
            if (_file == null) return;
            _file.Step();
            if (Time.unscaledTime >= _next) Save(false);
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(true); }
        private void OnApplicationFocus(bool focused) { if (!focused) Save(false); }
        private void OnApplicationQuit() => Save(true);
        private void OnDestroy() => Save(true);

        /// <param name="wait">Until it is on the disk. Otherwise other threads pack and write it.</param>
        public void Save(bool wait)
        {
            if (_file == null || !_on) return;
            _next = Time.unscaledTime + GroundFile.Every;
            _file.Save(wait);
        }

        /// <summary>For a new game: smooth mud, also when the trial is switched on again later. The ruts of the old one stay as a copy.</summary>
        public void StartOver()
        {
            Save(true);
            _file = null;
            GroundFile.PutAside(_name);
        }
    }
}
