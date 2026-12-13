using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Domain.Dialogue
{
    public enum DialogueCondition { None, QuestAvailable, QuestActive, QuestReady, QuestCompleted }
    public enum DialogueEffect { None, AcceptQuest, TurnInQuest }

    public sealed class DialogueChoice
    {
        public DialogueChoice(string textKey, string next, DialogueEffect effect = DialogueEffect.None, DialogueCondition condition = DialogueCondition.None)
        {
            TextKey = textKey;
            Next = string.IsNullOrEmpty(next) ? null : next;
            Effect = effect;
            Condition = condition;
        }

        public string TextKey { get; }
        /// <summary>Null ends the conversation.</summary>
        public string Next { get; }
        public DialogueEffect Effect { get; }
        public DialogueCondition Condition { get; }
    }

    public sealed class DialogueNode
    {
        public DialogueNode(string id, string textKey, params DialogueChoice[] choices)
        {
            Id = id;
            TextKey = textKey;
            Choices = choices;
        }

        public string Id { get; }
        public string TextKey { get; }
        public IReadOnlyList<DialogueChoice> Choices { get; }
    }

    public sealed class DialogueGraph
    {
        private readonly Dictionary<string, DialogueNode> _nodes;

        public DialogueGraph(IEnumerable<DialogueNode> nodes)
        {
            _nodes = nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);
            foreach (DialogueNode node in _nodes.Values)
            {
                if (!node.Choices.Any(c => c.Condition == DialogueCondition.None)) throw new ArgumentException("Dialogue node without a guaranteed way out: " + node.Id);
                DialogueChoice broken = node.Choices.FirstOrDefault(c => c.Next != null && !_nodes.ContainsKey(c.Next));
                if (broken != null) throw new ArgumentException("Dialogue node " + node.Id + " leads to unknown node " + broken.Next);
            }
        }

        public IEnumerable<DialogueNode> Nodes => _nodes.Values;
        public DialogueNode this[string id] => _nodes.TryGetValue(id, out DialogueNode node) ? node : throw new ArgumentException("Unknown dialogue node: " + id);
    }

    /// <summary>One conversation in progress.</summary>
    public sealed class DialogueRunner
    {
        private readonly DialogueGraph _graph;
        private readonly Func<DialogueCondition, bool> _isMet;
        private readonly Func<DialogueEffect, bool> _apply;

        /// <param name="apply">Returns false when the effect was refused: the conversation then stays where it is.</param>
        public DialogueRunner(DialogueGraph graph, Func<DialogueCondition, bool> isMet, Func<DialogueEffect, bool> apply)
        {
            _graph = graph;
            _isMet = isMet;
            _apply = apply;
        }

        public event Action<DialogueNode> NodeEntered;
        public event Action Ended;

        public DialogueNode Node { get; private set; }
        public IReadOnlyList<DialogueChoice> Choices { get; private set; } = Array.Empty<DialogueChoice>();
        public bool IsActive => Node != null;

        public void Start(string nodeId) => Enter(_graph[nodeId]);

        public bool Choose(int index)
        {
            if (!IsActive || index < 0 || index >= Choices.Count) return false;
            DialogueChoice choice = Choices[index];
            if (choice.Effect != DialogueEffect.None && !_apply(choice.Effect))
            {
                Enter(Node);
                return false;
            }
            if (choice.Next == null) Cancel();
            else Enter(_graph[choice.Next]);
            return true;
        }

        public void Cancel()
        {
            if (!IsActive) return;
            Node = null;
            Choices = Array.Empty<DialogueChoice>();
            Ended?.Invoke();
        }

        private void Enter(DialogueNode node)
        {
            Node = node;
            Choices = node.Choices.Where(c => c.Condition == DialogueCondition.None || _isMet(c.Condition)).ToArray();
            NodeEntered?.Invoke(node);
        }
    }
}
