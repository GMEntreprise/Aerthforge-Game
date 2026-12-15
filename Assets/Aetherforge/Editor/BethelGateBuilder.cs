using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>The south entrance to old Bethel. Two stepped towers carry a deep elliptical vault.</summary>
    internal static class BethelGateBuilder
    {
        public static readonly Vector2 Site = new Vector2(-0.75f, -19f);
        private const float Span = 2.65f;
        private const float Spring = 3.75f;
        private const float Rise = 2.1f;
        private const float HalfDepth = 1.65f;

        public static void Install()
        {
            var scene = EditorSceneManager.OpenScene(Paths.Scene);
            var village = GameObject.Find("World/Village").transform;
            Transform existing = village.Find("PorteDesVeilleurs");
            if (existing) Object.DestroyImmediate(existing.gameObject);
            Build(village, Terrain.activeTerrain);
            MapBaker.Bake();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Build(Transform village, Terrain terrain)
        {
            MaterialLibrary.BethelMasonry();
            Transform root = WorldBuilder.Group(village, "PorteDesVeilleurs");
            root.position = new Vector3(Site.x, 0f, Site.y);
            root.position += Vector3.up * (terrain.SampleHeight(root.position) + terrain.transform.position.y);

            var ashlar = new Masonry();
            var trim = new Masonry();
            var random = new System.Random(2719);
            foreach (int side in new[] { -1, 1 })
            {
                const float tower = 4.25f;
                trim.Block(side * tower, -0.75f, 0f, 1.85f, 0.6f, 2.2f);
                for (int course = 0; course < 19; course++)
                {
                    float y = -0.4f + 0.45f * course;
                    float halfWidth = course < 5 ? 1.6f : 1.48f;
                    float halfDepth = course < 5 ? 1.99f : 1.87f;
                    foreach (int face in new[] { -1, 1 })
                    {
                        float start = -halfWidth;
                        while (start < halfWidth - 0.04f)
                        {
                            float end = Mathf.Min(halfWidth, start + 0.42f + (float)random.NextDouble() * 0.43f);
                            float depth = halfDepth - 0.035f - (float)random.NextDouble() * 0.028f;
                            ashlar.Block(side * tower + (start + end) / 2f, y, face * depth,
                                (end - start - 0.017f) / 2f, 0.213f, 0.09f);
                            start = end;
                        }
                        for (int block = 0; block < 6; block++)
                        {
                            float z = (block - 2.5f) * halfDepth / 3f;
                            ashlar.Block(side * tower + face * (halfWidth - 0.04f), y, z,
                                0.105f, 0.213f, halfDepth / 6f - 0.008f);
                        }
                    }
                }
                ashlar.Block(side * tower, 3.61f, 0f, 1.46f, 4.29f, 1.8f);
                Solid(root, "Tower", new Vector3(side * tower, 3.61f, 0f), new Vector3(3.2f, 8.6f, 3.86f));
                trim.Block(side * tower, 8.12f, 0f, 1.65f, 0.17f, 2.02f);
                trim.Block(side * tower, 8.39f, 0f, 1.73f, 0.15f, 2.1f);
                foreach (int face in new[] { -1, 1 })
                    for (int crenel = -1; crenel <= 1; crenel++)
                        trim.Block(side * tower + crenel * 1.21f, 8.87f, face * 1.74f, 0.36f, 0.34f, 0.36f);

                for (int course = 0; course < 9; course++)
                    trim.Block(side * (Span + 0.24f), -0.37f + course * 0.48f, 0f, 0.22f, 0.231f, HalfDepth + 0.11f);

                string model = Paths.Quaternius + "/Props/Models/Banner_1.fbx";
                WorldBuilder.Place(model, root, root.TransformPoint(new Vector3(side * tower, 6.05f, -2.04f)), Quaternion.Euler(0f, 180f, 0f), 1.28f);
            }

            // The ring is tessellated independently of the towers. Gaps catch light and expose the joints.
            const int stones = 17;
            for (int i = 0; i < stones; i++)
            {
                float a = Mathf.PI * i / stones;
                float b = Mathf.PI * (i + 1) / stones;
                float joint = 0.003f;
                Vector2 insideA = Arch(a + joint, 0f), insideB = Arch(b - joint, 0f);
                Vector2 outsideA = Arch(a + joint, 0.53f), outsideB = Arch(b - joint, 0.53f);
                trim.Prism(insideA, outsideA, outsideB, insideB, HalfDepth + 0.12f);
                Vector2 edgeA = Arch(a, 0.49f), edgeB = Arch(b, 0.49f);
                ashlar.Prism(edgeA, new Vector2(edgeA.x, 6.92f), new Vector2(edgeB.x, 6.92f), edgeB, HalfDepth);
            }
            trim.Block(0f, 7.01f, 0f, 3.22f, 0.13f, 1.82f);
            trim.Block(0f, 7.22f, 0f, 3.32f, 0.10f, 1.89f);
            Solid(root, "Upper walkway", new Vector3(0f, 6.4f, 0f), new Vector3(6f, 1.65f, 3.3f));
            ashlar.Attach(root, "Wall", "MI_BethelLimestone", "BethelGate_Wall");
            trim.Attach(root, "Dressed stone", "MI_BethelDressedStone", "BethelGate_Trim");
        }

        private static Vector2 Arch(float angle, float thickness) => new Vector2(
            (Span + thickness) * Mathf.Cos(angle), Spring + (Rise + thickness) * Mathf.Sin(angle));

        private static void Solid(Transform root, string name, Vector3 center, Vector3 size)
        {
            BoxCollider box = WorldBuilder.Group(root, name).gameObject.AddComponent<BoxCollider>();
            box.transform.localPosition = Vector3.zero;
            box.center = center;
            box.size = size;
        }

        private sealed class Masonry
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int> _indices = new List<int>();
            private readonly List<Color> _tones = new List<Color>();
            private readonly System.Random _random = new System.Random(2719);
            private Color _tone;

            public void Block(float x, float y, float z, float w, float h, float d)
            {
                AddPrism(new Vector2(x + w, y - h), new Vector2(x + w, y + h),
                    new Vector2(x - w, y + h), new Vector2(x - w, y - h), z - d, z + d);
            }

            public void Prism(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float depth) => AddPrism(a, b, c, d, -depth, depth);

            private void AddPrism(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float front, float back)
            {
                Vector3 A = new Vector3(a.x, a.y, front), B = new Vector3(b.x, b.y, front);
                Vector3 C = new Vector3(c.x, c.y, front), D = new Vector3(d.x, d.y, front);
                Vector3 depth = Vector3.forward * (back - front);
                float tint = Mathf.Lerp(0.73f, 1f, (float)_random.NextDouble());
                _tone = new Color(tint, tint * 0.99f, tint * 0.97f, 1f);
                Vector3[] outline = { A, B, C, D };
                Vector3 center = (A + B + C + D) / 4f;
                Vector3[] frontFace = new Vector3[4];
                Vector3[] backFace = new Vector3[4];
                float bevel = Mathf.Min(0.02f, (back - front) * 0.13f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 inset = Vector3.MoveTowards(outline[i], center, bevel * 1.4f);
                    frontFace[i] = inset;
                    backFace[i] = inset + depth;
                }
                Face(frontFace[3], frontFace[2], frontFace[1], frontFace[0]);
                Face(backFace[0], backFace[1], backFace[2], backFace[3]);
                for (int i = 0; i < 4; i++)
                {
                    int next = (i + 1) % 4;
                    Vector3 near = outline[i] + Vector3.forward * bevel;
                    Vector3 nearNext = outline[next] + Vector3.forward * bevel;
                    Vector3 far = outline[i] + depth - Vector3.forward * bevel;
                    Vector3 farNext = outline[next] + depth - Vector3.forward * bevel;
                    Face(frontFace[i], frontFace[next], nearNext, near);
                    Face(near, nearNext, farNext, far);
                    Face(far, farNext, backFace[next], backFace[i]);
                }
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = _vertices.Count;
                _vertices.AddRange(new[] { a, b, c, d });
                _indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                Vector3 u = (b - a).normalized;
                Vector3 v = Vector3.Cross(Vector3.Cross(u, c - a).normalized, u);
                foreach (Vector3 point in new[] { a, b, c, d })
                {
                    _uv.Add(new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v)) * 0.65f);
                    _tones.Add(_tone);
                }
            }

            public void Attach(Transform root, string name, string material, string asset)
            {
                Mesh mesh = Paths.LoadOrCreate(Paths.Generated + "/" + asset + ".asset", () => new Mesh { name = asset });
                mesh.Clear();
                mesh.SetVertices(_vertices);
                mesh.SetUVs(0, _uv);
                mesh.SetColors(_tones);
                mesh.SetTriangles(_indices, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
                GameObject part = WorldBuilder.Group(root, name).gameObject;
                part.transform.localPosition = Vector3.zero;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = Paths.Require<Material>(Paths.Materials + "/" + material + ".mat");
                GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            }
        }
    }
}
