using System;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// 3.1E: where Aubin can kneel and cup water. A kneeling adult leaning over reaches about 0.7 m in front of
    /// the knees and a hand's breadth below them; the old search accepted banks 0.6 m above the water with the
    /// water 0.95 m away, so at the Remous du pont the hands stopped by the boots (capture of 17:45).
    /// </summary>
    internal static class DrinkingBank
    {
        /// <summary>The stand: dry, but no more than this above the water.</summary>
        public const float MinAbove = 0.06f, MaxAbove = 0.2f;
        /// <summary>The hands' point, horizontally from the stand.</summary>
        public const float MinReach = 0.3f, MaxReach = 0.7f;
        /// <summary>Water deep enough to cup.</summary>
        public const float MinDepth = 0.04f;
        /// <summary>Height change across 0.6 m under the feet and the knee.</summary>
        public const float MaxUnevenness = 0.14f;

        /// <summary>
        /// Walks out of the water along <paramref name="outward"/> (unit, away from the stream) and keeps the first
        /// stand that is dry, low, flat and in reach of water, with nothing (rock, bridge deck) between hands and water.
        /// </summary>
        public static bool Choose(Func<Vector2, float> height, Func<Vector3, Vector3, bool> blocked, Vector2 centre, Vector2 outward,
            float waterLevel, out Vector3 stand, out Vector3 water)
        {
            stand = water = default;
            Vector2 side = new Vector2(-outward.y, outward.x);
            for (float d = 0.5f; d < 8f; d += 0.05f)
            {
                Vector2 p = centre + outward * d;
                float h = height(p);
                if (h < waterLevel + MinAbove) continue;
                if (h > waterLevel + MaxAbove) return false;
                if (Mathf.Abs(height(p + outward * 0.3f) - height(p - outward * 0.3f)) > MaxUnevenness) continue;
                if (Mathf.Abs(height(p + side * 0.3f) - height(p - side * 0.3f)) > MaxUnevenness) continue;
                for (float r = MinReach; r <= MaxReach + 1e-3f; r += 0.05f)
                {
                    Vector2 w = p - outward * r;
                    if (height(w) > waterLevel - MinDepth) continue;
                    var s = new Vector3(p.x, h, p.y);
                    var target = new Vector3(w.x, waterLevel, w.y);
                    // From the knees to the surface: a rock or a deck in between is no place to drink.
                    if (blocked(s + Vector3.up * 0.45f, target + Vector3.up * 0.03f)) break;
                    stand = s;
                    water = target;
                    return true;
                }
            }
            return false;
        }
    }
}
