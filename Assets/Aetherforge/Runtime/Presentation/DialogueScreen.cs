using Aetherforge.Domain.Dialogue;
using Aetherforge.World;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Shows one dialogue node and its answers.</summary>
    public sealed class DialogueScreen
    {
        // The press that opened the conversation must not also answer it.
        private const int AnswerDelay = 250;

        private readonly UiKit _kit;
        private readonly VisualElement _panel, _choices;
        private readonly Label _speaker, _role, _text;
        private readonly Conversation _conversation;

        public DialogueScreen(UiKit kit, Conversation conversation)
        {
            _kit = kit;
            _conversation = conversation;
            _panel = kit.Box(kit.Root, "surface", "dialogue", "hidden");
            _panel.name = "dialogue";
            VisualElement head = kit.Box(_panel, "dialogue-head");
            _speaker = kit.Raw(head, string.Empty, "dialogue-speaker");
            _role = kit.Raw(head, string.Empty, "dialogue-role");
            _text = kit.Raw(_panel, string.Empty, "dialogue-text");
            _text.name = "dialogue-text";
            _choices = kit.Box(_panel, "dialogue-choices");
            _choices.name = "choices";
            conversation.Started += OnStarted;
            conversation.NodeEntered += Show;
            conversation.Ended += Hide;
        }

        public bool IsOpen => UiKit.IsVisible(_panel);
        public string Text => _text.text;

        private void OnStarted(ISpeaker speaker)
        {
            // Residents' names are keys of their own ("resident.lina.name"); the guardian's are a stem.
            string stem = speaker.NameKey.EndsWith(".name", System.StringComparison.Ordinal) ? speaker.NameKey.Substring(0, speaker.NameKey.Length - 5) : speaker.NameKey;
            _speaker.text = _kit[stem + ".name"];
            _role.text = _kit[stem + ".role"];
            UiKit.SetVisible(_panel, true);
        }

        private void Show(DialogueNode node)
        {
            _text.text = _kit[node.TextKey];
            _kit.Play(_kit.Sounds.Talk, 0.5f);
            _choices.Clear();
            for (int i = 0; i < _conversation.Runner.Choices.Count; i++)
            {
                int index = i;
                _kit.Button(_choices, _conversation.Runner.Choices[i].TextKey, () => _conversation.Runner.Choose(index), "dialogue-choice").name = "choice-" + i;
            }
            _choices.SetEnabled(false);
            _choices.schedule.Execute(() =>
            {
                if (_conversation.Runner.Node != node) return;
                _choices.SetEnabled(true);
                _choices.ElementAt(0).Focus();
            }).StartingIn(AnswerDelay);
        }

        private void Hide() => UiKit.SetVisible(_panel, false);
    }
}
