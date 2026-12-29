using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>One kind of ground as it is kept in the list.</summary>
    [Serializable]
    public class GroundType
    {
        /// <summary>The game asks for it by this name. Small letters, digits and dashes.</summary>
        public string Id;
        public Surface Surface;

        public GroundType Copy() => (GroundType)MemberwiseClone();
    }

    /// <summary>
    /// Every kind of ground. Grip and rolling resistance follow published tables, docs/game.md lists them. Soft ground adds the
    /// resistance of the bank the wheel pushes, so its totals are higher than the rolling resistance here.
    /// </summary>
    [Serializable]
    public class GroundList
    {
        public GroundType[] All;

        /// <summary>A copy that shares nothing with this one.</summary>
        public GroundList Copy() => new GroundList { All = Array.ConvertAll(All, g => g.Copy()) };

        /// <param name="id">Checked before: it is in the list.</param>
        public Surface Get(string id) => Array.Find(All, g => g.Id == id).Surface;

        /// <summary>What cannot be, in words; empty when all is well. Conditions are written so that "not a number" fails them.</summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            if (!Ids.Check(All, g => g.Id, "Grounds", found)) return found;
            foreach (GroundType g in All)
            {
                void Need(bool ok, string what) { if (!ok) found.Add($"{g.Id}: {what}"); }
                Surface s = g.Surface;
                Need(s.Grip >= 0.01f && s.Grip <= 3f, "Grip");
                Need(s.SlideRatio > 0f && s.SlideRatio <= 1f, "SlideRatio: above 0, at most 1");
                Need(s.RollingResistance >= 0f && s.RollingResistance <= 1f, "RollingResistance");
                Need(s.SinkDepth >= 0f && s.SinkDepth <= 2f, "SinkDepth");
            }
            foreach (string id in Grounds.Needed) if (!Array.Exists(All, g => g.Id == id)) found.Add($"Grounds: there is no {id}, which the map needs");
            return found;
        }
    }

    /// <summary>
    /// The kinds of ground the map is made of, looked up once. Wheels ask for the ground many times in each physics step, so nothing
    /// here searches for a name.
    /// </summary>
    public class Grounds
    {
        /// <summary>In the order of <see cref="Ground"/>.</summary>
        private static readonly string[] Roads = { "earth", "gravel", "rock", "sand", "wet-earth" };
        internal static readonly string[] Needed = { "earth", "gravel", "rock", "sand", "wet-earth", "grass", "snow", "mud", "deep-mud" };

        /// <summary>Gravel is also the field, rock also everything built or made of wood.</summary>
        public readonly Surface Gravel, Rock, Grass, Snow, Mud, DeepMud;
        private readonly Surface[] _roads;

        /// <param name="list">Without problems.</param>
        public Grounds(GroundList list)
        {
            _roads = Array.ConvertAll(Roads, list.Get);
            Gravel = list.Get("gravel");
            Rock = list.Get("rock");
            Grass = list.Get("grass");
            Snow = list.Get("snow");
            Mud = list.Get("mud");
            DeepMud = list.Get("deep-mud");
        }

        public Surface Of(Ground road) => _roads[(int)road];
    }
}
