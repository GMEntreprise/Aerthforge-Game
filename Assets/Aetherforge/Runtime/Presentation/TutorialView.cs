using Aetherforge.Domain.Activities;
using Aetherforge.Settings;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// Top left: the one tutorial in progress, with the controls the player really has (layout, rebinding, gamepad).
    /// It disappears when its action is done; it can be skipped, turned off in the settings, and replayed.
    /// </summary>
    public sealed class TutorialView
    {
        private readonly UiKit _kit;
        private readonly System.Func<string, string> _keyName;
        private readonly VisualElement _panel;
        private readonly Label _title, _text;
        private string _shown;

        public TutorialView(UiKit kit, VisualElement root, System.Func<string, string> keyName)
        {
            _kit = kit;
            _keyName = keyName;
            _panel = new VisualElement { name = "tutorial", pickingMode = PickingMode.Ignore };
            _panel.AddToClassList("tutorial");
            _title = new Label { pickingMode = PickingMode.Ignore };
            _title.AddToClassList("tutorial-title");
            _text = new Label { name = "tutorial-text", pickingMode = PickingMode.Ignore };
            _text.AddToClassList("tutorial-text");
            _panel.Add(_title);
            _panel.Add(_text);
            root.Add(_panel);
        }

        public string Text => UiKit.IsVisible(_panel) ? _title.text + " " + _text.text : string.Empty;

        /// <summary>Called when the step, the controls, the language or the context may have changed.</summary>
        public void Refresh(bool exploring)
        {
            TutorialTracker tutorials = _kit.Game.State.Tutorials;
            tutorials.Enabled = _kit.Game.Settings.IsOn(SettingId.Tutorials);
            TutorialStep step = tutorials.Current;
            UiKit.SetVisible(_panel, exploring && step != null);
            if (step == null) return;
            _shown = step.Id;
            _title.text = _kit[step.Id + ".title"];
            string text = _kit[step.Id + ".text"];
            foreach (string action in new[] { "Move", "Look", "Zoom", "Interact", "Map", "Greet", "QuestJournal" })
                text = text.Replace("{" + action + "}", "[" + _keyName(action) + "]");
            _text.text = text;
        }
    }
}
