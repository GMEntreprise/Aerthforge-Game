#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Aetherforge.Character;
using Unity.Cinemachine;
using Unity.Profiling;
using UnityEngine;

namespace Aetherforge.Diagnostics
{
    /// <summary>Development builds only: started with "-benchmark folder", measures each preset and quits.</summary>
    public sealed class BenchmarkRun : MonoBehaviour
    {
        private static readonly (string name, Vector3 place, float yaw)[] Views =
        {
            ("arrivee", new Vector3(-1.5f, 0f, -47f), 0f), ("place", new Vector3(-0.5f, 0f, -9.5f), 5f),
            ("foret", new Vector3(4.5f, 0f, 33.5f), 8f), ("point de vue", new Vector3(-40f, 0f, -20.5f), 68f)
        };

        private string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-benchmark");
            if (index < 0 || index + 1 >= arguments.Length) return;
            new GameObject("Benchmark").AddComponent<BenchmarkRun>()._folder = arguments[index + 1];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_folder);
            Application.runInBackground = true;
            var motor = FindAnyObjectByType<PlayerMotor>();
            var orbit = FindAnyObjectByType<CinemachineOrbitalFollow>();
            Terrain terrain = Terrain.activeTerrain;
            var report = new StringBuilder("quality,view,width,height,median_ms,p95_ms,cpu_main_ms,gpu_ms,gc_bytes_per_frame,draw_calls,setpass,triangles,memory_mb\n");

            using ProfilerRecorder gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using ProfilerRecorder memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            using ProfilerRecorder draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var timings = new FrameTiming[1];

            for (int level = 0; level < QualitySettings.count; level++)
            {
                QualitySettings.SetQualityLevel(level, true);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                foreach ((string view, Vector3 place, float yaw) in Views)
                {
                    motor.Teleport(new Vector3(place.x, terrain.SampleHeight(place) + terrain.transform.position.y + 0.1f, place.z));
                    motor.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    orbit.HorizontalAxis.Value = yaw;
                    yield return new WaitForSecondsRealtime(2.5f);

                    var frames = new List<float>(4096);
                    double cpu = 0, gpu = 0, garbage = 0;
                    int timed = 0;
                    for (float end = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < end;)
                    {
                        yield return null;
                        frames.Add(Time.unscaledDeltaTime * 1000f);
                        garbage += gc.LastValue;
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timings) == 0) continue;
                        cpu += timings[0].cpuMainThreadFrameTime;
                        gpu += timings[0].gpuFrameTime;
                        timed++;
                    }
                    int count = frames.Count;
                    frames.Sort();
                    report.AppendLine(FormattableString.Invariant($"{QualitySettings.names[level]},{view},{Screen.width},{Screen.height},{frames[count / 2]:F2},{frames[(int)(count * 0.95f)]:F2},{cpu / Math.Max(timed, 1):F2},{gpu / Math.Max(timed, 1):F2},{garbage / count:F0},{draws.LastValue},{passes.LastValue},{triangles.LastValue},{memory.LastValue / 1048576}"));
                    ScreenCapture.CaptureScreenshot(Path.Combine(_folder, QualitySettings.names[level] + "_" + view.Replace(' ', '_') + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
            }
            File.WriteAllText(Path.Combine(_folder, "benchmark.csv"), report.ToString());
            Application.Quit();
        }
    }
}
#endif
