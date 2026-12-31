using System.Collections.Generic;
using UnityEngine;

namespace Offroad
{
    /// <summary>Steering, pedals and winch as the thumbs hold them, for <see cref="TruckInput"/>. Says only what is wanted; it knows no truck.</summary>
    public class DrivingControls : IDriverControls
    {
        private readonly ScreenArea _screen;
        private readonly List<HoldArea> _holds = new List<HoldArea>();
        private readonly List<RectTransform> _others = new List<RectTransform>();

        public readonly SteeringField Steering;
        public readonly Pedal Drive, Brake;
        public HoldArea PullIn, LetOut;

        public DrivingControls(ScreenArea screen, Transform steering, Transform pedals)
        {
            _screen = screen;
            Steering = new SteeringField(steering);
            Brake = new Pedal(pedals, "Brake", Look.BrakePedal, Texts.Brake);
            Drive = new Pedal(pedals, "Drive", Look.DrivePedal, Texts.Drive);
            _holds.AddRange(new[] { Steering.Left, Steering.Right, Steering.Slide, Brake.Area, Drive.Area });
        }

        public void AddCable(HoldArea pullIn, HoldArea letOut)
        {
            PullIn = pullIn;
            LetOut = letOut;
            _holds.Add(pullIn);
            _holds.Add(letOut);
        }

        /// <summary>Something else that takes fingers, so the camera leaves them alone there.</summary>
        public void Keep(RectTransform other) => _others.Add(other);

        private bool _on = true;
        public bool enabled
        {
            get => _on;
            set { _on = value; if (!value) LetGo(); }
        }

        public void Read(out float steer, out float drive)
        {
            steer = _on ? Steering.Step(Time.deltaTime) : 0f;
            drive = _on ? Drive.Pressed - Brake.Pressed : 0f;
        }

        public float Reel => !_on ? 0f : (PullIn.Held ? 1f : 0f) - (LetOut.Held ? 1f : 0f);

        public bool Owns(Vector2 screen)
        {
            for (int i = 0; i < _holds.Count; i++) if (_holds[i].isActiveAndEnabled && (_holds[i].Follows(screen) || On(_holds[i].Rect, screen))) return true;
            if (Steering.Grip.isActiveAndEnabled && (Steering.Grip.Follows(screen) || On(Steering.Grip.Rect, screen))) return true;
            for (int i = 0; i < _others.Count; i++) if (_others[i].gameObject.activeInHierarchy && On(_others[i], screen)) return true;
            return false;
        }

        private bool On(RectTransform place, Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(place, screen, _screen.Through);

        public void LetGo()
        {
            foreach (HoldArea area in _holds) area.LetGo();
            Steering.LetGo();
        }
    }
}
