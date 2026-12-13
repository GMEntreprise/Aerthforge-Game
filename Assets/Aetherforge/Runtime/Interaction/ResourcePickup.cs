using System;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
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

        public ResourceNode Node => _node ??= new ResourceNode(_nodeId, new ItemId(_itemId), _quantity);
        public string PromptKey => _promptKey;
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => !Node.IsCollected;
        public float Duration => _duration;

        public GatherResult Begin(GatherInteraction gather, float distance, bool hasLineOfSight) =>
            gather.Begin(Node, distance, hasLineOfSight);

        public void OnCompleted(GatherResult result)
        {
            if (result != GatherResult.Collected) return;
            _visual.SetActive(false);
            _collected.Invoke();
        }
    }
}
