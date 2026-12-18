using System;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// The weapons one may start with (Personnaliser, 17/12), from the user's Tripo models (Documentation/Assets/ARMES.csv).
    /// The look's "start.weapon" names one; the preview holds it in the right hand, in a guard.
    /// </summary>
    public enum WeaponHand { Right, Left, LeftForearm }

    [CreateAssetMenu(menuName = "Aetherforge/Starting Weapons")]
    public sealed class StartingWeapons : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public string Kind;
            public GameObject Prefab;
            /// <summary>Where the hand closes, from the weapon's base, as a share of its length.</summary>
            public float Grip = 0.18f;
            /// <summary>3.2 §3: which hand holds it (bows in the left, shields on the left forearm).</summary>
            public WeaponHand Hand = WeaponHand.Right;
            /// <summary>
            /// The grip frame in the prefab's own space (WeaponGripAnalysis): its origin on the handle's axis where the
            /// palm closes, x along the handle towards the head, z towards the edge (or the bow's back, the shield's face).
            /// </summary>
            public Vector3 GripPosition;
            public Quaternion GripRotation = Quaternion.identity;
            /// <summary>Half the handle's thickness: how far from the palm its axis lies.</summary>
            public float Radius = 0.016f;
        }

        public const string ItemPrefix = "equipment.weapon.";

        public Entry[] Weapons = Array.Empty<Entry>();

        public Entry Find(string id) => Array.Find(Weapons, w => w.Id == id);

        internal static bool IsBow(ItemId item) =>
            item.Value == ItemPrefix + "longbow" || item.Value == ItemPrefix + "recurve_bow";

        internal Entry InSlot(CharacterLook look, EquipmentSlot slot)
        {
            if (look == null || !look.TryGet(slot, out ItemId item) || !item.Value.StartsWith(ItemPrefix, StringComparison.Ordinal))
                return null;
            return Find(item.Value.Substring(ItemPrefix.Length));
        }
    }
}
