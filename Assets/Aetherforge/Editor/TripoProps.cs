using System.IO;
using Aetherforge.World;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Props made from the user's Tripo exports by Tools/Blender/build_props_tripo.py (phase 1.4): mesh-only FBX plus
    /// base colour, normal and URP metallic-smoothness maps, and a JSON report with provenance and measures.
    /// Import settings and materials are applied once per version; running again creates nothing new.
    /// </summary>
    internal static class TripoProps
    {
        public const string Folder = Paths.Content + "/Props/Tripo/";
        private const string Version = "aetherforge-tripo-1";

        [System.Serializable]
        private sealed class Report
        {
            public string manifestId, sha256;
            public Measures measures;
        }

        [System.Serializable]
        public sealed class Measures
        {
            public float rimTop, outerRadius, basinFloor, rimInnerRadius, pillarRadius, height, top;
        }

        public static string Model(string name) => Folder + name + "/" + name + ".fbx";

        public static Measures MeasuresOf(string name) => Read(name).measures;

        private static Report Read(string name) => JsonUtility.FromJson<Report>(File.ReadAllText(Folder + name + "/" + name + ".json"));

        /// <summary>Import rules for every Tripo prop folder: textures by role, mesh without materials.</summary>
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.userData == Version) continue;
                bool normal = path.EndsWith("_Normal.png"), mask = path.EndsWith("_Mask.png");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal && !mask;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.userData = Version;
                importer.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Folder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                if (importer.userData == Version) continue;
                importer.importCameras = importer.importLights = false;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.bakeAxisConversion = true;
                importer.isReadable = false;
                importer.userData = Version;
                importer.SaveAndReimport();
            }
        }

        /// <summary>The URP Lit material of a prop, made from its three maps.</summary>
        public static Material MaterialOf(string name)
        {
            string path = Folder + name + "/" + name + ".mat";
            Material material = Paths.LoadOrCreate(path, () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            Texture2D Map(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + "/" + name + "_" + suffix + ".png");
            material.SetTexture("_BaseMap", Map("BaseColor"));
            material.SetColor("_BaseColor", Color.white);
            Texture2D normal = Map("Normal"), mask = Map("Mask");
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            if (normal != null) material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            if (mask != null) material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Places a prop with its material and its provenance. The object is named after the prop so that existing
        /// references by name (the fountain of the square) keep working.
        /// </summary>
        public static GameObject Place(string name, Transform parent, Vector3 position, Quaternion rotation, string objectName = null)
        {
            GameObject model = Paths.Require<GameObject>(Model(name));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.name = objectName ?? name;
            go.transform.SetPositionAndRotation(position, rotation * model.transform.rotation);
            Material material = MaterialOf(name);
            foreach (MeshRenderer renderer in go.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = material;
            Report report = Read(name);
            Wiring.Wire(go.AddComponent<SourceAsset>(), ("_manifestId", report.manifestId), ("_sha256", report.sha256));
            return go;
        }
    }
}
