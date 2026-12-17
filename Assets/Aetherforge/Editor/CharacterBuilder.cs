using System.Collections.Generic;
using System.Linq;
using Aetherforge.Character;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static Aetherforge.EditorTools.Wiring;

namespace Aetherforge.EditorTools
{
    /// <summary>Assembles the two modular bodies into one dressable character: used by the player, Elwen and the menus.</summary>
    internal static class CharacterBuilder
    {
        /// <param name="model">3.1F: a resident wearing one rigged Tripo character (TripoCharacters name) instead of the modular body.</param>
        public static CharacterView Build(Transform parent, string name, int layer, bool placement, string model = null)
        {
            var view = new GameObject(name).transform;
            view.SetParent(parent, false);
            view.localRotation = Quaternion.Euler(0f, 180f, 0f); // The humanoid clips face -Z.
            CharacterBody broad = Body(view, ModelImport.BroadBody, "Broad", layer, placement), slight = Body(view, ModelImport.SlightBody, "Slight", layer, placement);
            // The player also wears the realistic Aubin (phase 2.8.3C), built from the Tripo generation; so does the
            // mirror of the menus and the book (17/12: they showed the old modular character), the creator choosing.
            bool aubin = layer == ProjectSetup.PlayerLayer || layer == ProjectSetup.PreviewLayer;
            CharacterBody realistic = model != null && AssetDatabase.LoadAssetAtPath<GameObject>(TripoCharacters.Model(model)) != null
                ? Body(view, TripoCharacters.Model(model), "Realistic", layer, placement, modular: false)
                : aubin && AssetDatabase.LoadAssetAtPath<GameObject>(AubinBuilder.TripoModel) != null
                ? Body(view, AubinBuilder.TripoModel, "Realistic", layer, placement, modular: false) : null;
            CharacterView built = Wire(view.gameObject.AddComponent<CharacterView>(), ("_library", Paths.Require<CharacterLibrary>(CharacterContent.Library)), ("_broad", broad), ("_slight", slight));
            if (realistic != null) Wire(built, ("_realistic", realistic));
            if (realistic != null && model == null) Models(view, built, layer, placement);
            Wire(view.gameObject.AddComponent<CharacterFace>(), ("_view", built));
            return built;
        }

        /// <summary>The other realistic characters of the catalogue (CharacterModels), one body each, chosen by "body.model".</summary>
        private static void Models(Transform view, CharacterView built, int layer, bool placement)
        {
            var bodies = new List<CharacterBody>();
            var ids = new List<string>();
            foreach ((string id, string _, string model) in CharacterModels.All())
            {
                if (id == CharacterModels.AubinId) continue;
                bodies.Add(Body(view, model, "Model_" + id, layer, placement, modular: false));
                ids.Add(id);
            }
            Wire(built, ("_models", bodies.ToArray()), ("_modelIds", ids.ToArray()));
        }

        private static CharacterBody Body(Transform parent, string model, string name, int layer, bool placement, bool modular = true)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Require<GameObject>(model), parent);
            body.name = name;
            foreach (Transform part in body.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
            SkinnedMeshRenderer[] parts = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(p => p.name).ToArray();
            foreach (SkinnedMeshRenderer part in parts) part.updateWhenOffscreen = false;
            var animator = body.GetComponent<Animator>();
            // The realistic Aubin plays his own clips (AubinBuilder.Override) where the game's controller allows it.
            RuntimeAnimatorController own = !modular ? AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AubinBuilder.Override) : null;
            animator.runtimeAnimatorController = own != null ? own : Paths.Require<AnimatorController>(ContentSetup.Animator);
            animator.applyRootMotion = false;
            // The player's steps are heard and placed even when a wall hides them.
            // Residents are moved by script, not by their animation: off screen, nothing needs evaluating at all.
            animator.cullingMode = layer == ProjectSetup.PlayerLayer ? AnimatorCullingMode.AlwaysAnimate
                : layer == ProjectSetup.PreviewLayer ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullCompletely;
            if (placement) body.AddComponent<BodyPlacement>();
            if (modular) Springs(body);
            CharacterBody result = Wire(body.AddComponent<CharacterBody>(), ("_parts", parts));
            body.SetActive(false);
            return result;
        }

        private static void Springs(GameObject body)
        {
            Dictionary<string, Transform> bones = body.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Transform[] Bones(params string[] names) => names.Select(n => bones[n]).ToArray();
            var springs = new SerializedObject(body.AddComponent<SpringChains>());
            SerializedProperty chains = springs.FindProperty("_chains"), obstacles = springs.FindProperty("_obstacles");
            (Transform[] bones, float stiffness, float drag, float gravity, float wind, float swing)[] authored =
            {
                (Bones("scarf_l_01", "scarf_l_02", "scarf_l_03"), 0.035f, 0.07f, 5f, 1f, 50f), (Bones("scarf_r_01", "scarf_r_02", "scarf_r_03"), 0.045f, 0.08f, 5f, 0.85f, 50f),
                (Bones("hair_01", "hair_02", "hair_03"), 0.10f, 0.14f, 3f, 0.45f, 32f), (Bones("satchel"), 0.16f, 0.12f, 6f, 0.05f, 18f)
            };
            chains.arraySize = authored.Length;
            for (int i = 0; i < authored.Length; i++)
            {
                SerializedProperty chain = chains.GetArrayElementAtIndex(i), list = chain.FindPropertyRelative("Bones");
                list.arraySize = authored[i].bones.Length;
                for (int b = 0; b < authored[i].bones.Length; b++) list.GetArrayElementAtIndex(b).objectReferenceValue = authored[i].bones[b];
                chain.FindPropertyRelative("Stiffness").floatValue = authored[i].stiffness;
                chain.FindPropertyRelative("Drag").floatValue = authored[i].drag;
                chain.FindPropertyRelative("Gravity").floatValue = authored[i].gravity;
                chain.FindPropertyRelative("Wind").floatValue = authored[i].wind;
                chain.FindPropertyRelative("MaxSwing").floatValue = authored[i].swing;
            }
            (string bone, float radius)[] volumes = { ("spine_03", 0.155f), ("spine_01", 0.145f), ("pelvis", 0.15f), ("Head", 0.11f) };
            obstacles.arraySize = volumes.Length;
            for (int i = 0; i < volumes.Length; i++)
            {
                SerializedProperty obstacle = obstacles.GetArrayElementAtIndex(i);
                obstacle.FindPropertyRelative("Bone").objectReferenceValue = bones[volumes[i].bone];
                obstacle.FindPropertyRelative("Offset").vector3Value = volumes[i].bone == "Head" ? new Vector3(0f, 0.07f, 0f) : Vector3.zero;
                obstacle.FindPropertyRelative("Radius").floatValue = volumes[i].radius;
            }
            springs.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Turntable, camera and lights that show a character in a menu.</summary>
        public static Aetherforge.Presentation.PreviewStage Stage(Transform parent, Camera camera, params GameObject[] lights)
        {
            var stage = new GameObject("PreviewStage").transform;
            stage.SetParent(parent, false);
            Transform table = new GameObject("Turntable").transform;
            table.SetParent(stage, false);
            CharacterView view = Build(table, "Character", ProjectSetup.PreviewLayer, true);
            foreach (GameObject light in lights)
            {
                light.transform.SetParent(stage, false);
                light.SetActive(light == lights[0]);
            }
            var component = stage.gameObject.AddComponent<Aetherforge.Presentation.PreviewStage>();
            Wire(component, ("_camera", camera), ("_view", view), ("_turntable", table), ("_lights", lights));
            StageWeapon(component.gameObject, view);
            return component;
        }

        /// <summary>The weapons of the main and off hand slots, on the player or in the inventory's mirror (3.2 §4).</summary>
        public static void EquippedWeapons(CharacterView view, bool drawn)
        {
            var weapons = AssetDatabase.LoadAssetAtPath<StartingWeapons>(CharacterModels.WeaponsAsset);
            if (weapons == null) return;
            Wire(view.gameObject.AddComponent<EquippedWeapons>(), ("_view", view), ("_weapons", weapons), ("_drawn", drawn ? 1 : 0));
        }

        /// <summary>The chosen starting weapon in the hand of the preview (Personnaliser, 17/12).</summary>
        private static void StageWeapon(GameObject stage, CharacterView view)
        {
            var weapons = AssetDatabase.LoadAssetAtPath<StartingWeapons>(CharacterModels.WeaponsAsset);
            if (weapons == null) return;
            Wire(stage.AddComponent<Aetherforge.Presentation.PreviewWeapon>(), ("_view", view), ("_weapons", weapons));
        }

        public static Light Lamp(Transform parent, string name, LightType type, Vector3 position, Vector3 target, string colour, float intensity, float range = 10f)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.transform.localRotation = Quaternion.LookRotation(target - position);
            light.type = type;
            light.color = MaterialLibrary.Hex(colour);
            light.intensity = intensity;
            light.range = range;
            if (type == LightType.Spot)
            {
                light.spotAngle = 70f;
                light.innerSpotAngle = 35f;
            }
            return light;
        }
    }
}
