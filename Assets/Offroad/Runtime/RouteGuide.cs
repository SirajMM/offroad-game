using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Follows the truck along the chosen route and puts it at the start of one.</summary>
    public class RouteGuide : MonoBehaviour
    {
        public TruckController truck;
        public Winch winch;
        public DeliveryRun run;
        public Land land;

        public readonly RouteProgress Progress = new RouteProgress();

        /// <summary>Puts the truck at the start of a route, facing along it.</summary>
        public void GoTo(int route)
        {
            Progress.Choose(route);
            if (winch != null) winch.Unhook();
            land.Routes[route].Sample(6f, out float x, out _, out float z, out float dx, out float dz);
            if (run != null) run.Moved();
            truck.MoveTo(new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            Vector3 p = truck.transform.position;
            Progress.Step(land.At(p.x, p.z), land.Routes);
        }
    }
}
