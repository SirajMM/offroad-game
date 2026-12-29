#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The solid axles, <see cref="TruckController.SolidAxles"/>, in the real game: one wheel on a block beside the wheels that move alone, and then everything
    /// <see cref="TyreCheck"/> asks of the tyres. How they drive is tested by all other parts with "axles-" before their name.
    /// </summary>
    internal static class AxleCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            check.Report("the axles of the game are as they were: switched off", !truck.SolidAxles, "");
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            truck.GivingTyres = true;
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            const float high = 0.25f;
            var loads = new float[2, 6];
            var lean = new float[2];
            var wheels = new float[2];
            Vector3 place = new Vector3(-45f, 0.1f, -20f);
            for (int way = 0; way < 2; way++)
            {
                truck.SolidAxles = way == 1;
                block.SetActive(false);
                truck.MoveTo(place, 0f);
                yield return Wait(truck, 2f);
                // Under the left front wheel, put there while the truck is lifted off.
                Transform wheel = truck.axles[0].leftVisual;
                Vector3 under = wheel.position;
                block.transform.SetPositionAndRotation(new Vector3(under.x, 0.5f * high, under.z), Quaternion.identity);
                block.transform.localScale = new Vector3(0.9f, high, 1.2f);
                block.SetActive(true);
                truck.MoveTo(place, 0f);
                yield return Wait(truck, 8f);
                for (int i = 0; i < 6; i++) loads[way, i] = truck.WheelState(i).Load / 1000f;
                lean[way] = Mathf.Asin(-truck.transform.right.y) * Mathf.Rad2Deg;
                Vector3 across = truck.axles[0].rightVisual.position - truck.axles[0].leftVisual.position;
                // How far the wheel itself leans away from the line between both hubs.
                wheels[way] = Vector3.Angle(truck.axles[0].leftVisual.right, across);
            }
            block.SetActive(false);
            Object.Destroy(block);
            float apart = 0f;
            string line = "";
            for (int i = 0; i < 6; i++)
            {
                apart = Mathf.Max(apart, Mathf.Abs(loads[1, i] - loads[0, i]));
                line += $" {loads[0, i]:0.0}/{loads[1, i]:0.0}";
            }
            check.Report("one wheel on a block of 25 cm: the wheels stand square to their axle", wheels[1] < 0.3f && wheels[0] > 3f, $"off by {wheels[1]:0.0} degrees, {wheels[0]:0.0} when they move alone");
            check.Report("the axles carry about as the wheels did, because springs and bar are as stiff", apart < 6f && Mathf.Abs(lean[1] - lean[0]) < 1f, $"kN, alone/on axles:{line}; the body leans {lean[0]:0.0}/{lean[1]:0.0} degrees");
            truck.SolidAxles = truck.GivingTyres = false;
            yield return TyreCheck.Run(check, true);
            truck.SolidAxles = false;
        }

        private static IEnumerator Wait(TruckController truck, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
                yield return step;
            }
        }
    }
}
#endif
