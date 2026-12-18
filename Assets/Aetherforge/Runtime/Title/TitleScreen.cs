using System.Collections;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Persistence;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aetherforge.Title
{
    /// <summary>First screen of the game: main menu, character creation and settings, around one preview.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class TitleScreen : MonoBehaviour
    {
        private const float StickTurn = 160f, StickZoom = 0.9f;

        [SerializeField] private GameAssets _assets;
        [SerializeField] private PreviewStage _stage;
        [SerializeField] private GraphicsApplier _graphics;
        [SerializeField] private AudioSource _source;

        private GameContext _game;
        private UiKit _kit;
        private ContinueResult _profile;
        private VisualElement _menu, _veil;
        private InputAction _look, _cancel, _next, _previous;
        private InputActionMap _ui;
        private int _handledFrame = -1;
        private bool _loading, _returnToValley;

        public UiKit Kit => _kit;
        public CreatorScreen Creator { get; private set; }
        public SettingsScreen Settings { get; private set; }
        public PreviewStage Stage => _stage;
        public ContinueResult Profile => _profile;
        public bool IsMenuOpen => UiKit.IsVisible(_menu);

        private void Start()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            Time.timeScale = 1f;
            _game = GameContext.Ensure(_assets);
            _profile = _game.CustomizeRequested && _game.State != null ? ContinueResult.Ready : _game.Continue();
            _kit = new UiKit(_game, GetComponent<UIDocument>(), _source);
            _menu = _kit.Box(_kit.Root, "menu");
            _menu.name = "menu";
            Creator = new CreatorScreen(_kit, _stage, OnConfirmed, OnCreatorLeft);
            Settings = new SettingsScreen(_kit, CloseSettings, _ => _handledFrame = Time.frameCount);
            _veil = _kit.Box(_kit.Root, "veil", "hidden");
            _veil.pickingMode = PickingMode.Ignore;
            _graphics.Initialize(_game.Settings);
            _game.Settings.Apply();
            ConnectControls();

            _stage.SetOutdoor(false);
            ShowMenu();
            if (_game.CustomizeRequested && _profile == ContinueResult.Ready)
            {
                _returnToValley = true;
                Customize();
            }
            _game.CustomizeRequested = false;
        }

        private void OnDestroy()
        {
            _cancel.performed -= OnCancel;
            _next.performed -= OnNext;
            _previous.performed -= OnPrevious;
            if (_game.Controls.Actions != null)
            {
                _look.Disable();
                _ui.Disable();
            }
            _kit.Dispose();
        }

        private void ConnectControls()
        {
            InputActionAsset actions = _game.Controls.Actions;
            _look = actions.FindAction("Gameplay/Look", true);
            _ui = actions.FindActionMap("UI", true);
            _cancel = _ui.FindAction("Cancel", true);
            _next = _ui.FindAction("NextTab", true);
            _previous = _ui.FindAction("PreviousTab", true);
            _cancel.performed += OnCancel;
            _next.performed += OnNext;
            _previous.performed += OnPrevious;
            _look.Enable();
            _ui.Enable();
        }

        private void Update()
        {
            if (!Creator.IsOpen || !(_look.activeControl?.device is UnityEngine.InputSystem.Gamepad)) return;
            Vector2 stick = _look.ReadValue<Vector2>();
            if (stick.magnitude < _game.Settings[SettingId.DeadZone]) return;
            _stage.Turn(-stick.x * StickTurn * Time.unscaledDeltaTime);
            _stage.ZoomBy(stick.y * StickZoom * Time.unscaledDeltaTime);
        }

        // ------------------------------------------------------------ menu

        private void ShowMenu()
        {
            _menu.Clear();
            _kit.Raw(_menu, "AETHERFORGE", "menu-title");
            _kit.Text(_menu, "title.subtitle", "menu-subtitle");
            bool ready = _profile == ContinueResult.Ready;
            if (ready)
            {
                _kit.Raw(_menu, _game.Profile.Name.Value, "menu-profile").name = "profile-name";
                _kit.Button(_menu, "title.continue", Play, "menu-item", "primary").name = "continue";
            }
            else if (_profile != ContinueResult.NoProfile) _kit.Text(_menu, _profile == ContinueResult.TooRecent ? "title.too_recent" : "title.damaged", "note");
            if (ready && _game.LastRead == SaveStatus.RecoveredFromBackup) _kit.Text(_menu, "title.recovered", "note");

            _kit.Button(_menu, "title.new_game", AskForNewGame, "menu-item").name = "new-game";
            if (ready) _kit.Button(_menu, "title.customize", Customize, "menu-item").name = "customize";
            _kit.Button(_menu, "title.settings", OpenSettings, "menu-item").name = "settings";
            _kit.Button(_menu, "title.quit", Application.Quit, "menu-item").name = "quit";
            UiKit.SetVisible(_menu, true);
            _stage.AutoPreviewGuard = false;
            _stage.SetGait(PreviewGait.Idle);
            _stage.ResetView();
            _stage.Open(ready ? _game.CurrentLook : CharacterLook.StartingOutfit(_assets.Characters.Schema.Default),
                realistic: !_game.Settings.HasFlag(Flow.GameInstaller.LegacyBody));
            UiKit.Focus(_menu.Q<Button>());
        }

        private void AskForNewGame()
        {
            if (_profile == ContinueResult.NoProfile) CreateCharacter();
            else _kit.Confirm(_kit["title.confirm_new"], "title.new_game", CreateCharacter);
        }

        private void CreateCharacter()
        {
            UiKit.SetVisible(_menu, false);
            Creator.Open(GameContext.DefaultName, _assets.Characters.Schema.Default, null);
        }

        private void Customize()
        {
            UiKit.SetVisible(_menu, false);
            Creator.Open(_game.Profile.Name.Value, _game.Look, _game.State.Equipment);
        }

        private void OnConfirmed(CharacterName name, Appearance look)
        {
            Creator.Hide();
            if (Creator.IsForNewCharacter) _game.StartNew(name, look);
            else
            {
                _game.Customize(name, look);
                if (!_returnToValley)
                {
                    ShowMenu();
                    return;
                }
            }
            Play();
        }

        private void OnCreatorLeft()
        {
            Creator.Hide();
            if (_returnToValley) Play();
            else ShowMenu();
        }

        private void OpenSettings()
        {
            UiKit.SetVisible(_menu, false);
            Settings.Open();
        }

        private void CloseSettings()
        {
            Settings.Hide();
            ShowMenu();
        }

        private void Play()
        {
            if (_loading) return;
            _loading = true;
            UiKit.SetVisible(_menu, false);
            UiKit.SetVisible(_veil, true);
            StartCoroutine(LoadValley());
        }

        private static IEnumerator LoadValley()
        {
            yield return new WaitForSecondsRealtime(0.45f);
            yield return SceneManager.LoadSceneAsync("Brumeval");
        }

        // ------------------------------------------------------------ controls

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (_handledFrame == Time.frameCount || _loading || _game.Controls.IsListening) return;
            _handledFrame = Time.frameCount;
            if (Creator.IsOpen) Creator.RequestLeave();
            else if (Settings.IsOpen)
            {
                if (Settings.TryLeave()) CloseSettings();
            }
            else if (_kit.IsDialogOpen) _kit.Dismiss();
        }

        private void OnNext(InputAction.CallbackContext context) => Step(1);
        private void OnPrevious(InputAction.CallbackContext context) => Step(-1);

        private void Step(int direction)
        {
            if (Settings.IsOpen) Settings.Step(direction);
            else Creator.Step(direction);
        }
    }
}
