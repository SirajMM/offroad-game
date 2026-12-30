using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The job cargo standing on the truck's bed: shown piece by piece, and thrown off if the truck rolls over.</summary>
    public class CargoBed : MonoBehaviour
    {
        public const float Floor = 0.84f; // of the bed that TruckModel makes
        private const float Under = 3f; // m below the frame: wheels, and the 1.5 m it is lifted when it is put back up

        public TruckController truck;
        public TruckSetup setup;
        public TrackLook look;
        [Tooltip("Middle of the load when there is no job, local metres. Job cargo lies at the same place along the truck.")]
        public Vector3 empty;

        private readonly Dictionary<CargoKind, GameObject[]> _pieces = new Dictionary<CargoKind, GameObject[]>();
        private readonly Dictionary<CargoKind, GameObject> _straps = new Dictionary<CargoKind, GameObject>();
        private static readonly List<Rigidbody> _lost = new List<Rigidbody>(); // lies about for a while, from the truck and from a trailer
        private Cargo _cargo;

        // Between the boards of the bed that TruckModel makes, local metres.
        private const float Front = -0.10f, Rear = -3.80f, Half = 1.15f;
        /// <summary>Whether cargo can slide: chosen by a test, otherwise by the setting, which is on trial.</summary>
        [System.NonSerialized] public bool? slides;
        private Vector3 _shown; // how far the pieces are drawn from where they were loaded

        public void Build()
        {
            _pieces[CargoKind.Logs] = setup.logs;

            var crates = new List<Transform>();
            for (int i = 0; i < 8; i++) crates.Add(Props.Crate(transform, new Vector3(i % 2 == 0 ? -0.56f : 0.56f, Floor + 0.45f, -0.55f - i / 2 * 0.93f), new Vector3(1.0f, 0.88f, 0.85f), look));
            Keep(CargoKind.Crates, crates, Floor + 0.91f, 1.07f, new[] { -0.55f, -1.48f, -2.41f, -3.34f });

            var barrels = new List<Transform>();
            for (int i = 0; i < 10; i++) barrels.Add(Props.Barrel(transform, new Vector3((i % 3 - 1) * 0.68f, Floor + 0.44f, -0.55f - i / 3 * 0.80f), look.signs[i % 4 == 3 ? 1 : 0], look));
            barrels[9].localPosition = new Vector3(0f, Floor + 0.44f, -2.95f);
            Keep(CargoKind.Barrels, barrels, Floor + 0.90f, 0.98f, new[] { -0.55f, -1.35f, -2.15f, -2.95f });

            var stones = new List<Transform>();
            Vector2[] at = { new Vector2(-0.55f, -1.10f), new Vector2(0.55f, -1.10f), new Vector2(-0.55f, -1.98f), new Vector2(0.55f, -1.98f), new Vector2(0f, -2.86f) };
            foreach (Vector2 p in at) stones.Add(Props.Block(transform, new Vector3(p.x, Floor + 0.25f, p.y), look));
            Keep(CargoKind.Stone, stones, Floor + 0.52f, 1.05f, new[] { -1.10f, -1.98f, -2.86f });

            var cases = new List<Transform>
            {
                Props.Case(transform, new Vector3(0f, Floor + 0.45f, -1.2f), new Vector3(1.7f, 0.88f, 1.0f), look),
                Props.Case(transform, new Vector3(-0.5f, Floor + 0.32f, -2.4f), new Vector3(0.8f, 0.62f, 0.8f), look),
                Props.Case(transform, new Vector3(0.5f, Floor + 0.32f, -2.4f), new Vector3(0.8f, 0.62f, 0.8f), look),
            };
            Keep(CargoKind.RadioParts, cases, Floor + 0.91f, 0.88f, new[] { -1.2f });
            foreach (Transform part in GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
        }

        private void Keep(CargoKind kind, List<Transform> parts, float top, float half, float[] rows)
        {
            var objects = new GameObject[parts.Count];
            for (int i = 0; i < objects.Length; i++) { objects[i] = parts[i].gameObject; objects[i].SetActive(false); }
            _pieces[kind] = objects;
            // A lashing over each row, down to the sides of the bed.
            var strap = new MeshBuilder();
            foreach (float z in rows)
            {
                strap.Place(0f, top, z).Box(half * 2f, 0.008f, 0.05f, 0.002f);
                foreach (float s in new[] { -1f, 1f }) strap.Place(0f, 0f, 0f).Tube(0.012f, new Vector3(s * half, top, z), new Vector3(s * (half + 0.03f), top - 0.12f, z), new Vector3(s * 1.15f, Floor + 0.12f, z));
            }
            _straps[kind] = strap.Show("Straps", transform, look.strap).gameObject;
            _straps[kind].SetActive(false);
        }

        /// <summary>How many pieces a look is made of.</summary>
        public int Pieces(CargoKind kind) => _pieces[kind].Length;

        /// <summary>Puts part of a cargo on the bed, 0 to 1. The weight grows with it.</summary>
        public void Show(Cargo cargo, float part)
        {
            if (cargo != _cargo) Clear();
            _cargo = cargo;
            setup.Carrying = cargo;
            GameObject[] pieces = _pieces[cargo.Kind];
            int count = Mathf.FloorToInt(part * pieces.Length + 0.001f);
            for (int i = 0; i < pieces.Length; i++) if (pieces[i].activeSelf != i < count) pieces[i].SetActive(i < count);
            if (_straps.TryGetValue(cargo.Kind, out GameObject strap)) strap.SetActive(count == pieces.Length);
            float mass = cargo.Mass * count / pieces.Length;
            if (Mathf.Abs(mass - truck.load) < 1f) return;
            truck.loadPosition = new Vector3(0f, cargo.Height, empty.z);
            truck.SetLoad(mass);
            if (count == pieces.Length && (slides ?? Options.Is(Option.LooseCargo))) truck.LetSlide(Room(pieces));
        }

        /// <summary>The room the pieces have between the boards.</summary>
        private static LooseLoad Room(GameObject[] pieces)
        {
            float front = float.MinValue, rear = float.MaxValue, half = 0f;
            foreach (GameObject piece in pieces)
            {
                Bounds size = piece.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector3 middle = piece.transform.localPosition + piece.transform.localRotation * size.center, reach = piece.transform.localRotation * size.extents;
                front = Mathf.Max(front, middle.z + Mathf.Abs(reach.z));
                rear = Mathf.Min(rear, middle.z - Mathf.Abs(reach.z));
                half = Mathf.Max(half, Mathf.Abs(middle.x) + Mathf.Abs(reach.x));
            }
            return new LooseLoad(Front - front, rear - Rear, Half - half);
        }

        /// <summary>For a saved one: the cargo lies where it had slid to. When cargo does not slide any more, it lies where it is loaded.</summary>
        public void Lay(float x, float z, float lashing)
        {
            if (truck.Loose == null) return;
            truck.Loose.Restore(x, z, lashing);
            truck.LetSlide(truck.Loose); // the balance goes with it
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_cargo == null) return;
            LooseLoad load = truck.Loose;
            Vector3 at = load == null ? Vector3.zero : new Vector3(load.X, 0f, load.Z);
            if (load != null && load.Lashing <= 0f && _straps.TryGetValue(_cargo.Kind, out GameObject strap) && strap.activeSelf) strap.SetActive(false);
            if (at == _shown) return;
            foreach (GameObject piece in _pieces[_cargo.Kind]) piece.transform.localPosition += at - _shown;
            _shown = at;
        }

        /// <summary>Empties the bed.</summary>
        public void Clear()
        {
            foreach (GameObject[] pieces in _pieces.Values) foreach (GameObject piece in pieces) piece.SetActive(false);
            foreach (GameObject strap in _straps.Values) strap.SetActive(false);
            truck.LetSlide(null);
            LateUpdate(); // back to where they are loaded
            _cargo = setup.Carrying = null;
            truck.loadPosition = empty;
            setup.SetLogs(0);
        }

        /// <summary>The same pieces and lashings once more, hidden, for another bed.</summary>
        /// <param name="shift">From this bed to that one, m.</param>
        public (GameObject[] Pieces, GameObject Strap) Copy(CargoKind kind, Transform onto, Vector3 shift)
        {
            GameObject One(GameObject from)
            {
                GameObject copy = Instantiate(from, onto, false);
                copy.SetActive(false);
                copy.transform.localPosition += shift;
                return copy;
            }
            return (System.Array.ConvertAll(_pieces[kind], One), _straps.TryGetValue(kind, out GameObject strap) ? One(strap) : null);
        }

        /// <summary>The lashings gave way: the pieces fall to the ground and stay there for a while.</summary>
        public void Spill()
        {
            if (_cargo == null) return;
            Drop(_pieces[_cargo.Kind], _cargo.Mass, truck.GetComponent<Rigidbody>());
            Clear();
        }

        /// <summary>Has the pieces that are there fall from what carries them.</summary>
        public static void Drop(GameObject[] pieces, float mass, Rigidbody body)
        {
            foreach (GameObject piece in pieces)
            {
                if (!piece.activeSelf) continue;
                GameObject loose = Instantiate(piece, piece.transform.position + body.transform.up * 0.25f, piece.transform.rotation);
                foreach (Transform part in loose.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 0;
                var box = loose.AddComponent<BoxCollider>(); // takes the size of the mesh
                Bounds size = loose.GetComponent<MeshFilter>().sharedMesh.bounds;
                box.center = size.center;
                box.size = size.size * 0.96f;
                var fall = loose.AddComponent<Rigidbody>();
                fall.mass = mass / pieces.Length;
                fall.linearVelocity = body.GetPointVelocity(piece.transform.position);
                Destroy(loose, 90f);
                _lost.Add(fall);
            }
        }

        /// <summary>
        /// The truck was set down by hand: lost cargo that lies where it stands now goes away. Else it would stand on it, lean, and lose the
        /// next cargo by that. What lies beside it stays.
        /// </summary>
        public void MakeRoom()
        {
            _lost.RemoveAll(piece => piece == null);
            if (_lost.Count == 0) return;
            Bounds truckSize = default;
            foreach (BoxCollider part in truck.GetComponents<BoxCollider>())
            {
                var size = new Bounds(part.center, part.size);
                if (truckSize.size == Vector3.zero) truckSize = size; else truckSize.Encapsulate(size);
            }
            var body = truck.GetComponent<Rigidbody>(); // the transform follows only with the next step
            Vector3 half = truckSize.extents + new Vector3(0.1f, Under * 0.5f, 0.1f), middle = truckSize.center + Vector3.down * (Under * 0.5f);
            Physics.SyncTransforms();
            foreach (Collider found in Physics.OverlapBox(body.position + body.rotation * middle, half, body.rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (found.attachedRigidbody == null || !_lost.Remove(found.attachedRigidbody)) continue;
                found.gameObject.SetActive(false); // at once; destroying waits for the end of the picture
                Destroy(found.gameObject);
            }
        }
    }
}
