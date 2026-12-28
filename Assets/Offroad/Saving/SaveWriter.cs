using System;
using System.Threading.Tasks;

namespace Offroad.Saving
{
    /// <summary>
    /// Writes saves without holding up the picture: the disk work happens on another thread, one at a time. A text is taken only
    /// when the disk is free, and then the newest, so an older one can never land on top of a newer one.
    /// </summary>
    public class SaveWriter
    {
        private readonly SaveFile _file;
        private readonly object _texts = new object(), _disk = new object(); // taken in the order disk, texts
        private string _waiting, _newest, _problem;
        private bool _busy;
        private System.Diagnostics.Stopwatch _asked = new System.Diagnostics.Stopwatch();

        /// <param name="written">What the file already holds, so the same is not written again.</param>
        public SaveWriter(SaveFile file, string written)
        {
            _file = file;
            _newest = written;
        }

        /// <summary>Times the disk was used.</summary>
        public int Writes { get; private set; }
        /// <summary>How long the last write took, ms.</summary>
        public double LastWrite { get; private set; }
        /// <summary>From handing over the last text until it was on the disk, ms.</summary>
        public double LastDone { get; private set; }

        /// <summary>Why the last write failed, or null. Asking takes it away, so it is told once.</summary>
        public string TakeProblem()
        {
            lock (_texts)
            {
                string problem = _problem;
                _problem = null;
                return problem;
            }
        }

        /// <summary>Hands over a text and returns at once. One that is still waiting is replaced.</summary>
        public void Queue(string text)
        {
            lock (_texts)
            {
                if (text == _newest) return;
                _waiting = _newest = text;
                _asked = System.Diagnostics.Stopwatch.StartNew();
                if (_busy) return;
                _busy = true;
            }
            Task.Run(() =>
            {
                while (WriteWaiting()) { }
            });
        }

        /// <summary>Returns when everything handed over is on the disk, or has failed. For the moment the app may be stopped.</summary>
        public void Flush() => WriteWaiting(); // waits for one that has begun

        private bool WriteWaiting()
        {
            lock (_disk)
            {
                string text;
                System.Diagnostics.Stopwatch asked;
                lock (_texts)
                {
                    asked = _asked;
                    text = _waiting;
                    _waiting = null;
                    if (text == null) { _busy = false; return false; }
                }
                var clock = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    _file.Write(text);
                    Writes++;
                }
                catch (Exception error) // told on screen; the next save tries again, even with the same text
                {
                    lock (_texts)
                    {
                        _problem = error.Message;
                        if (_newest == text) _newest = null;
                    }
                }
                LastWrite = clock.Elapsed.TotalMilliseconds;
                LastDone = asked.Elapsed.TotalMilliseconds;
                return true;
            }
        }
    }
}
