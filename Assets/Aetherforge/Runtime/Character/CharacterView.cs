using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Inventory;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// Shows a look on one of two bodies by switching skinned parts and tinting them through property blocks.
    /// Nothing is instantiated, so changing clothes a thousand times costs no object and no material.
    /// </summary>
    public sealed class CharacterView : MonoBehaviour
    {
        private static readonly int Tint = Shader.PropertyToID("_Tint"), Primary = Shader.PropertyToID("_PrimaryTint"), Secondary = Shader.PropertyToID("_SecondaryTint"),
            MarkWeights = Shader.PropertyToID("_MarkWeights"), MarkTint = Shader.PropertyToID("_MarkTint");
        private static readonly string[] Faces = { "Soft", "Angular", "Slender", "Broad", "Marked" };
        // The neutral skin texture stores half of the average tone, leaving headroom for highlights.
        private const float SkinScale = 2f;
        private const float HairScale = 1.5f;
        // Trousers are painted dark: a dye has to lift them to stay recognisable.
        private const float LegsDyeScale = 2.6f;

        [SerializeField] private CharacterLibrary _library;
        [SerializeField] private CharacterBody _broad;
        [SerializeField] private CharacterBody _slight;
        // Player only (phase 2.8.3C): Aubin from Tripo on V2's skeleton, one fused body. The modular bodies remain for
        // the residents, the creator and as the player's option (GameInstaller.LegacyBody).
        [SerializeField] private CharacterBody _realistic;
        /// <summary>Other realistic characters of the catalogue (17/12), chosen by the look's "body.model".</summary>
        [SerializeField] private CharacterBody[] _models = Array.Empty<CharacterBody>();
        [SerializeField] private string[] _modelIds = Array.Empty<string>();

        private readonly HashSet<string> _visible = new HashSet<string>(StringComparer.Ordinal);
        private MaterialPropertyBlock _block;
        private bool _knightSkinApplied;
        private BlacksmithWardrobe _blacksmithWardrobe;

        /// <summary>Raised when the animated body is replaced by the other one.</summary>
        public event Action<CharacterBody> BodyChanged;

        /// <summary>Raised after every applied look.</summary>
        public event Action Applied;

        public CharacterBody Body { get; private set; }
        public CharacterLook Look { get; private set; }
        public CharacterLibrary Library => _library;
        public string PostureIdentity { get; set; }
        public string PostureName { get; private set; }
        internal float CivilTurnSpeed { get; private set; } = 140f;

        /// <summary>Shows the realistic Aubin when this view has one; false brings the modular body back.</summary>
        public bool UseRealistic { get; set; } = true;

        public bool IsRealistic => Body != null && (Body == _realistic || Array.IndexOf(_models, Body) >= 0);

        /// <summary>The realistic body for a look: the chosen model of the catalogue, else Aubin.</summary>
        private CharacterBody RealisticFor(string chosen)
        {
            int index = Array.IndexOf(_modelIds, chosen);
            return index >= 0 && index < _models.Length && _models[index] != null ? _models[index] : _realistic;
        }

        public void Apply(CharacterLook look)
        {
            Look = look;
            string identity = look.Appearance.Entries.FirstOrDefault(entry => entry.Key == Looks.Model).Value;
            IdentityPosture posture = IdentityPosture.For(identity, PostureIdentity);
            PostureName = posture.Name;
            CivilTurnSpeed = posture.TurnSpeed;
            bool realistic = _realistic != null && UseRealistic;
            CharacterBody body = realistic ? RealisticFor(identity) : look.Appearance[Looks.Body] == "slight" ? _slight : _broad;
            if (body != Body)
            {
                if (realistic && identity == "knight_warrior" && !_knightSkinApplied &&
                    Resources.Load<Mesh>("Postures/KnightEquipmentReady") is Mesh knightSkin)
                {
                    if (body.Parts.Count == 1) body.Parts[0].sharedMesh = knightSkin;
                    _knightSkinApplied = true;
                }
                // The two elder FBXs were exported with the character quarter-turned inside the rig.
                // Keep the visual correction below the movement authority and apply it in every view.
                if (realistic && identity is "elderly_man" or "elderly_man2") body.AlignModel(-90f);
                CharacterBody previous = Body;
                body.gameObject.SetActive(true);
                body.ApplyPosture(posture);
                if (body.TryGetComponent(out BodyPlacement placement)) placement.CivilGazeWeight = posture.Gaze;
                if (previous != null) body.MatchPose(previous);
                else if (body.Animator.runtimeAnimatorController != null)
                {
                    body.Animator.Update(0f);
                    int rest = Animator.StringToHash("Base Layer.Locomotion");
                    if (!string.IsNullOrEmpty(PostureIdentity) && body.Animator.isInitialized && body.Animator.HasState(0, rest))
                    {
                        body.Animator.Play(rest, 0, IdentityPosture.Phase(PostureIdentity));
                        body.Animator.Update(0f);
                    }
                }
                _broad.gameObject.SetActive(body == _broad);
                _slight.gameObject.SetActive(body == _slight);
                if (_realistic != null) _realistic.gameObject.SetActive(body == _realistic);
                foreach (CharacterBody model in _models) if (model != null) model.gameObject.SetActive(body == model);
                Body = body;
                BodyChanged?.Invoke(body);
            }
            else
            {
                body.ApplyPosture(posture);
                if (body.TryGetComponent(out BodyPlacement placement)) placement.CivilGazeWeight = posture.Gaze;
            }
            if (realistic)
            {
                // A finished, fused character: its own height (1.83 m), colours and clothes.
                transform.localScale = Vector3.one;
                _visible.Clear();
                foreach (SkinnedMeshRenderer part in body.Parts) _visible.Add(part.name);
                body.Show(_visible);
                if (identity == BlacksmithWardrobe.Model && body != _realistic)
                {
                    _blacksmithWardrobe ??= new BlacksmithWardrobe(body);
                    _blacksmithWardrobe.Apply(look, _library);
                }
                Applied?.Invoke();
                return;
            }
            transform.localScale = Vector3.one * look.Appearance.Amount(Looks.Height);
            SelectParts(look);
            Colour(look);
            Shape(look);
            body.Show(_visible);
            Applied?.Invoke();
        }

        private void SelectParts(CharacterLook look)
        {
            _visible.Clear();
            foreach (string part in new[] { "Skin_Head", "Skin_Hands", "Eyes", "Brows" }) _visible.Add(part);
            if (!look.TryGet(EquipmentSlot.Feet, out _)) _visible.Add("Skin_Feet");
            foreach (ItemId item in look.Worn)
            {
                Garment garment = _library.GarmentOf(item);
                if (garment == null) continue;
                foreach (string part in garment.Parts) _visible.Add(part);
                foreach (string skin in garment.Reveals) _visible.Add(skin);
            }
            foreach (ItemId item in look.Worn)
            {
                if (!(_library.GarmentOf(item) is Garment garment)) continue;
                _visible.ExceptWith(garment.Hides);
                if (Body == _slight) _visible.ExceptWith(garment.HidesOnSlight);
            }
            string hair = look.Appearance[Looks.Hair];
            // Any volume would cross the fabric of a hood.
            if (hair != "bald") _visible.Add(_visible.Contains("Hood") ? "Hair_Shaved" : "Hair_" + char.ToUpperInvariant(hair[0]) + hair.Substring(1));
            string beard = look.Appearance[Looks.Beard];
            if (beard != Looks.None) _visible.Add(beard == "full" ? "Beard" : "Beard_" + char.ToUpperInvariant(beard[0]) + beard.Substring(1));
        }

        private void Colour(CharacterLook look)
        {
            _block ??= new MaterialPropertyBlock();
            Vector4 skin = Linear(Looks.Skin, look, SkinScale), hair = Linear(Looks.HairColour, look, HairScale), eyes = Linear(Looks.Eyes, look, 1f);
            string mark = look.Appearance[Looks.Marks];
            var weights = new Vector4(mark == "freckles" ? 0.75f : 0f, mark == "scar" ? 0.6f : 0f, mark == "star" ? 1f : 0f, mark == "stripes" ? 0.85f : 0f);
            Color tone = _library.ColourOf(Looks.Skin, look.Appearance[Looks.Skin]).linear;
            Vector4 ink = mark == Looks.None ? Vector4.one : (Vector4)_library.ColourOf(Looks.Marks, mark).linear;
            if (mark == "freckles") ink = new Vector4(tone.r * 0.45f, tone.g * 0.30f, tone.b * 0.25f, 1f);
            if (mark == "scar") ink = new Vector4(Mathf.Min(1f, tone.r * 1.35f), tone.g * 1.05f, tone.b * 1.1f, 1f);

            foreach (SkinnedMeshRenderer part in Body.Parts)
            {
                string name = part.name;
                if (!_visible.Contains(name)) continue;
                _block.Clear();
                if (name.StartsWith("Skin_", StringComparison.Ordinal))
                {
                    _block.SetVector(Tint, skin);
                    _block.SetVector(MarkWeights, name == "Skin_Head" ? weights : Vector4.zero);
                    _block.SetVector(MarkTint, ink);
                }
                // Stubble is the beard cut very short: the skin shows through, so it reads darker and thinner.
                else if (name == "Beard_Stubble") _block.SetVector(Tint, hair * 0.7f);
                else if (name.StartsWith("Hair_", StringComparison.Ordinal) || name == "Brows" || name.StartsWith("Beard", StringComparison.Ordinal)) _block.SetVector(Tint, hair);
                else if (name == "Eyes") _block.SetVector(Primary, eyes);
                part.SetPropertyBlock(_block);
            }
            foreach (ItemId item in look.Worn) Dye(look, item);
        }

        private void Dye(CharacterLook look, ItemId item)
        {
            Garment garment = _library.GarmentOf(item);
            if (garment == null) return;
            string field = garment.Slot == EquipmentSlot.Torso || garment.Slot == EquipmentSlot.Head ? Looks.TorsoDye : garment.Slot == EquipmentSlot.Legs ? Looks.LegsDye
                : garment.Slot == EquipmentSlot.Feet || garment.Slot == EquipmentSlot.Hands || garment.Slot == EquipmentSlot.Back ? Looks.FeetDye : Looks.ScarfDye;
            string dye = look.Appearance[field];
            Color primary = garment.Primary, secondary = garment.Secondary;
            if (dye != Looks.Original)
            {
                // Leather pieces are dyed through their leather; cloth keeps its own leather trims.
                if (field == Looks.FeetDye) secondary = _library.ColourOf(field, dye);
                else primary = _library.ColourOf(field, dye);
            }
            Vector4 trim = secondary.linear;
            if (dye != Looks.Original && field == Looks.LegsDye) trim = (Vector4)primary.linear * LegsDyeScale;
            foreach (string part in garment.Parts)
            {
                SkinnedMeshRenderer renderer = Body.Find(part);
                _block.Clear();
                _block.SetVector(Primary, primary.linear);
                _block.SetVector(Secondary, trim);
                if (garment.Slot == EquipmentSlot.Scarf) _block.SetVector(Tint, primary.linear);
                else if (garment.Slot == EquipmentSlot.Back) _block.SetVector(Tint, secondary.linear);
                if (renderer.sharedMaterials.Length == 1) renderer.SetPropertyBlock(_block);
                else renderer.SetPropertyBlock(_block, 0); // Gold trims keep their metal.
            }
        }

        private void Shape(CharacterLook look)
        {
            float build = look.Appearance.Amount(Looks.Build) * 100f;
            string face = look.Appearance[Looks.Face], brows = look.Appearance[Looks.Brows];
            float Amount(string field) => look.Appearance.Entries.Any(e => e.Key == field) ? look.Appearance.Amount(field) * 100f : 0f;
            var features = new (string key, float weight)[]
            {
                ("Jaw_Wide", Amount(Looks.Jaw)), ("Chin_Long", Amount(Looks.Chin)), ("Cheeks_High", Amount(Looks.Cheeks)),
                ("Nose_Wide", Amount(Looks.NoseWidth)), ("Nose_Long", Amount(Looks.NoseLength)), ("Lips_Full", Amount(Looks.Lips))
            };
            foreach (SkinnedMeshRenderer part in Body.Parts)
            {
                if (!_visible.Contains(part.name)) continue;
                Mesh mesh = part.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string key = mesh.GetBlendShapeName(i);
                    float weight = key == "Size" ? build : 0f;
                    foreach (string kind in Faces)
                        if (key == "Face_" + kind && string.Equals(face, kind, StringComparison.OrdinalIgnoreCase)) weight = 100f;
                    if (key == "Brow_Thick" && brows == "thick" || key == "Brow_Thin" && brows == "thin" || key == "Brow_Arched" && brows == "arched" || key == "Brow_Straight" && brows == "straight") weight = 100f;
                    foreach ((string feature, float amount) in features)
                        if (key == feature) weight = amount;
                    part.SetBlendShapeWeight(i, weight);
                }
            }
        }

        private Vector4 Linear(string field, CharacterLook look, float scale)
        {
            Color colour = _library.ColourOf(field, look.Appearance[field]).linear;
            return new Vector4(colour.r * scale, colour.g * scale, colour.b * scale, 1f);
        }
    }
}
