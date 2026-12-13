using Aetherforge.Audio;
using Aetherforge.CameraRig;
using Aetherforge.Domain.Interaction;
using Aetherforge.Domain.Inventory;
using Aetherforge.Interaction;
using Aetherforge.Inventory;
using Aetherforge.Localization;
using Aetherforge.Presentation;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.Flow
{
    /// <summary>Composition root: creates the session's domain objects and hands them to the scene.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInstaller : MonoBehaviour
    {
        [SerializeField] private ItemCatalogAsset _items;
        [SerializeField] private TextTable _french;
        [SerializeField] private TextTable _english;
        [SerializeField] private SystemLanguage _language = SystemLanguage.French;
        [SerializeField] private SoundBank _sounds;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private PlayerCameraController _camera;
        [SerializeField] private GameHud _hud;
        [SerializeField] private float _interactionRange = 2f;

        private GameSettings _settings;
        private ItemCatalog _catalog;

        public InventoryState Inventory { get; private set; }

        private void Awake()
        {
            _catalog = _items.Build();
            Inventory = new InventoryState(_catalog, _items.InventorySlots);
            _interactor.Initialize(new GatherInteraction(Inventory, _interactionRange));
            _settings = new GameSettings(_sounds.Mixer);
            _settings.Changed += ApplyCameraSettings;
        }

        private void Start()
        {
            _hud.Initialize(Inventory, _catalog, _items, _language == SystemLanguage.English ? _english : _french, _settings);
            _settings.Apply();
        }

        private void OnDestroy() => _settings.Changed -= ApplyCameraSettings;

        private void ApplyCameraSettings() => _camera.Sensitivity = _settings.Sensitivity;
    }
}
