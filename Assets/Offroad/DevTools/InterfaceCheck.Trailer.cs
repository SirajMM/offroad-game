#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    // The trailer in the game: the setting, the button, the messages, and the next start. How it drives is in TrailerCheck.
    internal partial class InterfaceCheck
    {
        private TrailerUse _use;
        private string _said = "";

        private Saving.TrailerSave OnDisk() => JsonUtility.FromJson<Saving.SaveData>(new Saving.SaveFile(Saves, "progress").Read(_ => Saving.SaveState.Good).Text).Trailer;

        /// <summary>Whether truck and trailer are inside the picture, by the corners of what they hit things with.</summary>
        private bool Seen(out string how)
        {
            Camera view = Camera.main;
            float left = 1f, right = 0f, low = 1f, high = 0f;
            bool before = true;
            foreach (Component thing in new Component[] { _screens.truck, _use.Trailer })
                foreach (BoxCollider box in thing.GetComponents<BoxCollider>())
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = box.center + Vector3.Scale(box.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                        Vector3 p = view.WorldToViewportPoint(thing.transform.TransformPoint(corner));
                        before &= p.z > 0f;
                        (left, right, low, high) = (Mathf.Min(left, p.x), Mathf.Max(right, p.x), Mathf.Min(low, p.y), Mathf.Max(high, p.y));
                    }
            how = $"from {left:0.00} to {right:0.00} across and {low:0.00} to {high:0.00} up";
            return before && left > 0.05f && right < 0.95f && low > 0.05f && high < 0.95f;
        }

        private IEnumerator WithTrailer()
        {
            SavedProgress.On = true;
            yield return Again(Texts.NewGame);
            yield return Drive(1f);
            _screens.save.SaveNow();
            Report("without the setting there is no trailer, no button and nothing saved", _use != null && _use.Trailer == null && Button(Texts.HookUp) == null && !OnDisk().Placed, "");

            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialLoad);
            yield return Tap(Texts.Trailer + " " + Texts.TrailerChoices[1]);
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            yield return Drive(2f);
            Transform r = _use.Trailer.transform;
            Vector3 home = r.position;
            yield return Drive(4f, 4f);
            Report("switched on, it stands beside the start", _use.Trailer != null && r.up.y > 0.99f && Vector3.Distance(home, r.position) < 0.01f && Vector3.Distance(r.position, _screens.truck.transform.position) < 20f, $"at {r.position:0.0}, moved {Vector3.Distance(home, r.position) * 1000f:0} mm, upright {r.up.y:0.000}");
            Report("far away there is no button for it", Button(Texts.HookUp) == null, $"{_use.Away:0.0} m");
            yield return Snap("20-trailer-home", false);

            // Too far, then close enough. The truck is set down, because how it drives is not the question here.
            yield return Before(3f);
            _said = "";
            yield return Tap(Texts.HookUp);
            Report("too far away it says how much further", !_use.Trailer.Coupled && _said.Contains("m to go"), $"{_use.Away:0.0} m: {_said}");
            yield return Before(0.6f);
            Report("backing up to it, both are in the picture", Seen(out string seen), seen);
            yield return Snap("21-trailer-hook-up", true);
            yield return Tap(Texts.HookUp);
            bool begun = _use.Trailer.Coupled;
            yield return Drive(6f, 2f);
            Report("close enough, a tap hooks it up", begun && _use.Trailer.Locked && _said == Texts.TrailerOn, $"{_use.Away * 1000f:0} mm apart: {_said}");

            // Away with it, by the pedal.
            if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            Vector3 left = r.position;
            var gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.85f));
            yield return Drive(6f);
            _said = "";
            _use.Press();
            Report("it is not let go while driving", _use.Trailer.Locked && _said == Texts.StopFirst, $"{_screens.truck.State.Speed * 3.6f:0} km/h");
            Report("driving with it, both are in the picture", Seen(out seen), seen);
            yield return Snap("22-trailer-driving", true);
            gas.Up();
            _screens.input.SwitchParkBrake();
            yield return Drive(5f, 2f);
            Report("the truck takes it along", _use.Trailer.Locked && Vector3.Distance(left, r.position) > 8f, $"{Vector3.Distance(left, r.position):0} m");

            // The next start: on the flat, and on the 15 degree hill with the full load.
            yield return Same("on the flat");
            _use.Trailer.Uncouple();
            _use.Trailer.PutDown(new Vector3(-60f, 0f, 100f), 0f);
            _screens.truck.MoveTo(new Vector3(20f, 16f * Mathf.Tan(15f * Mathf.Deg2Rad) + 0.5f, 36f), 0f); // the hill begins at z 20
            _screens.run.Moved();
            yield return Drive(3f, 3f);
            _use.Trailer.StandBehind(_screens.truck, TrailerBuilder.Hitch, 0.05f);
            string track = "";
            Vector3 waits = _use.Trailer.transform.position;
            for (int i = 0; i < 6; i++)
            {
                waits = _use.Trailer.transform.position; // it leans onto its leg first
                yield return Drive(5f, 5f);
                track += $"{Vector3.Distance(waits, _use.Trailer.transform.position) * 1000f:0.0} ";
            }
            Report("alone and empty it stays on the hill", Vector3.Distance(waits, _use.Trailer.transform.position) < 0.005f, $"mm in each 5 s: {track}, nose up {-Mathf.DeltaAngle(0f, _use.Trailer.transform.eulerAngles.x):0.0} degrees, hook {_use.Away:0.00} m");
            _use.Press();
            yield return Drive(6f, 3f);
            _use.Trailer.SetLoad(_use.Trailer.spec.MostLoad); // loaded and alone it would tip onto its tail here, see the plan
            yield return Drive(6f, 3f);
            Report("hooked up on the 15 degree hill, loaded", _use.Trailer.Locked && _screens.truck.transform.position.y > 1f, $"height {_screens.truck.transform.position.y:0.0} m, {_use.Away * 1000f:0} mm apart: {_said}");
            yield return Same("on the hill");
            Report("with its load", _use.Trailer.Load == _use.Trailer.spec.MostLoad, $"{_use.Trailer.Load:0} kg");

            // Put back on its wheels, the truck comes off the trailer by itself.
            _said = "";
            _screens.input.Recover();
            yield return Drive(4f, 2f);
            Report("the truck put back on its wheels comes off it, and the player is told", !_use.Trailer.Coupled && _said == Texts.TrailerLost, _said);

            // Alone.
            _use.Trailer.SetLoad(0f);
            _use.Trailer.PutDown(new Vector3(-50f, 0f, 100f), 30f);
            Stand(-40f, 70f);
            yield return Drive(4f, 2f);
            Vector3 place = _use.Trailer.transform.position;
            Quaternion turn = _use.Trailer.transform.rotation;
            yield return Restarted();
            r = _use.Trailer.transform;
            yield return Drive(3f);
            Report("left somewhere, it is still there at the next start", !_use.Trailer.Coupled && Vector3.Distance(place, r.position) < 0.02f && Quaternion.Angle(turn, r.rotation) < 0.5f, $"{Vector3.Distance(place, r.position) * 1000f:0} mm away");

            // On its side, its ring 3.65 m behind the hook: too far to be brought there (TrailerController.Brings).
            _use.Trailer.Stand(new Vector3(-50f, 1.6f, 100f), Quaternion.Euler(0f, 0f, 90f));
            Stand(-50f, 112f);
            yield return Drive(4f, 2f);
            bool lay = r.up.y < 0.7f;
            yield return Tap(Texts.HookUp); // its name stays, what it says changes
            yield return Drive(4f, 2f);
            Report("lying on its side it can be put upright", lay && r.up.y > 0.99f && !_use.Trailer.Coupled && _said.Contains("Back up"), $"lay {lay}, upright {r.up.y:0.000}: {_said}");

            // Nothing overlaps with a third button in the row.
            _use.Trailer.PutDown(new Vector3(0f, 0f, 44f), 0f);
            Stand(0f, 55f);
            yield return Drive(2f, 2f);
            Report("the button is there for the next check", Button(Texts.HookUp) != null, $"{_use.Away:0.0} m");
            yield return Layout();

            // What was saved of it makes no sense, or there is nothing, as in a file from before there was a trailer. The rest of the progress counts.
            foreach (bool older in new[] { false, true })
            {
                _screens.save.SaveNow();
                _screens.save.enabled = false;
                var file = new Saving.SaveFile(Saves, "progress");
                var data = JsonUtility.FromJson<Saving.SaveData>(file.Read(_ => Saving.SaveState.Good).Text);
                data.Player.Money = 77;
                if (older) data.Trailer = new Saving.TrailerSave();
                else data.Trailer.TurnW = data.Trailer.TurnX = data.Trailer.TurnY = data.Trailer.TurnZ = 0f;
                string text = JsonUtility.ToJson(data);
                file.Write(older ? text.Substring(0, text.IndexOf(",\"Trailer\"", System.StringComparison.Ordinal)) + "}" : text);
                yield return Again(Texts.Continue);
                yield return Drive(2f, 2f);
                Report($"{(older ? "progress from before there was a trailer" : "a trailer that makes no sense")}: it stands beside the start, the money is there", Vector3.Distance(_use.Trailer.transform.position, home) < 0.1f && !_use.Trailer.Coupled
                    && _screens.run.Delivery.Money == 77, $"at {_use.Trailer.transform.position:0.0}, {_screens.run.Delivery.Money}");
                _use.Trailer.PutDown(new Vector3(0f, 0f, 44f), 0f);
            }

            yield return JobWithTrailer();
            yield return Signs();
            _use.Trailer.PutDown(home, 0f);

            // Off again: gone, and the truck does not notice.
            Options.Set(Option.Trailer, 0);
            yield return null;
            yield return null;
            Report("switched off again it is gone", _use.Trailer == null && Object.FindFirstObjectByType<TrailerController>() == null && Button(Texts.HookUp) == null, "");
        }

        /// <summary>Only the job, for a quick look.</summary>
        private IEnumerator TrailerJob()
        {
            SavedProgress.On = true;
            yield return Again(Texts.NewGame);
            Options.Set(Option.Trailer, 1);
            yield return Drive(2f);
            yield return JobWithTrailer();
            Options.Set(Option.Trailer, 0);
        }

        private bool Reads(string text) => Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == text);

        private IEnumerator Choose(int choice)
        {
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialLoad);
            yield return Tap(Texts.Trailer + " " + Texts.TrailerChoices[choice]);
        }

        private IEnumerator Leave()
        {
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            yield return Drive(1f);
        }

        /// <summary>What a player reads and can do on a delivery with the trailer. How it drives there is in "save-towed".</summary>
        private IEnumerator JobWithTrailer()
        {
            DeliveryRun run = Work;
            Job job = All.First(j => j.From.Route < 0 && j.Cargo.Mass < _use.Trailer.spec.MostLoad);
            string at = string.Format(Texts.AtTrailer, job.From.Name);
            IEnumerator Stop(float ahead) // both on flat ground in one line, the truck this far past the place
            {
                if (_use.Trailer.Coupled) _use.Trailer.Uncouple();
                _use.Trailer.PutDown(new Vector3(0f, 0f, 44f), 0f); // out of the way
                _screens.truck.MoveTo(new Vector3(job.From.X + ahead, 0f, job.From.Z + 4f), 90f); // clear of the hut and the logs
                run.Moved();
                if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
                yield return Drive(3f, 2f); // on its springs
                _use.Trailer.StandBehind(_screens.truck, TrailerBuilder.Hitch, 0.05f);
                yield return Drive(3f, 2f);
                _use.Press();
                yield return Drive(4f, 2f);
            }

            run.GiveUp(); // of the check before
            run.Take(job);
            yield return Stop(5f);
            Report("chosen without jobs, the truck is loaded as before", _use.Trailer.Locked && !run.ByTrailer && run.CanHandle && Reads(string.Format(Texts.At, job.From.Name)), $"{_use.Away * 1000f:0} mm apart, {_said}");
            yield return Choose(2);
            yield return Leave();
            Report("chosen for jobs, the card says that the trailer is loaded", run.ByTrailer && run.CanHandle && Reads(at), $"trailer {Vector3.Distance(_use.Trailer.transform.position, new Vector3(job.From.X, 0f, job.From.Z)):0.0} m from the place");
            yield return Snap("23-trailer-job", true);
            yield return Stop(-4f);
            Report("with only the truck there, it says that the trailer has to stand there", !run.CanHandle && Reads(Texts.TrailerHere) && Button("Load") == null, "");
            yield return Stop(5f);

            // Given up half loaded, nothing stays on it.
            run.Handle();
            yield return Drive(2f);
            float half = _use.Trailer.Load;
            Report("half loaded, it lies on the trailer", half > 0f && run.OnTrailer, $"{half:0} kg");
            run.GiveUp();
            yield return Drive(0.5f);
            Report("given up while loading, it is empty again", half > 0f && _use.Trailer.Load == 0f && !run.OnTrailer, $"{half:0} kg before, {_use.Trailer.Load:0} after");

            run.Take(job);
            run.Handle();
            yield return Drive(5f);
            bool carries = run.Delivery.Stage == Stage.Carrying && run.OnTrailer && Mathf.Abs(_use.Trailer.Load - job.Cargo.Mass) < 1f && _screens.truck.load == 0f;
            yield return Choose(0);
            bool stays = Options.Get(Option.Trailer) == 2 && _use.Trailer != null && Reads(Texts.TrailerFull);
            yield return Snap("24-trailer-refused", false);
            yield return Leave();
            Report("with the cargo on it, it cannot be switched off, and the game says why", carries && stays && run.OnTrailer, $"loaded {carries}, refused {stays}");
            _use.Press();
            yield return Drive(1f);
            Report("left behind with the cargo, the card says so", !_use.Trailer.Locked && run.LeftBehind && Reads(Texts.HookFirst), _said);
            run.GiveUp();
            yield return Drive(0.5f);
            yield return Choose(1);
            yield return Leave();
            Report("then it is empty and can be chosen without jobs again", _use.Trailer.Load == 0f && !run.ByTrailer && Options.Get(Option.Trailer) == 1 && !Reads(Texts.TrailerFull), "");
        }

        /// <summary>The scene anew, from its menu into the truck.</summary>
        private IEnumerator Again(string button)
        {
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(button);
            _use = Find<TrailerUse>();
            if (_use != null) _use.Tell += text => _said = text;
        }

        private IEnumerator Restarted()
        {
            _screens.save.SaveNow();
            yield return Again(Texts.Continue);
        }

        /// <summary>Truck with its hook this far in front of the ring.</summary>
        private IEnumerator Before(float room)
        {
            TrailerController trailer = _use.Trailer;
            Vector3 hook = trailer.Eye + trailer.transform.forward * room, at = hook - trailer.transform.rotation * TrailerBuilder.Hitch;
            Stand(at.x, at.z);
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(3f, 2f);
        }

        private IEnumerator Same(string where)
        {
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(6f, 3f);
            Vector3 truck = _screens.truck.transform.position, trailer = _use.Trailer.transform.position;
            Quaternion turned = _use.Trailer.transform.rotation;
            yield return Restarted();
            bool hooked = _use.Trailer != null && _use.Trailer.Locked;
            var body = _screens.truck.GetComponent<Rigidbody>();
            float fastest = 0f;
            for (float until = Time.time + 4f; Time.time < until;)
            {
                yield return new WaitForFixedUpdate();
                fastest = Mathf.Max(fastest, body.linearVelocity.magnitude, _use.Trailer.Body.linearVelocity.magnitude);
            }
            float a = Vector3.Distance(truck, _screens.truck.transform.position), b = Vector3.Distance(trailer, _use.Trailer.transform.position);
            Report($"after a restart {where} it hangs on the hook as before", hooked && _use.Trailer.Locked && a < 0.05f && b < 0.05f && Quaternion.Angle(turned, _use.Trailer.transform.rotation) < 0.5f && fastest < 0.1f,
                $"truck {a * 1000f:0} mm away, trailer {b * 1000f:0} mm, at most {fastest * 100f:0.0} cm/s");
        }
    }
}
#endif
