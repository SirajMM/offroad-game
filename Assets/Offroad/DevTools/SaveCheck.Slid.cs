#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Text.RegularExpressions;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>Cargo that has slid, on trial: it lies there after a restart too, and what a file does not say is lashed in its place.</summary>
    internal partial class SaveCheck
    {
        private IEnumerator Slid()
        {
            bool slides = true;
            void Set(Scene scene, LoadSceneMode mode) => Object.FindFirstObjectByType<CargoBed>().slides = slides; // before GameSave starts
            SceneManager.sceneLoaded += Set;
            Fresh();
            yield return Restart();
            yield return Load(3); // 4.6 t of stone
            _input.Restore(false, false, false, GearMode.Auto);

            yield return Put(-60f, -40f, 30f);
            _run.bed.Lay(0.05f, 0.31f, 0.4f);
            yield return Settle(3f);
            yield return SlidKept("on flat ground, half loose");

            _run.bed.Lay(0f, 0f, 1f);
            _input.Restore(false, false, true, GearMode.Auto); // set down from above with loose cargo it would roll before it is held
            yield return Put(34f, 30f, 0f, 6f);
            _run.bed.Lay(0f, 0f, 0f);
            yield return Settle(6f);
            _check.Report("on the 25 degree hill it slid by itself", _truck.Loose.Z == -_truck.Loose.Rear, $"{_truck.Loose.Z:0.000} m");
            yield return SlidKept("on the 25 degree hill, at the tailgate");

            // A file from before there was sliding cargo.
            string old = Regex.Replace(JsonUtility.ToJson(new SaveData { Job = new JobSave { SlidX = 0.1f, SlidZ = 0.2f, Lashing = 0.3f } }), ",\"(SlidX|SlidZ|Lashing)\":[^,}]*", "");
            JobSave read = JsonUtility.FromJson<SaveData>(old).Job;
            _check.Report("a file without the new values means lashed in its place", !old.Contains("Slid") && !old.Contains("Lashing") && read.SlidX == 0f && read.SlidZ == 0f && read.Lashing == 1f, "");

            // On flat ground, so that nothing slides again by itself.
            yield return Put(-60f, -40f, 30f);
            _run.bed.Lay(0f, 0.31f, 0f);
            yield return Settle(3f);
            yield return Changed("cargo put back to where it was loaded, as from an old file", d => { d.Job.SlidX = d.Job.SlidZ = 0f; d.Job.Lashing = 1f; });
            _check.Report("then it is lashed there", _truck.Loose.X == 0f && _truck.Loose.Z == 0f && _truck.Loose.Lashing == 1f, "");
            yield return Changed("cargo further away than the bed is long", d => { d.Job.SlidZ = 15f; d.Job.Lashing = 0f; });
            _check.Report("then it lies at the front board", _truck.Loose.Z == _truck.Loose.Front, $"{_truck.Loose.Z:0.000} m");

            slides = false;
            yield return Changed("sliding switched off", null);
            _check.Report("then it is one with the truck, and whole", _truck.Loose == null && Mathf.Abs(_truck.load - 4600f) < 1f && _run.Delivery.Stage == Stage.Carrying, $"{_truck.load:0} kg");
            SceneManager.sceneLoaded -= Set;
        }

        private IEnumerator SlidKept(string where)
        {
            (float x, float z, float lashing) = (_truck.Loose.X, _truck.Loose.Z, _truck.Loose.Lashing);
            Vector3 stone = _truck.transform.Find("Stone block").localPosition;
            yield return Same(where);
            LooseLoad now = _truck.Loose;
            _check.Report($"the cargo lies where it lay, {where}", now != null && now.X == x && now.Z == z && now.Lashing == lashing && (_truck.transform.Find("Stone block").localPosition - stone).magnitude < 1e-4f,
                now == null ? "it does not slide" : $"{now.X:0.000} and {now.Z:0.000} m, lashing {now.Lashing:0.00}");
        }
    }
}
#endif
