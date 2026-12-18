using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Shows the hand slots of the current view, including temporary comparisons in the inventory.</summary>
    public sealed class EquippedWeapons : MonoBehaviour
    {
        [SerializeField] private CharacterView _view;
        [SerializeField] private StartingWeapons _weapons;
        [SerializeField] private bool _drawn;

        private WeaponDisplay _display;
        public GameObject MainHand => _display?.MainHand;
        public GameObject OffHand => _display?.OffHand;

        private void OnEnable()
        {
            _display ??= new WeaponDisplay(_view, _weapons);
            _view.Applied += Refresh;
            Refresh();
        }

        private void OnDisable() => _view.Applied -= Refresh;
        private void Refresh() => _display.Refresh();
        private void LateUpdate() => _display.Place(_drawn);
    }

    /// <summary>Owns the visible weapon instances and uses the same grip in every view.</summary>
    internal sealed class WeaponDisplay
    {
        private readonly CharacterView _view;
        private readonly StartingWeapons _weapons;
        private readonly bool _creator;
        private readonly Held[] _hands = { new Held(), new Held() };

        private sealed class Held
        {
            public GameObject Instance;
            public StartingWeapons.Entry Entry;
        }

        public WeaponDisplay(CharacterView view, StartingWeapons weapons, bool creator = false)
        {
            _view = view;
            _weapons = weapons;
            _creator = creator;
        }

        public GameObject MainHand => _hands[0].Instance;
        public GameObject OffHand => _hands[1].Instance;
        public string MainId => _hands[0].Entry?.Id;
        public string OffId => _hands[1].Entry?.Id;

        public void Refresh()
        {
            Show(0, _weapons?.InSlot(_view.Look, EquipmentSlot.MainHand));
            Show(1, _weapons?.InSlot(_view.Look, EquipmentSlot.OffHand));
        }

        private void Show(int index, StartingWeapons.Entry entry)
        {
            Held held = _hands[index];
            if (held.Entry == entry) return;
            if (held.Instance != null)
            {
                held.Instance.SetActive(false);
                Object.Destroy(held.Instance);
            }
            held.Instance = null;
            held.Entry = entry;
            if (entry == null || entry.Prefab == null) return;
            held.Instance = Object.Instantiate(entry.Prefab, _view.transform);
            string prefix = _creator ? "Weapon " : index == 0 ? "MainHand " : "OffHand ";
            held.Instance.name = prefix + entry.Id;
            held.Instance.transform.localScale = Vector3.one;
            held.Instance.SetActive(false);
            foreach (Transform part in held.Instance.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = _view.gameObject.layer;
            foreach (Collider collider in held.Instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }

        public void Place(bool drawn)
        {
            Animator animator = _view.Body != null ? _view.Body.Animator : null;
            for (int i = 0; i < _hands.Length; i++)
            {
                Held held = _hands[i];
                if (held.Instance == null) continue;
                Pose pose = default;
                Vector3 scale = held.Instance.transform.lossyScale;
                // A left-handed bow occupies the same side as the shield; the equipped shield stays visible on the back.
                bool inHand = drawn && !(i == 1 && _hands[0].Entry?.Hand == WeaponHand.Left);
                bool placed = animator != null && animator.isHuman && animator.isInitialized &&
                    (inHand ? WeaponGrip.TryHold(animator, held.Entry, scale, out pose) :
                        Carry(animator, held.Entry, i, scale, out pose));
                if (placed) held.Instance.transform.SetPositionAndRotation(pose.position, pose.rotation);
                if (held.Instance.activeSelf != placed) held.Instance.SetActive(placed);
            }
        }

        private static bool Carry(Animator animator, StartingWeapons.Entry entry, int index, Vector3 scale, out Pose pose)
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
            pose = WeaponGrip.Place(frame, entry.GripPosition, entry.GripRotation, entry.Radius, scale);
            return true;
        }
    }
}
