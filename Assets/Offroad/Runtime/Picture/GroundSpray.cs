using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What wheels throw up on one kind of ground. Only looks, all of it judgement.</summary>
    public struct Spray
    {
        /// <summary>How much, beside dust on gravel and clods in mud, which are 1.</summary>
        public float Dust, Clods;
        /// <summary>Size and life of a cloud beside dust.</summary>
        public float Cloud, Life;
        public Color DustColor, ClodColor;
        /// <summary>It sticks to the truck.</summary>
        public bool Dirties;
    }

    /// <summary>The spray of every kind of ground on the map.</summary>
    public class GroundSpray
    {
        private readonly (Surface Ground, Spray Look)[] _all;
        private readonly Spray _other;

        public GroundSpray(Grounds g)
        {
            Color earth = new Color(0.46f, 0.37f, 0.28f), damp = new Color(0.30f, 0.23f, 0.16f);
            var mud = new Spray { Clods = 1f, ClodColor = earth, Dirties = true };
            _all = new[]
            {
                (g.Mud, mud), (g.DeepMud, mud),
                (g.Of(Ground.WetEarth), new Spray { Clods = 0.35f, ClodColor = damp, Dirties = true }),
                (g.Grass, new Spray { Clods = 0.18f, ClodColor = damp }),
                (g.Of(Ground.Earth), new Spray { Dust = 1.2f, Clods = 0.08f, Cloud = 1f, Life = 1f, DustColor = new Color(0.58f, 0.46f, 0.34f, 0.28f), ClodColor = earth }),
                (g.Gravel, new Spray { Dust = 1f, Clods = 0.05f, Cloud = 1f, Life = 1f, DustColor = new Color(0.70f, 0.62f, 0.51f, 0.28f), ClodColor = new Color(0.55f, 0.52f, 0.47f) }),
                (g.Rock, new Spray { Dust = 0.35f, Cloud = 0.8f, Life = 0.8f, DustColor = new Color(0.62f, 0.60f, 0.56f, 0.20f) }),
                (g.Of(Ground.Sand), new Spray { Dust = 1.5f, Clods = 0.45f, Cloud = 1.1f, Life = 0.9f, DustColor = new Color(0.80f, 0.68f, 0.48f, 0.32f), ClodColor = new Color(0.82f, 0.68f, 0.46f) }),
                (g.Snow, new Spray { Dust = 1.6f, Clods = 0.40f, Cloud = 0.8f, Life = 0.7f, DustColor = new Color(0.92f, 0.95f, 1f, 0.34f), ClodColor = new Color(1.5f, 1.55f, 1.65f) }),
            };
            _other = _all[5].Look;
        }

        public Spray Of(Surface ground)
        {
            foreach ((Surface g, Spray look) in _all)
                if (g.Grip == ground.Grip && g.SinkDepth == ground.SinkDepth && g.RollingResistance == ground.RollingResistance && g.SlideRatio == ground.SlideRatio) return look;
            return _other;
        }
    }
}
