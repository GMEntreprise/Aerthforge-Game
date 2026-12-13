using System;
using System.Collections.Generic;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Displays prompt, notifications, inventory and pause. Reads state, forwards commands, owns neither.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHud : MonoBehaviour
    {
        private const string Hidden = "hidden";
        private static readonly string[] HintedActions = { "Move", "Sprint", "Jump", "Inventory", "Pause" };

        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private GameFlow _flow;
        [SerializeField] private SoundBank _bank;
        [SerializeField] private AudioSource _source;
        [SerializeField] private float _hintDuration = 14f;

        private readonly List<VisualElement> _slots = new List<VisualElement>();
        private InventoryState _inventory;
        private ItemCatalog _catalog;
        private ItemCatalogAsset _items;
        private TextTable _texts;
        private GameSettings _settings;
        private VisualElement _prompt, _toast, _toastIcon, _inventoryPanel, _pausePanel, _pauseMain, _pauseSettings, _scrim, _hints;
        private Label _promptKey, _promptText, _toastText, _hintText, _itemName, _itemDescription;
        private GameMode _mode = GameMode.Exploring;
        private float _toastLeft;

        public bool IsPromptVisible => !_prompt.ClassListContains(Hidden);
        public bool IsInventoryVisible => !_inventoryPanel.ClassListContains(Hidden);
        public string PromptText => _promptKey.text + " " + _promptText.text;

        public void Initialize(InventoryState inventory, ItemCatalog catalog, ItemCatalogAsset items, TextTable texts, GameSettings settings)
        {
            _inventory = inventory;
            _catalog = catalog;
            _items = items;
            _texts = texts;
            _settings = settings;
            BuildReferences(GetComponent<UIDocument>().rootVisualElement);

            _interactor.TargetChanged += ShowPrompt;
            _interactor.Completed += OnInteractionCompleted;
            _input.DeviceChanged += RefreshBindings;
            _flow.ModeChanged += OnModeChanged;
            _inventory.Changed += RefreshInventory;
            RefreshInventory();
            RefreshBindings();
            ShowPrompt(null);
        }

        private void OnDestroy()
        {
            if (_inventory == null) return;
            _interactor.TargetChanged -= ShowPrompt;
            _interactor.Completed -= OnInteractionCompleted;
            _input.DeviceChanged -= RefreshBindings;
            _flow.ModeChanged -= OnModeChanged;
            _inventory.Changed -= RefreshInventory;
        }

        private void Update()
        {
            if (_toastLeft > 0f && (_toastLeft -= Time.deltaTime) <= 0f) SetVisible(_toast, false);
            if (_hintDuration > 0f && (_hintDuration -= Time.deltaTime) <= 0f) SetVisible(_hints, false);
        }

        private void BuildReferences(VisualElement root)
        {
            _prompt = root.Q("prompt");
            _promptKey = root.Q<Label>("prompt-key");
            _promptText = root.Q<Label>("prompt-text");
            _toast = root.Q("toast");
            _toastIcon = root.Q("toast-icon");
            _toastText = root.Q<Label>("toast-text");
            _inventoryPanel = root.Q("inventory");
            _itemName = root.Q<Label>("item-name");
            _itemDescription = root.Q<Label>("item-description");
            _pausePanel = root.Q("pause");
            _pauseMain = root.Q("pause-main");
            _pauseSettings = root.Q("pause-settings");
            _scrim = root.Q("scrim");
            _hints = root.Q("hints");
            _hintText = root.Q<Label>("hint-text");

            // Every static text carries its localisation key in the document.
            root.Query<TextElement>().Where(e => e.text.StartsWith("@")).ForEach(e => e.text = _texts.Get(e.text.Substring(1)));

            VisualElement grid = root.Q("slots");
            for (int i = 0; i < _inventory.Slots.Count; i++)
            {
                int index = i;
                var slot = new VisualElement { focusable = true };
                slot.AddToClassList("slot");
                var icon = new VisualElement { name = "icon", pickingMode = PickingMode.Ignore };
                icon.AddToClassList("slot-icon");
                var count = new Label { name = "count", pickingMode = PickingMode.Ignore };
                count.AddToClassList("slot-count");
                slot.Add(icon);
                slot.Add(count);
                slot.RegisterCallback<PointerEnterEvent>(_ => ShowDetails(index));
                slot.RegisterCallback<FocusInEvent>(_ => ShowDetails(index));
                grid.Add(slot);
                _slots.Add(slot);
            }

            OnClick(root, "resume", _flow.Resume);
            OnClick(root, "settings", () => ShowSettings(true));
            OnClick(root, "quit", Quit);
            OnClick(root, "back", () => ShowSettings(false));
            BindSlider(root, "volume", _settings.Volume, _settings.SetVolume);
            BindSlider(root, "music", _settings.Music, _settings.SetMusic);
            BindSlider(root, "sensitivity", _settings.Sensitivity, _settings.SetSensitivity);

            var fullscreen = root.Q<Toggle>("fullscreen");
            fullscreen.SetValueWithoutNotify(_settings.Fullscreen);
            fullscreen.RegisterValueChangedCallback(e => _settings.SetFullscreen(e.newValue));

            var quality = root.Q<DropdownField>("quality");
            quality.choices = new List<string> { _texts.Get("quality.low"), _texts.Get("quality.medium"), _texts.Get("quality.high") };
            quality.SetValueWithoutNotify(quality.choices[_settings.Quality]);
            quality.RegisterValueChangedCallback(_ => _settings.SetQuality(quality.index));
        }

        private void OnClick(VisualElement root, string name, Action action) => root.Q<Button>(name).clicked += () =>
        {
            _source.PlayOneShot(_bank.Confirm);
            action();
        };

        private static void BindSlider(VisualElement root, string name, float value, Action<float> set)
        {
            var slider = root.Q<Slider>(name);
            slider.SetValueWithoutNotify(value);
            slider.RegisterValueChangedCallback(e => set(e.newValue));
        }

        private void ShowPrompt(IInteractable target)
        {
            if (target != null) _promptText.text = _texts.Get(target.PromptKey);
            SetVisible(_prompt, target != null);
        }

        /// <summary>Control names always come from the active device and keyboard layout.</summary>
        private void RefreshBindings()
        {
            _promptKey.text = KeyName("Interact");
            string hints = _texts.Get("hud.hints");
            foreach (string action in HintedActions) hints = hints.Replace("{" + action + "}", KeyName(action));
            _hintText.text = hints;
        }

        private string KeyName(string action)
        {
            string name = _input.BindingOf(action);
            return _texts.TryGet("key." + name, out string translated) ? translated : name;
        }

        private void OnInteractionCompleted(IInteractable target, GatherResult result)
        {
            if (result == GatherResult.Collected && target is ResourcePickup pickup && _catalog.TryGet(pickup.Node.Item, out ItemDefinition item))
            {
                _toastText.text = "+" + pickup.Node.Quantity + "  " + _texts.Get(item.NameKey);
                _toastIcon.style.backgroundImage = _items.IconOf(item.Id);
                _toastIcon.style.display = DisplayStyle.Flex;
            }
            else
            {
                _toastText.text = _texts.Get(result == GatherResult.InventoryFull ? "inventory.full" : "interaction.failed");
                _toastIcon.style.display = DisplayStyle.None;
            }
            _toastLeft = 3.2f;
            SetVisible(_toast, true);
        }

        private void OnModeChanged(GameMode mode)
        {
            if (_mode == GameMode.Exploring && mode != GameMode.Exploring) _source.PlayOneShot(_bank.Open);
            else if (_mode != GameMode.Exploring && mode == GameMode.Exploring) _source.PlayOneShot(_bank.Close);
            if (_mode == GameMode.Paused) _settings.Save();
            _mode = mode;

            SetVisible(_inventoryPanel, mode == GameMode.Inventory);
            SetVisible(_pausePanel, mode == GameMode.Paused);
            SetVisible(_scrim, mode != GameMode.Exploring);
            if (mode == GameMode.Inventory)
            {
                _slots[0].Focus();
                ShowDetails(0);
            }
            else if (mode == GameMode.Paused) ShowSettings(false);
        }

        private void ShowSettings(bool visible)
        {
            _pauseMain.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
            _pauseSettings.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            (visible ? (VisualElement)_pauseSettings.Q<Slider>("volume") : _pauseMain.Q<Button>("resume")).Focus();
        }

        private void RefreshInventory()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                InventoryStack stack = _inventory.Slots[i];
                _slots[i].EnableInClassList("slot-filled", !stack.IsEmpty);
                _slots[i].Q("icon").style.backgroundImage = stack.IsEmpty ? new StyleBackground(StyleKeyword.None) : new StyleBackground(_items.IconOf(stack.Item));
                _slots[i].Q<Label>("count").text = stack.IsEmpty ? string.Empty : stack.Quantity.ToString();
            }
        }

        private void ShowDetails(int index)
        {
            InventoryStack stack = _inventory.Slots[index];
            bool known = !stack.IsEmpty && _catalog.TryGet(stack.Item, out _);
            if (known)
            {
                _catalog.TryGet(stack.Item, out ItemDefinition item);
                _itemName.text = _texts.Get(item.NameKey);
                _itemDescription.text = _texts.Get(item.DescriptionKey);
            }
            else
            {
                _itemName.text = string.Empty;
                _itemDescription.text = _texts.Get("inventory.empty_slot");
            }
        }

        private static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(Hidden, !visible);

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
