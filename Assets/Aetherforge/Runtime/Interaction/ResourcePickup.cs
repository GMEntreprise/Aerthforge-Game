using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;
using UnityEngine.Events;

namespace Aetherforge.Interaction
{
    /// <summary>World presence of one ResourceNode. The node itself owns the collected state.</summary>
    public sealed class ResourcePickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _nodeId;
        [SerializeField] private string _itemId = "resource.aether_shard";
        [SerializeField, Min(1)] private int _quantity = 1;
        [SerializeField] private string _promptKey = "interaction.gather_aether_shard";
        [SerializeField, Min(0f)] private float _duration = 0.9f;
        [SerializeField] private Transform _focus;
        [SerializeField] private GameObject _visual;
        [SerializeField] private UnityEvent _collected = new UnityEvent();

        private ResourceNode _node;
        private GatherInteraction _gather;

        private static WorldState World => GameContext.Current.State.World;

        public ResourceNode Node => _node ??= new ResourceNode(_nodeId, new ItemId(_itemId), _quantity, World.Has(WorldFact.Collected, _nodeId));
        public string PromptKey => _promptKey;
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => !Node.IsCollected;
        public float Duration => _duration;
        public InteractionGesture Gesture => InteractionGesture.Gather;

        private void Start() => _visual.SetActive(IsAvailable);

        public bool Begin(InteractionAttempt attempt)
        {
            _gather = attempt.Gather;
            return _gather.Begin(Node, attempt.Distance, attempt.HasLineOfSight) == GatherResult.Started;
        }

        public InteractionReport Complete()
        {
            GatherResult result = _gather.Complete();
            if (result != GatherResult.Collected) return new InteractionReport(false, result == GatherResult.InventoryFull ? "inventory.full" : "interaction.failed");
            World.Set(WorldFact.Collected, _nodeId);
            _visual.SetActive(false);
            _collected.Invoke();
            return new InteractionReport(true, null, new ItemAmount(Node.Item, Node.Quantity));
        }

        public void Cancel() => _gather?.Cancel();
    }
}
