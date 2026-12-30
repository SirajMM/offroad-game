using System;
using System.IO;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The trailer in the game: whether there is one, what the driver can do with it now, and keeping it between sessions. On trial:
    /// switched on by a line in the settings of development builds. docs/plans/trailer.md.
    /// </summary>
    [DefaultExecutionOrder(110)] // after GameSave has set the truck down
    public class TrailerUse : MonoBehaviour
    {
        public enum Offer { None, Closer, HookUp, LetGo, StandUp }

        private const float Near = 8f, Slow = 0.3f; // m; m/s
        private const string FileName = "trailer";
        private static readonly Vector3 Home = new Vector3(-12f, 0f, -18f); // beside where a new game starts

        public TruckController truck;
        public TrackLook look;
        /// <summary>Null while the setting is off.</summary>
        public TrailerController Trailer { get; private set; }
        /// <summary>Something the player should know.</summary>
        public event Action<string> Tell;
        /// <summary>It was hooked up, let go, set upright or lost, and stands still again by now: worth saving. GameSave saves both at once.</summary>
        public event Action Settled;

        private SaveWriter _writer;
        private TrailerSave _saved; // read before the truck is set down, because the truck has to know what pulls at it
        private float _settles = float.MaxValue;
        private bool _started;

        /// <summary>Reads what was saved at once: behind the loading page the truck can be set down before this part starts.</summary>
        public static TrailerUse Add(GameObject game, TruckController truck, TrackLook look)
        {
            var use = game.AddComponent<TrailerUse>();
            use.truck = truck;
            use.look = look;
            if (Options.Is(Option.Trailer)) use.Read();
            return use;
        }

        /// <summary>What a coupled trailer does to the truck, N, in its axes. The truck is set down with it, before the trailer is there.</summary>
        public Vector3 Pull => _saved != null && _saved.Coupled ? new Vector3(_saved.PullX, _saved.PullY, _saved.PullZ) : Vector3.zero;

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Start()
        {
            _started = true;
            Follow();
        }

        private void Follow()
        {
            if (!_started || truck == null) return;
            bool on = Options.Is(Option.Trailer);
            if (on == (Trailer != null)) return;
            if (on)
            {
                if (_writer == null) Read();
                Trailer = TrailerBuilder.Build(TrailerSpec.Cargo(truck.tyre), look, truck.defaultSurface);
                Trailer.CameOff += Lost;
                PutBack();
            }
            else
            {
                Save();
                Flush();
                _writer = null;
                Destroy(Trailer.gameObject);
                Trailer = null;
            }
        }

        private void PutBack()
        {
            TrailerSave s = _saved;
            _saved = null;
            bool good = s != null && Trailer.Restore(s, truck, TrailerBuilder.Hitch);
            if (!good)
            {
                if (s != null) Debug.LogWarning("Saved trailer: something is in its way now, so it stands at the start.");
                Trailer.PutDown(Home, 0f);
            }
            _settles = 0f;
        }

        /// <summary>What the button does now.</summary>
        public Offer Now
        {
            get
            {
                if (Trailer == null) return Offer.None;
                if (Trailer.Coupled) return Offer.LetGo;
                float away = Away;
                if (away > Near) return Offer.None;
                if (Trailer.transform.up.y < 0.7f) return Offer.StandUp;
                return away <= TrailerController.Reach ? Offer.HookUp : Offer.Closer;
            }
        }

        /// <summary>From the hook to the ring, m.</summary>
        public float Away => Vector3.Distance(truck.transform.TransformPoint(TrailerBuilder.Hitch), Trailer.Eye);

        /// <summary>The driver presses the button.</summary>
        public void Press()
        {
            Offer now = Now;
            if (now == Offer.None) return;
            if (now == Offer.Closer) { Tell?.Invoke(string.Format(Texts.BackUp, Away.ToString("0.0"))); return; }
            if (Mathf.Abs(truck.State.Speed) > Slow) { Tell?.Invoke(Texts.StopFirst); return; }
            if (now == Offer.LetGo) Trailer.Uncouple();
            else if (now == Offer.StandUp) Trailer.PutDown(Trailer.transform.position, Trailer.transform.eulerAngles.y);
            else if (!Trailer.Couple(truck, TrailerBuilder.Hitch)) { Tell?.Invoke(Vector3.Angle(Trailer.transform.forward, truck.transform.forward) > TrailerController.Askew ? Texts.NotStraight : Texts.StopFirst); return; }
            Tell?.Invoke(now == Offer.LetGo ? Texts.TrailerOff : now == Offer.StandUp ? Texts.TrailerUp : Texts.TrailerOn);
            _settles = Time.unscaledTime + 3f; // when it hangs on the hook, or stands on its leg
        }

        private void Lost()
        {
            _settles = 0f;
            Tell?.Invoke(Texts.TrailerLost);
        }

        // Saving. The rules about files and damage are in Offroad.Saving.

        private static string Folder => SavedProgress.Folder ?? Application.persistentDataPath;

        private void Read()
        {
            _saved = null;
            if (!SavedProgress.On) return;
            var file = new SaveFile(Folder, FileName);
            SaveReading found = file.Read(text => TrailerSave.Judge(Parse(text)));
            foreach (string problem in found.Problems) Debug.LogWarning("Saved trailer: " + problem);
            if (found.State == SaveState.Good)
            {
                _saved = Parse(found.Text);
                TrailerSave.Judge(_saved);
            }
            // From a newer game, or out of reach now: the file is left alone.
            if (found.MayWrite) _writer = new SaveWriter(file, found.Text);
        }

        private static TrailerSave Parse(string text)
        {
            try { return JsonUtility.FromJson<TrailerSave>(text); }
            catch (ArgumentException) { return null; }
        }

        private void LateUpdate()
        {
            if (Trailer != null) Trailer.Ruts = truck.Ruts; // the player can switch them at any time
            if (Time.unscaledTime < _settles) return;
            _settles = float.MaxValue;
            Settled?.Invoke();
        }

        private void OnDestroy() => Flush();

        /// <summary>Called by GameSave together with the truck, never alone: what is on the disk has to be of one moment. Another thread writes it.</summary>
        public void Save()
        {
            if (_writer == null || Trailer == null || truck == null) return; // switched off, or the scene is ending
            _writer.Queue(JsonUtility.ToJson(Trailer.Collect(truck)));
            string problem = _writer.TakeProblem();
            if (problem != null) Debug.LogWarning("The trailer could not be saved: " + problem);
        }

        /// <summary>Returns when it is on the disk.</summary>
        public void Flush() => _writer?.Flush();

        /// <summary>For a new game: the trailer stands at the start again. After this nothing is saved until the scene starts anew.</summary>
        public void StartOver()
        {
            _writer?.Flush();
            _writer = null;
            if (!SavedProgress.On) return;
            var file = new SaveFile(Folder, FileName);
            try { foreach (string path in new[] { file.Unfinished, file.Backup, file.Main }) File.Delete(path); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Debug.LogWarning("The old trailer stays: " + error.Message); }
        }
    }
}
