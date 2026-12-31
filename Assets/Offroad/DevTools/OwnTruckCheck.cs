#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// With a second truck in the world, all that the player sees, hears and feels belongs to their own: camera, looks, sound, vibration, pages. Whoever holds a part of the other one is named.
    /// And the scripted drive is the same to the bit with the other one there.
    /// </summary>
    internal static class OwnTruckCheck
    {
        private static readonly Option[] Looks = { Option.NewTruck, Option.NewForest, Option.Ruts, Option.Rain, Option.DayTime, Option.ClearView, Option.KeepMud, Option.Vibration };
        /// <summary>Without these holding the own truck the search would have looked at nothing.</summary>
        private static readonly string[] Must = { "TruckCamera", "TruckSoundSource", "AirSoundSource", "PhoneTouch", "Screens", "RouteMap", "TruckInput", "GameSave", "DriveTrials", "TyreTrial", "TruckRig", "GroundLook", "Daylight" };

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);

            // Both are there, and the new look is asked for as at the start of a scene.
            Options.Set(Option.Rescue, 1);
            yield return Again();
            TruckController own = PlayersTruck.Find(), other = Object.FindFirstObjectByType<StuckTruck>().Truck;
            check.Report("whoever takes the first truck that Unity finds gets the other one, or the next line would prove nothing", Object.FindFirstObjectByType<TruckController>() == other, "");
            Trial.TruckPrototype.On = true;
            typeof(Trial.TruckPrototype).GetMethod("Loaded", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { SceneManager.GetActiveScene(), LoadSceneMode.Single });
            Trial.TruckPrototype.On = false;
            check.Report("the new look that is there from the start is on the own truck", Wears(own) && !Wears(other), "");

            foreach (Option look in Looks) Options.Set(look, Options.Choices(look) - 1);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            yield return Again();
            Belongs(check, "with everything on from the start");
            foreach (Option look in Looks) Options.Set(look, 0);
            yield return new WaitForSeconds(1f);
            foreach (Option look in Looks) Options.Set(look, Options.Choices(look) - 1);
            yield return new WaitForSeconds(1f);
            Belongs(check, "switched on beside it");

            // The other one rolls: nothing of that comes from the own truck.
            var stuck = Object.FindFirstObjectByType<StuckTruck>();
            own = PlayersTruck.Find();
            var effects = own.GetComponent<WheelEffects>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            own.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(2f);
            int thrown = effects.Clods + effects.Puffs;
            Vector3 was = stuck.Truck.transform.position;
            stuck.Truck.GetComponent<Rigidbody>().linearVelocity = stuck.Truck.transform.forward * -6f;
            yield return new WaitForSeconds(1.5f);
            float rolled = Vector3.Distance(was, stuck.Truck.transform.position);
            check.Report("when the other one rolls, the own truck throws nothing up", rolled > 0.5f && effects.Clods + effects.Puffs == thrown, $"it rolled {rolled:0.0} m");

            foreach (Option look in Looks) Options.Set(look, 0);
            Options.Set(Option.Rescue, 0);
            TyreTrial.Wanted = RouteRuts.Wanted = false;
            yield return VehicleCheck.Run(check, folder);
            string alone = File.ReadAllText(Path.Combine(folder, "vehicle-trace.txt"));
            Options.Set(Option.Rescue, 1);
            yield return VehicleCheck.Run(check, folder);
            stuck = Object.FindFirstObjectByType<StuckTruck>();
            check.Report("the scripted drive is the same to the bit with the stuck truck there", stuck.There && alone.Length > 1000 && File.ReadAllText(Path.Combine(folder, "vehicle-trace.txt")) == alone, "");
            Options.Set(Option.Rescue, 0);
            Time.timeScale = 1f;
        }

        private static IEnumerator Again()
        {
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            while (!WarmUp.Done) yield return null;
            yield return new WaitForSeconds(1f);
        }

        private static bool Wears(TruckController truck) => truck.GetComponentInChildren<Trial.TruckRig>() != null;

        private static void Belongs(DriveCheck check, string when)
        {
            TruckController own = PlayersTruck.Find(), other = Object.FindFirstObjectByType<StuckTruck>().Truck;
            var ours = new HashSet<string>();
            var theirs = new SortedSet<string>();
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (part.GetType().Namespace?.StartsWith("Offroad") != true || part is StuckTruck || part.transform.IsChildOf(other.transform)) continue;
                string name = part.GetType().Name;
                Look(part, name, new HashSet<object>(), (held, at) =>
                {
                    if (held.IsChildOf(other.transform)) theirs.Add(at);
                    else if (held.IsChildOf(own.transform)) ours.Add(name);
                });
            }
            string[] missing = Must.Where(m => !ours.Contains(m)).ToArray();
            check.Report($"nothing the player sees, hears or feels holds a part of the stuck truck, {when}", theirs.Count == 0 && missing.Length == 0,
                $"{ours.Count} kinds of parts hold the own truck{(missing.Length > 0 ? ", not " + string.Join(", ", missing) : "")}{(theirs.Count > 0 ? "; the other one: " + string.Join(", ", theirs) : "")}");
            bool quiet = other.GetComponentsInChildren<AudioSource>(true).Length == 0, old = other.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled) > 10;
            check.Report($"the own truck has the new look, the stuck one keeps today's and is silent, {when}", Wears(own) && !Wears(other) && old && quiet, "");
        }

        /// <summary>Everything a part holds, also through the classes of the game that are no parts themselves.</summary>
        private static void Look(object holder, string at, HashSet<object> seen, Action<Transform, string> found)
        {
            for (Type type = holder.GetType(); type != null && type != typeof(MonoBehaviour) && type != typeof(object); type = type.BaseType)
                foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!field.FieldType.IsPrimitive) Take(field.GetValue(holder), $"{at}.{field.Name}", seen, found);
        }

        private static void Take(object value, string at, HashSet<object> seen, Action<Transform, string> found)
        {
            if (value is null || value is string || value is Delegate) return;
            if (value is Object thing)
            {
                if (thing == null) return;
                if (thing is Component part) found(part.transform, at);
                else if (thing is GameObject o) found(o.transform, at);
                return;
            }
            Type type = value.GetType();
            if (value is ICollection many)
            {
                Type of = type.IsArray ? type.GetElementType() : null;
                if (of != null && (of.IsPrimitive || of.Namespace == "UnityEngine" && of.IsValueType)) return;
                if (seen.Add(value)) foreach (object one in many) Take(one, at, seen, found);
                return;
            }
            if (type.Namespace?.StartsWith("Offroad") != true || type.IsEnum || type.Namespace == "Offroad.Core") return; // Core knows no parts of Unity
            if (type.IsValueType || seen.Add(value)) Look(value, at, seen, found);
        }
    }
}
#endif
