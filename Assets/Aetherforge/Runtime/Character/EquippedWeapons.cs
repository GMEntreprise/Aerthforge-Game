using Aetherforge.Domain.Inventory;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// 3.2 §4: what the character wears in the main and off hand, seen on the body the moment it is equipped or
    /// removed. The single source is the adventure's equipment; the inventory's mirror shows the weapons in hand, the
    /// player in the world carries them on the back (sheathed) until a drawn state exists. One object per slot and view.
    /// </summary>
    public sealed class EquippedWeapons : MonoBehaviour
    {
        [SerializeField] private CharacterView _view;
        [SerializeField] private StartingWeapons _weapons;
        /// <summary>True in the inventory's mirror: held as in a guard. False on the player: carried on the back.</summary>
        [SerializeField] private bool _drawn;

        private readonly Held[] _held = { new Held(), new Held() };
        private EquipmentState _equipment;

        private sealed class Held
        {
            public GameObject Instance;
            public StartingWeapons.Entry Entry;
            public string Item;
        }

        public GameObject MainHand => _held[0].Instance;
        public GameObject OffHand => _held[1].Instance;

        private void OnEnable()
        {
            _view.Applied += Refresh;
            Bind();
        }

        private void OnDisable()
        {
            _view.Applied -= Refresh;
            if (_equipment != null) _equipment.Changed -= Refresh;
            _equipment = null;
        }

        private void Bind()
        {
            EquipmentState current = GameContext.Current?.State?.Equipment;
            if (current == _equipment) return;
            if (_equipment != null) _equipment.Changed -= Refresh;
            _equipment = current;
            if (_equipment != null) _equipment.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            Show(0, _equipment?[EquipmentSlot.MainHand]);
            Show(1, _equipment?[EquipmentSlot.OffHand]);
        }

        private void Show(int index, InventoryStack? stack)
        {
            Held held = _held[index];
            string item = stack.HasValue && !stack.Value.IsEmpty ? stack.Value.Item.Value : null;
            const string prefix = "equipment.weapon.";
            StartingWeapons.Entry entry = item != null && item.StartsWith(prefix) && _weapons != null ? _weapons.Find(item.Substring(prefix.Length)) : null;
            if (item == held.Item && held.Instance != null && held.Instance.transform.parent == _view.transform) return;
            if (held.Instance != null) Destroy(held.Instance);
            held.Instance = null;
            held.Item = item;
            held.Entry = entry;
            if (entry == null) return;
            held.Instance = Instantiate(entry.Prefab, _view.transform);
            held.Instance.name = (index == 0 ? "MainHand " : "OffHand ") + entry.Id;
            held.Instance.transform.localScale = Vector3.one;
            foreach (Transform part in held.Instance.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = _view.gameObject.layer;
            foreach (Collider c in held.Instance.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        private void LateUpdate()
        {
            if (_equipment == null || GameContext.Current?.State?.Equipment != _equipment) Bind();
            if (_view.Body == null || !_view.Body.Animator.isHuman) return;
            Animator animator = _view.Body.Animator;
            for (int i = 0; i < _held.Length; i++)
            {
                Held held = _held[i];
                if (held.Instance == null) continue;
                held.Instance.SetActive(_view.Body.gameObject.activeInHierarchy);
                Pose pose;
                if (_drawn) { if (!Hold(animator, held.Entry, out pose)) continue; }
                else if (!Carry(animator, held.Entry, i, out pose)) continue;
                held.Instance.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
        }

        private static bool Hold(Animator animator, StartingWeapons.Entry entry, out Pose pose)
        {
            pose = default;
            if (entry.Hand == WeaponHand.LeftForearm)
            {
                if (!WeaponGrip.TryForearm(animator, out WeaponGrip.Palm arm)) return false;
                pose = WeaponGrip.Place(arm, entry.GripPosition, entry.GripRotation, entry.Radius, Vector3.one);
                return true;
            }
            bool right = entry.Hand == WeaponHand.Right;
            if (!WeaponGrip.TryPalm(animator, right, out WeaponGrip.Palm palm)) return false;
            WeaponGrip.CloseFingers(animator, right, palm);
            pose = WeaponGrip.Place(palm, entry.GripPosition, entry.GripRotation, entry.Radius, Vector3.one);
            return true;
        }

        /// <summary>
        /// On the back: a blade or haft diagonally, its grip over the right shoulder and the head down to the left;
        /// a shield flat between the shoulder blades, face out.
        /// </summary>
        private static bool Carry(Animator animator, StartingWeapons.Entry entry, int index, out Pose pose)
        {
            pose = default;
            Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (chest == null || left == null || right == null) return false;
            Vector3 across = (right.position - left.position).normalized;
            Vector3 up = chest.up.y > 0.2f ? Vector3.ProjectOnPlane(chest.up, across).normalized : Vector3.up;
            Vector3 back = Vector3.Cross(up, across).normalized; // body forward is across × up; back is its opposite
            float depth = 0.16f + entry.Radius;
            var frame = new WeaponGrip.Palm();
            if (entry.Hand == WeaponHand.LeftForearm)
            {
                frame.Normal = back;
                frame.Origin = chest.position + back * 0.1f - up * 0.05f;
                frame.Rotation = Quaternion.LookRotation(Vector3.Cross(up, back), back);
            }
            else
            {
                Vector3 down = (Quaternion.AngleAxis(-35f, back) * -up).normalized;
                frame.Normal = back;
                frame.Origin = chest.position + up * 0.22f + across * 0.12f + back * (depth - entry.Radius - 0.012f) + back * (index * 0.05f);
                Vector3 z = Vector3.Cross(back, down).normalized;
                frame.Rotation = Quaternion.LookRotation(z, Vector3.Cross(z, down));
            }
            pose = WeaponGrip.Place(frame, entry.GripPosition, entry.GripRotation, entry.Radius, Vector3.one);
            return true;
        }
    }
}
