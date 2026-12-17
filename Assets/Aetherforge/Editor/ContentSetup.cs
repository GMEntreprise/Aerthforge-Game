using System.Collections.Generic;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Dialogue;
using Aetherforge.Domain.Movement;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using Aetherforge.Session;
using Aetherforge.Domain.Inventory;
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
        public const string Spanish = Paths.Settings + "/Localization/Texts_ES.asset";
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
            var spanish = texts.Select(t => (t.key, SpanishTexts.Of(t.key) ?? t.en)).ToList();
            foreach (var line in GameTexts.Village.Concat(WorldContent.Texts).Concat(LifeTexts.Texts))
            {
                texts.Add((line.key, line.fr, line.en));
                spanish.Add((line.key, line.es));
            }
            WriteTable(French, texts.Select(t => (t.key, t.fr)).ToArray());
            WriteTable(English, texts.Select(t => (t.key, t.en)).ToArray());
            WriteTable(Spanish, spanish.ToArray());
            CreatePanel();
            CreateAnimator();
            AddSeatingAnimations();
            AddHandsAndBreath();
            AddDrinkingPose();
            AddGreetingWave();
            AddGestures();
            AddRelaxedIdle();
            AddAubinStates();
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
            // 3.2 §4: the starting weapons are real items, worn in the main or off hand, pictured from their models.
            foreach ((string id, string _, string kind, float _) in CharacterModels.Weapons)
            {
                string key = "equipment.weapon." + id;
                (string fr, string en) = CharacterModels.WeaponText(kind);
                texts.Add((key + ".description", fr, en));
                entries.Add(new ItemEntry
                {
                    Id = key, NameKey = "look.weapon." + id, DescriptionKey = key + ".description", LoreKey = key + ".description", MaxStack = 1,
                    Icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Paths.Generated + "/Thumbnails/weapon_" + id + ".png"),
                    Rarity = Rarity.Common, Wearable = true, Slot = kind == "bouclier" ? EquipmentSlot.OffHand : EquipmentSlot.MainHand
                });
            }
            entries.AddRange(WorldContent.Items(texts, new Dictionary<string, string>()));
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
            assets.Spanish = Paths.Require<TextTable>(Spanish);
            assets.Spanish.Fallback = null;
            EditorUtility.SetDirty(assets.Spanish);
            assets.Sounds = Paths.Require<SoundBank>(AudioSetup.BankPath);
            assets.Controls = Paths.Require<InputActionAsset>(Paths.Content + "/Input/AetherforgeControls.inputactions");
            assets.Places = WorldContent.Places;
            assets.Fish = WorldContent.Fish();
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

        internal static void AddSeatingAnimations()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            if (machine.states.Any(s => s.state.name == "Seated")) return;
            AnimatorState enter = State(machine, "Sit down", ModelImport.Library1, "Sitting_Enter", 1.4f);
            AnimatorState idle = State(machine, "Seated", ModelImport.Library1, "Sitting_Idle_Loop", 1f);
            AnimatorState leave = State(machine, "Stand up", ModelImport.Library1, "Sitting_Exit", 1.5f);
            End(enter, idle, 0.86f, 0.15f);
            End(leave, machine.defaultState, 0.85f, 0.15f);
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// Kneeling to drink: the lowest moment of the licensed harvest clip, held as a still pose, so that the hands
        /// can be brought to the water by IK while the body stays down.
        /// </summary>
        internal static void AddDrinkingPose()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            if (controller.parameters.Any(p => p.name == "Drinking")) return;
            AnimationClip harvest = Clip(ModelImport.Library2, "Farm_Harvest");
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(harvest);
            AnimationCurve height = AnimationUtility.GetEditorCurve(harvest, bindings.First(b => b.propertyName == "RootT.y"));
            float lowest = 0f;
            for (float t = 0f; t <= harvest.length; t += 1f / 30f)
                if (height.Evaluate(t) < height.Evaluate(lowest)) lowest = t;
            var kneel = Paths.LoadOrCreate(Paths.Player + "/Clips/Kneel_Drink.anim", () => new AnimationClip());
            kneel.ClearCurves();
            foreach (EditorCurveBinding binding in bindings)
            {
                float value = AnimationUtility.GetEditorCurve(harvest, binding).Evaluate(lowest);
                AnimationUtility.SetEditorCurve(kneel, binding, AnimationCurve.Constant(0f, 1f, value));
            }
            EditorUtility.SetDirty(kneel);
            controller.AddParameter("Drinking", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState drink = machine.AddState("Drink");
            drink.motion = kneel;
            AnimatorState locomotion = machine.states.First(s => s.state.name == "Locomotion").state;
            Transition(locomotion, drink, 0.35f, ("Drinking", true));
            Transition(drink, locomotion, 0.4f, ("Drinking", false));
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// Two finger-only layers (relaxed ↔ holding, one per hand) and a light additive breath. They are humanoid
        /// muscle poses, so every character sharing the controller gets them, whatever its body.
        /// </summary>
        internal static void AddHandsAndBreath()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            Paths.EnsureFolder(Paths.Player + "/Clips");
            // Stretched: 1 straight, -1 closed. Relaxed hands curl a little more towards the little finger.
            // Kept close to the realistic Aubin's sculpted hand (fingers nearly straight, HandRestProbe: 0.3 / 0.6 / 0.8):
            // curled further (17/12), its fused, loosely weighted fingers crumpled into lumps. Relaxed, curled hands
            // need rebuilt hands (Documentation/Personnaliser/PLAN.md).
            var relaxed = new Dictionary<string, (float one, float two, float three, float spread)>
            {
                ["Thumb"] = (0.3f, 0.25f, 0.2f, 0f), ["Index"] = (0.35f, 0.3f, 0.3f, 0.1f), ["Middle"] = (0.25f, 0.2f, 0.25f, 0f),
                ["Ring"] = (0.15f, 0.1f, 0.2f, -0.1f), ["Little"] = (0.05f, 0.05f, 0.15f, -0.2f)
            };
            var grip = new Dictionary<string, (float one, float two, float three, float spread)>
            {
                ["Thumb"] = (-0.2f, -0.4f, -0.4f, 0f), ["Index"] = (-0.75f, -0.8f, -0.7f, 0f), ["Middle"] = (-0.8f, -0.8f, -0.7f, 0f),
                ["Ring"] = (-0.8f, -0.85f, -0.7f, 0f), ["Little"] = (-0.8f, -0.85f, -0.7f, 0f)
            };
            AnimationClip Pose(string name, string side, Dictionary<string, (float one, float two, float three, float spread)> pose)
            {
                var clip = Paths.LoadOrCreate(Paths.Player + "/Clips/" + name + ".anim", () => new AnimationClip());
                clip.ClearCurves();
                foreach (var finger in pose)
                {
                    void Curve(string muscle, float value) => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), side + "Hand." + finger.Key + "." + muscle), AnimationCurve.Constant(0f, 1f, value));
                    Curve("1 Stretched", finger.Value.one);
                    Curve("2 Stretched", finger.Value.two);
                    Curve("3 Stretched", finger.Value.three);
                    Curve("Spread", finger.Value.spread);
                }
                EditorUtility.SetDirty(clip);
                return clip;
            }

            AvatarMask Mask(string name, params AvatarMaskBodyPart[] only)
            {
                AvatarMask mask = Paths.LoadOrCreate(Paths.Player + "/" + name + ".mask", () => new AvatarMask());
                foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
                    if (part != AvatarMaskBodyPart.LastBodyPart) mask.SetHumanoidBodyPartActive(part, System.Array.IndexOf(only, part) >= 0);
                EditorUtility.SetDirty(mask);
                return mask;
            }

            // The poses are rewritten on every build; the layers are made once.
            if (controller.parameters.Any(p => p.name == "GripLeft"))
            {
                foreach (string side in new[] { "Left", "Right" })
                {
                    Pose("Hand_Relaxed_" + side, side, relaxed);
                    Pose("Hand_Grip_" + side, side, grip);
                }
                return;
            }
            foreach (string side in new[] { "Left", "Right" })
            {
                string parameter = "Grip" + side;
                controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
                controller.AddLayer("Hand" + side);
                AnimatorControllerLayer[] layers = controller.layers;
                int index = layers.Length - 1;
                layers[index].avatarMask = Mask(side + "Fingers", side == "Left" ? AvatarMaskBodyPart.LeftFingers : AvatarMaskBodyPart.RightFingers);
                layers[index].defaultWeight = 1f;
                controller.layers = layers;
                AnimatorState hold = controller.CreateBlendTreeInController("Hold", out BlendTree tree, index);
                tree.blendParameter = parameter;
                tree.useAutomaticThresholds = false;
                tree.AddChild(Pose("Hand_Relaxed_" + side, side, relaxed), 0f);
                tree.AddChild(Pose("Hand_Grip_" + side, side, grip), 1f);
                controller.layers[index].stateMachine.defaultState = hold;
            }

            // Breathing: chest and shoulders rise a little every four seconds, added on top of every animation.
            AnimationClip breath = Paths.LoadOrCreate(Paths.Player + "/Clips/Breath.anim", () => new AnimationClip());
            breath.ClearCurves();
            void Wave(string muscle, float amplitude)
            {
                var curve = new AnimationCurve();
                for (int k = 0; k <= 8; k++) curve.AddKey(k * 0.525f, amplitude * (1f - Mathf.Cos(k / 8f * Mathf.PI * 2f)) * 0.5f);
                AnimationUtility.SetEditorCurve(breath, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle), curve);
            }
            Wave("Chest Front-Back", -0.05f);
            Wave("UpperChest Front-Back", -0.04f);
            Wave("Left Shoulder Down-Up", 0.035f);
            Wave("Right Shoulder Down-Up", 0.035f);
            AnimationClipSettings loop = AnimationUtility.GetAnimationClipSettings(breath);
            loop.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(breath, loop);
            EditorUtility.SetDirty(breath);
            controller.AddLayer("Breath");
            AnimatorControllerLayer[] all = controller.layers;
            int last = all.Length - 1;
            all[last].blendingMode = AnimatorLayerBlendingMode.Additive;
            all[last].defaultWeight = 1f;
            all[last].avatarMask = Mask("Torso", AvatarMaskBodyPart.Body, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm);
            controller.layers = all;
            AnimatorState breathe = controller.layers[last].stateMachine.AddState("Breathe");
            breathe.motion = breath;
            controller.layers[last].stateMachine.defaultState = breathe;
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// Phase 2.8.3 greeting: a real wave (Mixamo Waving_2) on the arms layer, so that the legs keep walking.
        /// It replaces both the base-layer "Yes" state and the player's procedural IK wave, whose hard-coded hand
        /// rotation bent the wrist by 118° (GreetingTests). Idempotent: an existing controller is upgraded in place.
        /// </summary>
        private static void AddGreetingWave()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            AnimatorStateMachine body = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState old in body.states.Where(s => s.state.name == "Greet").ToArray()) body.RemoveState(old.state);
            AnimatorControllerLayer armsLayer = controller.layers.First(l => l.name == "Arms");
            AnimatorStateMachine arms = armsLayer.stateMachine;
            AnimatorState wave = arms.states.Select(s => s.state).FirstOrDefault(s => s.name == "Wave");
            if (wave == null)
            {
                wave = arms.AddState("Wave");
                AnimatorState rest = arms.defaultState;
                Transition(rest, wave, 0.2f).AddCondition(AnimatorConditionMode.If, 0f, "Greet");
                End(wave, rest, 0.86f, 0.3f);
            }
            wave.motion = ModelImport.MixamoClip("Waving_2");
            EditorUtility.SetDirty(controller);
        }

        /// <summary>Gesture of the wheel (Domain.Activities.Gesture) and its Mixamo clip; the wave lives on the arms layer.</summary>
        public static readonly (Domain.Activities.Gesture gesture, string clip, float enter)[] GestureClips =
        {
            (Domain.Activities.Gesture.Thank, "Thankful", 0.3f), (Domain.Activities.Gesture.Nod, "Head_Nod_Yes", 0.25f),
            (Domain.Activities.Gesture.Refuse, "Shaking_Head_No", 0.25f), (Domain.Activities.Gesture.Point, "Pointing", 0.3f),
            (Domain.Activities.Gesture.Clap, "Standing_Clap", 0.3f), (Domain.Activities.Gesture.Stretch, "Arm_Stretching", 0.35f),
            (Domain.Activities.Gesture.Kneel, "Kneel", 0.35f), (Domain.Activities.Gesture.Pray, "Praying", 0.7f),
            (Domain.Activities.Gesture.Contemplate, "Looking_Around", 0.35f), (Domain.Activities.Gesture.Call, "Calling", 0.3f)
        };

        /// <summary>
        /// Phase 2.8.3 social gestures, full body on the base layer: "Gesture" trigger with "GestureId". Moving cancels a
        /// gesture at once; otherwise it plays to its end and blends back to the walk. Idempotent.
        /// </summary>
        private static void AddGestures()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            if (controller.parameters.All(p => p.name != "GestureId")) controller.AddParameter("GestureId", AnimatorControllerParameterType.Int);
            if (controller.parameters.All(p => p.name != "Gesture")) controller.AddParameter("Gesture", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine body = controller.layers[0].stateMachine;
            AnimatorState locomotion = body.states.Select(s => s.state).First(s => s.name == "Locomotion");
            // An earlier attempt used dotted names, which Unity refuses: those states were left unnamed. Remove them.
            foreach (ChildAnimatorState orphan in body.states.Where(s => s.state.name == "New State" || string.IsNullOrEmpty(s.state.name)).ToArray())
                body.RemoveState(orphan.state);
            foreach ((Domain.Activities.Gesture gesture, string clip, float enter) in GestureClips)
            {
                string name = "Gesture_" + gesture;
                AnimatorState state = body.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
                if (state == null)
                {
                    state = body.AddState(name);
                    AnimatorStateTransition start = Transition(locomotion, state, enter);
                    start.AddCondition(AnimatorConditionMode.If, 0f, "Gesture");
                    start.AddCondition(AnimatorConditionMode.Equals, (int)gesture, "GestureId");
                    End(state, locomotion, 0.94f, 0.35f);
                    Transition(state, locomotion, 0.25f).AddCondition(AnimatorConditionMode.Greater, 0.6f, "Speed");
                }
                state.motion = ModelImport.MixamoClip(clip);
            }
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// The relaxed standing pose. Idle_17 ("Standing Idle") since 17/12, chosen among twelve Mixamo idles measured on
        /// the real Aubin against Unreal's rest (hands 27-28 cm from the mid-plane, 51 cm below the shoulders): hands
        /// 31 / 28 cm and 48 / 48 cm, elbows softly bent (170 / 166°), head level (2°). Neutral_Idle held one arm out
        /// (34 / 27 cm) and Breathing_Idle the hands in front of the hips (RestClipDiagnostic).
        /// </summary>
        public const string RestClip = "Idle_17";

        /// <summary>Upgrades the standing rest of the locomotion tree in place, for the player and every resident.</summary>
        private static void AddRelaxedIdle()
        {
            var controller = Paths.Require<AnimatorController>(Animator);
            AnimatorState locomotion = controller.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Locomotion");
            var posture = (BlendTree)locomotion.motion;
            ChildMotion[] postures = posture.children;
            var standing = (BlendTree)postures[0].motion;
            ChildMotion[] gaits = standing.children;
            gaits[0].motion = ModelImport.MixamoClip(RestClip);
            gaits[0].timeScale = 1f;
            standing.children = gaits;
            EditorUtility.SetDirty(standing);
            EditorUtility.SetDirty(controller);
        }

        /// <summary>
        /// States for clips that only Aubin V3 brings (17/12): swimming (bool "Swimming", set by the player's animation
        /// from PlayerMotor.Swim), climbing (bool "Climbing", no climbing yet) and a hit reaction (trigger "Hit", no
        /// combat damage yet). Residents never set them. Idempotent; nothing happens until Aubin's clips exist.
        /// </summary>
        private static void AddAubinStates()
        {
            if (AubinBuilder.Clip("Swimming") == null) return;
            var controller = Paths.Require<AnimatorController>(Animator);
            void Parameter(string name, AnimatorControllerParameterType type)
            {
                if (controller.parameters.All(p => p.name != name)) controller.AddParameter(name, type);
            }
            foreach (string name in new[] { "Swimming", "Climbing", "Combat", "Block" }) Parameter(name, AnimatorControllerParameterType.Bool);
            foreach (string name in new[] { "Hit", "Attack", "Impact", "Dodge", "Death" }) Parameter(name, AnimatorControllerParameterType.Trigger);
            Parameter("DodgeSide", AnimatorControllerParameterType.Int);
            AnimatorStateMachine body = controller.layers[0].stateMachine;
            AnimatorState locomotion = body.states.Select(s => s.state).First(s => s.name == "Locomotion");
            AnimatorState Find(string name) => body.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
            // Created once with its transitions; its motion is set again on every run.
            AnimatorState Ensure(string name, Motion motion, System.Action<AnimatorState> wire)
            {
                AnimatorState state = Find(name);
                if (state == null)
                {
                    state = body.AddState(name);
                    wire(state);
                }
                state.motion = motion;
                return state;
            }

            // Swimming: treading water at rest, swimming strokes when moving.
            AnimatorState swim = Ensure("Swim", null, s =>
            {
                Transition(locomotion, s, 0.3f, ("Swimming", true));
                Transition(s, locomotion, 0.3f, ("Swimming", false));
            });
            var strokes = new BlendTree { name = "Strokes", blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(strokes, controller);
            strokes.AddChild(AubinBuilder.Clip("Treading_Water"), 0f);
            strokes.AddChild(AubinBuilder.Clip("Swimming"), 1.2f);
            if (swim.motion is BlendTree old && AssetDatabase.IsSubAsset(old)) AssetDatabase.RemoveObjectFromAsset(old);
            swim.motion = strokes;
            Ensure("Climb", AubinBuilder.Clip("Climbing"), s =>
            {
                Transition(locomotion, s, 0.2f, ("Climbing", true));
                Transition(s, locomotion, 0.25f, ("Climbing", false));
            });
            Ensure("Hit", AubinBuilder.Clip("Aubin_hit_to_side"), s =>
            {
                Transition(locomotion, s, 0.06f).AddCondition(AnimatorConditionMode.If, 0f, "Hit");
                End(s, locomotion, 0.85f, 0.2f);
            });

            // Combat (no combat rules drive it yet): sword-and-shield guard, a three-slash combo, block, impact,
            // dodges and death, all Mixamo.
            AnimatorState guard = Ensure("Combat Idle", AubinBuilder.Clip("Sword_And_Shield_Idle"), s =>
            {
                AnimatorStateTransition enter = Transition(locomotion, s, 0.25f, ("Combat", true));
                enter.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
                Transition(s, locomotion, 0.25f, ("Combat", false));
                Transition(s, locomotion, 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            });
            AnimatorState previous = guard;
            foreach (string slash in new[] { "Sword_And_Shield_Slash_2", "Sword_And_Shield_Slash_3", "Sword_And_Shield_Slash_4" })
            {
                AnimatorState from = previous;
                previous = Ensure(slash, AubinBuilder.Clip(slash), s =>
                {
                    AnimatorStateTransition next = Transition(from, s, 0.08f);
                    next.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                    if (from != guard)
                    {
                        next.hasExitTime = true;
                        next.exitTime = 0.55f;
                    }
                    End(s, guard, 0.9f, 0.2f);
                });
            }
            Ensure("Block", AubinBuilder.Clip("Sword_And_Shield_Block_Idle"), s =>
            {
                Transition(guard, s, 0.12f, ("Block", true));
                Transition(s, guard, 0.15f, ("Block", false));
            });
            Ensure("Impact", AubinBuilder.Clip("Sword_And_Shield_Impact"), s =>
            {
                Transition(guard, s, 0.05f).AddCondition(AnimatorConditionMode.If, 0f, "Impact");
                End(s, guard, 0.85f, 0.15f);
            });
            foreach ((string clip, int side) in new[] { ("Dodging_Back", 0), ("Dodging_Right", 1) })
                Ensure(clip, AubinBuilder.Clip(clip), s =>
                {
                    AnimatorStateTransition dodge = Transition(guard, s, 0.06f);
                    dodge.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");
                    dodge.AddCondition(AnimatorConditionMode.Equals, side, "DodgeSide");
                    End(s, guard, 0.85f, 0.15f);
                });
            Ensure("Death", AubinBuilder.Clip("Sword_And_Shield_Death"), s =>
            {
                foreach (AnimatorState from in new[] { locomotion, guard }) Transition(from, s, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "Death");
            });
            EditorUtility.SetDirty(controller);
        }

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

            foreach (AnimatorState from in new[] { locomotion, observing }) Transition(from, talking, 0.35f, ("Talking", true));
            Transition(talking, locomotion, 0.4f, ("Talking", false));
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
