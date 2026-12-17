using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal static class TerrainBuilder
    {
        private const float Size = 500f;
        private const float Base = -6f;
        private const float Range = 70f;

        public static Terrain Build(Transform parent)
        {
            TerrainData data = Paths.LoadOrCreate(Paths.Generated + "/BrumevalTerrain.asset", () => new TerrainData());
            data.heightmapResolution = 1025;
            data.size = new Vector3(Size, Range, Size);
            data.alphamapResolution = 1024;
            data.baseMapResolution = 1024;
            data.terrainLayers = new[]
            {
                Layer("Grass", "Ground037", 4f), Layer("Dirt", "brown_mud_dry", 3f), Layer("Cobble", "cobblestone_floor_05", 3.5f),
                Layer("Forest", "forest_ground_04", 3.5f), Layer("Rock", "rock_face_03", 6f)
            };
            Sculpt(data);
            Paint(data);
            Grass(data);

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(-Size / 2f, Base, -Size / 2f);
            go.isStatic = true;
            Terrain terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = Paths.LoadOrCreate(Paths.Materials + "/MI_Terrain.mat", () => new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")));
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 180f;
            terrain.detailObjectDistance = 80f;
            terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            return terrain;
        }

        /// <summary>A ground layer on a photographed CC0 scan, at its real-world size. The maps are always re-applied.</summary>
        private static TerrainLayer Layer(string name, string scan, float metres)
        {
            TerrainLayer layer = Paths.LoadOrCreate(Paths.Materials + "/TL_" + name + ".terrainlayer", () => new TerrainLayer());
            (Texture2D albedo, Texture2D normal, _) = MaterialLibrary.Scan(scan);
            layer.diffuseTexture = albedo;
            layer.normalMapTexture = normal;
            layer.maskMapTexture = null;
            layer.tileSize = new Vector2(metres, metres);
            layer.smoothness = name == "Rock" ? 0.12f : 0.04f;
            layer.smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly;
            layer.diffuseRemapMax = Vector4.one;
            layer.normalScale = 1f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static void Sculpt(TerrainData data)
        {
            int n = data.heightmapResolution;
            var heights = new float[n, n];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    heights[z, x] = Mathf.Clamp01((ValleyLayout.Height(World(x, z, n - 1)) - Base) / Range);
            data.SetHeights(0, 0, heights);
        }

        private static void Paint(TerrainData data)
        {
            int n = data.alphamapResolution;
            var map = new float[n, n, 5];
            var weights = new float[5];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (z + 0.5f) / n;
                    ValleyLayout.Ground(new Vector2((u - 0.5f) * Size, (v - 0.5f) * Size), data.GetSteepness(u, v), weights);
                    for (int i = 0; i < 5; i++) map[z, x, i] = weights[i];
                }
            data.SetAlphamaps(0, 0, map);
        }

        private static void Grass(TerrainData data)
        {
            const int n = 512;
            data.SetDetailResolution(n, 32);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = new[]
            {
                Prototype("GrassClump_1", 0.85f, 1.25f), Prototype("GrassClump_2", 0.8f, 1.35f), Prototype("GrassClump_3", 0.75f, 1.2f)
            };
            var random = new System.Random(11);
            var layers = new[] { new int[n, n], new int[n, n], new int[n, n] };
            var weights = new float[5];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    Vector2 p = World(x + 0.5f, z + 0.5f, n);
                    float radius = p.magnitude;
                    // In town, no clump grows against a house front (3.1A, 17:44).
                    if (radius > 92f || !WorldBuilder.IsFree(p, ValleyLayout.Town(p) > 0.5f ? 1.4f : 0.15f) || ValleyLayout.StreamDistance(p) < ValleyLayout.StreamHalfWidth + 0.9f) continue;
                    ValleyLayout.Ground(p, data.GetSteepness((x + 0.5f) / n, (z + 0.5f) / n), weights);
                    float cover = weights[0] + weights[3] * 0.55f;
                    if (cover < 0.45f) continue;
                    float clump = ValleyLayout.Noise(p, 0.16f, 31f), drift = ValleyLayout.Noise(p, 0.07f, 57f);
                    float density = cover * Mathf.Lerp(1.2f, 4.2f, clump) * (radius > 66f ? 0.6f : 1f) * ValleyLayout.Smooth(40f, 16f, data.GetSteepness((x + 0.5f) / n, (z + 0.5f) / n));
                    layers[0][z, x] = Round(density * 0.8f, random);
                    layers[1][z, x] = Round(density * 0.55f * ValleyLayout.Smooth(0.45f, 0.75f, drift) * ValleyLayout.Smooth(1.5f, 4f, ValleyLayout.PathDistance(p)), random);
                    layers[2][z, x] = Round(density * 0.35f, random);
                }
            for (int i = 0; i < layers.Length; i++) data.SetDetailLayer(0, 0, i, layers[i]);
        }

        private static int Round(float value, System.Random random) => Mathf.Clamp((int)(value + random.NextDouble()), 0, 8);

        private static DetailPrototype Prototype(string model, float min, float max) => new DetailPrototype
        {
            prototype = BakePrefab(model),
            usePrototypeMesh = true,
            useInstancing = true,
            renderMode = DetailRenderMode.VertexLit,
            minWidth = min, maxWidth = max, minHeight = min, maxHeight = max,
            noiseSpread = 0.4f, healthyColor = Color.white, dryColor = Color.white,
            alignToGround = 0.6f,
            positionJitter = 1f
        };

        /// <summary>Terrain details need the mesh on the prefab root without import rotation.</summary>
        private static GameObject BakePrefab(string model)
        {
            string path = Paths.Generated + "/Details/" + model + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            Paths.EnsureFolder(Paths.Generated + "/Details");
            string folder = model.StartsWith("GrassClump") ? WorldBuilder.Vegetation : Paths.Quaternius + "/Nature/Models/";
            var source = Paths.Require<GameObject>(folder + model + ".fbx");
            var filter = source.GetComponentInChildren<MeshFilter>();
            var mesh = new Mesh { name = model };
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = filter.sharedMesh, transform = filter.transform.localToWorldMatrix } }, true, true);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Paths.Generated + "/Details/" + model + "_Mesh.asset");
            var go = new GameObject(model, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = filter.GetComponent<MeshRenderer>().sharedMaterial;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static void BuildStream(Transform parent)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const float half = ValleyLayout.StreamHalfWidth + 1.3f;
            float length = 0f;
            Vector2 previous = new Vector2(-235f, ValleyLayout.StreamZ(-235f));
            for (float x = -235f; x <= 235f; x += 1.5f)
            {
                var centre = new Vector2(x, ValleyLayout.StreamZ(x));
                length += Vector2.Distance(centre, previous);
                previous = centre;
                Vector2 tangent = new Vector2(1f, ValleyLayout.StreamZ(x + 0.5f) - ValleyLayout.StreamZ(x - 0.5f)).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                for (int s = 0; s <= 4; s++)
                {
                    float offset = Mathf.Lerp(-half, half, s / 4f);
                    Vector2 p = centre + normal * offset;
                    vertices.Add(new Vector3(p.x, 0f, p.y));
                    uvs.Add(new Vector2(offset, length));
                }
            }
            for (int i = 0; i + 9 < vertices.Count; i += 5)
                for (int s = 0; s < 4; s++)
                {
                    int a = i + s;
                    triangles.AddRange(new[] { a, a + 1, a + 5, a + 1, a + 6, a + 5 });
                }
            string path = Paths.Generated + "/Stream.asset";
            Mesh mesh = Paths.LoadOrCreate(path, () => new Mesh { name = "Stream" });
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            EditorUtility.SetDirty(mesh);
            var go = new GameObject("Stream", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent);
            go.transform.position = Vector3.up * ValleyLayout.WaterLevel;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("MI_Water");
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Vector2 World(float x, float z, float n) => new Vector2((x / n - 0.5f) * Size, (z / n - 0.5f) * Size);
    }
}
