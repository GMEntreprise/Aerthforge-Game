using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.EditorTools
{
    /// <summary>Project-wide settings: identity, layers, input backend and the three rendering presets.</summary>
    internal static class ProjectSetup
    {
        public const int InteractableLayer = 6;
        public const int PlayerLayer = 7;
        public const int FoliageLayer = 8;
        /// <summary>Solid for the player, ignored by the camera and by line-of-sight checks.</summary>
        public const int PropsLayer = 9;
        /// <summary>The character shown in menus, seen by the preview camera only.</summary>
        public const int PreviewLayer = 10;

        private readonly struct Preset
        {
            public readonly string Name;
            public readonly float RenderScale, ShadowDistance, DetailDensity, LodBias, DetailDistance;
            public readonly int ShadowResolution, Cascades, Msaa, TextureLimit;
            public readonly bool AmbientOcclusion;

            public Preset(string name, float scale, float shadows, int resolution, int cascades, int msaa, bool ao, float density, float detailDistance, float lod, int textureLimit)
            {
                Name = name; RenderScale = scale; ShadowDistance = shadows; ShadowResolution = resolution; Cascades = cascades;
                Msaa = msaa; AmbientOcclusion = ao; DetailDensity = density; DetailDistance = detailDistance; LodBias = lod; TextureLimit = textureLimit;
            }
        }

        private static readonly Preset[] Presets =
        {
            new Preset("Low", 0.85f, 45f, 1024, 2, 1, false, 0.35f, 35f, 0.8f, 1),
            new Preset("Medium", 1f, 75f, 2048, 3, 1, true, 0.7f, 55f, 1.2f, 0),
            new Preset("High", 1f, 110f, 4096, 4, 4, true, 1f, 80f, 2f, 0)
        };

        public static void Apply()
        {
            PlayerSettings.companyName = "Shavod Studio";
            PlayerSettings.productName = "Aetherforge";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.shavodstudio.aetherforge");
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            SetSerialized("ProjectSettings/ProjectSettings.asset", "activeInputHandler", p => p.intValue = 1);
            NameLayer(InteractableLayer, "Interactable");
            NameLayer(PlayerLayer, "Player");
            NameLayer(FoliageLayer, "Foliage");
            NameLayer(PropsLayer, "Props");
            NameLayer(PreviewLayer, "Preview");
            ConfigureRendering();
        }

        private static void ConfigureRendering()
        {
            UniversalRenderPipelineAsset[] assets = Presets.Select(CreatePipeline).ToArray();
            GraphicsSettings.defaultRenderPipeline = assets[2];

            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            SerializedProperty levels = quality.FindProperty("m_QualitySettings");
            levels.arraySize = Presets.Length;
            for (int i = 0; i < Presets.Length; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Presets[i].Name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                level.FindPropertyRelative("lodBias").floatValue = Presets[i].LodBias;
                level.FindPropertyRelative("vSyncCount").intValue = 1;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = Presets[i].TextureLimit;
                level.FindPropertyRelative("anisotropicTextures").intValue = i == 0 ? 1 : 2;
                level.FindPropertyRelative("terrainQualityOverrides").intValue = (int)(TerrainQualityOverrides.DetailDensity | TerrainQualityOverrides.DetailDistance);
                level.FindPropertyRelative("terrainDetailDensityScale").floatValue = Presets[i].DetailDensity;
                level.FindPropertyRelative("terrainDetailDistance").floatValue = Presets[i].DetailDistance;
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
            }
            quality.FindProperty("m_CurrentQuality").intValue = 2;
            quality.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(2, true);
        }

        private static UniversalRenderPipelineAsset CreatePipeline(Preset preset)
        {
            string folder = Paths.Settings + "/Rendering";
            var renderer = Paths.LoadOrCreate(folder + "/Renderer_" + preset.Name + ".asset", ScriptableObject.CreateInstance<UniversalRendererData>);
            if (preset.AmbientOcclusion && renderer.rendererFeatures.Count == 0) AddAmbientOcclusion(renderer);
            var asset = Paths.LoadOrCreate(folder + "/URP_" + preset.Name + ".asset", () => UniversalRenderPipelineAsset.Create(renderer));

            var s = new SerializedObject(asset);
            s.FindProperty("m_RenderScale").floatValue = preset.RenderScale;
            s.FindProperty("m_MSAA").intValue = preset.Msaa;
            s.FindProperty("m_ShadowDistance").floatValue = preset.ShadowDistance;
            s.FindProperty("m_MainLightShadowmapResolution").intValue = preset.ShadowResolution;
            s.FindProperty("m_ShadowCascadeCount").intValue = preset.Cascades;
            s.FindProperty("m_SoftShadowsSupported").boolValue = true;
            s.FindProperty("m_RequireDepthTexture").boolValue = true;
            // The water refracts the river bed: it needs a copy of the opaque scene (downsampled, cheap).
            s.FindProperty("m_RequireOpaqueTexture").boolValue = true;
            s.FindProperty("m_SupportsHDR").boolValue = true;
            s.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            s.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static void AddAmbientOcclusion(UniversalRendererData renderer)
        {
            var feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            feature.name = "Ambient Occlusion";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            var ao = new SerializedObject(feature);
            ao.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            ao.FindProperty("m_Settings.Radius").floatValue = 0.45f;
            ao.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.15f;
            ao.FindProperty("m_Settings.Downsample").boolValue = true;
            ao.ApplyModifiedPropertiesWithoutUndo();
            var data = new SerializedObject(renderer);
            SerializedProperty list = data.FindProperty("m_RendererFeatures");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = feature;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void NameLayer(int index, string name) =>
            SetSerialized("ProjectSettings/TagManager.asset", "layers", p => p.GetArrayElementAtIndex(index).stringValue = name);

        private static void SetSerialized(string path, string property, System.Action<SerializedProperty> edit)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(path)[0]);
            edit(settings.FindProperty(property));
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
