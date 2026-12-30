using System;

namespace Offroad.Core
{
    /// <summary>
    /// Sends the sound of the truck back from what stands around it: from two walls after the time it needs there and back, to and fro between them, and from a forest a little from everywhere. One store of
    /// a third of a second and six places to read it. Belongs to the sound thread and makes no garbage. How well things answer is judgement; times and the loss over the way are calculated.
    /// </summary>
    public class EchoVoice
    {
        private const float Air = 343f, Beside = 9f; // m/s, the speed of sound; m from where on the truck itself gets quieter
        private const float Rock = 0.75f, Wood = 0.050f, Between = 0.40f; // what comes back from rock and, for each of four ways, from a forest; what goes on to the other wall
        private const float Walk = 0.012f; // samples a way may grow in one sample: the pitch of the echo moves by a hundredth, as if the truck drove past
        private static readonly float[] Trunks = { 9f, 15f, 22f, 31f }; // m, no two times a multiple of another
        private readonly float[] _store;
        private readonly int _mask, _block;
        private readonly int[] _trunks = new int[4];
        private readonly float _rate, _dull, _soft, _soon;
        private Wall _near, _far;
        private Glide _wood;
        private float _low1, _low2;
        private int _at, _left;
        private bool _rested;

        /// <summary>Nothing answers and nothing is left to fade: <see cref="Next"/> need not be called until <see cref="Surroundings.Any"/>.</summary>
        public bool Silent => _near.Loud.Value <= 0f && _far.Loud.Value <= 0f && _wood.Value <= 0f;

        /// <summary>Forgets what was played, so that nothing old comes back when it is needed again.</summary>
        public void Rest()
        {
            if (_rested) return;
            Array.Clear(_store, 0, _store.Length);
            _near = _far = default;
            _low1 = _low2 = 0f;
            _left = 0;
            _rested = true;
        }

        private struct Wall
        {
            public Glide Loud;
            public float Way, Goal, Low;
        }

        public EchoVoice(float rate)
        {
            _rate = rate;
            int size = 1024;
            while (size < rate * (2f * PlaceEar.Farthest / Air + 0.01f)) size *= 2;
            _store = new float[size];
            _mask = size - 1;
            _block = Math.Max(8, (int)(rate / 1500f));
            _soon = 1f - MathF.Exp(-_block / rate / 0.25f);
            _dull = 1f - MathF.Exp(-2f * MathF.PI * 2600f / rate);
            _soft = 1f - MathF.Exp(-2f * MathF.PI * 1300f / rate);
            for (int i = 0; i < 4; i++) _trunks[i] = (int)(2f * Trunks[i] / Air * rate);
        }

        /// <summary>What comes back now of all that was played before, for this sample of it. Exactly 0 in open country.</summary>
        public float Next(float dry, in Surroundings place)
        {
            _rested = false;
            if (--_left < 0) Care(place.Checked());
            float a = From(ref _near), b = From(ref _far), wood = _wood.Next();
            _at = (_at + 1) & _mask;
            _store[_at] = Small.Gone(dry + (_far.Loud.Value > 0f ? Between * (a + b) : 0f));
            float back = a + b;
            if (wood > 0f)
            {
                float many = _store[(_at - _trunks[0]) & _mask] - _store[(_at - _trunks[1]) & _mask] + _store[(_at - _trunks[2]) & _mask] - _store[(_at - _trunks[3]) & _mask];
                _low1 += (many - _low1) * _soft;
                _low2 += (_low1 - _low2) * _soft;
                back += _low2 * wood;
            }
            return back;
        }

        /// <summary>The truck with its echo, never above 1.</summary>
        public static float Join(float dry, float back)
        {
            float all = dry + back, loud = MathF.Abs(all);
            return back == 0f || loud < 0.8f ? all : MathF.Sign(all) * (0.8f + 0.2f * MathF.Tanh((loud - 0.8f) * 5f));
        }

        private float From(ref Wall wall)
        {
            float loud = wall.Loud.Next();
            if (loud <= 0f) return 0f;
            wall.Way += Mathx.Clamp(wall.Goal - wall.Way, -Walk, Walk);
            int whole = (int)wall.Way;
            float part = wall.Way - whole, one = _store[(_at - whole) & _mask], two = _store[(_at - whole - 1) & _mask];
            wall.Low += (one + (two - one) * part - wall.Low) * _dull;
            return wall.Low * loud;
        }

        private void Care(in Surroundings place)
        {
            _left = _block - 1;
            _near.Low = Small.Gone(_near.Low);
            _far.Low = Small.Gone(_far.Low);
            _low1 = Small.Gone(_low1);
            _low2 = Small.Gone(_low2);
            Care(ref _near, place.Near, place.NearAnswers);
            Care(ref _far, place.Far, place.FarAnswers);
            Set(ref _wood, Wood * place.Forest);
        }

        private void Care(ref Wall wall, float away, float answers)
        {
            float goal = 2f * away / Air * _rate, loud = answers > 0f ? Rock * answers * Beside / (Beside + 2f * away) : 0f;
            // Far from where the wall was: that is another one. The old one fades first.
            if (loud > 0f && MathF.Abs(goal - wall.Goal) > 0.012f * _rate && wall.Loud.Value > 0f) loud = 0f;
            else if (loud > 0f) { wall.Goal = goal; if (wall.Loud.Value <= 0f) { wall.Way = goal; wall.Low = 0f; } }
            Set(ref wall.Loud, loud);
        }

        private void Set(ref Glide glide, float goal)
        {
            float was = glide.Value, now = was + (goal - was) * _soon;
            if (goal <= 0f && now < 1e-4f) now = 0f;
            if (now == 0f && was == 0f) glide.Stay(0f);
            else if (now == 0f) { glide.To(0f, _block); if (was < 1e-6f) glide.Stay(0f); }
            else glide.To(now, _block);
        }
    }
}
