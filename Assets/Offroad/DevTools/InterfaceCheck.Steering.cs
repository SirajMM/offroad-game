#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "interface-steer": the three ways to steer. The wheel turned by made-up fingers, alone and with others, let go in every way there is; the stored choice of before; buttons and slider as they were;
    /// every shape of the display with the wheel; pictures of all three. What a finger makes of an angle is tested without Unity, in SteeringWheelTests.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private WheelGrip Grip => Controls.Steering.Grip;

        /// <summary>A place on the wheel, by the clock: degrees from the top to the right, radii from the hub.</summary>
        private Vector2 OnWheel(float degrees, float radius = 0.85f)
            => At(Grip.Rect, 0.5f + 0.5f * radius * Mathf.Sin(degrees * Mathf.Deg2Rad), 0.5f + 0.5f * radius * Mathf.Cos(degrees * Mathf.Deg2Rad));

        private IEnumerator Round(MadeUpFinger finger, float from, float to, int pictures = 12)
        {
            for (int i = 1; i <= pictures; i++) { finger.Move(OnWheel(Mathf.LerpUnclamped(from, to, i / (float)pictures))); yield return null; }
            yield return null;
        }

        private IEnumerator ThreeWaysToSteer()
        {
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(Texts.NewGame);
            Stand(0f, 55f);
            yield return Drive(1.5f, 4f);
            Stored();
            yield return ChosenInSettings();
            yield return ButtonsAsBefore();
            yield return SliderToo();
            yield return TurnedByFingers(false);
            yield return LetGoInEveryWay();
            Options.Set(Option.LeftHanded, 1);
            yield return null;
            yield return null;
            Report("steering wheel: for the left hand it is on the other side", At(Grip.Rect).x > _screen.Width * 0.6f && At(Controls.Drive.Area.Rect).x < _screen.Width * 0.4f, $"{At(Grip.Rect).x:0} of {_screen.Width}");
            yield return TurnedByFingers(true);
            Options.Set(Option.LeftHanded, 0);
            NoGarbage();
            yield return WheelInEveryShape();
            yield return PicturesOfAll();
            Options.Set(Option.SteerBySlider, 0);
        }

        /// <summary>What an earlier version of the game wrote down is read as it was meant.</summary>
        private void Stored()
        {
            string keys = Options.Keys;
            Options.Keys = "InterfaceTest3.";
            Options.Forget();
            bool none = (SteerBy)Options.Get(Option.SteerBySlider) == SteerBy.Buttons;
            var read = new SteerBy[6];
            int[] written = { 0, 1, 2, 3, -1, 99 };
            for (int i = 0; i < written.Length; i++)
            {
                PlayerPrefs.SetInt("InterfaceTest3.SteerBySlider", written[i]);
                Options.Keys = "InterfaceTest3."; // reads anew
                read[i] = (SteerBy)Options.Get(Option.SteerBySlider);
            }
            PlayerPrefs.SetString("InterfaceTest3.SteerBySlider", "wheel");
            Options.Keys = "InterfaceTest3.";
            bool words = (SteerBy)Options.Get(Option.SteerBySlider) == SteerBy.Buttons;
            Options.Forget();
            Options.Keys = keys;
            Report("steering: the stored choice of before counts, what cannot be gives buttons", none && words && read.SequenceEqual(new[] { SteerBy.Buttons, SteerBy.Slider, SteerBy.Wheel, SteerBy.Buttons, SteerBy.Buttons, SteerBy.Buttons }), string.Join(", ", read));
        }

        private IEnumerator ChosenInSettings()
        {
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Controls);
            bool all = true;
            foreach (int i in new[] { 2, 1, 0, 2 })
            {
                yield return Tap(Texts.Steering + " " + Texts.SteeringChoices[i]);
                all &= Options.Get(Option.SteerBySlider) == i && PlayerPrefs.GetInt(Options.Keys + "SteerBySlider", -1) == i;
            }
            yield return Snap("50-steering-settings", false);
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            SteeringField field = Controls.Steering;
            Report("steering: one line in the settings with three choices, kept at once", all && Texts.SteeringChoices.Length == 3 && field.Grip.isActiveAndEnabled && !field.Left.isActiveAndEnabled && !field.Right.isActiveAndEnabled && !field.Slide.isActiveAndEnabled, "");
        }

        /// <summary>By hand of a clock of its own, against the rule of before: full steering in a third of a second, and back in the same.</summary>
        private IEnumerator ButtonsAsBefore()
        {
            Options.Set(Option.SteerBySlider, 0);
            yield return Wait(0.6f);
            SteeringField field = Controls.Steering;
            float expected = field.Step(0f), worst = 0f;
            var finger = new MadeUpFinger(1);
            for (int i = 0; i < 60; i++)
            {
                if (i == 0) finger.Down(At(field.Right.Rect));
                if (i == 25) { finger.Up(); finger.Down(At(field.Left.Rect)); }
                if (i == 45) finger.Up();
                float wanted = i < 25 ? 1f : i < 45 ? -1f : 0f;
                expected = Mathf.MoveTowards(expected, wanted, 3f * 0.021f);
                worst = Mathf.Max(worst, Mathf.Abs(field.Step(0.021f) - expected));
            }
            Report("steering: the buttons give the values of before, to the bit", worst == 0f && expected == 0f, $"{worst}");
            field.LetGo();
        }

        private IEnumerator SliderToo()
        {
            Options.Set(Option.SteerBySlider, 1);
            yield return Wait(0.3f);
            SteeringField field = Controls.Steering;
            float Settled(MadeUpFinger f, float x, float y = 0.5f)
            {
                f.Move(At(field.Slide.Rect, x, y));
                for (int i = 0; i < 20; i++) field.Step(0.02f);
                return field.Step(0f);
            }
            var finger = new MadeUpFinger(1).Down(At(field.Slide.Rect));
            float middle = Settled(finger, 0.5f), right = Settled(finger, 0.98f), left = Settled(finger, 0.02f), a = Settled(finger, 0.6f), b = Settled(finger, 0.4f), above = Settled(finger, 0.6f, 4f);
            finger.Up();
            for (int i = 0; i < 20; i++) field.Step(0.02f);
            float after = field.Step(0f);
            Report("steering: the slider follows the thumb, evenly to both sides and to both ends, and springs back", Mathf.Abs(middle) < 0.01f && right == 1f && left == -1f && a > 0.1f && a < 0.6f && Mathf.Abs(a + b) < 0.01f && after == 0f,
                $"{left:0.00}, {b:0.00}, {middle:0.00}, {a:0.00}, {right:0.00}, let go {after:0.00}");
            Report("steering: the slider is held until the thumb is lifted, also beside it", Mathf.Abs(above - a) < 0.01f, $"{above:0.00}, on it {a:0.00}");
        }

        private IEnumerator TurnedByFingers(bool leftHanded)
        {
            string hand = leftHanded ? ", left-handed" : "";
            TruckController truck = _screens.truck;
            TruckInput input = _screens.input;
            Options.Set(Option.SteerBySlider, 2);
            yield return Wait(0.2f);
            Canvas.ForceUpdateCanvases();
            var finger = new MadeUpFinger(1).Down(OnWheel(140f));
            yield return null;
            yield return null;
            float taken = truck.SteerInput;
            // Across the lowest place, where the angle goes from 180 to -180, in steps as a quick thumb makes them.
            yield return Round(finger, 140f, 220f, 4);
            float crossed = truck.SteerInput, drawn = Mathf.DeltaAngle(0f, -Controls.Steering.Turning.localEulerAngles.z);
            Report("steering wheel: taken anywhere without a jump, turned over its lowest place, and it is drawn so" + hand, taken == 0f && Mathf.Abs(crossed - 80f / SteeringWheel.Lock) < 0.01f && Mathf.Abs(drawn - 80f) < 1f, $"{taken:0.000}, then {crossed:0.000}, drawn {drawn:0.0} degrees");
            yield return Round(finger, 220f, 600f);
            float right = truck.SteerInput;
            yield return Round(finger, 600f, 0f, 20);
            Report("steering wheel: it ends at both sides" + hand, right == 1f && truck.SteerInput == -1f, $"{right:0.000}, {truck.SteerInput:0.000}");

            // With gas, brake and the camera at the same time; a second finger on the wheel changes nothing.
            yield return Round(finger, 0f, SteeringWheel.Lock * 0.5f);
            float half = truck.SteerInput;
            var gas = new MadeUpFinger(2).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.6f));
            Vector2 free = At(Display.Dash.Plate) + new Vector2(0f, _height * 0.45f);
            var look = new MadeUpFinger(4).Down(free);
            var second = new MadeUpFinger(3).Down(OnWheel(-60f));
            yield return null;
            second.Move(OnWheel(60f));
            yield return null;
            yield return null;
            bool both = truck.SteerInput == half && input.Wanted > 0.4f && !input.OwnsScreenPoint(free) && input.OwnsScreenPoint(OnWheel(60f)) && input.OwnsScreenPoint(OnWheel(0f, 0f));
            Report("steering wheel: gas and camera at the same time, and a second finger on it changes nothing" + hand, both && Mathf.Abs(half + 0.5f) < 0.01f, $"steer {half:0.000} and {truck.SteerInput:0.000}, drive {input.Wanted:0.00}");
            gas.Up();
            var brake = new MadeUpFinger(2).Down(At(Controls.Brake.Area.Rect, 0.5f, 0.9f));
            yield return null;
            yield return null;
            bool brakes = input.Wanted < -0.8f && truck.SteerInput == half;
            brake.Up();
            // Far off it, still held, and not taken for a finger that turns the camera.
            Vector2 off = OnWheel(SteeringWheel.Lock * 0.5f + 20f, 3.2f);
            finger.Move(OnWheel(SteeringWheel.Lock * 0.5f, 3.2f));
            yield return null;
            finger.Move(off);
            yield return null;
            yield return null;
            float beside = truck.SteerInput;
            Report("steering wheel: the brake too, and a thumb that slides off still holds it" + hand, brakes && Mathf.Abs(beside - half - 20f / SteeringWheel.Lock) < 0.01f && input.OwnsScreenPoint(off), $"{beside:0.000}");

            // Let go: the other finger on it does not take over, and it is back in half a second.
            finger.Up();
            yield return null;
            yield return null;
            float soon = truck.SteerInput;
            float began = Time.time;
            while (truck.SteerInput != 0f && Time.time - began < 2f) yield return null;
            float took = Time.time - began;
            second.Up();
            look.Up();
            Report("steering wheel: let go it runs back to the middle" + hand, truck.SteerInput == 0f && soon != 0f && Mathf.Abs(soon) < Mathf.Abs(beside) && took < 0.7f, $"{beside:0.00}, {soon:0.00}, middle after {took:0.00} s");
        }

        /// <summary>Pause, map, losing the screen, another app, another way to steer: hands off, at once, and the finger counts again only after it was lifted.</summary>
        private IEnumerator LetGoInEveryWay()
        {
            TruckController truck = _screens.truck;
            GameObject screens = _screens.gameObject;
            var ways = new (string name, Action let, Action back)[]
            {
                ("pause", () => screens.SendMessage("OnApplicationPause", true), () => screens.SendMessage("OnApplicationPause", false)),
                ("focus", () => screens.SendMessage("OnApplicationFocus", false), () => screens.SendMessage("OnApplicationFocus", true)),
                ("map", () => _screens.map.Toggle(), () => _screens.map.Toggle()),
                ("slider chosen", () => Options.Set(Option.SteerBySlider, 1), () => Options.Set(Option.SteerBySlider, 2)),
                ("size changed", () => Options.Set(Option.ControlSize, 2), () => Options.Set(Option.ControlSize, 1)),
            };
            string wrong = "";
            foreach ((string name, Action let, Action back) in ways)
            {
                var finger = new MadeUpFinger(1).Down(OnWheel(0f));
                yield return Round(finger, 0f, 90f, 5);
                float turned = truck.SteerInput;
                let();
                for (int i = 0; i < 3; i++) yield return null;
                float then = truck.SteerInput;
                back();
                for (int i = 0; i < 3; i++) yield return null;
                if (_screens.Now == Shown.Pause) yield return Tap(Texts.DriveOn);
                yield return Round(finger, 90f, 30f, 3);
                float still = truck.SteerInput;
                finger.Up();
                yield return null;
                finger.Down(OnWheel(0f));
                yield return Round(finger, 0f, 45f, 3);
                float again = truck.SteerInput;
                finger.Up();
                yield return Wait(0.8f);
                if (turned < 0.6f || then != 0f || still != 0f || again < 0.3f || truck.SteerInput != 0f) wrong += $"{name}: {turned:0.00}, {then:0.00}, {still:0.00}, {again:0.00}, {truck.SteerInput:0.00}; ";
            }
            Report("steering wheel: pause, focus, map, another way to steer and another size let go of it", wrong == "", wrong);
        }

        private void NoGarbage()
        {
            SteeringField field = Controls.Steering;
            var finger = new MadeUpFinger(1).Down(OnWheel(0f));
            object kept = null;
            int made = BorderCheck.Count(() => { for (int i = 0; i < 1000; i++) { field.Grip.Wheel.Move(Mathf.Sin(i * 0.05f), Mathf.Cos(i * 0.05f)); field.Show(field.Step(0.01f)); } });
            int counted = BorderCheck.Count(() => { for (int i = 0; i < 1000; i++) kept = new object(); });
            finger.Up();
            field.LetGo();
            Report("steering wheel: no garbage while it is turned", made == 0 && counted >= 1000 && kept != null, $"{made} objects in 1000 steps, the counter sees {counted} of 1000 made on purpose");
        }

        private IEnumerator WheelInEveryShape()
        {
            _wrong.Clear();
            _looked = 0;
            DeliveryRun run = _screens.run;
            run.Resume(run.jobs.All[4], true, 0.94f, 61f, 0);
            Options.Set(Option.SteerBySlider, 2);
            float least = float.MaxValue;
            foreach ((int w, int h, int edge) in Sizes)
            {
                yield return Use(w, h, edge);
                yield return DrivingShapes($"{w}x{h}");
                Options.Set(Option.ControlSize, 0);
                yield return null;
                yield return null;
                least = Mathf.Min(least, Grip.Rect.rect.width);
                Options.Set(Option.ControlSize, 1);
                Options.Set(Option.LeftHanded, 0);
                Options.Set(Option.FrameRate, 0);
                Options.Set(Option.GearsByHand, 0);
                Options.Set(Option.TextSize, 0);
            }
            _screens.input.winch.Unhook();
            Report("steering wheel: nothing overlaps, is cut off or lies outside the safe area, and it is never small", _wrong.Count == 0 && least >= 103.9f, $"{_looked} pages on {Sizes.Length} screens, {_wrong.Count} wrong: {string.Join("; ", _wrong.Take(12))}; at least {least:0} points across");
            yield return Use(_width, _height, _edge);
        }

        private IEnumerator PicturesOfAll()
        {
            Stand(0f, 55f);
            yield return Drive(2f, 4f);
            foreach ((int w, int h, int edge) in new[] { (_width, _height, _edge), (2048, 1536, 0) })
            {
                yield return Use(w, h, edge);
                for (int by = 0; by < 3; by++)
                {
                    Options.Set(Option.SteerBySlider, by);
                    yield return Wait(0.3f);
                    SteeringField field = Controls.Steering;
                    var finger = new MadeUpFinger(1).Down(by == 0 ? At(field.Right.Rect) : by == 1 ? At(field.Slide.Rect, 0.7f) : OnWheel(-30f));
                    if (by == 2) yield return Round(finger, -30f, 40f, 5);
                    yield return Drive(0.6f);
                    _screen.Snap($"51-steer-{((SteerBy)by).ToString().ToLowerInvariant()}-{w}x{h}");
                    finger.Up();
                    GC.Collect(); // its pictures are large
                    yield return Wait(0.6f);
                }
            }
            yield return Use(_width, _height, _edge);
        }
    }
}
#endif
