using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// What the fingers do to the truck. <see cref="TruckInput"/> asks for it and does not know who draws the controls: those of the
    /// prototype or the new ones. That is why this is an interface.
    /// </summary>
    public interface IDriverControls
    {
        /// <summary>Off: nothing is drawn or pressed.</summary>
        bool enabled { get; set; }
        /// <summary>Asked for once in every frame.</summary>
        /// <param name="steer">-1 left to 1 right.</param>
        /// <param name="drive">-1 back to 1 forward, more when several fingers press.</param>
        void Read(out float steer, out float drive);
        /// <summary>1 pulls the cable in, -1 lets it out.</summary>
        float Reel { get; }
        /// <summary>There is a control at this place of the screen, so the camera leaves the finger alone.</summary>
        bool Owns(Vector2 screen);
    }
}
