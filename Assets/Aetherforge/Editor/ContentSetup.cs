using System.Collections.Generic;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Dialogue;
using Aetherforge.Domain.Movement;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using Aetherforge.Session;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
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
        public const string Animator = Paths.Player + "/Player.controller";
        public const string LumelinAnimator = Paths.Lumelin + "/Lumelin.controller";
        public const string Game = Paths.Settings + "/GameAssets.asset";

        public static void Configure()
        {
            PlayerMovementConfig movement = Paths.LoadOrCreate(Movement, ScriptableObject.CreateInstance<PlayerMovementConfig>);
            // Tuned against the measured strides: beyond these speeds the walking clips would have to slide or hurry.
            Wiring.Wire(movement, ("_settings.SlowWalkSpeed", 1.3f), ("_settings.WalkSpeed", 2f), ("_settings.CrouchSpeed", 1.4f));
            var texts = new List<(string key, string fr, string en)>(GameTexts.All);
            CharacterContent.Create(texts);
            CreateItems(texts);
            WriteTable(French, texts.Select(t => (t.key, t.fr)).ToArray());
            WriteTable(English, texts.Select(t => (t.key, t.en)).ToArray());
            CreatePanel();
            CreateAnimator();
            CreateLumelinAnimator();
            CreateGameAssets();
        }

        private static void CreateItems(List<(string key, string fr, string en)> texts)
        {
            ItemCatalogAsset catalog = Paths.LoadOrCreate(Items, ScriptableObject.CreateInstance<ItemCatalogAsset>);
            var entries = new List<ItemEntry>
            {
                new ItemEntry
                {
                    Id = "resource.aether_shard", NameKey = "item.aether_shard.name", DescriptionKey = "item.aether_shard.description", LoreKey = "item.aether_shard.lore",
                    MaxStack = 99, Icon = MaterialLibrary.Texture(Paths.Content + "/Icons/Icon_AetherShard"), Rarity = Rarity.Uncommon
                }
            };
            foreach (CharacterContent.Item item in CharacterContent.Items)
            {
                texts.Add((item.Id, item.French, item.English));
                texts.Add((item.Id + ".description", item.FrenchText, item.EnglishText));
                texts.Add((item.Id + ".lore", item.FrenchLore, item.EnglishLore));
                entries.Add(new ItemEntry
                {
                    Id = item.Id, NameKey = item.Id, DescriptionKey = item.Id + ".description", LoreKey = item.Id + ".lore", MaxStack = 1,
                    Icon = MaterialLibrary.Texture(Paths.Content + "/Icons/Icon_" + item.Icon), Rarity = item.Rarity, Wearable = true, Slot = item.Slot
                });
            }
            typeof(ItemCatalogAsset).GetField("_items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(catalog, entries.ToArray());
            EditorUtility.SetDirty(catalog);
        }

        private static void CreateGameAssets()
        {
            GameAssets assets = Paths.LoadOrCreate(Game, ScriptableObject.CreateInstance<GameAssets>);
            assets.Items = Paths.Require<ItemCatalogAsset>(Items);
            assets.Characters = Paths.Require<CharacterLibrary>(CharacterContent.Library);
            assets.French = Paths.Require<TextTable>(French);
            assets.English = Paths.Require<TextTable>(English);
            assets.Sounds = Paths.Require<SoundBank>(AudioSetup.BankPath);
            assets.Controls = Paths.Require<InputActionAsset>(Paths.Content + "/Input/AetherforgeControls.inputactions");
            assets.Quests = new[]
            {
                new QuestEntry { Id = "quest.whispers_of_the_arch", Place = "place.ancient_arch", RequiredItem = "resource.aether_shard", RewardItem = "equipment.scarf.brumeval" }
            };
            DialogueChoiceEntry To(string key, string next, DialogueEffect effect = DialogueEffect.None, DialogueCondition condition = DialogueCondition.None) =>
                new DialogueChoiceEntry { TextKey = "elwen.choice." + key, Next = next, Effect = effect, Condition = condition };
            DialogueNodeEntry Node(string id, params DialogueChoiceEntry[] choices) => new DialogueNodeEntry { Id = id, TextKey = "elwen." + id, Choices = choices };
            assets.GuardianDialogue = new[]
            {
                Node("intro", To("go", "accepted", DialogueEffect.AcceptQuest), To("about", "about"), To("later", "later")),
                Node("about", To("go", "accepted", DialogueEffect.AcceptQuest, DialogueCondition.QuestAvailable), To("leave", null)),
                Node("accepted", To("have", "ready", DialogueEffect.None, DialogueCondition.QuestReady), To("leave", null)),
                Node("later", To("leave", null)),
                Node("active", To("searching", null), To("about", "about")),
                Node("ready", To("give", "thanks", DialogueEffect.TurnInQuest), To("keep", null)),
                Node("thanks", To("thanks", null)),
                Node("after", To("leave", null))
            };
            EditorUtility.SetDirty(assets);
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
            StrideProbe.Stride walk = StrideProbe.Measure(Clip(ModelImport.Library1, "Walk_Loop")), jog = StrideProbe.Measure(Clip(ModelImport.Library1, "Jog_Fwd_Loop")),
                sprint = StrideProbe.Measure(Clip(ModelImport.Library1, "Sprint_Loop")), crouch = StrideProbe.Measure(Clip(ModelImport.Library1, "Crouch_Fwd_Loop"));

            MovementSettings pace = Paths.Require<PlayerMovementConfig>(Movement).Settings;
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Animator);
            foreach (string name in new[] { "Speed", "Crouch", "VerticalVelocity" }) controller.AddParameter(name, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "CycleRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            foreach (string name in new[] { "Gathering", "Talking", "Observing" }) controller.AddParameter(name, AnimatorControllerParameterType.Bool);
            foreach (string name in new[] { "Jump", "Use", "Fidget", "Greet" }) controller.AddParameter(name, AnimatorControllerParameterType.Trigger);

            AnimatorControllerLayer[] layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree posture, 0);
            locomotion.speedParameter = "CycleRate";
            locomotion.speedParameterActive = true;
            posture.blendParameter = "Crouch";
            posture.useAutomaticThresholds = false;
            Gaits(posture.CreateBlendTreeChild(0f), "Standing", walk.Phase, (Clip(ModelImport.Library1, "Idle_Loop"), default, 0f), (walk.Clip, walk, pace.SlowWalkSpeed), (walk.Clip, walk, pace.WalkSpeed), (jog.Clip, jog, pace.RunSpeed), (sprint.Clip, sprint, pace.SprintSpeed));
            Gaits(posture.CreateBlendTreeChild(1f), "Crouching", walk.Phase, (Clip(ModelImport.Library1, "Crouch_Idle_Loop"), default, 0f), (crouch.Clip, crouch, pace.CrouchSpeed));

            AnimatorState start = State(machine, "Jump Start", ModelImport.Library1, "Jump_Start", 1.6f);
            AnimatorState airborne = State(machine, "Airborne", ModelImport.Library1, "Jump_Loop", 1f);
            AnimatorState landing = State(machine, "Landing", ModelImport.Library1, "Jump_Land", 1.7f);
            AnimatorState gather = State(machine, "Gather", ModelImport.Library2, "Farm_Harvest", 2.2f);
            AnimatorState talking = State(machine, "Talking", ModelImport.Library1, "Idle_Talking_Loop", 1f);
            AnimatorState observing = State(machine, "Observing", ModelImport.Library2, "Idle_FoldArms_Loop", 1f);
            AnimatorState fidget = State(machine, "Fidget", ModelImport.Library2, "Idle_FoldArms_Loop", 1f);
            AnimatorState greet = State(machine, "Greet", ModelImport.Library2, "Yes", 1f);
            machine.defaultState = locomotion;

            foreach (AnimatorState from in new[] { locomotion, landing, airborne, fidget })
                Transition(from, start, 0.06f).AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            Transition(locomotion, airborne, 0.15f, ("Grounded", false));
            AnimatorStateTransition rise = Transition(start, airborne, 0.14f);
            rise.hasExitTime = true;
            rise.exitTime = 0.55f;
            Transition(start, airborne, 0.14f).AddCondition(AnimatorConditionMode.Less, 0f, "VerticalVelocity");
            Transition(airborne, landing, 0.06f, ("Grounded", true));
            Transition(landing, locomotion, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
            End(landing, locomotion, 0.55f, 0.2f);
            foreach (AnimatorState from in new[] { locomotion, landing, fidget }) Transition(from, gather, 0.12f, ("Gathering", true));
            Transition(gather, locomotion, 0.18f, ("Gathering", false));

            Transition(locomotion, fidget, 0.45f).AddCondition(AnimatorConditionMode.If, 0f, "Fidget");
            Transition(fidget, locomotion, 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Transition(fidget, locomotion, 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.05f, "Crouch");
            End(fidget, locomotion, 1.6f, 0.5f);

            foreach (AnimatorState from in new[] { locomotion, observing, greet }) Transition(from, talking, 0.35f, ("Talking", true));
            Transition(talking, locomotion, 0.4f, ("Talking", false));
            foreach (AnimatorState from in new[] { locomotion, observing }) Transition(from, greet, 0.3f).AddCondition(AnimatorConditionMode.If, 0f, "Greet");
            End(greet, locomotion, 0.85f, 0.3f);
            AnimatorStateTransition watch = Transition(locomotion, observing, 0.5f, ("Observing", true));
            watch.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Transition(observing, locomotion, 0.4f, ("Observing", false));

            // Reaching for a handle only involves the upper body, so that the legs keep walking.
            AvatarMask mask = Paths.LoadOrCreate(Paths.Player + "/UpperBody.mask", () => new AvatarMask());
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
                if (part != AvatarMaskBodyPart.LastBodyPart) mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);
            controller.AddLayer("Arms");
            layers = controller.layers;
            layers[1].avatarMask = mask;
            layers[1].defaultWeight = 1f;
            controller.layers = layers;
            AnimatorStateMachine arms = controller.layers[1].stateMachine;
            AnimatorState rest = arms.AddState("Rest"), use = State(arms, "Use", ModelImport.Library1, "Interact", 1.5f);
            arms.defaultState = rest;
            Transition(rest, use, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "Use");
            End(use, rest, 0.75f, 0.25f);
            EditorUtility.SetDirty(controller);
        }

        /// <summary>Blend by speed. Every cycle is shifted so that the same foot strikes at the same moment in all of them.</summary>
        private static void Gaits(BlendTree tree, string name, float phase, params (AnimationClip clip, StrideProbe.Stride stride, float speed)[] gaits)
        {
            tree.name = name;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach ((AnimationClip clip, StrideProbe.Stride _, float speed) in gaits) tree.AddChild(clip, speed);
            ChildMotion[] children = tree.children;
            for (int i = 0; i < gaits.Length; i++)
            {
                if (gaits[i].stride.Clip == null) continue;
                children[i].timeScale = gaits[i].speed / gaits[i].stride.Speed;
                children[i].cycleOffset = Mathf.Repeat(gaits[i].stride.Phase - phase, 1f);
                Debug.Log("GAIT " + gaits[i].clip.name + " at " + gaits[i].speed + " m/s: rate " + children[i].timeScale.ToString("F2") + ", offset " + children[i].cycleOffset.ToString("F2"));
            }
            tree.children = children;
        }

        private static void CreateLumelinAnimator()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(LumelinAnimator) != null) return;
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(LumelinAnimator);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Resting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Alert", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState move = controller.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach ((string clip, float speed, float rate) in new[] { ("Lumelin_Idle", 0f, 1f), ("Lumelin_Walk", 0.35f, 0.75f), ("Lumelin_Walk", 1.1f, 2f), ("Lumelin_Run", 4.2f, 1.25f) })
            {
                tree.AddChild(Clip(ModelImport.LumelinModel, clip), speed);
                ChildMotion[] children = tree.children;
                children[children.Length - 1].timeScale = rate;
                tree.children = children;
            }
            AnimatorState alert = State(machine, "Alert", ModelImport.LumelinModel, "Lumelin_Alert", 1f), rest = State(machine, "Rest", ModelImport.LumelinModel, "Lumelin_Rest", 1f);
            machine.defaultState = move;
            Transition(move, alert, 0.25f, ("Alert", true)).AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
            Transition(alert, move, 0.2f, ("Alert", false));
            Transition(alert, move, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
            Transition(move, rest, 0.7f, ("Resting", true)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Transition(rest, move, 0.45f, ("Resting", false));
            EditorUtility.SetDirty(controller);
        }

        private static void End(AnimatorState from, AnimatorState to, float exit, float duration)
        {
            AnimatorStateTransition transition = Transition(from, to, duration);
            transition.hasExitTime = true;
            transition.exitTime = exit;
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
