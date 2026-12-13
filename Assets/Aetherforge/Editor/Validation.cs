using System.Collections.Generic;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Interaction;
using Aetherforge.Inventory;
using Aetherforge.Localization;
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
            foreach ((int layer, string name) in new[] { (ProjectSetup.InteractableLayer, "Interactable"), (ProjectSetup.PlayerLayer, "Player"), (ProjectSetup.FoliageLayer, "Foliage"), (ProjectSetup.PropsLayer, "Props") })
                if (LayerMask.LayerToName(layer) != name) problems.Add("Layer " + layer + " should be " + name);
            if (EditorBuildSettings.scenes.Count(s => s.enabled && s.path == Paths.Scene) != 1) problems.Add("Brumeval is not in the build settings");
            return problems;
        }

        public static List<string> Content()
        {
            var problems = new List<string>();
            problems.AddRange(Paths.Require<PlayerMovementConfig>(ContentSetup.Movement).Settings.Validate());

            var items = new SerializedObject(Paths.Require<ItemCatalogAsset>(ContentSetup.Items));
            Paths.Require<ItemCatalogAsset>(ContentSetup.Items).Build();
            HashSet<string> french = Keys(ContentSetup.French, problems), english = Keys(ContentSetup.English, problems);
            foreach (string key in french.Except(english)) problems.Add("English text missing: " + key);
            foreach (string key in english.Except(french)) problems.Add("French text missing: " + key);
            SerializedProperty list = items.FindProperty("_items");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                foreach (string field in new[] { "NameKey", "DescriptionKey" })
                    if (!french.Contains(item.FindPropertyRelative(field).stringValue)) problems.Add("Unknown text " + item.FindPropertyRelative(field).stringValue);
                if (item.FindPropertyRelative("Icon").objectReferenceValue == null) problems.Add("No icon for " + item.FindPropertyRelative("Id").stringValue);
            }

            var bank = Paths.Require<SoundBank>(AudioSetup.BankPath);
            foreach (string field in new[] { "Mixer", "Effects", "Interface", "Discover", "Gather", "Collect", "Open", "Close", "Confirm", "Denied" })
                if (new SerializedObject(bank).FindProperty(field).objectReferenceValue == null) problems.Add("Sound bank has no " + field);
            foreach (GroundSurface surface in System.Enum.GetValues(typeof(GroundSurface)))
                if (bank.StepsFor(surface).Length < 2 || bank.StepsFor(surface).Any(c => c == null)) problems.Add("Footsteps incomplete for " + surface);
            return problems;
        }

        /// <summary>Validates the scene that is currently open.</summary>
        public static List<string> Scene()
        {
            var problems = new List<string>();
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (Transform t in all)
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) problems.Add("Missing script on " + t.name);
                foreach (MonoBehaviour behaviour in t.GetComponents<MonoBehaviour>())
                    if (behaviour != null && behaviour.GetType().Namespace?.StartsWith("Aetherforge") == true) CheckReferences(behaviour, problems);
            }
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (!(renderer is ParticleSystemRenderer) && renderer.sharedMaterials.Any(m => m == null)) problems.Add("Missing material on " + renderer.name);

            Single<Camera>(problems);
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
            foreach (IGrouping<string, ResourcePickup> group in Object.FindObjectsByType<ResourcePickup>(FindObjectsInactive.Include).GroupBy(p => p.Node.Id))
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
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name.StartsWith("_") && property.objectReferenceValue == null)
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
