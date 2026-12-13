using System;
using Aetherforge.Audio;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Builds interface elements with one style, one language source and one set of sounds.</summary>
    public sealed class UiKit
    {
        private const string Hidden = "hidden";
        private static readonly string[] TextSizes = { "text-small", "text-normal", "text-large", "text-very-large" };

        private sealed class TextKey
        {
            public string Key;
        }

        private readonly AudioSource _source;
        private readonly PanelSettings _panel;
        private readonly VisualElement _root;
        private VisualElement _dialog;
        private Focusable _focusBeforeDialog;
        private Action _dismiss;

        public UiKit(GameContext game, UIDocument document, AudioSource source)
        {
            Game = game;
            _source = source;
            // A copy, so that the interface scale never changes the authored asset.
            _panel = UnityEngine.Object.Instantiate(document.panelSettings);
            document.panelSettings = _panel;
            _root = document.rootVisualElement.Q("root") ?? document.rootVisualElement;
            Game.Settings.Changed += Refresh;
            Refresh();
        }

        /// <summary>Language, text size or interface scale may have changed.</summary>
        public event Action Refreshed;

        public GameContext Game { get; }
        public VisualElement Root => _root;
        public SoundBank Sounds => Game.Assets.Sounds;
        public bool IsDialogOpen => _dialog != null;
        public string this[string key] => Game.Texts.Get(key);

        public void Dispose()
        {
            Game.Settings.Changed -= Refresh;
            UnityEngine.Object.Destroy(_panel);
        }

        public void Play(AudioClip clip, float volume = 1f) => _source.PlayOneShot(clip, volume);

        public static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList(Hidden, !visible);
        public static bool IsVisible(VisualElement element) => !element.ClassListContains(Hidden);
        public static void SetShown(VisualElement element, bool shown) => element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        public VisualElement Box(VisualElement parent, params string[] classes)
        {
            var box = new VisualElement();
            foreach (string name in classes) box.AddToClassList(name);
            parent.Add(box);
            return box;
        }

        public Label Text(VisualElement parent, string key, params string[] classes)
        {
            Label label = Raw(parent, string.Empty, classes);
            Assign(label, key);
            return label;
        }

        public Label Raw(VisualElement parent, string text, params string[] classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string name in classes) label.AddToClassList(name);
            parent.Add(label);
            return label;
        }

        /// <summary>Text that follows the language from now on.</summary>
        public void Assign(TextElement element, string key)
        {
            element.userData = new TextKey { Key = key };
            element.text = this[key];
        }

        public Button Button(VisualElement parent, string key, Action action, params string[] classes)
        {
            var button = new Button { name = key.Substring(key.LastIndexOf('.') + 1) };
            button.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
            button.AddToClassList("action");
            foreach (string name in classes) button.AddToClassList(name);
            Assign(button, key);
            button.clicked += () =>
            {
                Play(Sounds.Confirm, 0.7f);
                action();
            };
            parent.Add(button);
            return button;
        }

        /// <summary>Any element that can be chosen with a click, the keyboard or a controller.</summary>
        public static void OnChosen(VisualElement element, Action action)
        {
            element.focusable = true;
            element.RegisterCallback<ClickEvent>(_ => action());
            element.RegisterCallback<NavigationSubmitEvent>(_ => action());
        }

        /// <summary>Printed name of a control, as the player's keyboard or pad shows it.</summary>
        public string Key(string display)
        {
            if (string.IsNullOrEmpty(display)) return this["key.none"];
            return Game.Texts.TryGet("key." + display, out string translated) ? translated : display;
        }

        public void Confirm(string message, string acceptKey, Action accept, string refuseKey = "dialog.cancel", Action refuse = null)
        {
            CloseDialog(null);
            _focusBeforeDialog = _root.focusController?.focusedElement;
            _dialog = Box(_root, "modal");
            VisualElement panel = Box(_dialog, "surface", "dialog");
            Raw(panel, message, "dialog-text").name = "dialog-text";
            VisualElement row = Box(panel, "dialog-row");
            _dismiss = refuse;
            Button first = null;
            if (refuseKey != null) first = Button(row, refuseKey, Dismiss, "dialog-action");
            Button yes = Button(row, acceptKey, () => CloseDialog(accept), "dialog-action", "primary");
            yes.name = "dialog-accept";
            if (first != null) first.name = "dialog-refuse";
            Focus(first ?? yes);
        }

        public void Tell(string message) => Confirm(message, "dialog.ok", null, null);

        /// <summary>Replaces the message of the open dialog, for a countdown.</summary>
        public void UpdateDialog(string message)
        {
            if (_dialog != null) _dialog.Q<Label>("dialog-text").text = message;
        }

        /// <summary>Closes the open dialog as if it had been refused.</summary>
        public void Dismiss() => CloseDialog(_dismiss);

        public static void Focus(VisualElement element) => element.schedule.Execute(element.Focus);

        private void CloseDialog(Action then)
        {
            if (_dialog == null) return;
            _dialog.RemoveFromHierarchy();
            _dialog = null;
            _dismiss = null;
            if (_focusBeforeDialog is VisualElement previous && previous.panel != null) Focus(previous);
            then?.Invoke();
        }

        private void Refresh()
        {
            _root.Query<TextElement>().ForEach(element =>
            {
                if (element.text.StartsWith("@", StringComparison.Ordinal)) element.userData = new TextKey { Key = element.text.Substring(1) };
                if (element.userData is TextKey key) element.text = this[key.Key];
            });
            int size = Game.Settings.Index(SettingId.TextSize);
            for (int i = 0; i < TextSizes.Length; i++) _root.EnableInClassList(TextSizes[i], i == size);
            _root.EnableInClassList("still", Game.Settings.IsOn(SettingId.ReducedMotion));
            _panel.scale = Game.Settings[SettingId.InterfaceScale];
            Refreshed?.Invoke();
        }
    }
}
