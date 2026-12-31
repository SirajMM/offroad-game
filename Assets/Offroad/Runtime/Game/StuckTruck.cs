using System;
using System.Collections.Generic;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, step R3 of the plan for recovery: one truck without a driver beside the Forest Track, to be found and pulled out with the winch. Why it stands there, where, how it looks and
    /// that its brake is on are stand-ins until the owner has decided: docs/plans/stuck-truck.md. It brings no money. Once the player was told of it, it is in the saved game and comes back as it was left;
    /// switched off, it is forgotten.
    /// </summary>
    [DefaultExecutionOrder(120)] // after GameSave, which gives it what was saved before it sets down the player's truck; that one may hang on it
    public class StuckTruck : MonoBehaviour
    {
        /// <summary>Where it stands: a road, metres along it, metres to the right of its middle, and where it looks, degrees from the way the road goes.</summary>
        private const string Road = "forest-track";
        private const float Along = 208f, Beside = 5.5f, Turned = 200f;
        private const float Room = 20f, Told = 45f, Still = 0.1f; // m that the player's truck has to be away when it is put there; m at which the player is told; m/s
        private static readonly Color Paint = new Color(0.34f, 0.38f, 0.20f);

        private TruckController _player;
        private Vehicle _kind;
        private TrackLook _look;
        private Land _land;
        private WorldStream _stream;
        private Rigidbody _body;
        private WinchAnchor[] _hooks = Array.Empty<WinchAnchor>();
        private bool _started, _waits;
        private VehicleSave _saved;
        // How hard it may start to move after a restart, g, as for the player's truck in GameSave.
        private const float StartStill = 0.05f, StartOnCable = 0.25f;
        private float _looks;

        /// <summary>Null until it was wanted for the first time.</summary>
        public TruckController Truck { get; private set; }
        public LoneTruck Alone { get; private set; }
        public Rigidbody Body => _body;
        /// <summary>It is somewhere in the world now.</summary>
        public bool There => Truck != null && Truck.gameObject.activeSelf;
        /// <summary>It was pulled onto a road or the field, and stands there upright, on no cable.</summary>
        public bool Free { get; private set; }
        /// <summary>The player was told that it is there. From then on it is worth saving; before, it stands where it always stands.</summary>
        public bool Known { get; private set; }
        /// <summary>Where a cable can hold it. Empty while it is not there.</summary>
        public IReadOnlyList<WinchAnchor> Hooks => There ? _hooks : Array.Empty<WinchAnchor>();
        /// <summary>Something the player should know.</summary>
        public event Action<string> Tell;

        public static StuckTruck Add(GameObject game, TruckController player, Vehicle kind, TrackLook look, Land land, WorldStream stream)
        {
            var stuck = game.AddComponent<StuckTruck>();
            stuck._player = player;
            stuck._kind = kind;
            stuck._look = look;
            stuck._land = land;
            stuck._stream = stream;
            return stuck;
        }

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Start()
        {
            _started = true;
            Follow();
        }

        private void Follow()
        {
            if (!_started) return;
            bool on = Options.Is(Option.Rescue);
            if (on == (There || _waits)) return;
            _waits = on;
            if (on) { Put(); return; }
            if (!There) return;
            Leave();
            Known = Free = false;
        }

        private void Leave()
        {
            if (_stream != null) _stream.LetGo(_body); // at once: in the menu there are no steps in which it would notice
            Truck.gameObject.SetActive(false); // kept: its meshes and materials are its own, and nobody would clear them away
        }

        /// <summary>Puts it there, unless somebody stands in the place. Then it comes when they have gone.</summary>
        private void Put()
        {
            (Vector3 at, float yaw) = Place(_land);
            if ((_player.transform.position - at).sqrMagnitude < Room * Room) return;
            Come(at);
            Truck.Restore(at + Vector3.up * 1.5f, Quaternion.Euler(0f, yaw, 0f), Array.Empty<float>());
            string problem = Truck.SetDown(at, Quaternion.Euler(0f, yaw, 0f));
            if (problem != null) Debug.LogWarning("Stuck truck: it does not stand well in its place: " + problem + ".");
            _waits = Free = false;
        }

        /// <summary>Into the world, on ground that is there.</summary>
        private void Come(Vector3 at)
        {
            if (Truck == null) Build();
            else Truck.gameObject.SetActive(true);
            if (_stream != null) _stream.Hold(_body, at); // before it is put there; and from now on wherever it goes
        }

        /// <summary>
        /// What was saved. It then stands in its place, but for its balance, and can be hooked to. Before the player's truck is set down.
        /// </summary>
        /// <param name="saved">Null when there is nothing. Not placed when its place makes no sense: then it goes back to where it always stands.</param>
        public void Give(VehicleSave saved)
        {
            _saved = null;
            if (saved == null || !Options.Is(Option.Rescue)) return;
            Known = true;
            if (!saved.Placed || saved.Type != _kind.Copy().Id) return;
            var at = new Vector3(saved.X, saved.Y, saved.Z);
            Come(at);
            Truck.Restore(at, new Quaternion(saved.TurnX, saved.TurnY, saved.TurnZ, saved.TurnW).normalized, saved.Sink);
            _waits = Free = false;
            _saved = saved;
        }

        /// <summary>Lets it stand as it stood, now that the player's truck stands and hangs on it or not.</summary>
        /// <returns>Null, or why the cable is off.</returns>
        public string PutBack(Winch winch)
        {
            if (_saved == null) return null;
            VehicleSave s = _saved;
            _saved = null;
            bool pulled = winch.Moves && winch.Anchor.carrier == _body;
            string problem = Truck.Hold(pulled ? -winch.Pull : Vector3.zero, pulled ? winch.HookPoint : Vector3.zero, s.Stretch, s.Load, s.Mass, pulled ? StartOnCable : StartStill);
            if (problem != null)
            {
                Debug.LogWarning($"Saved stuck truck: it cannot stand as it did, {problem}. It is set down there on the ground of today.");
                if (pulled) winch.Unhook(); // a cable only fits what stands exactly where it stood
                problem = Truck.SetDown(_body.position, _body.rotation);
                if (problem != null)
                {
                    Debug.LogWarning($"Saved stuck truck: it cannot stand there, {problem}. It goes back to where it was found.");
                    Leave();
                    _waits = true;
                    Put();
                }
                return pulled ? "the stuck truck does not stand where it did" : null;
            }
            // Whether it was free need not be saved: standing still, on no cable and on firm ground, it was.
            Free = !pulled && s.Stretch.Length > 0 && Upright && Firm();
            return null;
        }

        /// <summary>On the ground, and where it looks, degrees.</summary>
        public static (Vector3 At, float Yaw) Place(Land land)
        {
            Route road = Array.Find(land.Routes, r => r.Id == Road);
            road.Sample(Along, out float x, out _, out float z, out float dx, out float dz);
            (x, z) = (x + dz * Beside, z - dx * Beside);
            return (new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + Turned);
        }

        private void Build()
        {
            Truck = VehicleBuilder.Build(_kind.Copy(), _look, _player.defaultSurface, new Vector3(0f, -500f, 0f));
            Truck.name = "Stuck truck";
            _body = Truck.GetComponent<Rigidbody>();
            var setup = Truck.GetComponent<TruckSetup>();
            foreach (GameObject log in setup.logs) log.SetActive(false);
            setup.logs = Array.Empty<GameObject>(); // empty, also after its own start
            setup.SetLogs(0);
            foreach (Material paint in Truck.GetComponent<WheelEffects>().body) if (paint.name.StartsWith(_look.paint.name)) paint.SetColor("_BaseColor", Paint);
            Alone = LoneTruck.Leave(Truck, _player.transform, true);
            _hooks = Truck.GetComponentsInChildren<WinchAnchor>(true);
        }

        private void Update()
        {
            if ((!There && !_waits) || Time.time < _looks) return;
            _looks = Time.time + 0.5f;
            if (_waits) { Put(); return; }
            if (Free) return;
            if (!Known && (_body.position - _player.transform.position).sqrMagnitude < Told * Told)
            {
                Known = true;
                Tell?.Invoke(Texts.StuckFound);
            }
            if (_body.linearVelocity.sqrMagnitude > Still * Still || !Upright || OnCable || !Firm()) return;
            Free = true;
            Tell?.Invoke(Texts.StuckFree);
        }

        private bool Upright => Truck.transform.up.y >= 0.7f;

        private bool OnCable
        {
            get
            {
                foreach (WinchAnchor hook in _hooks) if (hook.Pulled) return true;
                return false;
            }
        }

        /// <summary>On the level part of a road or on the field, and no wheel in mud.</summary>
        private bool Firm()
        {
            Vector3 p = _body.position;
            if (!_land.OnField(p.x, p.z) && _land.FromRoad(p.x, p.z) > 0f) return false;
            for (int i = 0; i < Truck.WheelCount; i++) if (Truck.TryGetContact(i, out _, out _, out bool mud) && mud) return false;
            return true;
        }
    }
}
