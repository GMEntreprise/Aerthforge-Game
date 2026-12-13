using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    internal static class Paths
    {
        public const string Root = "Assets/Aetherforge";
        public const string Content = Root + "/Content";
        public const string Quaternius = Content + "/ThirdParty/Quaternius";
        public const string Materials = Content + "/Materials";
        public const string Environments = Content + "/Environments";
        public const string Hero = Content + "/Characters/Hero";
        public const string Player = Content + "/Characters/Player";
        public const string Lumelin = Content + "/Characters/Lumelin";
        public const string Settings = Root + "/Settings";
        public const string Generated = Content + "/Generated";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scene = Root + "/Scenes/World/Brumeval.unity";
        public const string Title = Root + "/Scenes/Title/Title.unity";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T Require<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("Required asset is missing: " + path);
            return asset;
        }

        /// <summary>Returns the existing asset so that manual edits survive, or creates it.</summary>
        public static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
