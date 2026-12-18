using System.Linq;
using Aetherforge.Character;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal static class BlacksmithWardrobeBuilder
    {
        private const string Folder = "Assets/Aetherforge/Content/Resources/" + BlacksmithWardrobe.ResourceFolder;

        [MenuItem("Aetherforge/Animation/Ajuster les accessoires du forgeron")]
        public static void Build()
        {
            Paths.EnsureFolder(Folder.TrimEnd('/'));
            GameObject donor = Object.Instantiate(Paths.Require<GameObject>(ModelImport.BroadBody));
            GameObject smith = Object.Instantiate(Paths.Require<GameObject>(TripoCharacters.Model("BlackBlacksmith")));
            try
            {
                Animator rig = CharacterModels.EvaluatePortraitRest(smith);
                Vector3 chest = rig.GetBoneTransform(HumanBodyBones.Chest).position;
                Vector3 neck = rig.GetBoneTransform(HumanBodyBones.Neck).position;
                Vector3 hips = rig.GetBoneTransform(HumanBodyBones.Hips).position;
                Vector3 forward = CharacterModels.PortraitForward(rig);
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                var donorParts = donor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Piece("equipment.scarf.brumeval", "Scarf_Brumeval", HumanBodyBones.Chest);
                Piece("equipment.scarf.traveler", "Scarf_Traveler", HumanBodyBones.Chest);
                Piece("equipment.back.satchel", "Satchel", HumanBodyBones.Hips);
                AssetDatabase.SaveAssets();

                void Piece(string id, string name, HumanBodyBones anchor)
                {
                    SkinnedMeshRenderer part = donorParts.Single(renderer => renderer.name == name);
                    var mesh = new Mesh { name = name };
                    part.BakeMesh(mesh);
                    Vector3[] source = mesh.vertices.Select(part.transform.TransformPoint).ToArray();
                    float top = source.Max(point => point.y);
                    Vector3[] fitted = new Vector3[source.Length];
                    Transform bone = rig.GetBoneTransform(anchor);
                    bool scarf = anchor == HumanBodyBones.Chest;
                    for (int i = 0; i < source.Length; i++)
                    {
                        Vector3 point = source[i];
                        Vector3 world;
                        if (scarf)
                        {
                            float collar = Mathf.InverseLerp(top - 0.18f, top, point.y);
                            float drop = top - point.y;
                            Vector3 middle = Vector3.Lerp(chest, neck, Mathf.Lerp(0.65f, 1f, collar));
                            float depth = Mathf.Lerp(0.292f + point.z * 0.35f, -point.z * 1.2f, collar);
                            world = middle + Vector3.up * (0.035f - drop * 0.54f)
                                + right * (point.x * 1.32f) + forward * depth;
                        }
                        else
                        {
                            world = hips + right * (0.178f + (point.x + 0.21f) * 1.35f)
                                + Vector3.up * ((point.y - top) * 1.27f + 0.115f)
                                + forward * (0.23f - point.z * 1.1f);
                        }
                        fitted[i] = bone.InverseTransformPoint(world);
                    }

                    mesh.vertices = fitted;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    if (mesh.uv.Length == mesh.vertexCount) mesh.RecalculateTangents();
                    string path = Folder + id + ".asset";
                    Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (previous == null) AssetDatabase.CreateAsset(mesh, path);
                    else
                    {
                        EditorUtility.CopySerialized(mesh, previous);
                        Object.DestroyImmediate(mesh);
                        mesh = previous;
                    }

                    var root = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
                    root.GetComponent<MeshFilter>().sharedMesh = mesh;
                    root.GetComponent<MeshRenderer>().sharedMaterials = part.sharedMaterials;
                    PrefabUtility.SaveAsPrefabAsset(root, Folder + id + ".prefab");
                    Object.DestroyImmediate(root);
                }
            }
            finally
            {
                Object.DestroyImmediate(smith);
                Object.DestroyImmediate(donor);
            }
        }
    }
}
