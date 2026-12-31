#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Offroad
{
    /// <summary>
    /// Measures frames, physics, garbage and saves while something else drives, and sums them up in one line. A physics step counts
    /// from the first FixedUpdate to the end of Unity's own physics, so scripts and engine together.
    /// </summary>
    [DefaultExecutionOrder(-32001)]
    internal class FrameMeter : MonoBehaviour
    {
        /// <summary>Numbers of which the middle and the ends count, not only the average.</summary>
        public class Numbers
        {
            private readonly List<float> _all = new List<float>(65536); // so that measuring makes no garbage of its own
            private bool _sorted;
            public int Count => _all.Count;
            public void Add(double value) { _all.Add((float)value); _sorted = false; }
            public void Clear() => _all.Clear();
            public float Mean { get { double sum = 0; foreach (float v in _all) sum += v; return _all.Count == 0 ? 0f : (float)(sum / _all.Count); } }
            public float At(float share)
            {
                if (_all.Count == 0) return 0f;
                if (!_sorted) { _all.Sort(); _sorted = true; }
                return _all[Mathf.Clamp(Mathf.CeilToInt(_all.Count * share) - 1, 0, _all.Count - 1)];
            }
            public int Above(float limit) { int n = 0; foreach (float v in _all) if (v > limit) n++; return n; }
            public string Text(string format = "0.00") => _all.Count == 0 ? "not measured" : $"mean {Mean.ToString(format)}, median {At(0.5f).ToString(format)}, 95 % {At(0.95f).ToString(format)}, worst {At(1f).ToString(format)}";
        }

        private struct FrameSpent { public double Physics; public int Steps; public bool Save; }

        public readonly Numbers Times = new Numbers(), Physics = new Numbers(), Steps = new Numbers(), Step = new Numbers(), Main = new Numbers(), Gpu = new Numbers(), Garbage = new Numbers(), Saved = new Numbers();
        /// <summary>False when something else asks Unity for the times of each frame; asking twice would disturb it.</summary>
        public bool Capture = true;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private ProfilerRecorder _garbage;
        private GameSave _save;
        private FrameSpent _now, _last;
        private double _start, _real, _game;
        private long _from;
        private int _collections, _writes, _firstWrites, _worst;
        private bool _any;

        public static FrameMeter Begin(bool capture = true)
        {
            var meter = new GameObject("Frame meter").AddComponent<FrameMeter>();
            DontDestroyOnLoad(meter.gameObject);
            meter.Capture = capture;
            return meter;
        }

        private void OnEnable()
        {
            _garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            StartCoroutine(Ends());
            Restart();
        }

        private void OnDisable() => _garbage.Dispose();

        public void Restart()
        {
            foreach (Numbers v in new[] { Times, Physics, Steps, Step, Main, Gpu, Garbage, Saved }) v.Clear();
            _save = FindFirstObjectByType<GameSave>();
            _writes = _firstWrites = _save != null ? _save.Writes : 0;
            _collections = GC.CollectionCount(0);
            _real = Time.realtimeSinceStartupAsDouble;
            _game = Time.timeAsDouble;
            _any = false;
            _now = default;
            _from = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _worst = HeatWatch.Phone.Status;
        }

        private void FixedUpdate() => _start = _clock.Elapsed.TotalMilliseconds;

        private IEnumerator Ends()
        {
            var end = new WaitForFixedUpdate(); // comes after the engine's part of the step
            while (true)
            {
                yield return end;
                double ms = _clock.Elapsed.TotalMilliseconds - _start;
                Step.Add(ms);
                _now.Physics += ms;
                _now.Steps++;
            }
        }

        // The time Unity gives here is that of the frame before.
        private void Update()
        {
            HeatWatch.Phone.Look(Time.realtimeSinceStartupAsDouble);
            _worst = Math.Max(_worst, HeatWatch.Phone.Status);
            int writes = _save != null ? _save.Writes : 0;
            _now.Save = writes != _writes;
            _writes = writes;
            if (_any)
            {
                float ms = Time.unscaledDeltaTime * 1000f;
                Times.Add(ms);
                Physics.Add(_last.Physics);
                Steps.Add(_last.Steps);
                Garbage.Add(_garbage.Valid ? _garbage.LastValue / 1024.0 : 0.0);
                if (_now.Save || _last.Save) Saved.Add(ms); // asked in the last frame or the one before; written since
                if (Capture) FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0 && _timing[0].gpuFrameTime < 1000.0) 
                {
                    if (_timing[0].cpuMainThreadFrameTime < 1000.0) Main.Add(_timing[0].cpuMainThreadFrameTime); // time in another app counts as well
                    if (_timing[0].gpuFrameTime > 0.0) Gpu.Add(_timing[0].gpuFrameTime); // some devices give none
                }
            }
            _any = true;
            _last = _now;
            _now = default;
        }

        /// <summary>One line about everything since the last one, then starts again. "From" and "to" are the clock of the phone in ms, to find the clock of the graphics chip beside it.</summary>
        /// <param name="brief">Only the pictures, nothing of physics and memory.</param>
        public void Tell(string what, bool brief = false)
        {
            double real = Time.realtimeSinceStartupAsDouble - _real, game = Time.timeAsDouble - _game;
            float late = Times.Count == 0 ? 0f : Times.Above(1300f / Mathf.Max(30, Application.targetFrameRate)) * 100f / Times.Count;
            Debug.Log($"DRIVECHECK meter {what}: {real:0} s, {Times.Count / real:0.0} frames a second, scale {FixedPicture.Scale:0.00} | frame ms: {Times.Text("0.0")}, 99 % {Times.At(0.99f):0.0}, late {late:0.00} % | main thread ms: {Main.Text("0.0")} | GPU ms: {Gpu.Text("0.0")} | {HeatWatch.Phone.Text(_worst)} | from {_from} to {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");
            if (brief) { Restart(); return; }
            Debug.Log($"DRIVECHECK meter {what}, physics: a step ms: {Step.Text("0.000")} | a frame ms: {Physics.Text()} | steps a frame: mean {Steps.Mean:0.00}, most {Steps.At(1f):0} | game time {game / real * 100.0:0.00} % of real time");
            Debug.Log($"DRIVECHECK meter {what}, memory: garbage KB a frame: {Garbage.Text("0.0")} | {GC.CollectionCount(0) - _collections} collections | {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB used by Unity, {GC.GetTotalMemory(false) / 1048576} MB by scripts | {_writes - _firstWrites} saves, frames with one ms: {Saved.Text("0.0")}");
            Restart();
        }
    }
}
#endif
