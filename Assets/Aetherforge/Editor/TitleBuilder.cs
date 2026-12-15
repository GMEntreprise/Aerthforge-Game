using Aetherforge.Audio;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using Aetherforge.Title;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using static Aetherforge.EditorTools.Wiring;

namespace Aetherforge.EditorTools
{
    /// <summary>Title scene: a quiet stone courtyard where the character stands.</summary>
    internal static class TitleBuilder
    {
        private const string Village = Paths.Quaternius + "/Village/Models/", Props = Paths.Quaternius + "/Props/Models/", Nature = Paths.Quaternius + "/Nature/Models/";

        public static void Build()
        {
            Paths.EnsureFolder(Paths.Root + "/Scenes/Title");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bank = Paths.Require<SoundBank>(AudioSetup.BankPath);
            Courtyard(new GameObject("Courtyard").transform);
            Camera view = BuildCamera();
            PreviewStage stage = BuildStage(view);
            BuildAtmosphere();

            var document = new GameObject("Title", typeof(UIDocument)).GetComponent<UIDocument>();
            document.panelSettings = Paths.Require<PanelSettings>(ContentSetup.Panel);
            document.visualTreeAsset = Paths.Require<VisualTreeAsset>(Paths.Content + "/UI/Title.uxml");
            GraphicsApplier graphics = Wire(document.gameObject.AddComponent<GraphicsApplier>(), ("_camera", view), ("_sun", RenderSettings.sun));
            AudioSource sound = GameplayBuilder.Source(document.transform, "InterfaceSound", bank.Interface, 0f, 0.8f);
            foreach ((string name, string group, string clip, float volume) in new[] { ("Music", "Music", "Music_Brumeval", 0.4f), ("Wind", "Ambience", "Amb_Wind", 0.25f), ("Fountain", "Ambience", "Amb_Stream", 0.08f) })
            {
                AudioSource loop = GameplayBuilder.Source(document.transform, name, AudioSetup.Group(group), 0f, volume);
                loop.clip = AudioSetup.Clip(clip);
                loop.loop = loop.playOnAwake = true;
            }
            Wire(document.gameObject.AddComponent<TitleScreen>(), ("_assets", Paths.Require<GameAssets>(ContentSetup.Game)), ("_stage", stage), ("_graphics", graphics), ("_source", sound));
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Paths.Title);
        }

        private static GameObject Put(Transform root, string path, float x, float y, float z, float yaw, float scale = 1f) =>
            WorldBuilder.Place(path + ".fbx", root, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), scale);

        /// <summary>The camera looks towards -Z; walls are assembled behind the character.</summary>
        private static void Courtyard(Transform root)
        {
            for (int x = -5; x <= 5; x++)
                for (int z = -3; z <= 3; z++) Put(root, Village + "Floor_UnevenBrick", x * 2f, 0f, z * 2f, (x + z) % 2 == 0 ? 0f : 90f);
            for (int i = -5; i <= 5; i++)
            {
                if (i == 0) continue;
                bool window = i == -2 || i == 2;
                Put(root, Village + (window ? "Wall_UnevenBrick_Window_Wide_Round" : "Wall_UnevenBrick_Straight"), i * 2f, 0f, -4.2f, 0f);
                if (window) Put(root, Village + "Window_Wide_Round1", i * 2f, 0f, -4.2f, 0f);
            }
            Put(root, Village + "Wall_Arch", 0f, 0f, -4.2f, 0f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int z = 0; z < 3; z++) Put(root, Village + "Wall_Plaster_WoodGrid", side * 7.2f, 0f, -3.2f + z * 2f, side * -90f);
                Put(root, Props + "Banner_1", side * 2.05f, 2.35f, -4.02f, 0f);
                Put(root, Props + "CandleStick_Stand", side * 3.1f, 0f, -3.5f, 0f);
                Light flame = CharacterBuilder.Lamp(root, "Flame", LightType.Point, new Vector3(side * 3.1f, 1.9f, -3.2f), Vector3.zero, "#FFAE60", 2.2f, 5f);
                Wire(flame.gameObject.AddComponent<PulsingLight>(), ("_light", flame));
                Put(root, Village + "Prop_Vine1", side * 4.6f, 2.6f, -3.86f, 0f);
            }
            // Artisan corner on one side, garden on the other.
            Put(root, Props + "Workbench", -4.4f, 0f, -2.9f, 0f);
            Put(root, Props + "Book_Stack_1", -4.1f, 0.9f, -2.9f, 25f);
            Put(root, Props + "Shelf_Simple", -5.6f, 1.7f, -3.83f, 0f);
            Put(root, Props + "Anvil_Log", -5.9f, 0f, -1.7f, 40f);
            Put(root, Props + "Barrel", -6.3f, 0f, -3.2f, 0f);
            Put(root, Props + "Bench", 4.6f, 0f, -3.1f, 0f);
            Put(root, Props + "Vase_2", 6.2f, 0f, -3.2f, 0f);
            Put(root, Props + "Vase_4", 5.9f, 0f, -2.4f, 60f);
            foreach ((string plant, float x, float z, float scale) in new[] { ("Bush_Common_Flowers", 3.3f, -3.3f, 0.55f), ("Bush_Common", 6.5f, -1.8f, 0.7f), ("Fern_1", -4.9f, -3.6f, 0.22f), ("Flower_3_Group", 4.1f, -2.4f, 0.35f), ("Flower_4_Group", -2.5f, -3.75f, 0.2f) })
            {
                string real = WorldBuilder.RealisticPlant(plant);
                Put(root, real != null ? WorldBuilder.Vegetation + real : Nature + plant, x, 0f, z, x * 40f, real != null ? scale * 1.6f + 0.2f : scale);
            }
            foreach ((string tree, float x, float z, float scale) in new[] { ("CommonTree_1", -5.5f, -9f, 1f), ("CommonTree_3", 5.5f, -10f, 1.1f), ("CommonTree_2", 0.8f, -13f, 1.2f), ("CommonTree_1", 10f, -8f, 0.9f), ("CommonTree_3", -10.5f, -8f, 1f) })
                Put(root, WorldBuilder.Vegetation + WorldBuilder.RealisticPlant(tree), x, -0.1f, z, x * 33f, scale * 0.9f);
        }

        private static Camera BuildCamera()
        {
            var go = new GameObject("TitleCamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var view = go.GetComponent<Camera>();
            view.fieldOfView = 34f;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 400f;
            view.allowHDR = true;
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, 4.1f), Quaternion.Euler(2f, 180f, 0f));
            return view;
        }

        private static PreviewStage BuildStage(Camera view)
        {
            // One directional light only: the first one is the main light of the pipeline, whichever group is shown.
            var neutral = new GameObject("NeutralLight");
            CharacterBuilder.Lamp(neutral.transform, "Key", LightType.Spot, new Vector3(1.9f, 2.9f, 2.9f), Vector3.up, "#FFF1E0", 20f, 9f);
            CharacterBuilder.Lamp(neutral.transform, "Fill", LightType.Spot, new Vector3(-2.6f, 1.6f, 2.6f), Vector3.up, "#DCE6F6", 8f, 9f);
            CharacterBuilder.Lamp(neutral.transform, "Rim", LightType.Spot, new Vector3(-1.6f, 2.8f, -2.4f), Vector3.up, "#BBD2FF", 12f, 8f);
            var outdoor = new GameObject("OutdoorLight");
            CharacterBuilder.Lamp(outdoor.transform, "SunBounce", LightType.Point, new Vector3(2.4f, 0.8f, 2.4f), Vector3.up, "#FFD9A0", 2.2f, 6f);
            CharacterBuilder.Lamp(outdoor.transform, "SunEdge", LightType.Spot, new Vector3(2.6f, 3.6f, 1.6f), Vector3.up * 0.9f, "#FFDDAE", 42f, 10f);
            PreviewStage stage = CharacterBuilder.Stage(null, view, neutral, outdoor);
            var figure = new UnityEditor.SerializedObject(stage);
            figure.FindProperty("_figure").vector2Value = new Vector2(0.84f, 4.75f);
            figure.ApplyModifiedPropertiesWithoutUndo();
            return stage;
        }

        private static void BuildAtmosphere()
        {
            Light sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(38f, 152f, 0f);
            sun.color = MaterialLibrary.Hex("#FFD9A8");
            sun.intensity = 0.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = MaterialLibrary.Get("MI_Sky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = MaterialLibrary.Hex("#7E99C4").linear;
            RenderSettings.ambientEquatorColor = MaterialLibrary.Hex("#7C7F96").linear * 0.75f;
            RenderSettings.ambientGroundColor = MaterialLibrary.Hex("#5C4F42").linear * 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = MaterialLibrary.Hex("#9DB4CE");
            RenderSettings.fogDensity = 0.012f;
            var volume = new GameObject("PostProcessing", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Paths.Require<VolumeProfile>(Paths.Settings + "/Rendering/BrumevalVolume.asset");
            Transform effects = new GameObject("Effects").transform;
            EffectsBuilder.Motes(effects, new Vector3(0f, 1.8f, -1.6f), new Vector3(9f, 3.4f, 4f), 70, new Color(1f, 0.88f, 0.62f, 0.6f), new Vector2(0.012f, 0.03f));
            EffectsBuilder.Leaves(effects, new Vector3(1f, 4.5f, -3.5f), new Vector3(10f, 1f, 3f));
        }
    }
}
