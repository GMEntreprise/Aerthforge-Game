using System.Collections.Generic;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Quests;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Inventory;
using Aetherforge.Session;
using Aetherforge.Settings;
using Aetherforge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Prompt, notifications, quest tracker and pause menu; opens the other screens when the mode changes.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHud : MonoBehaviour
    {
        private const float ToastDuration = 3.4f;
        private static readonly string[] HintedActions = { "Move", "Sprint", "Crouch", "Jump", "Inventory", "QuestJournal", "Pause" };

        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private GameFlow _flow;
        [SerializeField] private Conversation _conversation;
        [SerializeField] private PreviewStage _mirror;
        [SerializeField] private AudioSource _source;
        [SerializeField] private float _hintDuration = 18f;
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _view;
        [SerializeField] private ObjectiveLocator _objective;
        [SerializeField] private VillageLife _village;
        [SerializeField] private PlayerCarrier _carrier;
        [SerializeField] private FishingController _fishing;

        private readonly List<(string text, Texture2D icon)> _pending = new List<(string, Texture2D)>();
        private UiKit _kit;
        private VisualElement _prompt, _toast, _toastIcon, _pause, _scrim, _hints, _tracker;
        private Label _promptKey, _promptText, _toastText, _hintText, _trackerTitle, _trackerText;
        private float _toastLeft;
        private InteractionOffer _offer;
        private VisualElement _promptMain, _promptMore, _subtitle;
        private Label _subtitleSpeaker, _subtitleText;
        private float _subtitleUntil;

        public bool IsPromptVisible => UiKit.IsVisible(_prompt);
        public bool IsInventoryVisible => Book.IsOpen && Book.Page == GameMode.Inventory;
        public string PromptText => _offer.PrimaryRefused ? _promptText.text : _promptKey.text + " " + _promptText.text;
        public InteractionOffer Offer => _offer;
        public string SubtitleText => UiKit.IsVisible(_subtitle) ? _subtitleSpeaker.text + " " + _subtitleText.text : string.Empty;
        public string ToastText => UiKit.IsVisible(_toast) ? _toastText.text : string.Empty;
        public UiKit Kit => _kit;
        public BookScreen Book { get; private set; }
        public WorldStatusView Status { get; private set; }
        public MapScreen Map { get; private set; }
        public TutorialView Tutorial { get; private set; }
        public GestureWheelView Gestures { get; private set; }
        public FishingView Fishing { get; private set; }
        /// <summary>The name of the place just discovered, while its banner shows.</summary>
        public string DiscoveryText => UiKit.IsVisible(_discovery) ? _discoveryName.text : string.Empty;

        private VisualElement _discovery;
        private Label _discoveryName;
        private float _discoveryLeft;
        public DialogueScreen Dialogue { get; private set; }
        public SettingsScreen Settings { get; private set; }

        /// <summary>The player asked to leave the valley for the title screen, or for the wardrobe when true.</summary>
        public event System.Action<bool> LeaveRequested;

        private GameContext Game => _kit.Game;

        public void Initialize(GameContext game)
        {
            _kit = new UiKit(game, GetComponent<UIDocument>(), _source);
            VisualElement root = _kit.Root;
            _scrim = root.Q("scrim");
            _hints = root.Q("hints");
            _hintText = root.Q<Label>("hint-text");
            _prompt = root.Q("prompt");
            _promptMain = root.Q("prompt-main");
            _promptMore = root.Q("prompt-more");
            _subtitle = root.Q("subtitle");
            _subtitleSpeaker = root.Q<Label>("subtitle-speaker");
            _subtitleText = root.Q<Label>("subtitle-text");
            _promptKey = root.Q<Label>("prompt-key");
            _promptText = root.Q<Label>("prompt-text");
            _toast = root.Q("toast");
            _toastIcon = root.Q("toast-icon");
            _toastText = root.Q<Label>("toast-text");
            _tracker = root.Q("tracker");
            _trackerTitle = root.Q<Label>("tracker-title");
            _trackerText = root.Q<Label>("tracker-text");

            Book = new BookScreen(_kit, _mirror, _flow, Notify, () => LeaveRequested?.Invoke(true));
            VillageResident[] residents = _village != null ? _village.Residents : null;
            Status = new WorldStatusView(_kit, root, game.Assets.Map, game.Assets.BuildProjection(), _player, _view, _objective, residents);
            Map = new MapScreen(_kit, root, game.Assets.Map, game.Assets.BuildProjection(), _player, _objective, residents);
            Tutorial = new TutorialView(_kit, root, TutorialKey);
            Gestures = new GestureWheelView(_kit, root);
            _input.GestureWheelOpened += OnGestureWheelOpened;
            _input.GestureWheelClosed += OnGestureWheelClosed;
            Fishing = new FishingView(_kit, root, _fishing);
            BuildDiscovery(root);
            game.State.Locations.Discovered += OnDiscovered;
            if (_fishing != null) _fishing.Ended += OnFishingEnded;
            _interactor.Started += OnStarted;
            _interactor.Greeted += OnGreetedTutorial;
            game.State.Tutorials.Changed += RefreshOverlay;
            Dialogue = new DialogueScreen(_kit, _conversation);
            BuildPause();
            BuildWelcome();
            Settings = new SettingsScreen(_kit, () => _flow.Back(), OnListening);
            _toast.BringToFront();

            _interactor.OfferChanged += ShowOffer;
            _interactor.Completed += OnInteractionCompleted;
            _conversation.Refused += OnRefused;
            _input.DeviceChanged += RefreshBindings;
            _input.NextTabPressed += NextTab;
            _input.PreviousTabPressed += PreviousTab;
            _flow.ModeChanged += OnModeChanged;
            _flow.MayLeave = MayLeave;
            game.Controls.Changed += RefreshBindings;
            game.State.Quests.Changed += OnQuestChanged;
            _kit.Refreshed += RefreshBindings;
            RefreshBindings();
            ShowOffer(_interactor.Offer);
        }

        private void OnDestroy()
        {
            if (_kit == null) return;
            Game.State.Tutorials.Changed -= RefreshOverlay;
            _interactor.Started -= OnStarted;
            _interactor.Greeted -= OnGreetedTutorial;
            if (_input != null)
            {
                _input.GestureWheelOpened -= OnGestureWheelOpened;
                _input.GestureWheelClosed -= OnGestureWheelClosed;
            }
            if (_fishing != null) _fishing.Ended -= OnFishingEnded;
            Game.State.Locations.Discovered -= OnDiscovered;
            _interactor.OfferChanged -= ShowOffer;
            _interactor.Completed -= OnInteractionCompleted;
            _conversation.Refused -= OnRefused;
            _input.DeviceChanged -= RefreshBindings;
            _input.NextTabPressed -= NextTab;
            _input.PreviousTabPressed -= PreviousTab;
            _flow.ModeChanged -= OnModeChanged;
            Game.Controls.Changed -= RefreshBindings;
            Game.State.Quests.Changed -= OnQuestChanged;
            Book.Dispose();
            _kit.Dispose();
        }

        private float _moved, _looked;
        private bool _fishingOverlay;

        private void Update()
        {
            bool exploring = _flow.Mode == GameMode.Exploring;
            bool fishing = _interactor.IsFishing;
            if (fishing != _fishingOverlay)
            {
                _fishingOverlay = fishing;
                RefreshOverlay();
            }
            if (Status != null && exploring && !fishing) Status.Update();
            if (Map != null && Map.IsOpen) Map.Update();
            UpdateGestureWheel();
            Fishing?.Update();
            if (_discoveryLeft > 0f && (_discoveryLeft -= Time.unscaledDeltaTime) <= 0f) UiKit.SetVisible(_discovery, false);
            if (exploring && !fishing && _kit != null) ReportTutorials();
            if (_toastLeft > 0f && (_toastLeft -= Time.unscaledDeltaTime) <= 0f) UiKit.SetVisible(_toast, false);
            else if (_toastLeft <= 0f && _pending.Count > 0) ShowNextToast();
            if (_hintDuration > 0f && (_hintDuration -= Time.deltaTime) <= 0f) RefreshOverlay();
        }

        /// <summary>Messages wait for each other instead of replacing one another.</summary>
        public void Notify(string text, Texture2D icon)
        {
            if (_toastLeft > 0f && _toastText.text == text) return;
            _pending.Add((text, icon));
        }

        /// <summary>Only the latest objective matters: older ones that were still waiting are dropped.</summary>
        private void NotifyObjective(string text)
        {
            string prefix = _kit["quest.updated"];
            _pending.RemoveAll(p => p.text.StartsWith(prefix, System.StringComparison.Ordinal));
            Notify(prefix + "  " + text, null);
        }

        private void ShowNextToast()
        {
            (string text, Texture2D icon) = _pending[0];
            _pending.RemoveAt(0);
            _toastText.text = text;
            UiKit.SetShown(_toastIcon, icon != null);
            if (icon != null) _toastIcon.style.backgroundImage = icon;
            _toastLeft = ToastDuration;
            UiKit.SetVisible(_toast, true);
        }

        // ------------------------------------------------------------ pause

        // ------------------------------------------------------------ welcome (phase 2.8.3)

        private void BuildWelcome()
        {
            _welcome = _kit.Box(_kit.Root, "surface", "panel", "welcome", "hidden");
            _welcome.name = "welcome";
            _kit.Text(_welcome, "welcome.title", "title");
            _kit.Box(_welcome, "rule");
            _kit.Text(_welcome, "welcome.text", "welcome-text");
            var actions = _kit.Box(_welcome, "welcome-actions");
            actions.name = "welcome-actions";
            var buttons = _kit.Box(_welcome, "welcome-buttons");
            _kit.Button(buttons, "welcome.start", CloseWelcome);
            _kit.Button(buttons, "welcome.controls", () =>
            {
                CloseWelcome();
                _flow.Enter(GameMode.Settings);
            });
            _kit.Button(buttons, "welcome.skip", CloseWelcome);
        }

        private void ShowWelcome()
        {
            if (_welcome == null) return;
            VisualElement actions = _welcome.Q("welcome-actions");
            actions.Clear();
            foreach ((string action, string key) in new[] { ("Move", "welcome.move"), ("Look", "welcome.look"), ("Interact", "welcome.interact"),
                         ("Greet", "welcome.greet"), ("GestureWheel", "welcome.gestures"), ("Map", "welcome.map") })
            {
                var line = new Label("[" + TutorialKey(action) + "]  " + _kit[key]);
                line.AddToClassList("welcome-line");
                actions.Add(line);
            }
            _flow.Enter(GameMode.Welcome);
        }

        private void CloseWelcome()
        {
            Game.Settings.SetFlag(WelcomeSeen);
            if (_flow.Mode == GameMode.Welcome) _flow.Back();
        }

        public bool IsWelcomeVisible => _welcome != null && UiKit.IsVisible(_welcome);

        private void BuildPause()
        {
            _pause = _kit.Box(_kit.Root, "surface", "panel", "pause", "hidden");
            _pause.name = "pause";
            _kit.Text(_pause, "pause.title", "title");
            _kit.Box(_pause, "rule");
            _kit.Button(_pause, "pause.resume", _flow.Resume);
            _kit.Button(_pause, "pause.settings", () => _flow.Enter(GameMode.Settings));
            _kit.Button(_pause, "pause.menu", () => LeaveRequested?.Invoke(false));
            _kit.Button(_pause, "pause.quit", AskToQuit);
        }

        private void AskToQuit()
        {
            if (Game.Settings.IsOn(SettingId.ConfirmQuit)) _kit.Confirm(_kit["pause.confirm_quit"], "pause.quit", Application.Quit);
            else Application.Quit();
        }

        // ------------------------------------------------------------ modes

        private bool MayLeave(GameMode mode)
        {
            if (mode == GameMode.Settings) return Settings.TryLeave();
            if (!_kit.IsDialogOpen) return true;
            _kit.Dismiss();
            return false;
        }

        private void OnListening(bool listening)
        {
            if (listening) _flow.Enter(GameMode.Rebinding);
            else if (_flow.Mode == GameMode.Rebinding) _flow.Back();
        }

        private void OnModeChanged(GameMode previous, GameMode mode)
        {
            if (previous == mode || previous == GameMode.Rebinding || mode == GameMode.Rebinding) return;
            if (previous == GameMode.Exploring && mode != GameMode.Dialogue) _kit.Play(_kit.Sounds.Open);
            else if (mode == GameMode.Exploring && previous != GameMode.Dialogue) _kit.Play(_kit.Sounds.Close);

            if (mode == GameMode.Map)
            {
                if (Book.IsOpen) Book.Hide();
                Map.Show();
                Game.State.Tutorials.Report(Domain.Activities.TutorialAction.OpenedMap);
            }
            else
            {
                if (Map.IsOpen) Map.Hide();
                if (ModeStack.IsPanel(mode)) Book.Show(mode);
                else if (Book.IsOpen) Book.Hide();
            }
            if (mode == GameMode.Journal) Game.State.Tutorials.Report(Domain.Activities.TutorialAction.OpenedJournal);
            if (mode == GameMode.Settings) Settings.Open();
            else if (Settings.IsOpen) Settings.Hide();
            UiKit.SetVisible(_pause, mode == GameMode.Paused);
            if (_welcome != null)
            {
                UiKit.SetVisible(_welcome, mode == GameMode.Welcome);
                if (mode == GameMode.Welcome) UiKit.Focus(_welcome.Q<Button>("start"));
                // Leaving it by Escape also counts as seen.
                if (previous == GameMode.Welcome && mode != GameMode.Welcome) Game.Settings.SetFlag(WelcomeSeen);
            }
            if (mode == GameMode.Paused) UiKit.Focus(_pause.Q<Button>("resume"));
            UiKit.SetVisible(_scrim, mode != GameMode.Exploring && mode != GameMode.Dialogue);
            RefreshOverlay();
        }

        private void NextTab() => Step(1);
        private void PreviousTab() => Step(-1);

        private void Step(int direction)
        {
            if (_flow.Mode == GameMode.Settings) Settings.Step(direction);
            else Book.Step(direction);
        }

        // ------------------------------------------------------------ overlay

        /// <summary>One line per action available now; a refused main action shows its reason without a control.</summary>
        private void ShowOffer(InteractionOffer offer)
        {
            _offer = offer;
            UiKit.SetVisible(_prompt, !offer.IsEmpty);
            if (offer.IsEmpty) return;
            _promptKey.text = KeyName("Interact");
            _promptText.text = offer.Primary != null ? _kit[offer.Primary] : string.Empty;
            _promptMain.EnableInClassList("prompt-refused", offer.PrimaryRefused);
            UiKit.SetVisible(_promptMain, offer.Primary != null);
            _promptMore.Clear();
            void Row(string action, string key)
            {
                if (key == null) return;
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("prompt-row");
                row.Add(new Label(KeyName(action)) { pickingMode = PickingMode.Ignore });
                row[0].AddToClassList("key");
                var text = new Label(_kit[key]) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("prompt-text");
                row.Add(text);
                _promptMore.Add(row);
            }
            Row("Secondary", offer.Secondary);
            Row("Rotate", offer.Rotate);
            Row("Pause", offer.Cancel);
        }

        /// <summary>Words said aloud by someone in the world, shown for a few seconds of real time.</summary>
        public void Say(string speaker, string text, float seconds = 3.6f)
        {
            if (_flow.Mode == GameMode.Dialogue || _interactor.IsFishing) return;
            _subtitleSpeaker.text = speaker;
            _subtitleText.text = text;
            UiKit.SetVisible(_subtitle, true);
            _subtitleUntil = Time.unscaledTime + seconds;
        }

        private void LateUpdate()
        {
            // Passers-by fall silent while the player is in a conversation.
            if (_subtitle != null && UiKit.IsVisible(_subtitle) && (Time.unscaledTime > _subtitleUntil || _flow.Mode == GameMode.Dialogue)) UiKit.SetVisible(_subtitle, false);
        }

        /// <summary>Control names always come from the active device, its layout and the player's own bindings.</summary>
        private void RefreshBindings()
        {
            _promptKey.text = KeyName("Interact");
            ShowOffer(_interactor.Offer);
            string hints = _kit["hud.hints"];
            foreach (string action in HintedActions) hints = hints.Replace("{" + action + "}", KeyName(action));
            _hintText.text = hints;
            RefreshOverlay();
        }

        private string KeyName(string action) => _kit.Key(_input.BindingOf(action));

        /// <summary>The camera has no binding to rebind: its control is named by device.</summary>
        private string TutorialKey(string action) => action == "Look" ? _kit[_input.IsGamepad ? "key.RS" : "key.mouse"]
            : action == "Zoom" ? _kit[_input.IsGamepad ? "key.dpad_vertical" : "key.wheel"] : KeyName(action);

        // ------------------------------------------------------------ tutorials

        /// <summary>Each tutorial completes with the action it teaches, measured, never by being shown.</summary>
        /// <summary>Situations the player is in, for place-bound lessons. Distance to the nearest fishing spot, for now.</summary>
        private readonly System.Collections.Generic.List<string> _contexts = new System.Collections.Generic.List<string>();
        private Interaction.FishingSpot[] _fishingSpots;
        private float _nextContextCheck;
        private const float FishingLessonRadius = 12f;

        private void UpdateContexts()
        {
            if ((_nextContextCheck -= Time.deltaTime) > 0f || _player == null) return;
            _nextContextCheck = 0.5f;
            _fishingSpots ??= FindObjectsByType<Interaction.FishingSpot>(FindObjectsSortMode.None);
            bool nearWater = false;
            foreach (Interaction.FishingSpot spot in _fishingSpots)
                if (spot != null && (spot.transform.position - _player.position).sqrMagnitude < FishingLessonRadius * FishingLessonRadius) nearWater = true;
            if (nearWater == _contexts.Contains("fishing-spot")) return;
            if (nearWater) _contexts.Add("fishing-spot"); else _contexts.Remove("fishing-spot");
            RefreshOverlay();
        }

        // ------------------------------------------------------------ gesture wheel

        private void OnGestureWheelOpened()
        {
            // Only while exploring: never over a menu, a dialogue or the fishing gauge.
            if (Gestures == null || _flow.Mode != GameMode.Exploring || _interactor.IsFishing || !_input.GameplayEnabled) return;
            Gestures.Open();
            _input.LookBlocked = true;
        }

        private void OnGestureWheelClosed()
        {
            if (Gestures == null || !Gestures.IsOpen) return;
            _input.LookBlocked = false;
            Domain.Activities.Gesture? chosen = Gestures.Close();
            if (chosen.HasValue && !_interactor.PerformGesture(chosen.Value)) Notify(_kit["gesture.unavailable"], null);
        }

        private void UpdateGestureWheel()
        {
            if (Gestures == null || !Gestures.IsOpen) return;
            if (_flow.Mode != GameMode.Exploring)
            {
                Gestures.Cancel();
                _input.LookBlocked = false;
                return;
            }
            // Mouse motion is in pixels per frame: about a hundred pixels reach the rim. A stick points directly.
            Vector2 look = _input.RawLook;
            Gestures.Aim(_input.LookIsRate ? look : look * 0.01f, _input.LookIsRate);
        }

        private void ReportTutorials()
        {
            UpdateContexts();
            var tutorials = Game.State.Tutorials;
            if (_input.Move.sqrMagnitude > 0.25f && (_moved += Time.deltaTime) > 1f) tutorials.Report(Domain.Activities.TutorialAction.Moved);
            if (_input.Look.sqrMagnitude > 0.25f && (_looked += Time.deltaTime) > 0.6f) tutorials.Report(Domain.Activities.TutorialAction.TurnedCamera);
            if (Mathf.Abs(_input.Zoom) > 0.01f) tutorials.Report(Domain.Activities.TutorialAction.Zoomed);
            if (_interactor.IsSeated) tutorials.Report(Domain.Activities.TutorialAction.Sat);
            if (_carrier != null && _carrier.IsCarrying) tutorials.Report(Domain.Activities.TutorialAction.PickedUp);
        }

        private void OnStarted(IInteractable target) => Game.State.Tutorials.Report(Domain.Activities.TutorialAction.Interacted);
        private void OnGreetedTutorial() => Game.State.Tutorials.Report(Domain.Activities.TutorialAction.Greeted);

        private void RefreshOverlay()
        {
            bool exploring = _flow.Mode == GameMode.Exploring;
            // Below the panels, so that it never hides their tabs.
            _toast.EnableInClassList("toast-low", !exploring && _flow.Mode != GameMode.Dialogue);
            UiKit.SetVisible(_hints, exploring && !_fishingOverlay && _hintDuration > 0f && Game.Settings.IsOn(SettingId.Hints));
            QuestDefinition active = null;
            foreach (QuestDefinition quest in Game.State.Quests.All)
                if (Game.State.Quests.StatusOf(quest.Id) is QuestStatus status && (status == QuestStatus.Active || status == QuestStatus.ReadyToTurnIn)) active = quest;
            // The objective now lives in the status block, with the map: the old tracker stays hidden.
            UiKit.SetVisible(_tracker, false);
            int mode = Game.Settings.Index(SettingId.HudMode);
            _kit.Root.EnableInClassList("hud-minimal", mode == 1);
            _kit.Root.EnableInClassList("hud-hidden", mode == 2);
            _kit.Root.EnableInClassList("subtitle-plain", !Game.Settings.IsOn(SettingId.SubtitleBackground));
            if (Status != null) UiKit.SetVisible(Status.Root, exploring && !_fishingOverlay && mode != 2);
            Tutorial?.Refresh(exploring && !_fishingOverlay && mode == 0, _contexts);
            if (_fishingOverlay) UiKit.SetVisible(_discovery, false);
            if (active == null) return;
            _trackerTitle.text = _kit[active.Id + ".title"];
            _trackerText.text = _kit[active.Id + ".step." + Game.State.Quests.StepOf(active.Id)];
        }

        private void OnQuestChanged(QuestDefinition quest)
        {
            QuestStep step = Game.State.Quests.StepOf(quest.Id);
            if (step == QuestStep.Done)
            {
                _kit.Play(_kit.Sounds.QuestCompleted);
                ItemEntry reward = Game.Assets.Items.Entry(quest.Reward.Item);
                Notify(_kit["quest.completed"] + "  " + _kit[quest.Id + ".title"], null);
                Notify("+" + quest.Reward.Quantity + "  " + _kit[reward.NameKey], reward.Icon);
            }
            else
            {
                _kit.Play(_kit.Sounds.QuestUpdated, 0.8f);
                NotifyObjective(_kit[quest.Id + ".step." + step]);
            }
            RefreshOverlay();
        }

        private void OnInteractionCompleted(IInteractable target, InteractionReport report)
        {
            if (target is AppearanceMirror && report.Success) LeaveRequested?.Invoke(true);
            if (report.Gained != null)
                foreach (ItemAmount gain in report.Gained)
                {
                    ItemEntry item = Game.Assets.Items.Entry(gain.Item);
                    Notify("+" + gain.Quantity + "  " + _kit[item.NameKey], item.Icon);
                }
            if (report.MessageKey != null) Notify(_kit[report.MessageKey], null);
        }

        /// <summary>A banner at the top: the place's name, once, the first time the player enters it.</summary>
        private void BuildDiscovery(VisualElement root)
        {
            _discovery = new VisualElement { name = "discovery", pickingMode = PickingMode.Ignore };
            _discovery.AddToClassList("discovery");
            var caption = new Label { pickingMode = PickingMode.Ignore };
            caption.AddToClassList("discovery-caption");
            caption.name = "discovery-caption";
            _discoveryName = new Label { pickingMode = PickingMode.Ignore };
            _discoveryName.AddToClassList("discovery-name");
            _discovery.Add(caption);
            _discovery.Add(_discoveryName);
            root.Add(_discovery);
            UiKit.SetVisible(_discovery, false);
        }

        /// <summary>Kept in the preferences: the welcome is shown once on this machine, at the first arrival in Bethel.</summary>
        public const string WelcomeSeen = "onboarding.welcome";
        private VisualElement _welcome;

        private void OnDiscovered(Domain.World.PlaceDefinition place)
        {
            if (place.Id == "place.bethel" && !Game.Settings.HasFlag(WelcomeSeen)) ShowWelcome();
            _discovery.Q<Label>("discovery-caption").text = _kit["hud.discovered"];
            _discoveryName.text = _kit[place.Id + ".name"];
            UiKit.SetVisible(_discovery, true);
            _discoveryLeft = 4.5f;
            _kit.Play(_kit.Sounds.Confirm, 0.5f);
        }

        private void OnFishingEnded(string key, ItemId? fish)
        {
            ItemEntry item = fish.HasValue ? Game.Assets.Items.Entry(fish.Value) : null;
            string text = _kit[key];
            if (item != null) text = string.Format(text, _kit[item.NameKey]);
            Notify(text, key == "fishing.caught" && item != null ? item.Icon : null);
        }

        private void OnRefused(string key)
        {
            _kit.Play(_kit.Sounds.Denied);
            Notify(_kit[key], null);
        }
    }
}
