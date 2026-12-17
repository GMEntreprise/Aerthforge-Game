using System.Collections.Generic;
using Aetherforge.Character;
using UnityEngine;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// The chosen starting weapon in the preview (Personnaliser, 17/12): held in the right hand of whichever body is
    /// shown, and the guard pose while one is chosen. Follows every applied look at once, so a quick change of mind never
    /// leaves the previous weapon or body on screen.
    /// </summary>
    public sealed class PreviewWeapon : MonoBehaviour
    {
        private static readonly int Combat = Animator.StringToHash("Combat");

        [SerializeField] private CharacterView _view;
        [SerializeField] private StartingWeapons _weapons;

        private GameObject _held;
        private string _heldId;
        private CharacterBody _heldBy;

        public string Held => _heldId;
        public StartingWeapons Weapons => _weapons;

        private void OnEnable() => _view.Applied += Refresh;
        private void OnDisable() => _view.Applied -= Refresh;

        private void Refresh()
        {
            string id = null;
            foreach (KeyValuePair<string, string> entry in _view.Look.Appearance.Entries)
                if (entry.Key == Looks.Weapon) id = entry.Value;
            StartingWeapons.Entry weapon = _weapons != null ? _weapons.Find(id) : null;
            if (weapon == null) id = null;
            if (id == _heldId && _view.Body == _heldBy) return;
            if (_held != null) Destroy(_held);
            _held = null;
            _heldId = id;
            _heldBy = _view.Body;
            if (weapon == null || _view.Body == null || !_view.Body.Animator.isHuman) return;
            // 3.2 §3: not parented to a bone (the rigs carry a 0.01 unit scale); placed in the palm after every clip.
            _held = Instantiate(weapon.Prefab, _view.transform);
            _held.name = "Weapon " + id;
            _held.transform.localScale = Vector3.one;
            int layer = _view.Body.gameObject.layer;
            foreach (Transform part in _held.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
            foreach (Collider c in _held.GetComponentsInChildren<Collider>()) Destroy(c);
            _weapon = weapon;
            LateUpdate();
        }

        private StartingWeapons.Entry _weapon;

        private void LateUpdate()
        {
            if (_held == null || _view.Body == null) return;
            Animator animator = _view.Body.Animator;
            bool right = _weapon.Hand == WeaponHand.Right;
            if (_weapon.Hand == WeaponHand.LeftForearm)
            {
                if (!WeaponGrip.TryForearm(animator, out WeaponGrip.Palm arm)) return;
                Pose shield = WeaponGrip.Place(arm, _weapon.GripPosition, _weapon.GripRotation, _weapon.Radius, _held.transform.lossyScale);
                _held.transform.SetPositionAndRotation(shield.position, shield.rotation);
                if (WeaponGrip.TryPalm(animator, false, out WeaponGrip.Palm strap)) WeaponGrip.CloseFingers(animator, false, strap, 0.8f);
                return;
            }
            if (!WeaponGrip.TryPalm(animator, right, out WeaponGrip.Palm palm)) return;
            WeaponGrip.CloseFingers(animator, right, palm);
            Pose pose = WeaponGrip.Place(palm, _weapon.GripPosition, _weapon.GripRotation, _weapon.Radius, _held.transform.lossyScale);
            _held.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private void Update()
        {
            if (_view.Body == null) return;
            Animator animator = _view.Body.Animator;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == Combat) animator.SetBool(Combat, _heldId != null);
        }
    }
}
