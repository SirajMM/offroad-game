using System.Threading;

namespace Offroad.Core
{
    /// <summary>
    /// Hands the newest value from one thread to one other without either ever waiting: the sound thread must not stand still because the physics
    /// is just writing. Three places: one is written, one is read, one lies between them, and only whole ones change hands.
    /// </summary>
    public class Handover<T> where T : struct
    {
        private const int Fresh = 4;
        private readonly T[] _places = new T[3];
        private int _written, _between = 1, _read = 2;

        /// <summary>For the thread that writes.</summary>
        public void Give(in T value)
        {
            _places[_written] = value;
            _written = Interlocked.Exchange(ref _between, _written | Fresh) & 3;
        }

        /// <summary>For the thread that reads: the newest whole value. It stays as it is until the next call.</summary>
        public ref readonly T Take()
        {
            if ((Volatile.Read(ref _between) & Fresh) != 0) _read = Interlocked.Exchange(ref _between, _read) & 3;
            return ref _places[_read];
        }
    }
}
