using System.Linq;
using Aetherforge.Character;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.EditorTools
{
    /// <summary>Game data assets: movement, items, texts, interface panel and the hero's animator.</summary>
    internal static class ContentSetup
    {
        public const string Movement = Paths.Settings + "/PlayerMovement.asset";
        public const string Items = Paths.Settings + "/ItemCatalog.asset";
        public const string French = Paths.Settings + "/Localization/Texts_FR.asset";
        public const string English = Paths.Settings + "/Localization/Texts_EN.asset";
        public const string Panel = Paths.Settings + "/HudPanel.asset";
        public const string Animator = Paths.Hero + "/Hero.controller";

        private static readonly (string key, string fr, string en)[] Texts =
        {
            ("hud.region", "Brumeval", "Brumeval"),
            ("hud.hints", "{Move}  se déplacer  ·  {Sprint}  sprinter  ·  {Jump}  sauter\n{Inventory}  inventaire  ·  {Pause}  pause", "{Move}  move  ·  {Sprint}  sprint  ·  {Jump}  jump\n{Inventory}  inventory  ·  {Pause}  pause"),
            ("key.Space", "Espace", "Space"),
            ("key.Left Shift", "Maj", "Shift"),
            ("key.Escape", "Échap", "Esc"),
            ("key.W/A/S/D", "WASD", "WASD"),
            ("key.Z/Q/S/D", "ZQSD", "ZQSD"),
            ("key.LS", "Stick gauche", "Left stick"),
            ("key.Left Stick Press", "L3", "L3"),
            ("interaction.gather_aether_shard", "Ramasser l'Éclat d'Aether", "Gather the Aether Shard"),
            ("interaction.failed", "Impossible de ramasser cet objet", "Unable to gather this"),
            ("item.aether_shard.name", "Éclat d'Aether", "Aether Shard"),
            ("item.aether_shard.description", "Un fragment lumineux retrouvé près des anciennes pierres de la vallée.", "A luminous fragment found near the valley's ancient stones."),
            ("inventory.title", "Inventaire", "Inventory"),
            ("inventory.full", "Inventaire plein", "Inventory full"),
            ("inventory.empty_slot", "Emplacement vide", "Empty slot"),
            ("pause.title", "Pause", "Paused"),
            ("pause.resume", "Reprendre", "Resume"),
            ("pause.settings", "Paramètres", "Settings"),
            ("pause.quit", "Quitter", "Quit"),
            ("settings.title", "Paramètres", "Settings"),
            ("settings.volume", "Volume général", "Master volume"),
            ("settings.music", "Musique", "Music"),
            ("settings.sensitivity", "Sensibilité caméra", "Camera sensitivity"),
            ("settings.quality", "Qualité", "Quality"),
            ("settings.fullscreen", "Plein écran", "Fullscreen"),
            ("settings.back", "Retour", "Back"),
            ("quality.low", "Basse", "Low"),
            ("quality.medium", "Moyenne", "Medium"),
            ("quality.high", "Élevée", "High")
        };

        public static void Configure()
        {
            Paths.LoadOrCreate(Movement, ScriptableObject.CreateInstance<PlayerMovementConfig>);
            CreateItems();
            WriteTable(French, Texts.Select(t => (t.key, t.fr)).ToArray());
            WriteTable(English, Texts.Select(t => (t.key, t.en)).ToArray());
            CreatePanel();
            CreateAnimator();
        }

        private static void CreateItems()
        {
            ItemCatalogAsset catalog = Paths.LoadOrCreate(Items, ScriptableObject.CreateInstance<ItemCatalogAsset>);
            var serialized = new SerializedObject(catalog);
            SerializedProperty items = serialized.FindProperty("_items");
            if (items.arraySize > 0) return;
            items.arraySize = 1;
            SerializedProperty shard = items.GetArrayElementAtIndex(0);
            shard.FindPropertyRelative("Id").stringValue = "resource.aether_shard";
            shard.FindPropertyRelative("NameKey").stringValue = "item.aether_shard.name";
            shard.FindPropertyRelative("DescriptionKey").stringValue = "item.aether_shard.description";
            shard.FindPropertyRelative("MaxStack").intValue = 99;
            shard.FindPropertyRelative("Icon").objectReferenceValue = MaterialLibrary.Texture(Paths.Content + "/Icons/Icon_AetherShard");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteTable(string path, (string key, string text)[] texts)
        {
            TextTable table = Paths.LoadOrCreate(path, ScriptableObject.CreateInstance<TextTable>);
            var serialized = new SerializedObject(table);
            SerializedProperty entries = serialized.FindProperty("_entries");
            entries.arraySize = texts.Length;
            for (int i = 0; i < texts.Length; i++)
            {
                entries.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue = texts[i].key;
                entries.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue = texts[i].text;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePanel()
        {
            PanelSettings panel = Paths.LoadOrCreate(Panel, ScriptableObject.CreateInstance<PanelSettings>);
            panel.themeStyleSheet = Paths.Require<ThemeStyleSheet>(Paths.Content + "/UI/AetherforgeTheme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f; // Height drives the scale, so ultrawide screens gain space instead of size.
            EditorUtility.SetDirty(panel);
        }

        // ------------------------------------------------------------ animator

        private static void CreateAnimator()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Animator) != null) return;
            // Measured before the asset exists: a failure here must not leave a half-built controller behind.
            // Playback rate = gameplay speed / natural stride speed, so that planted feet do not slide.
            (AnimationClip clip, float speed, float rate)[] gaits = new[] { ("Idle_Loop", 0f), ("Walk_Loop", 2f), ("Jog_Fwd_Loop", 4.5f), ("Sprint_Loop", 6.5f) }
                .Select(g => (clip: Clip(ModelImport.Library1, g.Item1), speed: g.Item2))
                .Select(g => (g.clip, g.speed, g.speed > 0f ? Mathf.Clamp(g.speed / StrideProbe.NaturalSpeed(g.clip), 0.6f, 1.7f) : 1f)).ToArray();
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Animator);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Gathering", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach ((AnimationClip clip, float speed, float rate) in gaits)
            {
                tree.AddChild(clip, speed);
                ChildMotion[] children = tree.children;
                children[children.Length - 1].timeScale = rate;
                tree.children = children;
            }

            AnimatorState start = State(machine, "Jump Start", ModelImport.Library1, "Jump_Start", 1.6f);
            AnimatorState airborne = State(machine, "Airborne", ModelImport.Library1, "Jump_Loop", 1f);
            AnimatorState landing = State(machine, "Landing", ModelImport.Library1, "Jump_Land", 1.7f);
            AnimatorState gather = State(machine, "Gather", ModelImport.Library2, "Farm_Harvest", 2.2f);
            machine.defaultState = locomotion;

            foreach (AnimatorState from in new[] { locomotion, landing, airborne })
                Transition(from, start, 0.06f).AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            Transition(locomotion, airborne, 0.15f, ("Grounded", false));
            AnimatorStateTransition rise = Transition(start, airborne, 0.14f);
            rise.hasExitTime = true;
            rise.exitTime = 0.55f;
            Transition(start, airborne, 0.14f).AddCondition(AnimatorConditionMode.Less, 0f, "VerticalVelocity");
            Transition(airborne, landing, 0.06f, ("Grounded", true));
            Transition(landing, locomotion, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
            AnimatorStateTransition settle = Transition(landing, locomotion, 0.2f);
            settle.hasExitTime = true;
            settle.exitTime = 0.55f;
            Transition(locomotion, gather, 0.12f, ("Gathering", true));
            Transition(landing, gather, 0.12f, ("Gathering", true));
            Transition(gather, locomotion, 0.18f, ("Gathering", false));
            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name, string library, string clip, float speed)
        {
            AnimatorState state = machine.AddState(name);
            state.motion = Clip(library, clip);
            state.speed = speed;
            return state;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float duration, params (string parameter, bool value)[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            foreach ((string parameter, bool value) in conditions)
                transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            return transition;
        }

        public static AnimationClip Clip(string library, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(library).OfType<AnimationClip>().First(c => c.name == name);
    }
}
