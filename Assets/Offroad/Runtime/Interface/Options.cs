using System;
using UnityEngine;

namespace Offroad
{
    public enum Option { SteerBySlider, LeftHanded, ControlSize, AutoResolution, FrameRate, TextSize, LessMovement, Miles, NewTyres, NewTruck, NewForest, Ruts, PictureLevel, View, GearsByHand, DayTime, Rain, Trailer, LooseCargo, BentCable, ClearView, LargeMap, FitParts, LoadGrip, FuelTank, SteadySinking, PlaceSound, Differentials, Damage, KeepMud, SoundWhole, SoundTruck, SoundAround, SoundButtons, Vibration, EaseOff, Rescue, RearPair, CalmDisplay, BendingTyres, SoundHaul }

    /// <summary>
    /// What the player set for controls, picture and reading. Kept in PlayerPrefs, apart from the saved game: a new game or a damaged
    /// save changes nothing here. Every value is checked when it is read.
    /// </summary>
    public static class Options
    {
        /// <summary>An option is on trial until it says that it is <see cref="Released"/>.</summary>
        private struct Rule { public string Name; public int Most, Usual; public bool Released; }

        // In the order of the list above.
        private static readonly Rule[] Rules =
        {
            new Rule { Name = "SteerBySlider", Most = 2, Usual = 0, Released = true }, // SteerBy: 0 buttons and 1 slider as ever, so nobody loses their choice; 2 is the wheel
            new Rule { Name = "LeftHanded", Most = 1, Usual = 0, Released = true }, new Rule { Name = "ControlSize", Most = 2, Usual = 1, Released = true },
            new Rule { Name = "AutoResolution", Most = 1, Usual = 1, Released = true }, new Rule { Name = "FrameRate", Most = 1, Usual = 0 },
            new Rule { Name = "TextSize", Most = 2, Usual = 0, Released = true }, new Rule { Name = "LessMovement", Most = 1, Usual = 0, Released = true }, new Rule { Name = "Miles", Most = 1, Usual = 0, Released = true },
            new Rule { Name = "NewTyres", Most = 2, Usual = 0 }, new Rule { Name = "NewTruck", Most = 1, Usual = 0 }, new Rule { Name = "NewForest", Most = 1, Usual = 0 }, new Rule { Name = "Ruts", Most = 2, Usual = 0 },
            new Rule { Name = "PictureLevel", Most = 2, Usual = 1 },
            new Rule { Name = "View", Most = 2, Usual = 0 },
            new Rule { Name = "GearsByHand", Most = 2, Usual = 0 },
            new Rule { Name = "DayTime", Most = 2, Usual = 0 }, new Rule { Name = "Rain", Most = 1, Usual = 0 },
            new Rule { Name = "Trailer", Most = 2, Usual = 0 },
            new Rule { Name = "LooseCargo", Most = 1, Usual = 0 }, new Rule { Name = "BentCable", Most = 1, Usual = 0 }, new Rule { Name = "ClearView", Most = 1, Usual = 0 },
            new Rule { Name = "LargeMap", Most = 1, Usual = 0 },
            new Rule { Name = "FitParts", Most = 1, Usual = 0 },
            new Rule { Name = "LoadGrip", Most = 1, Usual = 0 }, new Rule { Name = "FuelTank", Most = 2, Usual = 0 },
            new Rule { Name = "SteadySinking", Most = 1, Usual = 0 },
            new Rule { Name = "PlaceSound", Most = 1, Usual = 0 },
            new Rule { Name = "Differentials", Most = 2, Usual = 0 },
            new Rule { Name = "Damage", Most = 1, Usual = 0 },
            new Rule { Name = "KeepMud", Most = 1, Usual = 0 },
            new Rule { Name = "SoundWhole", Most = 2, Usual = 2 }, new Rule { Name = "SoundTruck", Most = 2, Usual = 2 }, new Rule { Name = "SoundAround", Most = 2, Usual = 2 }, new Rule { Name = "SoundButtons", Most = 2, Usual = 0 }, // 0 off, 1 low, 2 full
            new Rule { Name = "Vibration", Most = 1, Usual = 0 },
            new Rule { Name = "EaseOff", Most = 1, Usual = 0 },
            new Rule { Name = "Rescue", Most = 1, Usual = 0 },
            new Rule { Name = "RearPair", Most = 1, Usual = 0 },
            new Rule { Name = "CalmDisplay", Most = 1, Usual = 0 },
            new Rule { Name = "BendingTyres", Most = 1, Usual = 0 },
            new Rule { Name = "SoundHaul", Most = 1, Usual = 0 },
        };

        /// <summary>What the names begin with that belong to the player.</summary>
        public const string Players = "Interface.";
        private static string _keys = Players;
        private static int[] _values;

        /// <summary>What the names in PlayerPrefs begin with. Self-driving tests use names of their own.</summary>
        public static string Keys
        {
            get => _keys;
            set { _keys = value; _values = null; Changed?.Invoke(); }
        }

        public static event Action Changed;

        /// <summary>How many choices there are: 2 for on and off.</summary>
        public static int Choices(Option option) => Rules[(int)option].Most + 1;

        /// <summary>
        /// What is chosen. Where nothing on trial can be chosen, in a release, that is the usual for all that is on trial, whatever an earlier
        /// development build stored; the stored choice stays as it is.
        /// </summary>
        public static int Get(Option option)
        {
            if (!Rules[(int)option].Released && !NewInterface.CanChange) return Rules[(int)option].Usual;
            if (_values == null)
            {
                _values = new int[Rules.Length];
                for (int i = 0; i < Rules.Length; i++)
                {
                    int saved = PlayerPrefs.GetInt(_keys + Rules[i].Name, Rules[i].Usual);
                    _values[i] = saved >= 0 && saved <= Rules[i].Most ? saved : Rules[i].Usual;
                }
            }
            return _values[(int)option];
        }

        public static void Set(Option option, int value)
        {
            value = Mathf.Clamp(value, 0, Rules[(int)option].Most);
            if (Get(option) == value) return;
            _values[(int)option] = value;
            PlayerPrefs.SetInt(_keys + Rules[(int)option].Name, value);
            PlayerPrefs.Save(); // a phone may end the app without a word
            Changed?.Invoke();
        }

        public static bool Is(Option option) => Get(option) != 0;

        /// <summary>On trial: the game begins on the large map.</summary>
        public static bool WantsLargeMap => Is(Option.LargeMap);

        /// <summary>For the tests: back to how a new player finds it.</summary>
        public static void Forget()
        {
            foreach (Rule rule in Rules) PlayerPrefs.DeleteKey(_keys + rule.Name);
            _values = null;
            Changed?.Invoke();
        }

        public static float ControlScale => Get(Option.ControlSize) == 0 ? 0.9f : Get(Option.ControlSize) == 1 ? 1f : 1.14f;
        public static float TextScale => Get(Option.TextSize) == 0 ? 1f : Get(Option.TextSize) == 1 ? 1.15f : 1.3f;

        /// <summary>From m/s to what the player reads.</summary>
        public static float SpeedFactor => Is(Option.Miles) ? 2.236936f : 3.6f;
    }
}
