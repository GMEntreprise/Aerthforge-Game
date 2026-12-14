#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using Aetherforge.Settings;
using Aetherforge.World;
using Unity.Cinemachine;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Aetherforge.Diagnostics
{
    /// <summary>
    /// Development builds only: started with "-benchmark folder". Plays a new character kept in that folder
    /// (the player's own save and preferences are never touched), measures the Phase 01 views at every
    /// quality, then the Phase 02 scenarios at the highest one, and quits.
    /// </summary>
    public sealed class BenchmarkRun : MonoBehaviour
    {
        private static readonly (string name, Vector3 place, float yaw)[] Views =
        {
            ("arrivee", new Vector3(-1.5f, 0f, -47f), 0f), ("place", new Vector3(-0.5f, 0f, -9.5f), 5f),
            ("foret", new Vector3(4.5f, 0f, 33.5f), 8f), ("point de vue", new Vector3(-40f, 0f, -20.5f), 68f)
        };

        private static string s_folder;

        private readonly HashSet<Key> _held = new HashSet<Key>();
        private readonly StringBuilder _report = new StringBuilder("quality,scenario,frames,median_ms,p95_ms,max_ms,frames_over_50ms,gc_bytes_per_frame,draw_calls,setpass,triangles,memory_mb,objects_added,materials_added,meshes_added,characters,worst_frame_at,gc_runs,check,mean_ms,p99_ms,frames_over_33ms,frames_over_100ms,cpu_main_median_ms,cpu_main_p95_ms,gpu_median_ms,gpu_p95_ms\n");
        private readonly StringBuilder _slow = new StringBuilder("quality,scenario,frame,frame_ms,main_thread_ms,cpu_main_ms,cpu_render_ms,gpu_ms,gc_ran\n");
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private string _check = "";
        private Keyboard _keyboard;
        private PlayerMotor _motor;
        private CinemachineOrbitalFollow _orbit;
        private GameFlow _flow;
        private GameContext _game;
        private Camera _lens;
        private RenderTexture _target;
        private ProfilerRecorder _gc, _memory, _draws, _passes, _triangles, _mainThread;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Prepare()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-benchmark");
            if (index < 0 || index + 1 >= arguments.Length) return;
            s_folder = arguments[index + 1];
            GameContext.Isolate(Path.Combine(s_folder, "save"), new MemoryStore());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromCommandLine()
        {
            if (s_folder == null) return;
            var runner = new GameObject("Benchmark");
            DontDestroyOnLoad(runner);
            runner.AddComponent<BenchmarkRun>();
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(s_folder);
            Application.runInBackground = true;
            yield return null;
            GameAssets assets = Resources.FindObjectsOfTypeAll<GameAssets>().First();
            _game = GameContext.Ensure(assets);
            CharacterName.TryParse("Banc", out CharacterName name);
            _game.StartNew(name, assets.Characters.Schema.Default);
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return new WaitForSecondsRealtime(2f);

            _motor = FindAnyObjectByType<PlayerMotor>();
            _orbit = FindAnyObjectByType<CinemachineOrbitalFollow>();
            _flow = FindAnyObjectByType<GameFlow>();
            _lens = Camera.main;
            // The window may not have the focus while it is measured: keyboards must stay active.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keyboard = InputSystem.AddDevice<Keyboard>("BenchmarkKeyboard");
            _target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");

            // Shaders compile on first sight: look around every view once before measuring anything.
            for (int level = 0; level < QualitySettings.count; level++)
            {
                SetQuality(level);
                foreach ((string _, Vector3 place, float yaw) in Views)
                {
                    Place(place, yaw);
                    yield return new WaitForSecondsRealtime(1.5f);
                }
            }

            for (int level = 0; level < QualitySettings.count; level++)
            {
                SetQuality(level);
                foreach ((string view, Vector3 place, float yaw) in Views)
                {
                    Place(place, yaw);
                    yield return new WaitForSecondsRealtime(2.5f);
                    yield return Measure(view, Wait(4f));
                }
            }

            SetQuality(QualitySettings.count - 1);
            yield return Scenario("01 pont immobile", () => Place(new Vector3(4f, 0f, 26f), 0f), OnBridge());
            yield return Scenario("02 sprint vers l'arche", () => Place(new Vector3(3.5f, 0f, 8f), 3f), Sprint());
            yield return Scenario("03 accroupi debout", () => Place(new Vector3(0f, 0f, -6f), 0f), CrouchRepeatedly());
            Door door = GameObject.Find("Life/WorkshopDoor").GetComponent<Door>();
            yield return Scenario("04 course par la porte", () => PlaceNear(door.transform.position, door.transform.forward, 1.4f), ThroughDoor(door));
            yield return Scenario("05 inventaire ouvert ferme", () => Place(new Vector3(0f, 0f, -6f), 0f), InventoryRepeatedly());
            yield return Scenario("06 vingt coiffures", null, Looks("hair.style"));
            yield return Scenario("07 vingt teintures", null, Looks("dye.torso"));
            BridgeGuardian elwen = FindAnyObjectByType<BridgeGuardian>();
            yield return Scenario("09 dialogue ouvert ferme", () => NearElwen(elwen), DialogueRepeatedly(elwen));
            yield return Scenario("10 quete terminee", () => NearElwen(elwen), CompleteQuest(elwen));
            yield return Scenario("08 echarpe equipee retiree", () => Place(new Vector3(0f, 0f, -6f), 0f), ScarfRepeatedly());
            yield return Scenario("11 elwen et lumelin", () => Place(new Vector3(-1f, 0f, 8f), 0f), Wait(6f));

            // Phase 2.5: the living village.
            PlayerInteractor interactor = _motor.GetComponent<PlayerInteractor>();
            Seat bench = FindObjectsByType<Seat>(FindObjectsInactive.Exclude).First(x => x.Id == "seat.bench.m4p6_2p8.right");
            yield return Scenario("12 assis sur le banc", () => PlaceNear(bench.FocusPoint, bench.transform.forward, 1.1f), Sit(interactor));
            WorldObject jar = FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude).Where(o => o.Id.StartsWith("object.jar.", StringComparison.Ordinal))
                .OrderBy(o => (o.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude).First();
            yield return Scenario("13 porter une jarre", () => PlaceNear(jar.FocusPoint, Vector3.back, 1.2f), Carry(interactor));
            WaterSpot stream = FindObjectsByType<WaterSpot>(FindObjectsInactive.Exclude).First(x => x.Id.StartsWith("water.stream.", StringComparison.Ordinal));
            yield return Scenario("14 boire au ruisseau", () => PlaceNear(stream.Stand, -stream.transform.forward, 1.2f), Drink(interactor));
            yield return Scenario("15 habitants sur la place", () => Place(new Vector3(2f, 0f, -7f), 0f), Wait(6f));
            yield return Scenario("16 parcours du village", () => Place(new Vector3(-1.5f, 0f, -40f), 0f), Walkabout());

            File.WriteAllText(Path.Combine(s_folder, "benchmark.csv"), _report.ToString());
            File.WriteAllText(Path.Combine(s_folder, "slow_frames.csv"), _slow.ToString());
            InputSystem.RemoveDevice(_keyboard);
            _gc.Dispose();
            _memory.Dispose();
            _draws.Dispose();
            _passes.Dispose();
            _triangles.Dispose();
            _mainThread.Dispose();
            Application.Quit();
        }

        private static void SetQuality(int level)
        {
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        private IEnumerator Scenario(string name, Action setup, IEnumerator script)
        {
            setup?.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Measure(name, script);
            Release();
            _flow.Resume();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        /// <summary>
        /// Offscreen and fully synchronised: CPU and GPU work add up, whatever the window manager does.
        /// Real play overlaps them, so these figures are an upper bound. Every object, material and mesh
        /// created during the scenario and still alive afterwards is counted.
        /// </summary>
        private IEnumerator Measure(string scenario, IEnumerator script)
        {
            int objects = Resources.FindObjectsOfTypeAll<GameObject>().Length;
            int materials = Resources.FindObjectsOfTypeAll<Material>().Length;
            int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            _lens.targetTexture = _target;
            yield return null;
            yield return null;
            var frames = new List<float>(4096);
            var cpu = new List<float>(4096);
            var gpu = new List<float>(4096);
            string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            double garbage = 0;
            var steps = new Stack<IEnumerator>();
            steps.Push(script);
            int collections = GC.CollectionCount(0);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (steps.Count > 0)
            {
                IEnumerator top = steps.Peek();
                if (!top.MoveNext())
                {
                    steps.Pop();
                    continue;
                }
                if (top.Current is IEnumerator inner)
                {
                    steps.Push(inner);
                    continue;
                }
                yield return null;
                AsyncGPUReadback.Request(_target, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
                float elapsed = (float)clock.Elapsed.TotalMilliseconds;
                frames.Add(elapsed);
                clock.Restart();
                garbage += _gc.LastValue;
                // Frame timings arrive a few frames late; they describe the same steady scenario.
                FrameTimingManager.CaptureFrameTimings();
                bool timed = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
                if (timed && _timing[0].gpuFrameTime > 0)
                {
                    cpu.Add((float)_timing[0].cpuMainThreadFrameTime);
                    gpu.Add((float)_timing[0].gpuFrameTime);
                }
                int ran = GC.CollectionCount(0) - collections;
                if (elapsed > 33f && frames.Count > 1)
                    _slow.AppendLine(FormattableString.Invariant($"{quality},{scenario},{frames.Count - 1},{elapsed:F1},{_mainThread.LastValue / 1e6:F1},{(timed ? _timing[0].cpuMainThreadFrameTime : -1):F1},{(timed ? _timing[0].cpuRenderThreadFrameTime : -1):F1},{(timed ? _timing[0].gpuFrameTime : -1):F1},{ran}"));
            }
            int count = frames.Count;
            int spikes = frames.Count(f => f > 50f);
            // The first frame pays for switching the camera to the measurement texture: steady state starts after it.
            List<float> steady = frames.Skip(1).OrderBy(f => f).ToList();
            float Pick(List<float> list, float q) => list.Count == 0 ? -1f : list[Math.Min(list.Count - 1, (int)(list.Count * q))];
            cpu.Sort();
            gpu.Sort();
            string extra = FormattableString.Invariant($",{steady.Average():F2},{Pick(steady, 0.99f):F2},{steady.Count(f => f > 33f)},{steady.Count(f => f > 100f)},{Pick(cpu, 0.5f):F2},{Pick(cpu, 0.95f):F2},{Pick(gpu, 0.5f):F2},{Pick(gpu, 0.95f):F2}");
            int worst = frames.IndexOf(frames.Max());
            collections = GC.CollectionCount(0) - collections;
            frames.Sort();
            string file = Path.Combine(s_folder, QualitySettings.names[QualitySettings.GetQualityLevel()] + "_" + string.Concat(scenario.Where(char.IsLetterOrDigit)));
            _lens.Render();
            SaveImage(_target, file + ".png");
            _lens.targetTexture = null;
            yield return null;
            yield return null;
            ScreenCapture.CaptureScreenshot(file + "_window.png");
            yield return new WaitForSecondsRealtime(0.3f);
            Resources.UnloadUnusedAssets();
            GC.Collect();
            yield return null;
            _report.AppendLine(FormattableString.Invariant(
                $"{QualitySettings.names[QualitySettings.GetQualityLevel()]},{scenario},{count},{frames[count / 2]:F2},{frames[(int)(count * 0.95f)]:F2},{frames[count - 1]:F2},{spikes},{garbage / count:F0},{_draws.LastValue},{_passes.LastValue},{_triangles.LastValue},{_memory.LastValue / 1048576}") + "," + FormattableString.Invariant(
                $"{Resources.FindObjectsOfTypeAll<GameObject>().Length - objects},{Resources.FindObjectsOfTypeAll<Material>().Length - materials},{Resources.FindObjectsOfTypeAll<Mesh>().Length - meshes},{FindObjectsByType<CharacterView>(FindObjectsInactive.Include).Length},{worst}/{count},{collections},{_check}") + extra);
            _check = "";
        }

        // ------------------------------------------------------------ scenarios

        private static IEnumerator Wait(float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return null;
        }

        private IEnumerator Until(Func<bool> condition, float limit = 3f)
        {
            for (float end = Time.realtimeSinceStartup + limit; !condition() && Time.realtimeSinceStartup < end;) yield return null;
        }

        private IEnumerator OnBridge()
        {
            yield return Wait(4f);
            int solid = Physics.DefaultRaycastLayers & ~(1 << _motor.gameObject.layer);
            bool deck = Physics.Raycast(_motor.transform.position + Vector3.up, Vector3.down, out RaycastHit hit, 3f, solid, QueryTriggerInteraction.Ignore) && !(hit.collider is TerrainCollider);
            _check = (deck ? "on " : "off ") + hit.collider?.name;
        }

        private IEnumerator Sit(PlayerInteractor interactor)
        {
            yield return Tap(Key.E);
            yield return Wait(4f);
            _check = "seated " + interactor.IsSeated;
            yield return Tap(Key.Space);
            yield return Wait(1.2f);
        }

        private IEnumerator Carry(PlayerInteractor interactor)
        {
            yield return Tap(Key.E);
            bool carrying = interactor.Carrier.IsCarrying;
            Press(Key.W);
            yield return Wait(3f);
            Release(Key.W);
            _check = "carrying " + carrying;
            interactor.Carrier.Cancel();
        }

        private IEnumerator Drink(PlayerInteractor interactor)
        {
            yield return Tap(Key.E);
            bool drank = false;
            for (float end = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < end;)
            {
                drank |= interactor.IsGathering;
                yield return null;
            }
            _check = "drank " + drank;
        }

        /// <summary>A walk through the village with the camera turning, the way a player looks around.</summary>
        private IEnumerator Walkabout()
        {
            Vector3 start = _motor.transform.position;
            Press(Key.W);
            for (float t = 0f; t < 14f; t += Time.unscaledDeltaTime)
            {
                _orbit.HorizontalAxis.Value = Mathf.Sin(t * 0.5f) * 70f;
                yield return null;
            }
            Release(Key.W);
            _check = FormattableString.Invariant($"walked {Vector3.Distance(start, _motor.transform.position):F1} m");
        }

        private IEnumerator Sprint()
        {
            Press(Key.W);
            yield return null;
            Press(Key.LeftShift);
            Vector3 start = _motor.transform.position;
            yield return Wait(4f);
            _check = FormattableString.Invariant($"travelled {Vector3.Distance(start, _motor.transform.position):F1} m at {_motor.Speed:F1} m/s");
        }

        private IEnumerator CrouchRepeatedly()
        {
            int crouched = 0;
            for (int i = 0; i < 4; i++)
            {
                Press(Key.LeftCtrl);
                yield return Wait(0.6f);
                if (_motor.Posture == Domain.Movement.Posture.Crouching) crouched++;
                Release(Key.LeftCtrl);
                yield return Wait(0.6f);
            }
            _check = "crouched " + crouched + "/4 standing " + (_motor.Posture == Domain.Movement.Posture.Standing);
        }

        private IEnumerator ThroughDoor(Door door)
        {
            yield return Tap(Key.E);
            yield return Until(() => door.Phase == Domain.Interaction.DoorPhase.Open);
            _check = "door " + door.Phase;
            float deepest = 0f;
            for (int i = 0; i < 2; i++)
            {
                Press(Key.W);
                yield return Wait(1f);
                deepest = Mathf.Max(deepest, -Vector3.Dot(_motor.transform.position - door.transform.position, door.transform.forward));
                Release(Key.W);
                Press(Key.S);
                yield return Wait(1f);
                Release(Key.S);
            }
            _check += FormattableString.Invariant($" inside {deepest:F1} m");
        }

        private IEnumerator InventoryRepeatedly()
        {
            int opened = 0;
            for (int i = 0; i < 12; i++)
            {
                yield return Tap(Key.I);
                if (_flow.Mode == GameMode.Inventory) opened++;
                yield return Wait(0.3f);
            }
            _check = "inventory open " + opened + "/12";
        }

        /// <summary>Twenty different values of one appearance field shown on the player.</summary>
        private IEnumerator Looks(string field)
        {
            CharacterView view = _motor.GetComponentInChildren<CharacterView>();
            string[] options = _game.Assets.Characters.Fields.First(f => f.Id == field).Options.Select(o => o.Id).ToArray();
            for (int i = 0; i < 20; i++)
            {
                view.Apply(CharacterLook.Of(_game.Look.With(field, options[i % options.Length]), _game.State.Equipment));
                yield return Wait(0.15f);
            }
            _check = "shown " + view.Look.Appearance[field];
            view.Apply(_game.CurrentLook);
        }

        private IEnumerator ScarfRepeatedly()
        {
            EquipmentState equipment = _game.State.Equipment;
            for (int i = 0; i < 10; i++)
            {
                equipment.Unequip(EquipmentSlot.Scarf);
                yield return Wait(0.2f);
                IReadOnlyList<InventoryStack> slots = _game.State.Inventory.Slots;
                int scarf = Enumerable.Range(0, slots.Count).First(s => !slots[s].IsEmpty && slots[s].Item.Value.StartsWith("equipment.scarf", StringComparison.Ordinal));
                equipment.Equip(scarf);
                yield return Wait(0.2f);
            }
            _check = "scarf " + equipment[EquipmentSlot.Scarf].Item.Value + " inventory " + _game.State.Inventory.Slots.Count(x => !x.IsEmpty);
        }

        private IEnumerator DialogueRepeatedly(BridgeGuardian elwen)
        {
            int talks = 0;
            for (int i = 0; i < 3; i++)
            {
                NearElwen(elwen);
                yield return Wait(0.3f);
                yield return Tap(Key.E);
                yield return Until(() => _flow.Mode == GameMode.Dialogue);
                if (_flow.Mode == GameMode.Dialogue) talks++;
                yield return Wait(0.8f);
                yield return Tap(Key.Escape);
                yield return Wait(0.6f);
            }
            _check = "dialogues " + talks + "/3 closed " + (_flow.Mode == GameMode.Exploring) + " elwen " + elwen.Phase;
        }

        /// <summary>Accept, gather the crystal, return and receive the scarf, with the dialogue answered as a click would.</summary>
        private IEnumerator CompleteQuest(BridgeGuardian elwen)
        {
            Conversation conversation = FindAnyObjectByType<Conversation>();
            yield return Tap(Key.E);
            yield return Until(() => _flow.Mode == GameMode.Dialogue);
            yield return Wait(0.5f);
            conversation.Runner.Choose(0);
            yield return Wait(0.5f);
            conversation.Runner.Choose(0);
            yield return Wait(0.5f);
            ResourcePickup pickup = FindAnyObjectByType<ResourcePickup>();
            Vector3 p = pickup.transform.position;
            Place(new Vector3(p.x - 0.3f, 0f, p.z - 1.3f), 10f);
            yield return Wait(1f);
            yield return Tap(Key.E);
            yield return Wait(1.8f);
            NearElwen(elwen);
            yield return Wait(1f);
            yield return Tap(Key.E);
            yield return Until(() => _flow.Mode == GameMode.Dialogue);
            yield return Wait(0.5f);
            conversation.Runner.Choose(0);
            yield return Wait(0.8f);
            conversation.Runner.Choose(0);
            yield return Wait(0.8f);
            _check = "quest " + _game.State.Quests.StatusOf("quest.whispers_of_the_arch") + " scarves " + _game.State.Inventory.QuantityOf(new ItemId("equipment.scarf.brumeval"));
        }

        // ------------------------------------------------------------ placing and keys

        /// <summary>On whatever is highest at that place: terrain, bridge deck or floor.</summary>
        private void Place(Vector3 place, float yaw)
        {
            // Every solid layer but the player's own: the bridge deck is a prop.
            int solid = Physics.DefaultRaycastLayers & ~(1 << _motor.gameObject.layer);
            float top = Physics.Raycast(new Vector3(place.x, 200f, place.z), Vector3.down, out RaycastHit hit, 400f, solid, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : Terrain.activeTerrain.SampleHeight(place) + Terrain.activeTerrain.transform.position.y;
            _motor.Teleport(new Vector3(place.x, top + 0.1f, place.z));
            _motor.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, yaw);
        }

        private void PlaceNear(Vector3 target, Vector3 side, float distance)
        {
            side = Vector3.ProjectOnPlane(side, Vector3.up).normalized;
            Place(target + side * distance, Quaternion.LookRotation(-side).eulerAngles.y);
        }

        private void NearElwen(BridgeGuardian elwen) => PlaceNear(elwen.transform.position, new Vector3(-1f, 0f, -0.6f), 1.5f);

        private void Press(Key key)
        {
            _held.Add(key);
            Send();
        }

        private void Release(Key key)
        {
            _held.Remove(key);
            Send();
        }

        private void Release()
        {
            _held.Clear();
            Send();
        }

        private void Send() => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(_held.ToArray()));

        private IEnumerator Tap(Key key)
        {
            Press(key);
            yield return null;
            yield return null;
            Release(key);
            yield return null;
        }

        private static void SaveImage(RenderTexture source, string path)
        {
            RenderTexture.active = source;
            var image = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(path, image.EncodeToPNG());
            Destroy(image);
        }
    }
}
#endif
