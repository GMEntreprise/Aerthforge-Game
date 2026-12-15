using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Phase 2.8.2 character lab: an isolated scene where the current player body and the realistic MPFB candidate
    /// (Tools/Blender/build_human_candidate.py) stand side by side under the same sky, driven by the game's own
    /// animator. Nothing in Brumeval changes.
    /// </summary>
    internal static class CharacterLabBuilder
    {
        public const string Scene = Paths.Root + "/Scenes/Lab/CharacterLab.unity";
        public const string Candidate = Paths.Content + "/Characters/Human/Candidate.fbx";
        private const string Textures = Paths.Content + "/Characters/Human/Textures/";

        public static void Build()
        {
            MaterialLibrary.Build();
            ConfigureCandidate();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.1f;
            sun.color = new Color(1f, 0.92f, 0.82f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = MaterialLibrary.Get("MI_Sky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.55f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.25f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Get("MI_Brick");

            // The current player is compared through its in-game captures (VisualQA/Aubin): its modular body needs the
            // game's dressing code, which the lab does not run.
            Stand(Candidate, "Candidate", new Vector3(-0.75f, 0f, 0f));
            // Aubin V2 (phase 2.8.3C), the validation prefab, beside the 2.8.2 candidate.
            AubinBuilder.Build();
            var aubin = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(AubinBuilder.Prefab));
            aubin.transform.SetPositionAndRotation(new Vector3(0.75f, 0f, 0f), Quaternion.identity);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(AubinBuilder.TripoPrefab) != null)
            {
                var tripo = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(AubinBuilder.TripoPrefab));
                tripo.transform.SetPositionAndRotation(new Vector3(2.25f, 0f, 0f), Quaternion.identity);
            }

            var camera = new GameObject("LabCamera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 30f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -4.6f), Quaternion.Euler(4f, 0f, 0f));
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;

            Paths.EnsureFolder(System.IO.Path.GetDirectoryName(Scene).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, Scene);
            // Not in the build list: the game ships the title and the valley only (Validation). Tests load it by path.
        }

        private static void Stand(string model, string name, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(model));
            go.name = name;
            go.transform.SetPositionAndRotation(position, Quaternion.identity); // the exported candidate faces -Z, towards the lab camera
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.gameObject.SetActive(true);
            var animator = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            animator.runtimeAnimatorController = Paths.Require<AnimatorController>(ContentSetup.Animator);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        /// <summary>Humanoid import of the candidate, with project materials for skin, eyes, hair and brows.</summary>
        private static void ConfigureCandidate()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Candidate);
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Textures.TrimEnd('/') }))
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (texture.alphaIsTransparency && texture.maxTextureSize == 2048) continue;
                texture.alphaIsTransparency = true;
                texture.mipMapsPreserveCoverage = AssetDatabase.GUIDToAssetPath(guid).Contains("eye") && !AssetDatabase.GUIDToAssetPath(guid).Contains("brown_eye");
                texture.alphaTestReferenceValue = 0.4f;
                texture.maxTextureSize = 2048;
                texture.SaveAndReimport();
            }
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (Material embedded in AssetDatabase.LoadAllAssetsAtPath(Candidate).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(embedded), MaterialFor(embedded.name));
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Candidate).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman || !avatar.isValid) throw new System.InvalidOperationException("The candidate did not map to a valid humanoid avatar");
        }

        private static Material MaterialFor(string embedded)
        {
            string key = embedded.ToLowerInvariant();
            if (key.Contains("body")) return Skin();
            // Clothing (MakeHuman CC0 garments) wears photographed cloth and leather, dyed for the apprentice of Bethel.
            if (key.Contains("sweater") || key.Contains("shirt")) return Cloth("HU_Tunic", "rough_linen", "#33476F", 7f);
            if (key.Contains("pants")) return Cloth("HU_Trousers", "rough_linen", "#6B5640", 7f);
            if (key.Contains("boot") || key.Contains("belt") || key.Contains("glove")) return Cloth("HU_Leather", "brown_leather", "#8A6A52", 3f);
            if (key.Contains("low-poly") || key.Contains("high-poly")) return Lit("HU_Eyes", "brown_eye", 0.85f, false);
            if (key.Contains("eyebrow")) return Lit("HU_Eyebrows", "eyebrow001", 0.2f, true);
            if (key.Contains("eyelash")) return Lit("HU_Eyelashes", "eyelashes01", 0.2f, true);
            if (key.Contains("short02") || key.Contains("hair")) return Lit("HU_Hair", "short02_diffuse", 0.32f, true);
            if (key.Contains("teeth")) return Lit("HU_Teeth", "teeth", 0.5f, false);
            return Lit("HU_Tongue", "tongue01_diffuse", 0.55f, false);
        }

        private static Material Cloth(string name, string scan, string tint, float tiling)
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () => new Material(Shader.Find("Aetherforge/Surface")));
            (Texture2D albedo, Texture2D normal, Texture2D orm) = MaterialLibrary.Scan(scan);
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_OrmMap", orm);
            m.SetColor("_BaseColor", MaterialLibrary.Hex(tint));
            m.SetFloat("_Roughness", 1f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Occlusion", 1f);
            m.SetFloat("_Variation", 0f);
            m.SetFloat("_Moss", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Skin()
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/HU_Skin.mat", () => new Material(Shader.Find("Aetherforge/Character")));
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + "young_lightskinned_male_diffuse.png"));
            m.SetFloat("_Roughness", 0.72f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Scatter", 0.32f);
            m.SetFloat("_Rim", 0.12f);
            m.SetFloat("_Occlusion", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Lit(string name, string texture, float smoothness, bool cutout)
        {
            Material m = Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.SetTexture("_BaseMap", Paths.Require<Texture2D>(Textures + texture + ".png"));
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.4f);
            m.SetFloat("_Cull", cutout ? 0f : 2f);
            if (cutout) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = cutout ? (int)RenderQueue.AlphaTest : -1;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
