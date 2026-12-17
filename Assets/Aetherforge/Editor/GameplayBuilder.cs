using System.Linq;
using Aetherforge.Audio;
using Aetherforge.CameraRig;
using Aetherforge.Character;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using Aetherforge.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using static Aetherforge.EditorTools.Wiring;

namespace Aetherforge.EditorTools
{
    /// <summary>Adds the player, camera, interface, crystal, sound and effects to the open world scene.</summary>
    internal static class GameplayBuilder
    {
        private const float EyeLine = 1.55f;

        public static void Build()
        {
            var bank = Paths.Require<SoundBank>(AudioSetup.BankPath);
            Camera view = BuildCamera(out CinemachineCamera rig, out CinemachineOrbitalFollow orbit);
            GameObject player = BuildPlayer(view.transform, bank);
            var input = player.GetComponent<PlayerInputReader>();
            Transform target = player.transform.Find("CameraTarget");
            rig.Follow = rig.LookAt = target;
            Wire(rig.gameObject.AddComponent<PlayerCameraController>(), ("_camera", rig), ("_orbit", orbit), ("_input", input), ("_motor", player.GetComponent<PlayerMotor>()), ("_target", target));
            rig.transform.SetPositionAndRotation(player.transform.position + new Vector3(0f, 2.6f, -4.4f), Quaternion.Euler(12f, 0f, 0f));
            view.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);

            BuildGame(player, input, view, bank);
            BuildShard(WorldBuilder.Group(null, "Resources"));
            Transform life = WorldBuilder.Group(null, "Life");
            InhabitantsBuilder.Door(life, bank);
            InhabitantsBuilder.Chest(life, bank);
            InhabitantsBuilder.Mirror();
            InhabitantsBuilder.Arch(life, player.transform);
            InhabitantsBuilder.Elwen(life, player.transform);
            VillageBuilder.Residents(life, player.transform, view, player.GetComponent<PlayerInteractor>());
            InnBuilder.Build(life, player.transform);
            LifeBuilder.Build(life, player);
            // Where the tracked objective is, read by the HUD, the minimap and the full map alike.
            GameObject game = GameObject.Find("Game");
            ObjectiveLocator objective = Wire(game.AddComponent<ObjectiveLocator>(), ("_arch", Object.FindAnyObjectByType<ExploredPlace>().transform),
                ("_shard", Object.FindAnyObjectByType<ResourcePickup>()), ("_guardian", Object.FindAnyObjectByType<BridgeGuardian>()));
            Wire(Object.FindAnyObjectByType<GameHud>(), ("_player", player.transform), ("_view", view.transform), ("_objective", objective),
                ("_village", Object.FindAnyObjectByType<VillageLife>()), ("_carrier", player.GetComponent<PlayerCarrier>()), ("_fishing", player.GetComponent<FishingController>()));
            InhabitantsBuilder.Lumelin(life, player.GetComponent<PlayerMotor>(), bank);
            BuildAmbience(WorldBuilder.Group(null, "Ambience"), view.transform);
            BuildAtmosphere(WorldBuilder.Group(null, "Atmosphere"), view.transform, bank);
            BuildEffects(WorldBuilder.Group(null, "Effects"));
        }

        // ------------------------------------------------------------ player and camera

        private static GameObject BuildPlayer(Transform view, SoundBank bank)
        {
            var player = new GameObject("Player") { layer = ProjectSetup.PlayerLayer, tag = "Player" };
            player.transform.position = WorldBuilder.OnGround(ValleyLayout.Spawn) + Vector3.up * 0.05f;
            var body = player.AddComponent<CharacterController>();
            body.radius = 0.3f;
            body.height = 1.78f;
            body.skinWidth = 0.03f;
            body.center = new Vector3(0f, 0.92f, 0f);
            body.minMoveDistance = 0f;

            Transform pivot = new GameObject("Pivot").transform;
            pivot.SetParent(player.transform, false);
            CharacterView character = CharacterBuilder.Build(pivot, "Character", ProjectSetup.PlayerLayer, true);
            CharacterBuilder.EquippedWeapons(character, drawn: false);

            Transform target = new GameObject("CameraTarget").transform;
            target.SetParent(player.transform, false);
            target.localPosition = Vector3.up * EyeLine;

            PlayerInputReader input = player.AddComponent<PlayerInputReader>();
            PlayerMotor motor = Wire(player.AddComponent<PlayerMotor>(), ("_config", Paths.Require<PlayerMovementConfig>(ContentSetup.Movement)), ("_input", input), ("_viewpoint", view));
            PlayerAnimationController animation = Wire(player.AddComponent<PlayerAnimationController>(), ("_view", character), ("_pivot", pivot), ("_motor", motor));
            AudioSource carried = Source(player.transform, "Carried", bank.Effects, 1f, 0.7f);
            int solid = (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer);
            PlayerCarrier carrier = Wire(player.AddComponent<PlayerCarrier>(), ("_motor", motor), ("_animation", animation), ("_solid", solid),
                ("_interactables", 1 << ProjectSetup.InteractableLayer), ("_waterLevel", ValleyLayout.WaterLevel + 0.2f), ("_sound", carried),
                ("_takeClip", AudioSetup.Clip("Object_Take")), ("_placeClip", AudioSetup.Clip("Object_Place")), ("_refusedClip", AudioSetup.Clip("UI_Denied")));
            PlayerInteractor interactor = Wire(player.AddComponent<PlayerInteractor>(), ("_input", input), ("_motor", motor), ("_animation", animation), ("_viewpoint", view),
                ("_carrier", carrier), ("_interactableLayers", 1 << ProjectSetup.InteractableLayer), ("_obstacleLayers", 1),
                ("_fishing", FishingBuilder.Player(player, motor, animation, input, bank)));

            AudioSource feet = Source(player.transform, "Feet", bank.Effects, 1f, 0.55f);
            feet.minDistance = 4f;
            Wire(player.AddComponent<FootstepAudio>(), ("_motor", motor), ("_view", character), ("_source", feet), ("_bank", bank));
            AudioSource hands = Source(player.transform, "Hands", bank.Effects, 0f, 0.8f);
            Wire(player.AddComponent<InteractionFeedback>(), ("_interactor", interactor), ("_source", hands), ("_bank", bank));

            Paths.EnsureFolder(Paths.Prefabs);
            PrefabUtility.SaveAsPrefabAssetAndConnect(player, Paths.Prefabs + "/Player.prefab", InteractionMode.AutomatedAction);
            return player;
        }

        private static Camera BuildCamera(out CinemachineCamera rig, out CinemachineOrbitalFollow orbit)
        {
            var go = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain)) { tag = "MainCamera" };
            var view = go.GetComponent<Camera>();
            view.nearClipPlane = 0.15f;
            view.farClipPlane = 1300f;
            view.allowHDR = true;
            view.cullingMask = ~(1 << ProjectSetup.PreviewLayer);
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            rig = new GameObject("PlayerCamera", typeof(CinemachineCamera)).GetComponent<CinemachineCamera>();
            LensSettings lens = LensSettings.Default;
            lens.FieldOfView = 55f;
            lens.NearClipPlane = view.nearClipPlane;
            lens.FarClipPlane = view.farClipPlane;
            rig.Lens = lens;

            orbit = rig.gameObject.AddComponent<CinemachineOrbitalFollow>();
            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbit.Radius = 4.5f;
            orbit.TrackerSettings.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
            orbit.TrackerSettings.PositionDamping = new Vector3(0.12f, 0.18f, 0.12f);
            orbit.HorizontalAxis.Value = 0f;
            orbit.HorizontalAxis.Range = new Vector2(-180f, 180f);
            orbit.HorizontalAxis.Wrap = true;
            orbit.VerticalAxis.Range = new Vector2(-20f, 65f);
            orbit.VerticalAxis.Value = orbit.VerticalAxis.Center = 11f;

            var composer = rig.gameObject.AddComponent<CinemachineRotationComposer>();
            composer.Damping = Vector2.zero;
            composer.Composition.ScreenPosition = new Vector2(0f, 0.06f);

            var collision = rig.gameObject.AddComponent<CinemachineDeoccluder>();
            collision.CollideAgainst = 1;
            collision.MinimumDistanceFromTarget = 0.4f;
            collision.AvoidObstacles.Enabled = true;
            collision.AvoidObstacles.CameraRadius = 0.22f;
            collision.AvoidObstacles.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            collision.AvoidObstacles.DampingWhenOccluded = 0.05f;
            collision.AvoidObstacles.Damping = 0.35f;
            return view;
        }

        // ------------------------------------------------------------ composition root and interface

        private static void BuildGame(GameObject player, PlayerInputReader input, Camera view, SoundBank bank)
        {
            var interactor = player.GetComponent<PlayerInteractor>();
            var root = new GameObject("Game");
            GameFlow flow = Wire(root.AddComponent<GameFlow>(), ("_input", input));
            Conversation conversation = Wire(root.AddComponent<Conversation>(), ("_interactor", interactor), ("_flow", flow), ("_camera", Object.FindAnyObjectByType<PlayerCameraController>()));
            GraphicsApplier graphics = Wire(root.AddComponent<GraphicsApplier>(), ("_camera", view), ("_sun", RenderSettings.sun), ("_terrain", Terrain.activeTerrain));
            PreviewStage mirror = BuildMirror();

            var document = new GameObject("Hud", typeof(UIDocument)).GetComponent<UIDocument>();
            document.transform.SetParent(root.transform);
            document.panelSettings = Paths.Require<PanelSettings>(ContentSetup.Panel);
            document.visualTreeAsset = Paths.Require<VisualTreeAsset>(Paths.Content + "/UI/Hud.uxml");
            AudioSource sound = Source(document.transform, "InterfaceSound", bank.Interface, 0f, 0.8f);
            GameHud hud = Wire(document.gameObject.AddComponent<GameHud>(), ("_input", input), ("_interactor", interactor), ("_flow", flow), ("_conversation", conversation), ("_mirror", mirror), ("_source", sound));

            Wire(root.AddComponent<GameInstaller>(), ("_assets", Paths.Require<GameAssets>(ContentSetup.Game)), ("_player", player.GetComponent<PlayerMotor>()), ("_body", player.GetComponentInChildren<CharacterView>()),
                ("_interactor", interactor), ("_hud", hud), ("_graphics", graphics));
        }

        /// <summary>The character shown in the inventory. High above the valley, so that nothing shades or crosses it.</summary>
        private static PreviewStage BuildMirror()
        {
            RenderTexture image = Paths.LoadOrCreate(Paths.Settings + "/Mirror.renderTexture", () => new RenderTexture(720, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 });
            Transform root = new GameObject("Mirror").transform;
            root.position = new Vector3(0f, 400f, 0f);
            var camera = new GameObject("MirrorCamera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(root, false);
            camera.targetTexture = image;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << ProjectSetup.PreviewLayer;
            camera.fieldOfView = 28f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 12f;
            camera.allowHDR = false;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;
            var lights = new GameObject("Lights");
            CharacterBuilder.Lamp(lights.transform, "Key", LightType.Point, new Vector3(1.4f, 2.3f, 2f), Vector3.up, "#FFE3BD", 3.2f, 7f);
            CharacterBuilder.Lamp(lights.transform, "Fill", LightType.Point, new Vector3(-1.8f, 1.4f, 1.8f), Vector3.up, "#A9C6F2", 1.6f, 7f);
            PreviewStage stage = CharacterBuilder.Stage(root, camera, lights);
            // In the adventure the inventory's mirror shows what is equipped (3.2 §4), not the creator's choice.
            Object.DestroyImmediate(stage.GetComponent<Aetherforge.Presentation.PreviewWeapon>());
            CharacterBuilder.EquippedWeapons(stage.GetComponentInChildren<CharacterView>(true), drawn: true);
            stage.gameObject.SetActive(false);
            camera.enabled = false;
            return stage;
        }

        // ------------------------------------------------------------ crystal

        private static void BuildShard(Transform root)
        {
            Vector3 ground = WorldBuilder.OnGround(ValleyLayout.Shard);
            var node = new GameObject("AetherShard_Arch") { layer = ProjectSetup.InteractableLayer };
            node.transform.SetParent(root);
            node.transform.position = ground;
            var trigger = node.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.7f;
            trigger.center = Vector3.up * 0.5f;

            Transform focus = new GameObject("Focus").transform;
            focus.SetParent(node.transform, false);
            focus.localPosition = Vector3.up * 0.7f;

            GameObject visual = WorldBuilder.Group(node.transform, "Visual").gameObject;
            visual.transform.localPosition = Vector3.zero;
            WorldBuilder.Place(Paths.Environments + "/Models/AetherShard.fbx", visual.transform, ground + Vector3.down * 0.03f, Quaternion.Euler(0f, 25f, 0f), 1f);
            var glow = new GameObject("Glow", typeof(Light)).GetComponent<Light>();
            glow.transform.SetParent(visual.transform, false);
            glow.transform.localPosition = Vector3.up * 0.8f;
            glow.type = LightType.Point;
            glow.color = MaterialLibrary.Hex("#7CD6FF");
            glow.range = 6f;
            Wire(visual.AddComponent<PulsingLight>(), ("_light", glow));
            EffectsBuilder.Motes(visual.transform, ground + Vector3.up * 0.9f, new Vector3(1.6f, 1.4f, 1.6f), 26, new Color(0.45f, 0.85f, 1f, 0.9f), new Vector2(0.025f, 0.07f));

            ParticleSystem burst = EffectsBuilder.Burst(node.transform, ground + Vector3.up * 0.7f);
            ResourcePickup pickup = Wire(node.AddComponent<ResourcePickup>(), ("_nodeId", "brumeval.arch.shard_01"), ("_focus", focus), ("_visual", visual));
            var collected = (UnityEngine.Events.UnityEvent)typeof(ResourcePickup).GetField("_collected", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pickup);
            UnityEventTools.AddVoidPersistentListener(collected, burst.Play);
            EditorUtility.SetDirty(pickup);
        }

        // ------------------------------------------------------------ sound and particles

        /// <summary>The sky driven by the world clock and the weather: moon, lanterns, interior lights, rain.</summary>
        private static void BuildAtmosphere(Transform root, Transform view, SoundBank bank)
        {
            var moon = new GameObject("Moon", typeof(Light)).GetComponent<Light>();
            moon.transform.SetParent(root);
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.72f, 1f);
            moon.shadows = LightShadows.None;
            moon.intensity = 0f;
            ParticleSystem rain = EffectsBuilder.Rain(root);
            AudioSource rainSound = Source(root, "RainSound", bank.Ambience, 0f, 0f);
            rainSound.clip = AudioSetup.Clip("Rain_Loop");
            rainSound.loop = true;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            Wire(root.gameObject.AddComponent<WorldAtmosphere>(), ("_sun", RenderSettings.sun), ("_moon", moon), ("_sky", MaterialLibrary.Get("MI_Sky")),
                ("_lanterns", lights.Where(l => l.name == "WarmGlow").ToArray()), ("_interior", lights.Where(l => l.name == "InteriorLight").ToArray()),
                ("_rain", rain), ("_rainSound", rainSound), ("_camera", view), ("_roofs", (1 << 0) | (1 << ProjectSetup.PropsLayer)));
        }

        private static void BuildAmbience(Transform root, Transform listener)
        {
            AudioMixerGroupCache groups = new AudioMixerGroupCache();
            Loop(Source(root, "Wind", groups.Ambience, 0f, 0.35f), "Amb_Wind");
            Loop(Source(root, "Music", groups.Music, 0f, 0.4f), "Music_Brumeval");

            AudioSource village = Spatial(Source(root, "Village", groups.Ambience, 1f, 0.6f), new Vector3(8f, 2f, -2f), 10f, 45f);
            Loop(village, "Amb_Village");
            AudioSource fountain = Spatial(Source(root, "Fountain", groups.Ambience, 1f, 0.35f), Vector3.up, 2.5f, 18f);
            Loop(fountain, "Amb_Stream");
            AudioSource stream = Spatial(Source(root, "Stream", groups.Ambience, 1f, 0.7f), new Vector3(4f, 0f, 26f), 4f, 32f);
            Loop(stream, "Amb_Stream");
            Vector3[] course = Enumerable.Range(0, 21).Select(i => -80f + i * 8f).Select(x => new Vector3(x, 0f, ValleyLayout.StreamZ(x))).ToArray();
            Wire(stream.gameObject.AddComponent<StreamAudioFollower>(), ("_listener", listener), ("_course", course));

            AudioClip[] songs = Enumerable.Range(1, 5).Select(i => AudioSetup.Clip("Bird_" + i)).ToArray();
            foreach ((float x, float z) in new[] { (-9f, -33f), (-22f, 12f), (25f, 9f), (-9f, 51f), (18f, 44f) })
            {
                AudioSource bird = Spatial(Source(root, "Birds", groups.Ambience, 1f, 0.5f), WorldBuilder.OnGround(new Vector2(x, z)) + Vector3.up * 6f, 7f, 55f);
                Wire(bird.gameObject.AddComponent<RandomAmbientCalls>(), ("_clips", songs));
            }
        }

        private sealed class AudioMixerGroupCache
        {
            public readonly UnityEngine.Audio.AudioMixerGroup Ambience = AudioSetup.Group("Ambience");
            public readonly UnityEngine.Audio.AudioMixerGroup Music = AudioSetup.Group("Music");
        }

        public static AudioSource Source(Transform parent, string name, UnityEngine.Audio.AudioMixerGroup group, float spatial, float volume)
        {
            var source = new GameObject(name, typeof(AudioSource)).GetComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.outputAudioMixerGroup = group;
            source.spatialBlend = spatial;
            source.volume = volume;
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            return source;
        }

        public static AudioSource Spatial(AudioSource source, Vector3 position, float near, float far)
        {
            source.transform.position = position;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            return source;
        }

        private static void Loop(AudioSource source, string clip)
        {
            source.clip = AudioSetup.Clip(clip);
            source.loop = true;
            source.playOnAwake = true;
        }

        private static void BuildEffects(Transform root)
        {
            foreach (Transform chimney in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name == "Chimney").OrderBy(t => t.position.x))
            {
                Bounds bounds = chimney.GetComponentInChildren<Renderer>().bounds;
                EffectsBuilder.Smoke(root, new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            }
            EffectsBuilder.Motes(root, new Vector3(0f, 2.5f, -22f), new Vector3(46f, 6f, 60f), 260, new Color(1f, 0.88f, 0.62f, 0.55f), new Vector2(0.02f, 0.05f));
            Vector3 arch = WorldBuilder.OnGround(ValleyLayout.Arch);
            EffectsBuilder.Motes(root, arch + Vector3.up * 2.2f, new Vector3(9f, 4.5f, 7f), 60, new Color(0.55f, 0.82f, 1f, 0.7f), new Vector2(0.03f, 0.07f));
            EffectsBuilder.Leaves(root, new Vector3(-8f, 7f, -28f), new Vector3(26f, 3f, 34f));
            EffectsBuilder.Leaves(root, new Vector3(2f, 9f, 46f), new Vector3(34f, 3f, 20f));
        }
    }
}
