using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>
    /// Keeps thousands of short rows of bytes in a few large blocks. A row lies in links of 64 bytes, each knowing the next, and links given back are used again; so once there are
    /// enough blocks nothing is made any more, and none is ever thrown away. Not for several threads.
    /// </summary>
    public class ByteStock
    {
        private const int Link = 64, Shift = 10, Links = 1 << Shift; // 64 KB a block
        private readonly List<(byte[] Bytes, int[] Next)> _blocks = new List<(byte[], int[])>(64);
        private int _free = -1;

        /// <summary>Memory of all blocks, used or not.</summary>
        public int Held => _blocks.Count * (Links * (Link + sizeof(int)));

        /// <returns>Where the row begins, for <see cref="Get"/> and <see cref="GiveBack"/>.</returns>
        public int Keep(byte[] from, int at, int length)
        {
            int first = -1, last = -1;
            for (int done = 0; done < length || first < 0; done += Link)
            {
                int link = Take();
                Buffer.BlockCopy(from, at + done, _blocks[link >> Shift].Bytes, (link & Links - 1) * Link, Math.Min(Link, length - done));
                if (first < 0) first = link;
                else _blocks[last >> Shift].Next[last & Links - 1] = link;
                last = link;
            }
            return first;
        }

        /// <param name="length">As it was kept.</param>
        public void Get(int first, int length, byte[] into, int at)
        {
            for (int done = 0, link = first; done < length; done += Link)
            {
                (byte[] bytes, int[] next) = _blocks[link >> Shift];
                Buffer.BlockCopy(bytes, (link & Links - 1) * Link, into, at + done, Math.Min(Link, length - done));
                link = next[link & Links - 1];
            }
        }

        /// <summary>Its links are free for others; the row may not be asked for again.</summary>
        public void GiveBack(int first)
        {
            int last = first;
            for (int next; (next = _blocks[last >> Shift].Next[last & Links - 1]) >= 0;) last = next;
            _blocks[last >> Shift].Next[last & Links - 1] = _free;
            _free = first;
        }

        private int Take()
        {
            if (_free < 0) More();
            int link = _free;
            int[] next = _blocks[link >> Shift].Next;
            _free = next[link & Links - 1];
            next[link & Links - 1] = -1;
            return link;
        }

        /// <summary>One more block, for when it suits. Otherwise it comes when the others are full.</summary>
        public void More()
        {
            var next = new int[Links];
            int begin = _blocks.Count << Shift;
            for (int i = 0; i < Links; i++) next[i] = i + 1 < Links ? begin + i + 1 : _free;
            _blocks.Add((new byte[Links * Link], next));
            _free = begin;
        }
    }
}
