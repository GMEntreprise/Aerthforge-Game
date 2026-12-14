using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling.LowLevel;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Reads a profiler capture written by a development build (-profiler-log-file) and lists, for every slow frame,
    /// the markers that cost the most on each thread. Run with PROFILE_LOG=path Tools/unity.sh method ...Spikes.
    /// </summary>
    internal static class ProfileReader
    {
        public static void Spikes()
        {
            string path = Environment.GetEnvironmentVariable("PROFILE_LOG");
            float threshold = float.TryParse(Environment.GetEnvironmentVariable("PROFILE_THRESHOLD"), out float t) ? t : 33f;
            if (!ProfilerDriver.LoadProfile(path, false)) throw new InvalidOperationException("Cannot load " + path);
            var report = new StringBuilder();
            var times = new List<float>();
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            for (int frame = first; frame <= last; frame++)
            {
                using RawFrameDataView main = ProfilerDriver.GetRawFrameDataView(frame, 0);
                if (!main.valid) continue;
                times.Add(main.frameTimeMs);
                if (main.frameTimeMs < threshold) continue;
                report.AppendLine($"FRAME {frame} {main.frameTimeMs:F1} ms (frames before: {Slice(times, 5)})");
                for (int thread = 0; ; thread++)
                {
                    using RawFrameDataView data = ProfilerDriver.GetRawFrameDataView(frame, thread);
                    if (!data.valid) break;
                    var costs = new Dictionary<string, double>();
                    for (int sample = 0; sample < data.sampleCount; sample++)
                    {
                        double self = data.GetSampleTimeMs(sample);
                        int children = data.GetSampleChildrenCount(sample);
                        // Self time: the sample minus its direct children.
                        for (int child = 0, index = sample + 1; child < children; child++)
                        {
                            self -= data.GetSampleTimeMs(index);
                            index += data.GetSampleChildrenCountRecursive(index) + 1;
                        }
                        string name = data.GetSampleName(sample) ?? "marker " + data.GetSampleMarkerId(sample);
                        costs[name] = (costs.TryGetValue(name, out double sum) ? sum : 0) + self;
                    }
                    var top = costs.OrderByDescending(c => c.Value).Take(6).Where(c => c.Value > 1.5).ToArray();
                    if (top.Length > 0)
                        report.AppendLine($"  {data.threadGroupName}/{data.threadName}: " + string.Join(", ", top.Select(c => $"{c.Key} {c.Value:F1}")));
                }
            }
            times.Sort();
            report.Insert(0, $"{times.Count} frames, median {times[times.Count / 2]:F1} ms, p99 {times[(int)(times.Count * 0.99f)]:F1} ms, " +
                $"over 33 ms {times.Count(x => x > 33f)}, over 50 ms {times.Count(x => x > 50f)}, over 100 ms {times.Count(x => x > 100f)}\n");
            File.WriteAllText(path + ".spikes.txt", report.ToString());
            Debug.Log(report.ToString());
        }

        private static string Slice(List<float> times, int count) =>
            string.Join(" ", times.Skip(Math.Max(0, times.Count - 1 - count)).Take(count).Select(x => x.ToString("F0")));
    }
}
