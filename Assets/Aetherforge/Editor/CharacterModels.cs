using System.Collections.Generic;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The realistic characters one can play (Personnaliser, 17/12): Aubin and every rigged Tripo character of
    /// Content/Characters/Tripo. Adding one is a data step: drop the converted folder there and rebuild; the
    /// "body.model" choice, its pre-rendered picture and its body in the character views follow.
    /// Kept apart from CharacterContent: AddModelField only appends its own field to the library.
    /// </summary>
    internal static class CharacterModels
    {
        public const string AubinId = "aubin";

        /// <summary>Converted but not offered. Empty since the black blacksmith was re-exported standing (animation-2.0).</summary>
        public static readonly string[] Blocked = { };

        /// <summary>The user's PNJ folder (animation-2.0/PNJ): Béthel's guards and townsfolk, not offered as player looks.</summary>
        public static readonly string[] ResidentsOnly = { "GuardKnight", "GuardFemale", "Fisherman", "MiddleAgedMan" };

        public static IEnumerable<(string id, string label, string model)> All()
        {
            yield return (AubinId, "look.model.aubin", AubinBuilder.TripoModel);
            foreach (string name in TripoCharacters.Names.Except(Blocked).Except(ResidentsOnly))
                if (AssetDatabase.LoadAssetAtPath<GameObject>(TripoCharacters.Model(name)) != null)
                    yield return (Id(name), "look.model." + Id(name), TripoCharacters.Model(name));
        }

        public static string Id(string name) => string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

        /// <summary>Adds or refreshes the "body.model" field of the library, with a picture per model.</summary>
        public static void AddModelField()
        {
            var library = Paths.Require<CharacterLibrary>(CharacterContent.Library);
            var serialized = new SerializedObject(library);
            SerializedProperty fields = serialized.FindProperty("_fields");
            int at = -1;
            for (int i = 0; i < fields.arraySize; i++)
                if (fields.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue == Looks.Model) at = i;
            if (at < 0)
            {
                at = fields.arraySize;
                fields.arraySize++;
            }
            SerializedProperty field = fields.GetArrayElementAtIndex(at);
            field.FindPropertyRelative("Id").stringValue = Looks.Model;
            field.FindPropertyRelative("LabelKey").stringValue = "look.model";
            field.FindPropertyRelative("Category").enumValueIndex = (int)AppearanceCategory.Identity;
            field.FindPropertyRelative("Control").enumValueIndex = (int)AppearanceControl.Cards;
            field.FindPropertyRelative("Default").stringValue = AubinId;
            (string id, string label, string model)[] models = All().ToArray();
            SerializedProperty options = field.FindPropertyRelative("Options");
            options.arraySize = models.Length;
            for (int i = 0; i < models.Length; i++)
            {
                SerializedProperty option = options.GetArrayElementAtIndex(i);
                option.FindPropertyRelative("Id").stringValue = models[i].id;
                option.FindPropertyRelative("LabelKey").stringValue = models[i].label;
                option.FindPropertyRelative("Colour").colorValue = Color.white;
                option.FindPropertyRelative("Thumbnail").objectReferenceValue = Thumbnail(models[i].id, models[i].model);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        public const string WeaponsAsset = Paths.Settings + "/StartingWeapons.asset";

        /// <summary>The weapon item's description (FR, EN); Spanish in SpanishTexts.</summary>
        public static (string fr, string en) WeaponText(string kind)
        {
            switch (kind)
            {
                case "epee": return ("Une lame droite, équilibrée pour la taille et l'estoc.", "A straight blade, balanced to cut and thrust.");
                case "dague": return ("Courte et sûre, elle dégage quand l'adversaire serre de près.", "Short and sure, it frees you when a foe closes in.");
                case "hache": return ("Un fer lourd sur un manche de frêne : elle brise les gardes.", "A heavy head on an ash haft: it breaks guards.");
                case "lance": return ("Elle tient l'adversaire à distance.", "It keeps the enemy at a distance.");
                case "arc": return ("Tendu au matin, il porte loin et juste.", "Strung in the morning, it shoots far and true.");
                default: return ("Porté au bras gauche, il arrête les coups de face.", "Worn on the left arm, it stops blows from the front.");
            }
        }

        /// <summary>The starting weapons (Documentation/Assets/ARMES.csv): id, converted prop, kind, grip.</summary>
        public static readonly (string id, string prop, string kind, float grip)[] Weapons =
        {
            ("longsword", "Weapon_Longsword", "epee", 0.12f), ("short_sword", "Weapon_ShortSword", "epee", 0.14f),
            ("dagger", "Weapon_Dagger", "dague", 0.2f), ("axe", "Weapon_Axe", "hache", 0.18f), ("spear", "Weapon_Spear", "lance", 0.4f),
            ("longbow", "Weapon_Longbow", "arc", 0.5f), ("recurve_bow", "Weapon_RecurveBow", "arc", 0.5f),
            ("round_shield", "Weapon_RoundShield", "bouclier", 0.5f), ("kite_shield", "Weapon_KiteShield", "bouclier", 0.5f)
        };

        /// <summary>The StartingWeapons asset (a prefab per weapon, with its material) and the "start.weapon" field.</summary>
        public static void AddWeaponField()
        {
            var weapons = Paths.LoadOrCreate(WeaponsAsset, ScriptableObject.CreateInstance<StartingWeapons>);
            var entries = new List<StartingWeapons.Entry>();
            foreach ((string id, string prop, string kind, float grip) in Weapons)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(TripoProps.Model(prop)) == null) continue;
                string path = TripoProps.Folder + prop + "/" + prop + ".prefab";
                var holder = new GameObject(prop);
                GameObject placed = TripoProps.Place(prop, holder.transform, Vector3.zero, Quaternion.identity, "Model");
                foreach (Collider c in placed.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(holder, path);
                Object.DestroyImmediate(holder);
                WeaponGripAnalysis.Result hold = WeaponGripAnalysis.Analyse(prefab, kind);
                entries.Add(new StartingWeapons.Entry
                {
                    Id = id, Kind = kind, Prefab = prefab, Grip = grip,
                    Hand = hold.Hand, GripPosition = hold.Position, GripRotation = hold.Rotation, Radius = hold.Radius
                });
            }
            weapons.Weapons = entries.ToArray();
            EditorUtility.SetDirty(weapons);

            var library = Paths.Require<CharacterLibrary>(CharacterContent.Library);
            var serialized = new SerializedObject(library);
            SerializedProperty fields = serialized.FindProperty("_fields");
            int at = -1;
            for (int i = 0; i < fields.arraySize; i++)
                if (fields.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue == Looks.Weapon) at = i;
            if (at < 0)
            {
                at = fields.arraySize;
                fields.arraySize++;
            }
            SerializedProperty field = fields.GetArrayElementAtIndex(at);
            field.FindPropertyRelative("Id").stringValue = Looks.Weapon;
            field.FindPropertyRelative("LabelKey").stringValue = "look.weapon";
            field.FindPropertyRelative("Category").enumValueIndex = (int)AppearanceCategory.Identity;
            field.FindPropertyRelative("Control").enumValueIndex = (int)AppearanceControl.Cards;
            field.FindPropertyRelative("Default").stringValue = Looks.None;
            SerializedProperty options = field.FindPropertyRelative("Options");
            options.arraySize = entries.Count + 1;
            for (int i = 0; i <= entries.Count; i++)
            {
                string id = i == 0 ? Looks.None : entries[i - 1].Id;
                SerializedProperty option = options.GetArrayElementAtIndex(i);
                option.FindPropertyRelative("Id").stringValue = id;
                option.FindPropertyRelative("LabelKey").stringValue = "look.weapon." + id;
                option.FindPropertyRelative("Colour").colorValue = Color.white;
                option.FindPropertyRelative("Thumbnail").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(Paths.Generated + "/Thumbnails/weapon_" + id + ".png");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Aetherforge/Animation/Régénérer les portraits du catalogue")]
        public static void RefreshPortraits()
        {
            foreach (var (id, _, model) in All()) Thumbnail(id, model, refresh: true);
        }

        internal static Animator EvaluatePortraitRest(GameObject body)
        {
            Animator animator = body.GetComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AubinBuilder.Override) as RuntimeAnimatorController
                ?? Paths.Require<RuntimeAnimatorController>(ContentSetup.Animator);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.SetBool("Grounded", true);
            animator.SetFloat("Speed", 0f);
            animator.Play("Base Layer.Locomotion", 0, 0.13f);
            animator.Update(0f);
            return animator;
        }

        internal static Vector3 PortraitForward(Animator rig)
        {
            Vector3 right = rig.GetBoneTransform(HumanBodyBones.RightUpperLeg).position
                - rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            return Vector3.Cross(right, Vector3.up).normalized;
        }

        /// <summary>A 256 px portrait in the studio light, at rest (Idle_17), saved beside the model once.</summary>
        private static Texture2D Thumbnail(string id, string model, bool refresh = false)
        {
            string path = Paths.Generated + "/Thumbnails/model_" + id + ".png";
            if (!refresh && AssetDatabase.LoadAssetAtPath<Texture2D>(path) is Texture2D existing) return existing;
            Paths.EnsureFolder(Paths.Generated + "/Thumbnails");
            var root = new GameObject("ThumbnailStage");
            try
            {
                var body = (GameObject)Object.Instantiate(Paths.Require<GameObject>(model), root.transform);
                Animator rig = EvaluatePortraitRest(body);
                Vector3 direction = Quaternion.Euler(0f, 20f, 0f) * PortraitForward(rig);
                Vector3 head = rig.GetBoneTransform(HumanBodyBones.Head).position;
                Vector3 feet = (rig.GetBoneTransform(HumanBodyBones.LeftFoot).position
                    + rig.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
                float height = Mathf.Max(head.y - feet.y + 0.34f, 1.65f);
                Vector3 target = Vector3.Lerp(feet, head, 0.52f) + Vector3.up * 0.04f;
                var light = new GameObject("Key", typeof(Light)).GetComponent<Light>();
                light.transform.SetParent(root.transform);
                light.type = LightType.Directional;
                light.intensity = 1.4f;
                light.color = new Color(1f, 0.96f, 0.9f);
                light.transform.rotation = Quaternion.LookRotation(-direction - Vector3.up * 0.55f + Vector3.Cross(direction, Vector3.up) * 0.35f);
                var camera = new GameObject("Lens", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.07f, 0.09f, 0.15f, 1f);
                camera.fieldOfView = 22f;
                camera.transform.position = target + direction * (height * 3.03f);
                camera.transform.LookAt(target);
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                var texture = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                var image = new Texture2D(256, 256, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                RenderTexture.active = null;
                camera.targetTexture = null;
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
                texture.Release();
                Object.DestroyImmediate(texture);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
