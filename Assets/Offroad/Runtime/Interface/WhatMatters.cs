using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, off in every game: what of the driving display matters now. While the truck rolls that is what one drives with; once it stands, crawls or lies on its side, the ways out come as well.
    /// Reads the simulation and changes nothing in it. docs/plans/driving-display.md.
    /// </summary>
    public class WhatMatters
    {
        /// <summary>m from where a wheel is in trouble; by judgement.</summary>
        public const float Deep = 0.12f;
        private const float Spins = 1.5f; // m/s
        // All by judgement. Between the two speeds nothing changes, so that a truck that crawls over rocks keeps what it has.
        private const float Stands = 0.5f, Rolls = 1.5f;             // m/s
        private const float StandsFor = 0.5f, RollsFor = 2f;         // s
        private const float Lies = 0.5f;                             // of upright; a lean of 60 degrees
        private const float Sinks = Deep * 0.5f, Troubles = 0.3f, Over = 4f; // m, s, s
        private const float Harmed = 0.1f;                           // of a part
        private const float Ahead = 35f, Turned = 45f;                // degrees the head is turned from the dials; back at the first, away at the second

        private readonly TruckController _truck;
        private float _rolls, _stands, _trouble, _calm;
        private bool _dials;

        public WhatMatters(TruckController truck) => _truck = truck;

        /// <summary>The player chose it.</summary>
        public static bool On => Options.Is(Option.CalmDisplay);

        /// <summary>On the way: what is only used standing can go.</summary>
        public bool Rolling { get; private set; }
        /// <summary>A wheel sinks or spins, or did a moment ago.</summary>
        public bool Trouble { get; private set; }
        /// <summary>The dials of the cab are in the picture.</summary>
        public bool Dials => _dials;
        /// <summary>The worst broken part, 0 to 1; 0 while that is too little to tell.</summary>
        public float Broken { get; private set; }

        /// <summary>Once in each frame. By the time of the game: while that stands still nothing comes or goes.</summary>
        /// <param name="view">Where the picture is taken from while that is the cab, else null.</param>
        public void See(float seconds, Transform view)
        {
            float speed = Mathf.Abs(_truck.State.Speed);
            _rolls = speed > Rolls ? _rolls + seconds : 0f;
            _stands = speed < Stands ? _stands + seconds : 0f;
            if (_stands > StandsFor || _truck.transform.up.y < Lies) Rolling = false;
            else if (_rolls > RollsFor) Rolling = true;

            bool trouble = false;
            for (int i = 0; i < _truck.WheelCount; i++)
            {
                ref readonly WheelState w = ref _truck.WheelState(i);
                trouble |= w.Sink > Sinks || InTrouble(w);
            }
            _trouble = trouble ? _trouble + seconds : 0f;
            _calm = trouble ? 0f : _calm + seconds;
            if (_trouble > Troubles) Trouble = true;
            else if (_calm > Over) Trouble = false;

            _dials = view != null && Vector3.Angle(Vector3.ProjectOnPlane(view.forward, _truck.transform.up), _truck.transform.forward) < (_dials ? Turned : Ahead);
            float worst = Worst(_truck.Damage);
            Broken = worst < Harmed ? 0f : worst;
        }

        /// <summary>It is sunk deep, or it spins.</summary>
        public static bool InTrouble(in WheelState w) => w.Sink > Deep || (Mathf.Abs(w.SlipSpeed) > Spins && w.Grounded);

        private float Worst(DamageModel d)
        {
            if (d == null) return 0f;
            float worst = Mathf.Max(d.Engine, d.Gearbox);
            for (int i = 0; i < _truck.WheelCount; i++) worst = Mathf.Max(worst, Mathf.Max(d.Spring(i), d.Tyre(i)));
            return worst;
        }
    }
}
