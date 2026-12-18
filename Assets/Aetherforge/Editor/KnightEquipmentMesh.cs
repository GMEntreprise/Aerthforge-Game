using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Removes the rear props from the knight's working skin while keeping its source FBX and Avatar intact.</summary>
    internal static class KnightEquipmentMesh
    {
        private const string Knight = "KnightWarrior";
        // Exported vertex selection of the three detached weapon shells, in metres in the source's reference pose.
        private const string StowedProps = "Assets/Aetherforge/Editor/Art/KnightStowedPropVertices.json";

        [Serializable]
        private sealed class VertexSelection
        {
            public Vector3[] points;
        }

        private const string MeshPath = "Assets/Aetherforge/Content/Resources/Postures/KnightEquipmentReady.asset";

        [MenuItem("Aetherforge/Animation/Préparer le maillage du chevalier")]
        public static void Build()
        {
            GameObject source = Paths.Require<GameObject>(TripoCharacters.Model(Knight));
            var original = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh mesh = UnityEngine.Object.Instantiate(original.sharedMesh);
            mesh.name = "KnightEquipmentReady";

            // The back prop lies behind the coat on this particular authored mesh. Use the model root so the
            // cut is independent of the importer's intermediate transform and the mesh's local scale.
            Matrix4x4 toRoot = source.transform.worldToLocalMatrix * original.transform.localToWorldMatrix;
            Vector3[] points = mesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = toRoot.MultiplyPoint3x4(points[i]);

            var selection = JsonUtility.FromJson<VertexSelection>(File.ReadAllText(StowedProps));
            var stowed = new HashSet<Vector3Int>();
            foreach (Vector3 point in selection.points) stowed.Add(Grid(new Vector3(-point.x, point.y, point.z)));
            var prop = new bool[points.Length];
            int selected = 0;
            for (int i = 0; i < points.Length; i++)
            {
                prop[i] = stowed.Contains(Grid(points[i]));
                if (prop[i]) selected++;
            }
            if (selected < 700)
                throw new InvalidOperationException($"Unexpected stowed weapon selection: {selected} vertices.");
            int shield = 0, detached = 0;
            for (int section = 0; section < mesh.subMeshCount; section++)
            {
                int[] triangles = mesh.GetTriangles(section);
                var kept = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    if (OnShield(points[a]) || OnShield(points[b]) || OnShield(points[c]))
                    {
                        shield++;
                        continue;
                    }
                    if (prop[a] && prop[b] && prop[c])
                    {
                        detached++;
                        continue;
                    }
                    kept.Add(a);
                    kept.Add(b);
                    kept.Add(c);
                }
                mesh.SetTriangles(kept, section, false);
            }
            if (shield < 100 || shield > 300 || detached < 850 || detached > 2000)
                throw new InvalidOperationException($"Unexpected knight cut: shield={shield}, stowed={detached} triangles.");

            Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (previous == null) AssetDatabase.CreateAsset(mesh, MeshPath);
            else
            {
                EditorUtility.CopySerialized(mesh, previous);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(previous);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Knight cut: shield={shield}, stowed={detached} triangles.");
        }

        private static Vector3Int Grid(Vector3 point) => Vector3Int.RoundToInt(point * 5000f);

        private static bool OnShield(Vector3 point) => point.z < -0.12f && point.y > 0.5f && point.y < 1.68f;

    }
}
