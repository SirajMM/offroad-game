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
            Vector3 place = new Vector3(-45f, 0.1f, -20f);
            // A little: springs and bar are as stiff as before, so it has to stand as before. A lot: a wheel hangs, and what each way does then is only told.
            foreach (float high in new[] { 0.04f, 0.25f })
            {
                var loads = new float[2, 6];
                var lean = new float[2];
                var wheels = new float[2];
                for (int way = 0; way < 2; way++)
                {
                    truck.SolidAxles = way == 1;
                    block.SetActive(false);
                    truck.MoveTo(place, 0f);
                    yield return Wait(truck, 2f);
                    // From the simulation: the wheel that is drawn comes after it, and how far depends on how fast pictures are made.
                    AxleSetup front = truck.axles[0];
                    var hub = new Vector3(front.trackWidth * -0.5f, front.mountHeight - truck.suspension.Travel * (1f - truck.WheelState(0).Compression), front.z);
                    Vector3 under = truck.transform.TransformPoint(hub) + Vector3.down * truck.tyre.Radius;
                    block.transform.localScale = new Vector3(0.9f, 1f, 1.2f);
                    block.transform.SetPositionAndRotation(under + Vector3.up * (high - 0.5f), Quaternion.identity);
                    block.SetActive(true);
                    truck.MoveTo(place, 0f);
                    yield return Wait(truck, 6f);
                    for (int i = 0; i < 6; i++) loads[way, i] = truck.WheelState(i).Load / 1000f;
                    lean[way] = Mathf.Asin(-truck.transform.right.y) * Mathf.Rad2Deg;
                    // How far the wheel leans away from the line between both hubs.
                    wheels[way] = Vector3.Angle(truck.axles[0].leftVisual.right, truck.axles[0].rightVisual.position - truck.axles[0].leftVisual.position);
                }
                float apart = 0f;
                string line = "";
                for (int i = 0; i < 6; i++)
                {
                    apart = Mathf.Max(apart, Mathf.Abs(loads[1, i] - loads[0, i]));
                    line += $" {loads[0, i]:0.0}/{loads[1, i]:0.0}";
                }
                line = $"kN, alone/on axles:{line}; the body leans {lean[0]:0.0}/{lean[1]:0.0} degrees";
                string name = $"one wheel on a block of {high * 100f:0} cm";
                check.Report($"{name}: the wheels stand square to their axle", wheels[1] < 0.1f && (high < 0.1f || wheels[0] > 1f), $"off by {wheels[1]:0.00} degrees, {wheels[0]:0.00} when they move alone");
                if (high < 0.1f) check.Report($"{name}: the axles carry as the wheels did", apart < 2f && Mathf.Abs(lean[1] - lean[0]) < 0.5f, line);
                else Debug.Log($"DRIVECHECK beams {name}: {line}");
            }
            block.SetActive(false);
            Object.Destroy(block);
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
