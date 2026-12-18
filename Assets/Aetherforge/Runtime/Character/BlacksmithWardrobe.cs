using System.Collections.Generic;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Accessories fitted to the Blacksmith rig. The worn slots also drive comparisons and previews.</summary>
    public sealed class BlacksmithWardrobe
    {
        public const string Model = "black_blacksmith";
        public const string ResourceFolder = "Wardrobe/Blacksmith/";
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Primary = Shader.PropertyToID("_PrimaryTint");
        private static readonly int Secondary = Shader.PropertyToID("_SecondaryTint");

        private readonly Dictionary<ItemId, MeshRenderer> _parts = new Dictionary<ItemId, MeshRenderer>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly CharacterBody _body;

        public BlacksmithWardrobe(CharacterBody body) => _body = body;

        public void Apply(CharacterLook look, CharacterLibrary library)
        {
            foreach (var piece in _parts)
            {
                Garment garment = library.GarmentOf(piece.Key);
                piece.Value.enabled = look.TryGet(garment.Slot, out ItemId equipped) && equipped.Equals(piece.Key);
            }
            Show(EquipmentSlot.Scarf, HumanBodyBones.Chest);
            Show(EquipmentSlot.Back, HumanBodyBones.Hips);

            void Show(EquipmentSlot slot, HumanBodyBones anchor)
            {
                if (!look.TryGet(slot, out ItemId item)) return;
                Garment garment = library.GarmentOf(item);
                if (garment == null || garment.Slot != slot) return;
                if (!_parts.TryGetValue(item, out MeshRenderer renderer))
                {
                    Transform bone = _body.Animator.GetBoneTransform(anchor);
                    GameObject prefab = Resources.Load<GameObject>(ResourceFolder + item.Value);
                    if (bone == null || prefab == null) return;
                    GameObject model = Object.Instantiate(prefab, bone, false);
                    model.name = item.Value;
                    model.layer = _body.gameObject.layer;
                    renderer = model.GetComponent<MeshRenderer>();
                    _parts.Add(item, renderer);
                }

                _properties.Clear();
                Color primary = garment.Primary;
                string dye = look.Appearance[slot == EquipmentSlot.Scarf ? Looks.ScarfDye : Looks.FeetDye];
                if (dye != Looks.Original)
                    primary = library.ColourOf(slot == EquipmentSlot.Scarf ? Looks.ScarfDye : Looks.FeetDye, dye);
                _properties.SetVector(Tint, primary.linear);
                _properties.SetVector(Primary, primary.linear);
                _properties.SetVector(Secondary, garment.Secondary.linear);
                renderer.SetPropertyBlock(_properties, 0);
                renderer.enabled = true;
            }
        }
    }
}
