using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial: job cargo on the bed of the trailer, with the pieces of <see cref="CargoBed"/>. It is lashed and does not slide. docs/plans/trailer-delivery.md.</summary>
    public class TrailerBed : MonoBehaviour
    {
        private readonly Dictionary<CargoKind, (GameObject[] Pieces, GameObject Strap)> _made = new Dictionary<CargoKind, (GameObject[], GameObject)>();
        private TrailerController _trailer;
        private CargoBed _from;
        private Cargo _cargo;

        /// <summary>The bed of this trailer. Made when it is first asked for.</summary>
        public static TrailerBed Of(TrailerController trailer, CargoBed from)
        {
            if (trailer.TryGetComponent(out TrailerBed bed)) return bed;
            bed = trailer.gameObject.AddComponent<TrailerBed>();
            (bed._trailer, bed._from) = (trailer, from);
            return bed;
        }

        /// <summary>Where the middle of a cargo lies, in the axes of the trailer: as high above the boards as on the truck.</summary>
        public static Vector3 Middle(TrailerSpec spec, Cargo cargo) => new Vector3(spec.Load.X, cargo.Height - CargoBed.Floor + TrailerBuilder.Floor, spec.Load.Z);

        /// <summary>How many pieces are to be seen.</summary>
        public int Shown { get; private set; }

        /// <summary>Puts part of a cargo on the bed, 0 to 1. The weight grows with it.</summary>
        public void Show(Cargo cargo, float part)
        {
            if (cargo != _cargo) Clear();
            _cargo = cargo;
            if (!_made.TryGetValue(cargo.Kind, out var made))
                _made[cargo.Kind] = made = _from.Copy(cargo.Kind, transform, new Vector3(0f, TrailerBuilder.Floor - CargoBed.Floor, _trailer.spec.Load.Z - _from.empty.z));
            Shown = Mathf.FloorToInt(part * made.Pieces.Length + 0.001f);
            for (int i = 0; i < made.Pieces.Length; i++) if (made.Pieces[i].activeSelf != i < Shown) made.Pieces[i].SetActive(i < Shown);
            if (made.Strap != null) made.Strap.SetActive(Shown == made.Pieces.Length);
            float mass = cargo.Mass * Shown / made.Pieces.Length;
            if (Mathf.Abs(mass - _trailer.Load) >= 1f || part >= 1f) _trailer.SetLoad(mass, Middle(_trailer.spec, cargo));
        }

        /// <summary>Empties the bed.</summary>
        public void Clear()
        {
            foreach (var made in _made.Values)
            {
                foreach (GameObject piece in made.Pieces) piece.SetActive(false);
                if (made.Strap != null) made.Strap.SetActive(false);
            }
            _cargo = null;
            Shown = 0;
            _trailer.SetLoad(0f);
        }

        /// <summary>The lashings gave way: the pieces fall to the ground.</summary>
        public void Spill()
        {
            if (_cargo == null) return;
            CargoBed.Drop(_made[_cargo.Kind].Pieces, _cargo.Mass, _trailer.Body);
            Clear();
        }
    }
}
