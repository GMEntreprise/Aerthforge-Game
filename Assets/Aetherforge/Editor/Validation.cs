using System.Collections.Generic;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Interaction;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using Aetherforge.Session;
using Aetherforge.Settings;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherforge.EditorTools
{
    /// <summary>Checks shared by the Setup menu and the automated tests. Each returns the problems found.</summary>
    public static class Validation
    {
        public static List<string> Project()
        {
            var problems = new List<string>();
            if (PlayerSettings.colorSpace != ColorSpace.Linear) problems.Add("Colour space must be Linear");
            if (GraphicsSettings.defaultRenderPipeline == null) problems.Add("No render pipeline is assigned");
            if (!QualitySettings.names.SequenceEqual(new[] { "Low", "Medium", "High" })) problems.Add("Quality levels are " + string.Join(", ", QualitySettings.names));
            for (int i = 0; i < QualitySettings.count; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) == null) problems.Add("Quality level " + i + " has no pipeline asset");
            foreach ((int layer, string name) in new[] { (ProjectSetup.InteractableLayer, "Interactable"), (ProjectSetup.PlayerLayer, "Player"), (ProjectSetup.FoliageLayer, "Foliage"), (ProjectSetup.PropsLayer, "Props"), (ProjectSetup.PreviewLayer, "Preview") })
                if (LayerMask.LayerToName(layer) != name) problems.Add("Layer " + layer + " should be " + name);
            if (!EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(new[] { Paths.Title, Paths.Scene })) problems.Add("The build must start with the title screen, then Brumeval");
            return problems;
        }

        /// <summary>Every French line has an English and a Spanish line, written for that language.</summary>
        public static IEnumerable<string> Translations()
        {
            var village = new HashSet<string>(GameTexts.Village.Select(v => v.key).Concat(WorldContent.Texts.Select(v => v.key)).Concat(LifeTexts.Texts.Select(v => v.key)));
            foreach (string key in Keys(ContentSetup.French))
            {
                if (SpanishTexts.Of(key) == null && !village.Contains(key)) yield return "No Spanish text for " + key;
            }
            var english = new HashSet<string>(Keys(ContentSetup.English));
            var spanish = new HashSet<string>(Keys(ContentSetup.Spanish));
            foreach (string key in Keys(ContentSetup.French))
            {
                if (!english.Contains(key)) yield return "No English text for " + key;
                if (!spanish.Contains(key)) yield return "Spanish table lacks " + key;
            }
        }

        private static IEnumerable<string> Keys(string table)
        {
            SerializedProperty entries = new SerializedObject(Paths.Require<Localization.TextTable>(table)).FindProperty("_entries");
            for (int i = 0; i < entries.arraySize; i++) yield return entries.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue;
        }

        public static List<string> Content()
        {
            var problems = new List<string>();
            problems.AddRange(Paths.Require<PlayerMovementConfig>(ContentSetup.Movement).Settings.Validate());
            problems.AddRange(Translations());

            var items = new SerializedObject(Paths.Require<ItemCatalogAsset>(ContentSetup.Items));
            Paths.Require<ItemCatalogAsset>(ContentSetup.Items).Build();
            HashSet<string> french = Keys(ContentSetup.French, problems), english = Keys(ContentSetup.English, problems);
            foreach (string key in french.Except(english)) problems.Add("English text missing: " + key);
            foreach (string key in english.Except(french)) problems.Add("French text missing: " + key);
            SerializedProperty list = items.FindProperty("_items");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                foreach (string field in new[] { "NameKey", "DescriptionKey", "LoreKey" })
                    if (!french.Contains(item.FindPropertyRelative(field).stringValue)) problems.Add("Unknown text " + item.FindPropertyRelative(field).stringValue);
                if (item.FindPropertyRelative("Icon").objectReferenceValue == null) problems.Add("No icon for " + item.FindPropertyRelative("Id").stringValue);
            }

            var bank = Paths.Require<SoundBank>(AudioSetup.BankPath);
            foreach (string field in new[] { "Mixer", "Effects", "Interface", "Discover", "Gather", "Collect", "Open", "Close", "Confirm", "Denied", "Equip", "Unequip", "QuestUpdated", "QuestCompleted", "Talk" })
                if (new SerializedObject(bank).FindProperty(field).objectReferenceValue == null) problems.Add("Sound bank has no " + field);
            foreach (GroundSurface surface in System.Enum.GetValues(typeof(GroundSurface)))
                if (bank.StepsFor(surface).Length < 2 || bank.StepsFor(surface).Any(c => c == null)) problems.Add("Footsteps incomplete for " + surface);
            Adventure(Paths.Require<GameAssets>(ContentSetup.Game), french, problems);
            return problems;
        }

        /// <summary>Appearance options, garments, quests, dialogue and settings all have to name things that exist.</summary>
        private static void Adventure(GameAssets assets, HashSet<string> texts, List<string> problems)
        {
            void Text(string key) { if (!texts.Contains(key)) problems.Add("Unknown text " + key); }
            CharacterLibrary library = assets.Characters;
            ItemCatalog catalog = assets.Items.Build();
            foreach (LookField field in library.Fields)
            {
                Text(field.LabelKey);
                foreach (LookOption option in field.Options) Text(option.LabelKey);
            }
            foreach (LookPreset preset in library.Presets)
            {
                Text(preset.LabelKey);
                Appearance look = library.Apply(preset);
                foreach (string value in preset.Values)
                    if (look[value.Split('=')[0]] != value.Split('=')[1]) problems.Add("Preset " + preset.LabelKey + " has no effect for " + value);
            }
            foreach (string model in new[] { ModelImport.BroadBody, ModelImport.SlightBody })
            {
                var parts = new HashSet<string>(Paths.Require<GameObject>(model).GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.name));
                foreach (Garment garment in library.Garments)
                    foreach (string part in garment.Parts.Concat(garment.Reveals).Concat(garment.Hides).Concat(garment.HidesOnSlight))
                        if (!parts.Contains(part)) problems.Add(model + " has no part " + part);
                foreach (LookOption hair in library.Fields.First(f => f.Id == Looks.Hair).Options)
                    if (hair.Id != "bald" && !parts.Contains("Hair_" + char.ToUpperInvariant(hair.Id[0]) + hair.Id.Substring(1))) problems.Add(model + " has no hairstyle " + hair.Id);
            }
            foreach (ItemDefinition item in catalog.All)
                if (!(item.Slot is EquipmentSlot hand && !Looks.IsGarment(hand)) && item.Slot.HasValue != (library.GarmentOf(item.Id) != null))
                    problems.Add("Wearable and visual disagree for " + item.Id);
            foreach (Domain.Quests.QuestDefinition quest in assets.BuildQuests())
            {
                if (!catalog.TryGet(quest.Required.Item, out _) || !catalog.TryGet(quest.Reward.Item, out _)) problems.Add("Quest " + quest.Id + " names an unknown item");
                foreach (string suffix in new[] { ".title", ".summary", ".step.Explore", ".step.Collect", ".step.Return" }) Text(quest.Id + suffix);
            }
            foreach (Domain.Dialogue.DialogueNode node in assets.BuildGuardianDialogue().Nodes)
            {
                Text(node.TextKey);
                foreach (Domain.Dialogue.DialogueChoice choice in node.Choices) Text(choice.TextKey);
            }
            foreach (SettingDefinition setting in SettingsCatalog.All)
            {
                Text(setting.LabelKey);
                foreach (string choice in setting.Choices ?? System.Array.Empty<string>()) Text(choice);
            }
        }

        /// <summary>Validates the title scene, which must be open.</summary>
        public static List<string> TitleScene()
        {
            var problems = new List<string>();
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (!(renderer is ParticleSystemRenderer) && renderer.sharedMaterials.Any(m => m == null)) problems.Add("Missing material on " + renderer.name);
            Single<Camera>(problems);
            Single<AudioListener>(problems);
            Single<Title.TitleScreen>(problems);
            if (Object.FindObjectsByType<PlayerMotor>(FindObjectsInactive.Include).Length > 0) problems.Add("The title screen must not contain a player");
            return problems;
        }

        /// <summary>Validates the valley, which must be open.</summary>
        /// <summary>
        /// Every resident's places exist and every walk between two steps of its day is a clear straight line:
        /// residents walk without path finding, so a blocked leg would make them give up at each round.
        /// </summary>
        public static IEnumerable<string> Routines()
        {
            var spots = Object.FindObjectsByType<World.ResidentSpot>(FindObjectsInactive.Include).ToDictionary(s => s.Id, s => s.Position);
            foreach (Seat seat in Object.FindObjectsByType<Seat>(FindObjectsInactive.Include)) spots[seat.Id] = seat.Approach;
            int solid = (1 << 0) | (1 << ProjectSetup.PropsLayer);
            Physics.SyncTransforms();
            foreach (World.VillageResident resident in Object.FindObjectsByType<World.VillageResident>(FindObjectsInactive.Include))
            {
                SerializedProperty steps = new SerializedObject(resident).FindProperty("_steps");
                var points = new List<(string id, Vector3 position)>();
                for (int i = 0; i < steps.arraySize; i++)
                {
                    SerializedProperty step = steps.GetArrayElementAtIndex(i);
                    string spot = step.FindPropertyRelative("Spot").stringValue;
                    SerializedProperty via = step.FindPropertyRelative("Via");
                    for (int v = 0; v < via.arraySize; v++)
                    {
                        Vector2 p = via.GetArrayElementAtIndex(v).vector2Value;
                        points.Add((spot + " via " + v, new Vector3(p.x, 0f, p.y)));
                    }
                    if (!spots.TryGetValue(spot, out Vector3 position)) yield return resident.Id + " goes to unknown place " + spot;
                    else points.Add((spot, position));
                }
                for (int i = 0; i < points.Count; i++)
                {
                    (string fromId, Vector3 from) = points[i];
                    (string toId, Vector3 to) = points[(i + 1) % points.Count];
                    int count = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 0.5f));
                    for (int k = 0; k <= count; k++)
                    {
                        Vector3 p = Vector3.Lerp(from, to, (float)k / count);
                        p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
                        foreach (Collider hit in Physics.OverlapSphere(p + Vector3.up * 0.65f, 0.3f, solid, QueryTriggerInteraction.Ignore))
                            if (!(hit is TerrainCollider))
                            {
                                yield return $"{resident.Id}: {fromId} → {toId} blocked by {hit.name} at {p}";
                                k = count + 1;
                                break;
                            }
                    }
                }
            }
        }

        public static List<string> Scene()
        {
            var problems = new List<string>();
            problems.AddRange(Routines());
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (Transform t in all)
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) problems.Add("Missing script on " + t.name);
                foreach (MonoBehaviour behaviour in t.GetComponents<MonoBehaviour>())
                    if (behaviour != null && behaviour.GetType().Namespace?.StartsWith("Aetherforge") == true) CheckReferences(behaviour, problems);
            }
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (!(renderer is ParticleSystemRenderer) && renderer.sharedMaterials.Any(m => m == null)) problems.Add("Missing material on " + renderer.name);

            int screens = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Count(c => c.targetTexture == null);
            if (screens != 1) problems.Add("Expected one camera on screen, found " + screens);
            Single<AudioListener>(problems);
            Single<CinemachineCamera>(problems);
            Single<PlayerMotor>(problems);
            Single<Terrain>(problems);

            Physics.SyncTransforms();
            foreach (Collider collider in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                // Imported models carry internal scales: a badly sized box silently blocks the whole village.
                if (collider is TerrainCollider || collider.gameObject.layer == 2) continue;
                if (collider.bounds.size.magnitude > 30f) problems.Add("Oversized collider on " + collider.name + ": " + collider.bounds.size);
            }
            foreach (IGrouping<string, ResourcePickup> group in Object.FindObjectsByType<ResourcePickup>(FindObjectsInactive.Include).GroupBy(p => new SerializedObject(p).FindProperty("_nodeId").stringValue))
                if (group.Count() > 1) problems.Add("Duplicate resource id " + group.Key);
            return problems;
        }

        private static void Single<T>(List<string> problems) where T : Component
        {
            int count = Object.FindObjectsByType<T>(FindObjectsInactive.Include).Length;
            if (count != 1) problems.Add("Expected one " + typeof(T).Name + ", found " + count);
        }

        private static void CheckReferences(MonoBehaviour behaviour, List<string> problems)
        {
            SerializedProperty property = new SerializedObject(behaviour).GetIterator();
            while (property.NextVisible(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name.StartsWith("_") && property.objectReferenceValue == null
                    // Only the player wears the realistic Aubin; residents keep the modular bodies.
                    && !(behaviour is Aetherforge.Character.CharacterView && property.name == "_realistic" && behaviour.gameObject.layer != ProjectSetup.PlayerLayer))
                    problems.Add(behaviour.GetType().Name + "." + property.propertyPath + " is empty on " + behaviour.name);
        }

        private static HashSet<string> Keys(string path, List<string> problems)
        {
            var keys = new HashSet<string>();
            SerializedProperty entries = new SerializedObject(Paths.Require<TextTable>(path)).FindProperty("_entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                string key = entries.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue;
                if (!keys.Add(key)) problems.Add("Duplicate text " + key + " in " + path);
                if (string.IsNullOrWhiteSpace(entries.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue)) problems.Add("Empty text " + key + " in " + path);
            }
            return keys;
        }
    }
}
