using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.Settings
{
    /// <summary>Applies graphics preferences to the open scene. Pipeline assets changed in the editor are put back on exit.</summary>
    public sealed class GraphicsApplier : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Light _sun;
        [SerializeField] private Terrain _terrain;

        private readonly Dictionary<ScriptableRendererFeature, bool> _features = new Dictionary<ScriptableRendererFeature, bool>();
        private readonly Dictionary<UniversalRenderPipelineAsset, float> _scales = new Dictionary<UniversalRenderPipelineAsset, float>();
        private GameSettings _settings;
        private int _mipmapLimit;

        public static IReadOnlyList<Resolution> Resolutions => Screen.resolutions
            .GroupBy(r => (r.width, r.height)).Select(g => g.Last()).OrderByDescending(r => r.width * r.height).Take(SettingsCatalog.MaxResolutions).ToArray();

        public void Initialize(GameSettings settings)
        {
            _settings = settings;
            _mipmapLimit = QualitySettings.globalTextureMipmapLimit;
            _settings.Changed += Apply;
            Apply();
        }

        private void OnDestroy()
        {
            if (_settings == null) return;
            _settings.Changed -= Apply;
#if UNITY_EDITOR
            foreach (KeyValuePair<ScriptableRendererFeature, bool> feature in _features) feature.Key.SetActive(feature.Value);
            foreach (KeyValuePair<UniversalRenderPipelineAsset, float> scale in _scales) scale.Key.renderScale = scale.Value;
            QualitySettings.globalTextureMipmapLimit = _mipmapLimit;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
#endif
        }

        private void Apply()
        {
            int quality = _settings.Index(SettingId.Quality);
            if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, true);

            int shadows = _settings.Index(SettingId.Shadows);
            if (_sun != null) _sun.shadows = shadows == 0 ? LightShadows.None : shadows == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (_terrain != null) _terrain.detailObjectDensity = _settings[SettingId.Vegetation];
            QualitySettings.globalTextureMipmapLimit = 2 - _settings.Index(SettingId.Textures);

            UniversalAdditionalCameraData view = _camera.GetUniversalAdditionalCameraData();
            int smoothing = _settings.Index(SettingId.AntiAliasing);
            view.antialiasing = smoothing == 0 ? AntialiasingMode.None : smoothing == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                if (!_scales.ContainsKey(pipeline)) _scales[pipeline] = pipeline.renderScale;
                pipeline.renderScale = _scales[pipeline] * _settings[SettingId.RenderScale];
                foreach (ScriptableRendererData renderer in pipeline.rendererDataList)
                    foreach (ScriptableRendererFeature feature in renderer.rendererFeatures.Where(f => f != null && f.name.IndexOf("Occlusion", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        if (!_features.ContainsKey(feature)) _features[feature] = feature.isActive;
                        feature.SetActive(_features[feature] && _settings.IsOn(SettingId.AmbientOcclusion));
                    }
            }

            (int interval, int target) = FramePacing.Resolve(_settings.IsOn(SettingId.VSync),
                FramePacing.Limits[_settings.Index(SettingId.FrameLimit)], Screen.currentResolution.refreshRateRatio.value);
            QualitySettings.vSyncCount = interval;
            Application.targetFrameRate = target;
        }

        /// <summary>Called by the settings screen, which asks for a confirmation afterwards.</summary>
        public static void ApplyDisplay(GameSettings settings)
        {
            IReadOnlyList<Resolution> available = Resolutions;
            int index = settings.Index(SettingId.Resolution) - 1;
            Resolution desktop = Screen.currentResolution;
            bool full = settings.IsOn(SettingId.Fullscreen);
            (int width, int height) = index >= 0 && index < available.Count ? (available[index].width, available[index].height)
                : full ? (desktop.width, desktop.height) : (Mathf.Min(1600, desktop.width), Mathf.Min(900, desktop.height));
            Screen.SetResolution(width, height, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
