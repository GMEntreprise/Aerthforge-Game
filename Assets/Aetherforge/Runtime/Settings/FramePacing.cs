using System;

namespace Aetherforge.Settings
{
    /// <summary>
    /// Turns the VSync and frame-limit preferences into Unity's two knobs. With VSync on, Unity ignores
    /// targetFrameRate, so on a 120 Hz screen the only way to hold 60 without tearing is a sync interval of 2.
    /// </summary>
    public static class FramePacing
    {
        /// <summary>Images per second of each FrameLimit choice; -1 is unlimited.</summary>
        public static readonly int[] Limits = { -1, 30, 60, 120 };

        /// <returns>QualitySettings.vSyncCount and Application.targetFrameRate.</returns>
        public static (int vSyncCount, int targetFrameRate) Resolve(bool vSync, int limit, double refreshRate)
        {
            if (!vSync) return (0, limit);
            if (limit <= 0) return (1, -1);
            if (refreshRate <= 0) return (1, limit);

            double ratio = refreshRate / limit;
            int interval = (int)Math.Round(ratio);
            // Only an exact divisor (within 2 %) keeps the pace even; Unity accepts 1 to 4.
            if (interval >= 1 && interval <= 4 && Math.Abs(ratio - interval) <= 0.02 * interval) return (interval, -1);
            return (1, limit);
        }
    }
}
