using Aetherforge.Character;
using UnityEngine;

namespace Aetherforge.Presentation
{
    /// <summary>Shows both hand slots of the look currently previewed in the creator or on the title.</summary>
    public sealed class PreviewWeapon : MonoBehaviour
    {
        [SerializeField] private CharacterView _view;
        [SerializeField] private StartingWeapons _weapons;

        private WeaponDisplay _display;
        private PreviewStage _stage;

        public string Held => _display?.MainId ?? _display?.OffId;
        public StartingWeapons Weapons => _weapons;

        private void OnEnable()
        {
            _stage = GetComponent<PreviewStage>();
            _display ??= new WeaponDisplay(_view, _weapons, creator: true);
            _view.Applied += Refresh;
            _display.Refresh();
        }

        private void OnDisable() => _view.Applied -= Refresh;

        private void Refresh()
        {
            string main = _display.MainId, off = _display.OffId;
            _display.Refresh();
            if (_stage.AutoPreviewGuard && (main != _display.MainId || off != _display.OffId))
                _stage.SetGait(Held != null ? PreviewGait.Guard : PreviewGait.Idle);
        }

        private void LateUpdate() => _display.Place(drawn: true);
    }
}
