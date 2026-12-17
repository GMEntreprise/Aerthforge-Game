using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Single description of the valley's shape. Terrain, water, paths and scattering all read it,
    /// so the ground, the stream and the props can never disagree. +Z is north.
    /// </summary>
    internal static class ValleyLayout
    {
        public const float PlayRadius = 63f;
        public const float WaterLevel = -0.5f;
        public const float StreamHalfWidth = 2.6f;
        public const float SquareRadius = 9f;

        public static readonly Vector2 Spawn = new Vector2(-1.5f, -47f);
        public static readonly Vector2 Bridge = new Vector2(4f, 26f);
        public static readonly Vector2 Arch = new Vector2(6f, 46f);
        public static readonly Vector2 Shard = new Vector2(7.7f, 51.3f);
        public static readonly Vector2 Viewpoint = new Vector2(-40f, -20f);
        /// <summary>A deep pool of the stream (phase 1.6C), between the rapids and the spring, inside the walls: swim and dive there.</summary>
        public static readonly Vector2 Pool = new Vector2(-20.5f, StreamZ(-20.5f));
        public const float PoolRadius = 2.4f, PoolDepth = 2.2f;

        /// <summary>South bank only: Elwen never stands on the bridge itself.</summary>
        public static readonly Vector2[] GuardianRound = { new Vector2(1.4f, 19.6f), new Vector2(6.9f, 19.2f), new Vector2(2.2f, 14.6f) };
        public static readonly Vector2 LumelinHome = new Vector2(-1.5f, 41.5f);

        private static readonly Vector2[] MainPath =
        {
            new Vector2(-2f, -62f), new Vector2(-1.5f, -47f), new Vector2(2.5f, -36f), new Vector2(3f, -26f), new Vector2(-1f, -16f), new Vector2(0f, -8f),
            new Vector2(0f, 0f), new Vector2(1.5f, 9f), new Vector2(4f, 17f), new Vector2(4f, 26f), new Vector2(4f, 34f), new Vector2(7.5f, 40f),
            new Vector2(6f, 46f), new Vector2(5f, 53f), new Vector2(9f, 59f)
        };

        private static readonly Vector2[] ViewpointPath =
        {
            new Vector2(-6f, -4f), new Vector2(-16f, -8f), new Vector2(-25f, -9f), new Vector2(-32f, -13f), new Vector2(-36.5f, -17f), new Vector2(-40f, -20f)
        };

        /// <summary>
        /// 3.1E: low drinking shelves on both banks (x along the stream, side +1 north, -1 south), away from the
        /// bridge deck, the pool and the water gates. The natural banks rise 0.64 m per metre: never flat and low.
        /// </summary>
        public static readonly (float x, int side)[] Beaches = { (8.5f, -1), (-9f, -1), (19f, -1), (12f, 1), (-12f, 1) };

        /// <summary>Unit vector across the stream at x, pointing north.</summary>
        public static Vector2 Across(float x) => new Vector2(-(StreamZ(x + 0.5f) - StreamZ(x - 0.5f)), 1f).normalized;

        /// <summary>The shelf's height at p and how much it replaces the natural bank (0 away from every beach).</summary>
        public static float Beach(Vector2 p, out float weight)
        {
            weight = 0f;
            float best = 0f;
            foreach ((float bx, int side) in Beaches)
            {
                Vector2 across = Across(bx), along = new Vector2(across.y, -across.x);
                Vector2 v = p - new Vector2(bx, StreamZ(bx));
                float off = Vector2.Dot(v, across) * side;
                float w = Smooth(2.6f, 1.4f, Mathf.Abs(Vector2.Dot(v, along))) * Smooth(6f, 4.5f, off) * Smooth(1.2f, 2f, off);
                if (w <= weight) continue;
                weight = w;
                // Gentle above the waterline (16 cm per metre), shelving into the water below it.
                best = WaterLevel + 0.1f + (off - 3f) * (off > 3f ? 0.16f : 0.6f);
            }
            return best;
        }

        public static float StreamZ(float x) => Bridge.y + 5f * (1f - Mathf.Cos((x - Bridge.x) * 0.052f)) + 1.2f * Mathf.Sin((x - Bridge.x) * 0.021f) * Mathf.Abs(x - Bridge.x) * 0.05f;

        /// <summary>Approximate perpendicular distance to the stream centre line.</summary>
        public static float StreamDistance(Vector2 p)
        {
            float slope = (StreamZ(p.x + 0.5f) - StreamZ(p.x - 0.5f));
            return Mathf.Abs(p.y - StreamZ(p.x)) / Mathf.Sqrt(1f + slope * slope);
        }

        /// <summary>The roads of the valley, as polylines (the arrival road through the town to the arch, and the path to the heights).</summary>
        internal static Vector2[][] Paths => new[] { MainPath, ViewpointPath };

        public static float PathDistance(Vector2 p) => Mathf.Min(Distance(MainPath, p), Distance(ViewpointPath, p));

        public static float Height(Vector2 p)
        {
            float radius = p.magnitude;
            float entrance = 5.2f * Smooth(-22f, -50f, p.y) * Smooth(46f, 14f, Mathf.Abs(p.x));
            float forest = 2.6f * Smooth(33f, 58f, p.y);
            float knoll = 7.5f * Smooth(19f, 4.5f, Vector2.Distance(p, Viewpoint));
            float rolling = (Noise(p, 0.045f, 3f) - 0.5f) * 2.2f * Smooth(20f, 45f, radius);
            float rim = Smooth(60f, 92f, radius) * (17f + 15f * Noise(p, 0.017f, 40f)) + Smooth(95f, 220f, radius) * 12f * Noise(p, 0.02f, 80f);
            float land = entrance + forest + knoll + rolling + rim;

            float stream = StreamDistance(p);
            land *= Smooth(4f, 34f, stream) * 0.92f + 0.08f * Smooth(3f, 8f, stream);
            float path = PathDistance(p);
            land -= 0.10f * Smooth(1.9f, 0.5f, path) * Smooth(8f, 13f, radius);
            float natural = land - 1.35f * Smooth(StreamHalfWidth + 1.5f, StreamHalfWidth - 1.6f, stream)
                - PoolDepth * Smooth(PoolRadius, PoolRadius - 1.4f, Vector2.Distance(p, Pool));
            float shelf = Beach(p, out float beach);
            return Mathf.Lerp(natural, shelf, beach);
        }

        /// <summary>Layer weights: grass, dirt, cobble, forest floor, rock.</summary>
        public static void Ground(Vector2 p, float steepness, float[] weights)
        {
            float wobble = (Noise(p, 0.35f, 11f) - 0.5f) * 1.5f + (Noise(p, 1.3f, 17f) - 0.5f) * 0.7f;
            float path = PathDistance(p) + wobble;
            float square = p.magnitude + wobble * 1.4f;
            float forest = Smooth(34f, 44f, p.y + wobble * 3f) * 0.85f;
            forest = Mathf.Max(forest, Smooth(58f, 74f, p.magnitude + wobble * 4f) * 0.35f);
            float stream = StreamDistance(p) + wobble * 0.5f;
            forest *= Mathf.Lerp(0.25f, 1f, Smooth(76f, 60f, p.magnitude));

            float dirt = Smooth(1.9f, 0.9f, path);
            dirt = Mathf.Max(dirt, 0.55f * Smooth(15f, 10f, square));
            float shore = Smooth(StreamHalfWidth + 1.7f, StreamHalfWidth + 0.4f, stream);
            float cobble = Smooth(SquareRadius + 0.8f, SquareRadius - 0.8f, square);
            cobble = Mathf.Max(cobble, Smooth(1.6f, 0.8f, path) * Smooth(19f, 13f, p.magnitude));
            // 3.1A, capture of 17:44: tall meadow grass grew up to the doors inside the walls. A lived-in town is
            // trodden earth between the houses and cobbles along its streets; grass keeps to patches, yards and the
            // foot of the walls.
            float town = Town(p);
            dirt = Mathf.Max(dirt, town * Mathf.Lerp(0.6f, 0.97f, Smooth(0.6f, 0.38f, Noise(p, 0.22f, 71f))));
            cobble = Mathf.Max(cobble, town * Smooth(1.8f, 0.9f, path));
            float rock = Smooth(45f, 60f, steepness + (Noise(p, 0.09f, 5f) - 0.5f) * 22f) * Smooth(StreamHalfWidth + 1f, StreamHalfWidth + 3f, stream);

            weights[2] = cobble;
            weights[1] = Mathf.Max(dirt, shore) * (1f - weights[2]);
            float rest = 1f - weights[1] - weights[2];
            weights[4] = rock * rest;
            weights[3] = forest * (rest - weights[4]);
            weights[0] = Mathf.Max(0f, rest - weights[4] - weights[3]);
        }

        /// <summary>1 well inside Béthel's walls, 0 outside, easing to 0 over the last metres before the wall.</summary>
        public static float Town(Vector2 p) => CityWalls.Contains(p) ? Smooth(1.5f, 4.5f, CityWalls.DistanceToWallLine(p)) : 0f;

        public static float Noise(Vector2 p, float frequency, float seed) =>
            Mathf.PerlinNoise(p.x * frequency + 100f + seed, p.y * frequency + 200f + seed * 1.7f);

        /// <summary>Smoothstep that also accepts descending edges.</summary>
        public static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static float Distance(Vector2[] points, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < points.Length; i++)
            {
                // Catmull-Rom subdivision keeps the paths curved.
                Vector2 a = points[Mathf.Max(i - 1, 0)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Length - 1)];
                Vector2 previous = b;
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f;
                    Vector2 q = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                    Vector2 edge = q - previous;
                    float s = Mathf.Clamp01(Vector2.Dot(p - previous, edge) / Mathf.Max(edge.sqrMagnitude, 1e-5f));
                    best = Mathf.Min(best, Vector2.Distance(p, previous + edge * s));
                    previous = q;
                }
            }
            return best;
        }
    }
}
