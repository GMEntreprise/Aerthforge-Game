using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The enclosure of Bethel (phase 2.8.3): one authored, closed perimeter with its gates. The same data makes the
    /// masonry, the colliders, the ground kept free of trees and the tests (UnityCityWallTests), so that what the
    /// player sees, what stops the player and what the validation checks can never disagree.
    /// The river runs inside the town: the wall stands beyond its northern bank and crosses it east and west.
    /// </summary>
    internal static class CityWalls
    {
        public sealed class Gate
        {
            public string Id;
            public Vector2 Center;
            /// <summary>Half of the open passage, along the wall.</summary>
            public float HalfWidth;
            /// <summary>Built elsewhere (the Watchers' Gate): the wall only leaves its opening.</summary>
            public bool Existing;
        }

        public const float Height = 6.2f;
        public const float Thickness = 1.7f;
        private const float TowerRadius = 2.5f;
        private const float TowerHeight = 8.6f;
        private const float ChunkLength = 3.2f;

        /// <summary>Corners, going round the town; the south gate (the Watchers' Gate) closes the loop between the last and the first.</summary>
        public static readonly Vector2[] Perimeter =
        {
            new Vector2(5.1f, -19f), new Vector2(12f, -26.5f), new Vector2(26f, -28.5f), new Vector2(34f, -12f), new Vector2(34f, 6f),
            new Vector2(34f, 22f), new Vector2(31f, 38f), new Vector2(14f, 34.5f), new Vector2(-12f, 34.5f), new Vector2(-26f, 37f),
            new Vector2(-39f, 36f), new Vector2(-39f, 12f), new Vector2(-38f, -6f), new Vector2(-28f, -25f), new Vector2(-15f, -23f),
            new Vector2(-6.6f, -19f)
        };

        public static readonly Gate[] Gates =
        {
            new Gate { Id = "gate.south", Center = new Vector2(-0.75f, -19f), HalfWidth = 5.85f, Existing = true },
            new Gate { Id = "gate.north", Center = Crossing(7, new Vector2(4f, 34f), new Vector2(7.5f, 40f)), HalfWidth = 3f },
            new Gate { Id = "gate.west", Center = Crossing(12, new Vector2(-32f, -13f), new Vector2(-36.5f, -17f)), HalfWidth = 3f }
        };

        /// <summary>
        /// Where the river crosses the perimeter: an arch over the water closed by an iron grate. The water flows on,
        /// walkers and swimmers cannot pass. Found from the river's own course, so that it follows any change of it.
        /// </summary>
        public static readonly Gate[] WaterGates = FindWaterGates();

        private static Gate[] FindWaterGates()
        {
            var found = new List<Gate>();
            for (float x = -235f; x < 235f; x += 1f)
            {
                Vector2 a = new Vector2(x, ValleyLayout.StreamZ(x)), b = new Vector2(x + 1f, ValleyLayout.StreamZ(x + 1f));
                foreach (Vector2 hit in Crossings(a, b))
                    if (found.All(g => Vector2.Distance(g.Center, hit) > 3f))
                        found.Add(new Gate { Id = hit.x > 0f ? "water.east" : "water.west", Center = hit, HalfWidth = ValleyLayout.StreamHalfWidth + 2.2f });
            }
            return found.ToArray();
        }

        private static IEnumerable<Gate> Openings => Gates.Concat(WaterGates);

        private static Vector2 OnSegment(int index, float t) => Vector2.Lerp(Perimeter[index], Perimeter[(index + 1) % Perimeter.Length], t);

        private static Vector2 Crossing(int index, Vector2 a, Vector2 b) =>
            Intersect(Perimeter[index], Perimeter[(index + 1) % Perimeter.Length], a, b) ?? OnSegment(index, 0.5f);

        // ------------------------------------------------------------ geometry queries (pure, tested)

        public static float Area()
        {
            float sum = 0f;
            for (int i = 0; i < Perimeter.Length; i++)
            {
                Vector2 a = Perimeter[i], b = Perimeter[(i + 1) % Perimeter.Length];
                sum += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(sum) / 2f;
        }

        public static bool Contains(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = Perimeter.Length - 1; i < Perimeter.Length; j = i++)
            {
                Vector2 a = Perimeter[i], b = Perimeter[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        public static float DistanceToWallLine(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Perimeter.Length; i++)
            {
                Vector2 a = Perimeter[i], b = Perimeter[(i + 1) % Perimeter.Length];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        public static IEnumerable<Vector2> Crossings(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < Perimeter.Length; i++)
                if (Intersect(Perimeter[i], Perimeter[(i + 1) % Perimeter.Length], from, to) is Vector2 hit) yield return hit;
        }

        public static Gate GateAt(Vector2 p) => Gates.FirstOrDefault(g => Vector2.Distance(g.Center, p) <= g.HalfWidth);

        private static Vector2? Intersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2 r = b - a, s = d - c;
            float denominator = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(denominator) < 1e-6f) return null;
            float t = ((c.x - a.x) * s.y - (c.y - a.y) * s.x) / denominator;
            float u = ((c.x - a.x) * r.y - (c.y - a.y) * r.x) / denominator;
            return t >= 0f && t <= 1f && u >= 0f && u <= 1f ? a + r * t : (Vector2?)null;
        }

        /// <summary>The stretches of wall actually built: every segment, minus the gate openings.</summary>
        public static IEnumerable<(Vector2 from, Vector2 to)> Stretches()
        {
            for (int i = 0; i < Perimeter.Length; i++)
            {
                Vector2 a = Perimeter[i], b = Perimeter[(i + 1) % Perimeter.Length];
                float length = Vector2.Distance(a, b);
                var cuts = new List<(float start, float end)>();
                foreach (Gate gate in Openings)
                {
                    float along = Vector2.Dot(gate.Center - a, (b - a) / length);
                    Vector2 foot = a + (b - a) / length * along;
                    if (Vector2.Distance(foot, gate.Center) > 0.1f || along < -gate.HalfWidth || along > length + gate.HalfWidth) continue;
                    cuts.Add((along - gate.HalfWidth, along + gate.HalfWidth));
                }
                float start = 0f;
                foreach ((float s, float e) in cuts.OrderBy(c => c.start))
                {
                    if (s > start + 0.5f) yield return (Vector2.Lerp(a, b, start / length), Vector2.Lerp(a, b, s / length));
                    start = Mathf.Max(start, e);
                }
                if (start < length - 0.5f) yield return (Vector2.Lerp(a, b, start / length), b);
            }
        }

        /// <summary>Ground kept free of trees and props along the wall, the towers and the gates.</summary>
        public static IEnumerable<(Vector2 point, float radius)> Footprint()
        {
            for (int i = 0; i < Perimeter.Length; i++)
            {
                Vector2 a = Perimeter[i], b = Perimeter[(i + 1) % Perimeter.Length];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 2f);
                for (int k = 0; k <= steps; k++) yield return (Vector2.Lerp(a, b, k / (float)steps), 2.2f);
            }
        }

        // ------------------------------------------------------------ building

        public static void Build(Transform village, Terrain terrain)
        {
            Transform root = WorldBuilder.Group(village, "Remparts");
            var wall = new Mesher();
            float Ground(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

            foreach ((Vector2 from, Vector2 to) in Stretches())
            {
                Vector2 direction = (to - from).normalized;
                float length = Vector2.Distance(from, to);
                int chunks = Mathf.Max(1, Mathf.CeilToInt(length / ChunkLength));
                for (int c = 0; c < chunks; c++)
                {
                    Vector2 a = Vector2.Lerp(from, to, c / (float)chunks), b = Vector2.Lerp(from, to, (c + 1) / (float)chunks);
                    float low = Mathf.Min(Ground(a), Ground(b), Ground((a + b) / 2f));
                    float high = Mathf.Max(Ground(a), Ground(b), Ground((a + b) / 2f));
                    // Each chunk is founded below its lowest ground and topped above its highest: the top steps with the slope.
                    float bottom = Mathf.Min(low - 1.5f, ValleyLayout.WaterLevel - 2.5f), top = high + Height;
                    Vector2 mid = (a + b) / 2f;
                    float half = Vector2.Distance(a, b) / 2f + 0.05f;
                    wall.Box(new Vector3(mid.x, (bottom + top) / 2f, mid.y), direction, half, (top - bottom) / 2f, Thickness / 2f);
                    // Parapet merlons on both faces of the walkway.
                    int merlons = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 1.6f));
                    for (int m = 0; m < merlons; m++)
                    {
                        Vector2 at = Vector2.Lerp(a, b, (m + 0.5f) / merlons);
                        foreach (int face in new[] { -1, 1 })
                        {
                            Vector2 offset = new Vector2(-direction.y, direction.x) * face * (Thickness / 2f - 0.2f);
                            wall.Box(new Vector3(at.x + offset.x, top + 0.45f, at.y + offset.y), direction, 0.42f, 0.45f, 0.2f);
                        }
                    }
                    Solid(root, "Wall", new Vector3(mid.x, (bottom + top) / 2f + 0.5f, mid.y), direction, new Vector3(half * 2f, top - bottom + 1f, Thickness));
                }
            }

            // Towers at every corner, except where the Watchers' Gate already stands.
            for (int i = 0; i < Perimeter.Length; i++)
            {
                Vector2 corner = Perimeter[i];
                if (Gates.Any(g => g.Existing && Vector2.Distance(g.Center, corner) < g.HalfWidth + 1.5f)) continue;
                float ground = Ground(corner);
                Tower(wall, root, corner, Mathf.Min(ground - 1.5f, ValleyLayout.WaterLevel - 2.5f), ground + TowerHeight);
            }

            // Gate towers frame the new openings, with a vaulted lintel high enough to walk and ride under.
            foreach (Gate gate in Gates.Where(g => !g.Existing))
            {
                int index = Enumerable.Range(0, Perimeter.Length).First(i => DistanceToSegment(gate.Center, i) < 0.1f);
                Vector2 a = Perimeter[index], b = Perimeter[(index + 1) % Perimeter.Length], along = (b - a).normalized;
                float ground = Ground(gate.Center);
                foreach (int side in new[] { -1, 1 })
                    Tower(wall, root, gate.Center + along * side * (gate.HalfWidth + 1.2f), ground - 1.5f, ground + TowerHeight + 0.6f);
                wall.Box(new Vector3(gate.Center.x, ground + Height - 0.2f, gate.Center.y), along, gate.HalfWidth + 0.3f, 1.3f, Thickness / 2f + 0.15f);
                Solid(root, "Lintel", new Vector3(gate.Center.x, ground + Height - 0.2f, gate.Center.y), along, new Vector3(gate.HalfWidth * 2f + 0.6f, 2.6f, Thickness + 0.3f));
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 post = gate.Center + along * side * (gate.HalfWidth + 1.2f);
                    Vector2 normal = new Vector2(-along.y, along.x);
                    Vector3 at = new Vector3(post.x, ground + 5.2f, post.y) + new Vector3(normal.x, 0f, normal.y) * -(TowerRadius + 0.05f);
                    WorldBuilder.Place(Paths.Quaternius + "/Props/Models/Banner_1.fbx", root, at, Quaternion.LookRotation(new Vector3(-normal.x, 0f, -normal.y)), 1.2f);
                }
            }

            // Water arches: two piers, a vault over the river and an iron grate from the river bed to the vault.
            var iron = new Mesher();
            foreach (Gate arch in WaterGates)
            {
                int index = Enumerable.Range(0, Perimeter.Length).First(i => DistanceToSegment(arch.Center, i) < 0.1f);
                Vector2 a = Perimeter[index], b = Perimeter[(index + 1) % Perimeter.Length], along = (b - a).normalized;
                float bank = Mathf.Max(Ground(arch.Center + along * arch.HalfWidth), Ground(arch.Center - along * arch.HalfWidth));
                float bed = ValleyLayout.WaterLevel - 2.5f, top = bank + Height, spring = ValleyLayout.WaterLevel + 2.6f;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 pier = arch.Center + along * side * (arch.HalfWidth - 0.6f);
                    wall.Box(new Vector3(pier.x, (bed + top) / 2f, pier.y), along, 0.65f, (top - bed) / 2f, Thickness / 2f + 0.2f);
                    Solid(root, "WaterPier", new Vector3(pier.x, (bed + top) / 2f, pier.y), along, new Vector3(1.3f, top - bed, Thickness + 0.4f));
                }
                // The vault: stones following a flat arch from pier to pier, then solid wall up to the walkway.
                const int voussoirs = 11;
                float span = arch.HalfWidth - 1.25f;
                for (int i = 0; i < voussoirs; i++)
                {
                    float t0 = Mathf.PI * i / voussoirs, t1 = Mathf.PI * (i + 1) / voussoirs;
                    Vector2 p0 = new Vector2(-Mathf.Cos(t0) * span, Mathf.Sin(t0) * 1.4f), p1 = new Vector2(-Mathf.Cos(t1) * span, Mathf.Sin(t1) * 1.4f);
                    Vector2 mid = (p0 + p1) / 2f;
                    Vector2 c = arch.Center + along * mid.x;
                    float y = spring + mid.y;
                    wall.Box(new Vector3(c.x, (y + top) / 2f, c.y), along, Mathf.Abs(p1.x - p0.x) / 2f + 0.02f, (top - y) / 2f, Thickness / 2f + 0.1f);
                }
                Solid(root, "WaterVault", new Vector3(arch.Center.x, (spring + 1.4f + top) / 2f, arch.Center.y), along, new Vector3(span * 2f, top - spring - 1.4f, Thickness));
                // The grate: square iron bars every 22 cm, and two cross bars.
                Vector2 normal = new Vector2(-along.y, along.x);
                for (float x = -span + 0.11f; x < span; x += 0.22f)
                {
                    float height = spring + Mathf.Sqrt(Mathf.Max(0f, 1f - (x / span) * (x / span))) * 1.4f;
                    Vector2 c = arch.Center + along * x;
                    iron.Box(new Vector3(c.x, (bed + height) / 2f, c.y), along, 0.025f, (height - bed) / 2f, 0.025f);
                }
                foreach (float y in new[] { ValleyLayout.WaterLevel + 0.6f, ValleyLayout.WaterLevel + 1.8f })
                    iron.Box(new Vector3(arch.Center.x, y, arch.Center.y), along, span, 0.035f, 0.035f);
                Solid(root, "WaterGrate", new Vector3(arch.Center.x, (bed + spring + 1.4f) / 2f, arch.Center.y), along, new Vector3(span * 2f, spring + 1.4f - bed, 0.4f));
            }
            iron.Attach(root, "Grates", MaterialLibrary.Get("MI_Trim_Metal"), "BethelWaterGrates");

            wall.Attach(root, "Masonry", MaterialLibrary.Get("MI_BethelLimestone"));
        }

        private static float DistanceToSegment(Vector2 p, int index)
        {
            Vector2 a = Perimeter[index], b = Perimeter[(index + 1) % Perimeter.Length], ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        private static void Tower(Mesher wall, Transform root, Vector2 at, float bottom, float top)
        {
            wall.Prism(new Vector3(at.x, bottom, at.y), TowerRadius, top - bottom, 8);
            wall.Prism(new Vector3(at.x, top, at.y), TowerRadius + 0.25f, 0.35f, 8);
            for (int m = 0; m < 8; m++)
            {
                float angle = (m + 0.5f) * Mathf.PI * 2f / 8f;
                Vector2 o = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (TowerRadius - 0.05f);
                wall.Box(new Vector3(at.x + o.x, top + 0.8f, at.y + o.y), new Vector2(-o.y, o.x).normalized, 0.4f, 0.45f, 0.22f);
            }
            var collider = WorldBuilder.Group(root, "Tower").gameObject.AddComponent<CapsuleCollider>();
            collider.transform.position = new Vector3(at.x, (bottom + top) / 2f, at.y);
            collider.radius = TowerRadius;
            collider.height = top - bottom;
        }

        private static void Solid(Transform root, string name, Vector3 center, Vector2 along, Vector3 size)
        {
            Transform t = WorldBuilder.Group(root, name);
            // LookRotation(normal) already lays the local X axis along the wall: the box is length x height x thickness.
            // An extra quarter turn here once laid every box across the wall, leaving 27% of it open (wall audit test).
            t.SetPositionAndRotation(center, Quaternion.LookRotation(new Vector3(-along.y, 0f, along.x)));
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(size.x, size.y, size.z);
        }

        /// <summary>One mesh of oriented boxes and prisms with world-scaled UVs (2.5 m per tile of the scanned stone).</summary>
        private sealed class Mesher
        {
            private const float Tile = 2.5f;
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<Color> _colors = new List<Color>();
            private readonly List<int> _triangles = new List<int>();
            private readonly System.Random _random = new System.Random(4127);

            public void Box(Vector3 center, Vector2 along, float halfLength, float halfHeight, float halfThickness)
            {
                Vector3 x = new Vector3(along.x, 0f, along.y).normalized, z = new Vector3(-along.y, 0f, along.x).normalized, y = Vector3.up;
                Color tone = Color.Lerp(new Color(0.86f, 0.84f, 0.8f), Color.white, (float)_random.NextDouble());
                void Face(Vector3 normal, Vector3 u, Vector3 v, float hu, float hv)
                {
                    Vector3 c = center + normal;
                    int start = _vertices.Count;
                    foreach ((float su, float sv) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        Vector3 p = c + u * (su * hu) + v * (sv * hv);
                        _vertices.Add(p);
                        _normals.Add(normal.normalized);
                        _colors.Add(tone);
                        // World-space projection so that neighbouring chunks continue the same stone pattern.
                        Vector3 n = normal.normalized;
                        _uv.Add(Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z) / Tile : new Vector2(Vector3.Dot(p, u.normalized) * (Mathf.Abs(n.y) > 0.5f ? 1f : 1f), p.y) / Tile);
                    }
                    _triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
                Face(x * halfLength, -z, y, halfThickness, halfHeight);
                Face(-x * halfLength, z, y, halfThickness, halfHeight);
                Face(z * halfThickness, x, y, halfLength, halfHeight);
                Face(-z * halfThickness, -x, y, halfLength, halfHeight);
                Face(y * halfHeight, x, -z, halfLength, halfThickness);
                Face(-y * halfHeight, x, z, halfLength, halfThickness);
            }

            public void Prism(Vector3 bottom, float radius, float height, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                    Vector2 mid = (p0 + p1) / 2f;
                    Box(new Vector3(bottom.x + mid.x * 0.97f, bottom.y + height / 2f, bottom.z + mid.y * 0.97f), (p1 - p0).normalized,
                        Vector2.Distance(p0, p1) / 2f + 0.06f, height / 2f, radius * 0.25f);
                }
                Box(new Vector3(bottom.x, bottom.y + height - 0.1f, bottom.z), Vector2.right, radius * 0.9f, 0.1f, radius * 0.9f);
            }

            public void Attach(Transform root, string name, Material material, string asset = "BethelWalls")
            {
                var mesh = new Mesh { name = asset, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uv);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                string path = Paths.Generated + "/" + asset + ".asset";
                Mesh stored = Paths.LoadOrCreate(path, () => new Mesh());
                EditorUtility.CopySerialized(mesh, stored);
                stored.name = asset;
                EditorUtility.SetDirty(stored);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = stored;
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                go.isStatic = true;
            }
        }
    }
}
