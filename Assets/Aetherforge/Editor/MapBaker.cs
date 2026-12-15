using System.IO;
using Aetherforge.Session;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Photographs the generated valley from straight above and keeps the picture as the background of both maps.
    /// The minimap and the full map draw it; markers are placed on top by the same projection.
    /// </summary>
    internal static class MapBaker
    {
        public const string MapPath = Paths.Content + "/UI/Map_Valley.png";
        private const int Resolution = 2048;

        public static void Bake()
        {
            GameAssets assets = Paths.Require<GameAssets>(ContentSetup.Game);
            float size = assets.MapSize;
            var camera = new GameObject("MapCamera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size * 0.5f;
            camera.transform.SetPositionAndRotation(new Vector3(assets.MapMinX + size * 0.5f, 300f, assets.MapMinZ + size * 0.5f), Quaternion.Euler(90f, 0f, 0f));
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 600f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.36f, 0.5f, 0.32f);
            // The landscape only: no player, resident, creature or preview stage.
            camera.cullingMask = ~((1 << ProjectSetup.PlayerLayer) | (1 << ProjectSetup.InteractableLayer) | (1 << ProjectSetup.PreviewLayer));
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;
            var target = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            // A cartographer's light: from high above, so shadows stay short, no fog; then the scene's own light again.
            bool fog = RenderSettings.fog;
            Light sun = RenderSettings.sun;
            Quaternion sunRotation = sun.transform.rotation;
            float intensity = sun.intensity;
            Color ambient = RenderSettings.ambientSkyColor;
            RenderSettings.fog = false;
            // A clean map (phase 2.8.3): every tree and bush as a dark blot made the minimap unreadable. Vegetation and
            // grass are left out; forests still read by the colour of their ground. Walls, roads and houses stay.
            GameObject vegetation = GameObject.Find("World/Vegetation");
            bool vegetationShown = vegetation != null && vegetation.activeSelf;
            if (vegetation != null) vegetation.SetActive(false);
            Terrain terrain = Terrain.activeTerrain;
            bool foliage = terrain != null && terrain.drawTreesAndFoliage;
            if (terrain != null) terrain.drawTreesAndFoliage = false;
            sun.transform.rotation = Quaternion.Euler(80f, 30f, 0f);
            sun.intensity = 1.7f;
            RenderSettings.ambientSkyColor = ambient * 1.4f;
            camera.Render();
            RenderSettings.fog = fog;
            if (vegetation != null) vegetation.SetActive(vegetationShown);
            if (terrain != null) terrain.drawTreesAndFoliage = foliage;
            sun.transform.rotation = sunRotation;
            sun.intensity = intensity;
            RenderSettings.ambientSkyColor = ambient;

            RenderTexture.active = target;
            var image = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Resolution, Resolution), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(MapPath, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(camera.gameObject);

            AssetDatabase.ImportAsset(MapPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(MapPath);
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = Resolution;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            assets.Map = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }
    }
}
