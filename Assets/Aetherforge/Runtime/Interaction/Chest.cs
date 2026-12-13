using System;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>Opens once and gives its whole content, or stays shut when there is no room for it.</summary>
    public sealed class Chest : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _chestId;
        [SerializeField] private string[] _content = Array.Empty<string>();
        [SerializeField] private Transform _lid;
        [SerializeField] private Transform _focus;
        [SerializeField] private float _lidAngle = -105f;
        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _opening;

        private Quaternion _rest;
        private float _open;

        private static GameContext Game => GameContext.Current;

        public bool IsOpened => Game.State.World.Has(WorldFact.ChestOpened, _chestId);
        public string PromptKey => "interaction.open_chest";
        public Vector3 FocusPoint => _focus.position;
        public bool IsAvailable => !IsOpened;
        public float Duration => 0.9f;
        public InteractionGesture Gesture => InteractionGesture.Gather;

        private void Awake()
        {
            _rest = _lid.localRotation;
            _open = IsOpened ? 1f : 0f;
            Pose();
        }

        public bool Begin(InteractionAttempt attempt) => !IsOpened;

        public InteractionReport Complete()
        {
            ItemAmount[] content = _content.Select(id => new ItemAmount(new ItemId(id), 1)).ToArray();
            if (Game.State.Inventory.Exchange(Array.Empty<ItemAmount>(), content) != InventoryResult.Success) return new InteractionReport(false, "inventory.full");
            Game.State.World.Set(WorldFact.ChestOpened, _chestId);
            _source.PlayOneShot(_opening);
            return new InteractionReport(true, null, content);
        }

        public void Cancel() { }

        private void Update()
        {
            if (!IsOpened || _open >= 1f) return;
            _open = Mathf.Min(1f, _open + Time.deltaTime / 0.7f);
            Pose();
        }

        private void Pose() => _lid.localRotation = _rest * Quaternion.Euler(_lidAngle * Mathf.SmoothStep(0f, 1f, _open), 0f, 0f);
    }
}
