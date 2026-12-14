using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Settings and controls, generated from their catalogues. Shared by the title screen and the pause menu.</summary>
    public sealed class SettingsScreen
    {
        private const string ControlsTab = "Controls";
        private const int ConfirmationSeconds = 12;
        private static readonly string[] Tabs = { "General", ControlsTab, "Character", "Camera", "Gamepad", "Graphics", "Display", "Audio", "Accessibility", "Interface" };

        private readonly UiKit _kit;
        private readonly VisualElement _panel, _tabs;
        private readonly ScrollView _rows;
        private readonly Action _close;
        private readonly Action<bool> _listening;
        private readonly Button _apply, _cancel, _defaults;
        private readonly List<Action> _refresh = new List<Action>();
        private string _tab = Tabs[0], _device = InputBindings.Keyboard;
        private float _resolution, _fullscreen;
        private IVisualElementScheduledItem _countdown;

        /// <param name="listening">Told when the screen starts and stops waiting for a control.</param>
        public SettingsScreen(UiKit kit, Action close, Action<bool> listening)
        {
            _kit = kit;
            _close = close;
            _listening = listening;
            _panel = kit.Box(kit.Root, "surface", "panel", "settings-panel", "hidden");
            _panel.name = "settings-panel";
            kit.Text(_panel, "settings.title", "title");
            kit.Box(_panel, "rule");
            VisualElement body = kit.Box(_panel, "settings-body");
            _tabs = kit.Box(body, "nav");
            foreach (string tab in Tabs)
            {
                Button button = kit.Button(_tabs, "settings.tab." + tab, () => Select(tab), "nav-item");
                button.name = "tab-" + tab;
            }
            _rows = new ScrollView(ScrollViewMode.Vertical);
            _rows.AddToClassList("settings-rows");
            body.Add(_rows);
            VisualElement footer = kit.Box(_panel, "footer");
            _defaults = kit.Button(footer, "settings.defaults", RestoreDefaults, "footer-action");
            kit.Box(footer, "spacer");
            _cancel = kit.Button(footer, "settings.cancel", Cancel, "footer-action");
            _apply = kit.Button(footer, "settings.apply", Apply, "footer-action", "primary");
            kit.Refreshed += OnRefreshed;
        }

        private GameSettings Settings => _kit.Game.Settings;
        private InputBindings Controls => _kit.Game.Controls;
        public bool IsOpen => UiKit.IsVisible(_panel);
        public bool IsConfirmingDisplay => _countdown != null;

        public void Open()
        {
            _resolution = Settings[SettingId.Resolution];
            _fullscreen = Settings[SettingId.Fullscreen];
            UiKit.SetVisible(_panel, true);
            Select(_tab);
            UiKit.Focus(_tabs.Q<Button>("tab-" + _tab));
        }

        public void Hide()
        {
            Controls.CancelListening();
            UiKit.SetVisible(_panel, false);
        }

        /// <summary>False when something has to be answered first.</summary>
        public bool TryLeave()
        {
            if (_kit.IsDialogOpen)
            {
                _kit.Dismiss();
                return false;
            }
            if (!Settings.IsDirty) return true;
            _kit.Confirm(_kit["settings.unsaved"], "settings.apply", () => { Apply(); if (!IsConfirmingDisplay) _close(); }, "settings.discard", () => { Settings.Revert(); _close(); });
            return false;
        }

        public void Step(int direction)
        {
            if (!IsOpen || _kit.IsDialogOpen) return;
            int index = (Array.IndexOf(Tabs, _tab) + direction + Tabs.Length) % Tabs.Length;
            Select(Tabs[index]);
            UiKit.Focus(_tabs.Q<Button>("tab-" + _tab));
        }

        public void Select(string tab)
        {
            _tab = tab;
            foreach (VisualElement item in _tabs.Children()) item.EnableInClassList("selected", item.name == "tab-" + tab);
            _rows.Clear();
            _refresh.Clear();
            if (tab == ControlsTab) BuildControls();
            else
                foreach (SettingDefinition definition in SettingsCatalog.In(Enum.Parse<SettingSection>(tab))) BuildRow(definition);
            RefreshRows();
        }

        private void OnRefreshed()
        {
            if (IsOpen) RefreshRows();
        }

        private void RefreshRows()
        {
            foreach (Action refresh in _refresh) refresh();
            _apply.SetEnabled(Settings.IsDirty);
        }

        // ------------------------------------------------------------ rows

        private void BuildRow(SettingDefinition definition)
        {
            VisualElement row = _kit.Box(_rows, "row");
            _kit.Text(row, definition.LabelKey, "row-label");
            switch (definition.Kind)
            {
                case SettingKind.Toggle: BuildChoice(row, definition, new[] { "choice.no", "choice.yes" }); break;
                case SettingKind.Choice: BuildChoice(row, definition, definition.Choices); break;
                default: BuildSlider(row, definition); break;
            }
            // A frame limit has no effect while the screen sets the pace.
            if (definition.Id == SettingId.FrameLimit) _refresh.Add(() => row.SetEnabled(!Settings.IsOn(SettingId.VSync)));
        }

        private void BuildChoice(VisualElement row, SettingDefinition definition, IReadOnlyList<string> keys)
        {
            VisualElement group = _kit.Box(row, "segments");
            for (int i = 0; i < keys.Count; i++)
            {
                int index = i;
                Button segment = _kit.Button(group, keys[i], () => Settings.Set(definition.Id, index), "segment");
                segment.name = definition.Id + "-" + i;
                _refresh.Add(() => segment.EnableInClassList("selected", Settings.Index(definition.Id) == index));
            }
        }

        private void BuildSlider(VisualElement row, SettingDefinition definition)
        {
            bool resolution = definition.Id == SettingId.Resolution;
            float high = resolution ? GraphicsApplier.Resolutions.Count : definition.Max;
            var slider = new Slider(definition.Min, Mathf.Max(high, definition.Min + definition.Step)) { name = definition.Id.ToString(), pageSize = definition.Step };
            slider.AddToClassList("row-control");
            slider.RegisterValueChangedCallback(e => Settings.Set(definition.Id, e.newValue));
            row.Add(slider);
            Label value = _kit.Raw(row, string.Empty, "row-value");
            _refresh.Add(() =>
            {
                slider.SetValueWithoutNotify(Settings[definition.Id]);
                value.text = Describe(definition, Settings[definition.Id]);
            });
        }

        private string Describe(SettingDefinition definition, float value)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(Settings.Index(SettingId.Language) switch { 2 => "es-ES", 1 => "en-GB", _ => "fr-FR" });
            switch (definition.Format)
            {
                case "%": return Mathf.RoundToInt(value * 100f) + " %";
                case "deg": return Mathf.RoundToInt(value) + "°";
                case "m": return value.ToString("0.0", culture) + " m";
                case "resolution":
                    int index = Mathf.RoundToInt(value) - 1;
                    IReadOnlyList<Resolution> available = GraphicsApplier.Resolutions;
                    return index >= 0 && index < available.Count ? available[index].width + " × " + available[index].height : _kit["settings.native"];
                default: return "× " + value.ToString("0.00", culture);
            }
        }

        // ------------------------------------------------------------ actions

        private void RestoreDefaults()
        {
            if (_tab == ControlsTab) _kit.Confirm(_kit["settings.restore_controls"], "settings.defaults", () => { Controls.RestoreAll(_device); Select(_tab); });
            else Settings.RestoreDefaults(Enum.Parse<SettingSection>(_tab));
        }

        private void Cancel()
        {
            Settings.Revert();
            _close();
        }

        private void Apply()
        {
            bool display = !Mathf.Approximately(_resolution, Settings[SettingId.Resolution]) || !Mathf.Approximately(_fullscreen, Settings[SettingId.Fullscreen]);
            if (!display)
            {
                Settings.Save();
                RefreshRows();
                return;
            }
            GraphicsApplier.ApplyDisplay(Settings);
            int left = ConfirmationSeconds;
            _kit.Confirm(Countdown(left), "settings.keep", KeepDisplay, "settings.revert", RevertDisplay);
            _countdown = _panel.schedule.Execute(() =>
            {
                if (--left <= 0) _kit.Dismiss();
                else _kit.UpdateDialog(Countdown(left));
            }).StartingIn(1000).Every(1000);
        }

        private string Countdown(int seconds) => _kit["settings.confirm_display"].Replace("{0}", seconds.ToString());

        private void KeepDisplay()
        {
            StopCountdown();
            _resolution = Settings[SettingId.Resolution];
            _fullscreen = Settings[SettingId.Fullscreen];
            Settings.Save();
            RefreshRows();
        }

        /// <summary>Without an answer the previous display comes back: the new one may be unreadable.</summary>
        private void RevertDisplay()
        {
            StopCountdown();
            Settings.Set(SettingId.Resolution, _resolution);
            Settings.Set(SettingId.Fullscreen, _fullscreen);
            GraphicsApplier.ApplyDisplay(Settings);
            Settings.Save();
            RefreshRows();
        }

        private void StopCountdown()
        {
            _countdown?.Pause();
            _countdown = null;
        }

        // ------------------------------------------------------------ controls

        private void BuildControls()
        {
            VisualElement devices = _kit.Box(_rows, "segments", "devices");
            foreach ((string group, string key) in new[] { (InputBindings.Keyboard, "settings.keyboard"), (InputBindings.Gamepad, "settings.gamepad") })
            {
                Button device = _kit.Button(devices, key, () => { _device = group; Select(ControlsTab); }, "segment");
                device.EnableInClassList("selected", group == _device);
            }
            foreach (BindingSlot slot in Controls.Slots(_device).ToArray()) BuildBinding(slot);
            _kit.Text(_rows, _device == InputBindings.Keyboard ? "settings.fixed_keyboard" : "settings.fixed_gamepad", "note");
        }

        private void BuildBinding(BindingSlot slot)
        {
            VisualElement row = _kit.Box(_rows, "row");
            _kit.Raw(row, NameOf(slot), "row-label");
            Button key = null;
            key = _kit.Button(row, "settings.waiting", () => Listen(slot, key), "binding");
            key.name = "bind-" + slot.Action.name + (slot.Part != null ? "-" + slot.Part : string.Empty);
            key.userData = null;
            Button restore = _kit.Button(row, "settings.default", () => { Controls.Restore(slot); RefreshRows(); }, "binding-restore");
            _refresh.Add(() =>
            {
                key.text = _kit.Key(slot.Display);
                restore.SetEnabled(slot.Action.bindings[slot.Index].overridePath != null);
            });
        }

        public string NameOf(BindingSlot slot) => _kit["action." + slot.Action.name + (slot.Part != null ? "." + slot.Part : string.Empty)];

        private void Listen(BindingSlot slot, Button key)
        {
            if (Controls.IsListening) return;
            key.text = _kit["settings.waiting"];
            key.AddToClassList("selected");
            // The captured key must not also press the focused button.
            key.Blur();
            _listening(true);
            Controls.Listen(slot, path =>
            {
                key.RemoveFromClassList("selected");
                _listening(false);
                if (path != null) Assign(slot, path);
                RefreshRows();
                key.schedule.Execute(() => { if (!_kit.IsDialogOpen && IsOpen) key.Focus(); }).StartingIn(200);
            });
        }

        private void Assign(BindingSlot slot, string path)
        {
            BindingSlot? conflict = Controls.ConflictOf(slot, path);
            if (!conflict.HasValue)
            {
                Controls.Set(slot, path);
                return;
            }
            string name = _kit.Key(UnityEngine.InputSystem.InputControlPath.ToHumanReadableString(path, UnityEngine.InputSystem.InputControlPath.HumanReadableStringOptions.OmitDevice));
            if (InputBindings.IsFixed(conflict.Value)) _kit.Tell(_kit["settings.reserved"].Replace("{0}", name));
            else _kit.Confirm(_kit["settings.conflict"].Replace("{0}", name).Replace("{1}", NameOf(conflict.Value)), "settings.swap",
                () => { Controls.Swap(slot, conflict.Value, path); RefreshRows(); });
        }
    }
}
