using System;

namespace Offroad.Core
{
    /// <summary>
    /// A steering wheel that a finger turns. It adds up how far the finger has gone round the hub, from one place to the next, so that it neither jumps where the angle begins anew nor when somebody
    /// takes hold of it somewhere else. Let go, it runs back to the middle. How fast the wheels of the truck follow is no matter of this: the truck has that limit.
    /// </summary>
    public sealed class SteeringWheel
    {
        /// <summary>From the middle to either end, degrees. By judgement: a thumb gets that far without changing its grip, and has two and a half times the way of the slider for the same steering.</summary>
        public const float Lock = 135f;
        /// <summary>Of the radius. Nearer to the hub a hair's breadth is a large angle, so there the finger holds the wheel and does not turn it.</summary>
        public const float Hub = 0.30f;
        private const float Back = 6f, Last = 40f; // 1/s, and degrees a second at the very end: from an end to the middle in half a second. By judgement

        private float _x, _y, _at;
        private bool _known; // where the finger was is known, and it was not at the hub

        /// <summary>Degrees, right is positive.</summary>
        public float Angle { get; private set; }
        public bool Held { get; private set; }
        /// <summary>-1 left to 1 right.</summary>
        public float Steer => Angle / Lock;

        /// <summary>A finger takes hold. The wheel stays as it stands.</summary>
        /// <param name="x">From the hub to the right, in radii of the wheel.</param>
        /// <param name="y">From the hub up.</param>
        public void Take(float x, float y)
        {
            Held = true;
            _known = false;
            Move(x, y);
        }

        /// <summary>The finger is here now, on the wheel or beside it.</summary>
        public void Move(float x, float y)
        {
            if (!Held || !(MathF.Abs(x) < 1e4f) || !(MathF.Abs(y) < 1e4f)) return; // not a number is no place either
            bool outside = x * x + y * y >= Hub * Hub;
            if (outside)
            {
                float at = MathF.Atan2(x, y) * (180f / MathF.PI);
                if (_known && !PastHub(x, y))
                {
                    float way = at - _at;
                    way -= 360f * MathF.Round(way / 360f);
                    Angle = Math.Clamp(Angle + way, -Lock, Lock);
                }
                _at = at;
            }
            (_x, _y, _known) = (x, y, outside);
        }

        /// <summary>The finger is gone. The wheel begins to run back.</summary>
        public void Release() => Held = _known = false;

        /// <summary>Straight on at once, whoever holds it.</summary>
        public void Reset()
        {
            Release();
            Angle = 0f;
        }

        /// <summary>Time goes by. The same after a second, however many pictures that second had.</summary>
        public void Step(float seconds)
        {
            if (Held || Angle == 0f || !(seconds > 0f)) return;
            const float end = Last / Back;
            float left = (MathF.Abs(Angle) + end) * MathF.Exp(-Back * seconds) - end;
            Angle = left <= 0f ? 0f : Angle < 0f ? -left : left;
        }

        /// <summary>The straight way from where the finger was crosses the hub: which way round it went cannot be told.</summary>
        private bool PastHub(float x, float y)
        {
            float dx = x - _x, dy = y - _y, long2 = dx * dx + dy * dy, t = long2 > 0f ? Math.Clamp(-(_x * dx + _y * dy) / long2, 0f, 1f) : 0f, nx = _x + dx * t, ny = _y + dy * t;
            return nx * nx + ny * ny < Hub * Hub;
        }
    }
}
