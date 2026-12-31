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
        /// <summary>The ground of the large map, on trial; null where all of the land is there.</summary>
        [System.NonSerialized] public WorldStream stream;

        public readonly RouteProgress Progress = new RouteProgress();

        /// <summary>Puts the truck at the start of a route, facing along it.</summary>
        /// <returns>False with cargo on board, which has to be driven, and when there is no such route.</returns>
        public bool GoTo(int route)
        {
            if (route < 0 || route >= land.Routes.Length || (run != null && run.Delivery.HasCargo)) return false;
            Progress.Choose(route);
            if (winch != null) winch.Unhook();
            land.Routes[route].Sample(6f, out float x, out _, out float z, out float dx, out float dz);
            if (run != null) run.Moved();
            Ground(new Vector3(x, 0f, z));
            truck.MoveTo(new Vector3(x, land.Height(x, z), z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            return true;
        }

        /// <summary>Whoever puts the truck somewhere calls it first: then the ground is there. Costs nothing where all of the land is there.</summary>
        public void Ground(Vector3 at)
        {
            if (stream != null) stream.Ready(at);
        }

        private void Update()
        {
            Vector3 p = truck.transform.position;
            Progress.Step(land.At(p.x, p.z), land.Routes);
        }
    }
}
