#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>On trial: the game ends while the winch hangs on the trailer. A file knows no hook that moves, so the cable is off after a start, with a word, and truck and trailer stand.</summary>
    internal partial class SaveCheck
    {
        private IEnumerator Winched()
        {
            Options.Set(Option.Trailer, 1);
            Fresh();
            yield return Restart();
            yield return Settle(1f);
            FindBehind();
            _input.Restore(false, false, true, GearMode.Auto);
            yield return Put(-60f, -40f, 30f);
            Vector3 ahead = _truck.transform.position + Quaternion.Euler(0f, 30f, 0f) * new Vector3(0f, 0f, 20f);
            _behind.PutDown(ahead, 210f);
            yield return Settle(3f);
            WinchAnchor ring = null;
            foreach (WinchAnchor anchor in WinchAnchor.Moving) if (anchor.transform.localPosition.z > 0f) ring = anchor;
            bool hooked = _winch.Hook(ring);
            for (int i = 0; i < 300; i++) { _winch.Reel = 1f; _truck.Input = _winch.Assist(_input.Switches); yield return new WaitForFixedUpdate(); }
            _winch.Reel = 0f;
            yield return Settle(3f);
            Vector3 truck = _body.position, trailer = _behind.Body.position;
            hooked &= _winch.Moves;
            _save.SaveNow();
            SaveData disk = OnDisk();
            yield return Restart();
            FindBehind();
            Notice told = Object.FindFirstObjectByType<Notice>();
            string word = told != null ? told.Text : "nothing";
            bool free = !_winch.Hooked;
            yield return Settle(4f);
            float moved = Vector3.Distance(_body.position, truck), rolled = Vector3.Distance(_behind.Body.position, trailer);
            _check.Report("hung on the trailer, the winch is let go with a word after a start, and both stand where they stood", hooked && disk.Trailer.Placed && free && !_winch.Hooked && word.Contains("winch") && moved < 0.05f && rolled < 0.05f,
                $"hooked {hooked}, then free {free}; \"{word}\"; truck {moved * 100f:0.0} cm, trailer {rolled * 100f:0.0} cm");
            Options.Set(Option.Trailer, 0);
        }
    }
}
#endif
