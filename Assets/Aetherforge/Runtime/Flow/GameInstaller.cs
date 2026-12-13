using System.Collections;
using Aetherforge.Character;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Quests;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetherforge.Flow
{
    /// <summary>Composition root of the valley: connects the current adventure to the scene and saves its progress.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInstaller : MonoBehaviour
    {
        private const float SaveInterval = 60f;

        [SerializeField] private GameAssets _assets;
        [SerializeField] private PlayerMotor _player;
        [SerializeField] private CharacterView _body;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private GameHud _hud;
        [SerializeField] private GraphicsApplier _graphics;
        [SerializeField] private float _interactionRange = 2f;

        private GameContext _game;
        private bool _pending, _leaving;
        private float _sinceSave;

        public InventoryState Inventory => _game.State.Inventory;
        public GameContext Context => _game;

        private void Awake()
        {
            _game = GameContext.Ensure(_assets);
            if (_game.State == null) _game.StartUnsaved();
            _interactor.Initialize(new GatherInteraction(Inventory, _interactionRange));
            _body.Apply(_game.CurrentLook);
            _game.State.Inventory.Changed += RequestSave;
            _game.State.Equipment.Changed += OnEquipmentChanged;
            _game.State.Quests.Changed += OnQuestChanged;
            _game.State.World.Changed += OnWorldChanged;
        }

        private void Start()
        {
            if (_game.Position.HasValue)
            {
                _player.Teleport(_game.Position.Value + Vector3.up * 0.05f);
                _player.transform.rotation = Quaternion.Euler(0f, _game.Yaw, 0f);
            }
            _hud.Initialize(_game);
            _hud.LeaveRequested += Leave;
            _graphics.Initialize(_game.Settings);
            _game.Settings.Apply();
        }

        private void OnDestroy()
        {
            _game.State.Inventory.Changed -= RequestSave;
            _game.State.Equipment.Changed -= OnEquipmentChanged;
            _game.State.Quests.Changed -= OnQuestChanged;
            _game.State.World.Changed -= OnWorldChanged;
        }

        /// <summary>One save per frame at most, after every listener of a transaction has run.</summary>
        private void LateUpdate()
        {
            _sinceSave += Time.unscaledDeltaTime;
            if (_pending || _sinceSave > SaveInterval) Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();

        public void Save()
        {
            _pending = false;
            _sinceSave = 0f;
            if (_player.IsGrounded) _game.RememberPosition(_player.transform.position, _player.transform.eulerAngles.y);
            _game.Save();
        }

        private void RequestSave() => _pending = true;
        private void OnQuestChanged(QuestDefinition quest) => _pending = true;
        private void OnWorldChanged(WorldFact fact, string id) => _pending = true;

        private void OnEquipmentChanged()
        {
            _body.Apply(_game.CurrentLook);
            _pending = true;
        }

        private void Leave(bool customize)
        {
            if (_leaving) return;
            _leaving = true;
            Save();
            _game.CustomizeRequested = customize;
            StartCoroutine(LoadTitle());
        }

        private static IEnumerator LoadTitle()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Title");
        }
    }
}
