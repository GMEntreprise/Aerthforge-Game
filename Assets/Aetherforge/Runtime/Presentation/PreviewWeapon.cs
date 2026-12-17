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
            Transform hand = _view.Body.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            _held = Instantiate(weapon.Prefab, hand);
            _held.name = "Weapon " + id;
            // The rig's bones carry the export's unit scale (0.01): the weapon keeps its real size in the world.
            Vector3 handScale = hand.lossyScale;
            _held.transform.localScale = new Vector3(1f / handScale.x, 1f / handScale.y, 1f / handScale.z);
            foreach (Transform part in _held.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = hand.gameObject.layer;
            foreach (Collider c in _held.GetComponentsInChildren<Collider>()) Destroy(c);
            // Upright in the fist: the weapon's long side vertical, the hand a short way up from its lower end.
            MeshFilter mesh = _held.GetComponentInChildren<MeshFilter>();
            Vector3 size = mesh.sharedMesh.bounds.size;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            Vector3 along = mesh.transform.TransformDirection(axis);
            _held.transform.rotation = Quaternion.FromToRotation(along, Vector3.up) * _held.transform.rotation;
            Bounds b = Measure(_held);
            float length = b.size.y;
            _held.transform.position += new Vector3(hand.position.x - b.center.x, hand.position.y - (b.min.y + length * weapon.Grip), hand.position.z - b.center.z);
        }

        private void Update()
        {
            if (_view.Body == null) return;
            Animator animator = _view.Body.Animator;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == Combat) animator.SetBool(Combat, _heldId != null);
        }

        private static Bounds Measure(GameObject go)
        {
            Renderer[] parts = go.GetComponentsInChildren<Renderer>();
            Bounds b = parts.Length > 0 ? parts[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
