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
                    Vector3 pin = Vector3.Lerp(chest, neck, 0.81f) + forward * 0.22f;
                    Vector3 pinLocal = bone.InverseTransformPoint(pin);
                    Quaternion pinRotation = Quaternion.Inverse(bone.rotation) * Quaternion.LookRotation(forward, Vector3.up);
                    var weights = scarf ? new BoneWeight[source.Length] : null;
                    for (int i = 0; i < source.Length; i++)
                    {
                        Vector3 point = source[i];
                        Vector3 world;
                        if (scarf)
                        {
                            float collar = Mathf.InverseLerp(top - 0.18f, top, point.y);
                            float drop = top - point.y;
                            Vector3 middle = Vector3.Lerp(chest, neck, Mathf.Lerp(0.65f, 1f, collar));
                            float hanging = 1f - collar;
                            float depth = Mathf.Lerp(0.265f + point.z * 0.30f, -point.z * 1.2f, collar);
                            float asymmetry = point.x > 0f ? 0.055f * hanging * hanging : 0f;
                            world = middle + Vector3.up * (0.045f - drop * 0.47f + asymmetry)
                                + right * (point.x * Mathf.Lerp(1.05f, 1.32f, collar)) + forward * depth;
                            float influence = hanging * hanging;
                            weights[i] = influence <= 0.5f
                                ? new BoneWeight { boneIndex0 = 0, weight0 = 1f - influence, boneIndex1 = 1, weight1 = influence }
                                : new BoneWeight { boneIndex0 = 1, weight0 = influence, boneIndex1 = 0, weight1 = 1f - influence };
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
                    if (scarf)
                    {
                        mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.TRS(pinLocal, pinRotation, Vector3.one).inverse };
                        mesh.boneWeights = weights;
                    }
                    string path = Folder + id + ".asset";
                    Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (previous == null) AssetDatabase.CreateAsset(mesh, path);
                    else
                    {
                        EditorUtility.CopySerialized(mesh, previous);
                        Object.DestroyImmediate(mesh);
                        mesh = previous;
                    }

                    var root = new GameObject(id);
                    if (scarf)
                    {
                        var ends = new GameObject("ScarfEnds").transform;
                        ends.SetParent(root.transform, false);
                        ends.localPosition = pinLocal;
                        ends.localRotation = pinRotation;
                        var renderer = root.AddComponent<SkinnedMeshRenderer>();
                        renderer.sharedMesh = mesh;
                        renderer.sharedMaterials = part.sharedMaterials;
                        renderer.rootBone = root.transform;
                        renderer.bones = new[] { root.transform, ends };
                        Bounds bounds = mesh.bounds;
                        bounds.Expand(16f);
                        renderer.localBounds = bounds;
                    }
                    else
                    {
                        root.AddComponent<MeshFilter>().sharedMesh = mesh;
                        root.AddComponent<MeshRenderer>().sharedMaterials = part.sharedMaterials;
                    }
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
