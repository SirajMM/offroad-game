#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What the ear in the game is told about wind and trees, and that it reaches the sound card: in the open, between trees, high up and behind a page.</summary>
    internal static class AirCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            while (!WarmUp.Done) yield return null; // on a phone it gives the camera back to the truck at its end
            var air = Object.FindFirstObjectByType<AirSoundSource>();
            check.Report("there is air around the ear", air != null, "");
            int trucks = Object.FindObjectsByType<TruckSoundSource>(FindObjectsSortMode.None).Length, airs = Object.FindObjectsByType<AirSoundSource>(FindObjectsSortMode.None).Length;
            check.Report("truck and air are heard once each", trucks == 1 && airs == 1, $"{trucks} and {airs}");
            if (air == null) yield break;
            var follow = Camera.main.GetComponent<TruckCamera>();
            if (follow != null) follow.enabled = false; // the ear is put from place to place
            Land land = Object.FindFirstObjectByType<RouteMap>().land;

            WinchAnchor[] trees = WinchAnchor.All.Where(a => a.radius > 0f).ToArray();
            Vector3 thick = trees.OrderByDescending(t => trees.Count(o => (o.transform.position - t.transform.position).sqrMagnitude < 25f * 25f)).First().transform.position;
            Vector3 open = thick, high = thick;
            float most = 0f;
            for (float x = -200f; x <= 200f; x += 10f)
                for (float z = -200f; z <= 200f; z += 10f)
                {
                    var at = new Vector3(x, land.Height(x, z), z);
                    if (at.y > high.y) high = at;
                    if (at.y > 15f || at.y < -5f) continue;
                    float free = trees.Min(t => (t.transform.position - at).magnitude);
                    if (free > most) (most, open) = (free, at);
                }

            AirSound[] heard = new AirSound[3];
            float[] loud = new float[3];
            Vector3[] places = { open, thick, high };
            for (int i = 0; i < 3; i++)
            {
                Camera.main.transform.position = places[i] + 3f * Vector3.up;
                yield return new WaitForSeconds(2.5f);
                heard[i] = air.Now;
                yield return Listen(l => loud[i] = l);
            }
            check.Report("trees are told from the open", heard[0].Trees < 0.1f && heard[1].Trees > 0.6f, $"{heard[0].Trees:0.00} with the next tree {most:0} m away, {heard[1].Trees:0.00} in the thickest wood");
            check.Report("the wind is stronger high up", heard[2].Wind > heard[0].Wind + 1f, $"{heard[0].Wind:0.0} m/s at {open.y:0} m, {heard[2].Wind:0.0} m/s at {high.y:0} m");
            check.Report("putting the ear elsewhere is no storm", heard.All(h => h.Wind < 9f), "");

            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(1f);
            float still = 0f;
            yield return Listen(l => still = l);
            Time.timeScale = 1f;
            check.Report("silent behind a page", still < 1e-5f, $"{still:0.000000}; before {string.Join(", ", loud.Select(l => l.ToString("0.0000")))}");
            if (follow != null) follow.enabled = true;
        }

        /// <summary>What goes to the sound card, over half a second. The truck stands with its engine at idle meanwhile.</summary>
        private static IEnumerator Listen(System.Action<float> loud)
        {
            var part = new float[1024];
            double sum = 0;
            for (int i = 0; i < 20; i++)
            {
                AudioListener.GetOutputData(part, 0);
                foreach (float v in part) sum += v * v;
                yield return new WaitForSecondsRealtime(0.025f);
            }
            loud((float)System.Math.Sqrt(sum / (20 * part.Length)));
        }
    }
}
#endif
