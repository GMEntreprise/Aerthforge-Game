using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Inventory;
using UnityEngine;
using UnityEngine.UIElements;
using Random = System.Random;

namespace Aetherforge.Presentation
{
    /// <summary>Character creation around a live preview. Works on a draft; only confirming leaves this screen with a result.</summary>
    public sealed class CreatorScreen
    {
        private readonly UiKit _kit;
        private readonly PreviewStage _stage;
        private readonly Action<CharacterName, Appearance> _confirm;
        private readonly Action _leave;
        private readonly Random _random;
        private readonly VisualElement _screen, _nav, _previewBar;
        private readonly Label _title, _nameError;
        private readonly ScrollView _controls;
        private readonly TextField _name;
        private readonly Button _undo, _redo, _confirmButton;
        private readonly HashSet<AppearanceCategory> _locked = new HashSet<AppearanceCategory>();
        private readonly List<Action> _refresh = new List<Action>();

        private AppearanceEditor _editor;
        private EquipmentState _equipment;
        private string _initialName;
        private AppearanceCategory _category;

        public CreatorScreen(UiKit kit, PreviewStage stage, Action<CharacterName, Appearance> confirm, Action leave, Random random = null)
        {
            _kit = kit;
            _stage = stage;
            _confirm = confirm;
            _leave = leave;
            _random = random ?? new Random();

            _screen = kit.Box(kit.Root, "creator", "hidden");
            _screen.name = "creator";
            VisualElement drag = kit.Box(_screen, "creator-drag");
            drag.RegisterCallback<PointerDownEvent>(e => drag.CapturePointer(e.pointerId));
            drag.RegisterCallback<PointerUpEvent>(e => drag.ReleasePointer(e.pointerId));
            drag.RegisterCallback<PointerMoveEvent>(e => { if (drag.HasPointerCapture(e.pointerId)) _stage.Turn(-e.deltaPosition.x * 0.45f); });
            drag.RegisterCallback<WheelEvent>(e => _stage.ZoomBy(-Mathf.Sign(e.delta.y) * 0.08f));

            _title = kit.Text(_screen, "creator.title", "creator-title");
            _nav = kit.Box(_screen, "surface", "creator-nav");
            VisualElement side = kit.Box(_screen, "surface", "creator-side");
            _controls = new ScrollView(ScrollViewMode.Vertical);
            _controls.AddToClassList("creator-controls");
            side.Add(_controls);

            // One field for the whole life of the screen: rebuilding it would lose what is being typed.
            _name = new TextField { name = "character-name", maxLength = CharacterName.MaxLength + 8 };
            _name.AddToClassList("name-field");
            _name.RegisterValueChangedCallback(_ => RefreshControls());
            _nameError = new Label { name = "name-error", pickingMode = PickingMode.Ignore };
            _nameError.AddToClassList("name-error");

            _previewBar = kit.Box(_screen, "preview-bar");
            BuildPreviewBar();

            VisualElement footer = kit.Box(_screen, "creator-footer");
            kit.Button(footer, "creator.back", RequestLeave, "footer-action").name = "creator-back";
            kit.Box(footer, "spacer");
            kit.Button(footer, "creator.randomize", () => _editor.Randomize(_random, _locked), "footer-action");
            _undo = kit.Button(footer, "creator.undo", () => _editor.Undo(), "footer-action");
            _redo = kit.Button(footer, "creator.redo", () => _editor.Redo(), "footer-action");
            kit.Button(footer, "creator.reset_all", () => _editor.ResetAll(), "footer-action");
            kit.Box(footer, "spacer");
            _confirmButton = kit.Button(footer, "creator.start", Confirm, "footer-action", "primary", "wide");
            _confirmButton.name = "creator-confirm";
            kit.Refreshed += () => { if (IsOpen) { ShowCategory(_category); } };
        }

        public bool IsOpen => UiKit.IsVisible(_screen);
        public bool IsForNewCharacter => _equipment == null;
        public Appearance Draft => _editor.Current;
        public AppearanceCategory Category => _category;
        public VisualElement Root => _screen;

        /// <summary>
        /// The creator shows the Aubin the player plays (17/12): the realistic one, unless the player chose the old
        /// modular body. His body is one piece for now, so only what it can show is offered; the rest says why.
        /// </summary>
        private bool Realistic => !_kit.Game.Settings.HasFlag(Flow.GameInstaller.LegacyBody);
        private CharacterLibrary Library => _kit.Game.Assets.Characters;

        /// <param name="equipment">Null for a new character, who then also chooses a starting outfit.</param>
        public void Open(string name, Appearance appearance, EquipmentState equipment)
        {
            _equipment = equipment;
            _initialName = name;
            _editor = new AppearanceEditor(Library.Schema, appearance);
            _editor.Changed += OnDraftChanged;
            _locked.Clear();
            _name.SetValueWithoutNotify(name);
            _kit.Assign(_title, equipment == null ? "creator.title" : "creator.title_edit");
            _kit.Assign(_confirmButton, equipment == null ? "creator.start" : "creator.save");
            BuildNavigation();
            _stage.AutoPreviewGuard = equipment == null;
            _stage.ResetView();
            _stage.SetGait(PreviewGait.Idle);
            _stage.Open(Look(), realistic: Realistic);
            UiKit.SetVisible(_screen, true);
            ShowCategory(AppearanceCategory.Identity);
            UiKit.Focus(_nav.ElementAt(0));
        }

        public void Hide() => UiKit.SetVisible(_screen, false);

        public void RequestLeave()
        {
            if (_kit.IsDialogOpen) _kit.Dismiss();
            else if (_editor.IsDirty || _name.value != _initialName) _kit.Confirm(_kit["creator.abandon"], "creator.abandon_yes", Leave, "creator.abandon_no");
            else Leave();
        }

        public void Step(int direction)
        {
            if (!IsOpen || _kit.IsDialogOpen) return;
            AppearanceCategory[] categories = Categories().ToArray();
            ShowCategory(categories[(Array.IndexOf(categories, _category) + direction + categories.Length) % categories.Length]);
            UiKit.Focus(_nav.Q<Button>("category-" + _category));
        }

        private void Leave()
        {
            _editor.Cancel();
            _leave();
        }

        private void Confirm()
        {
            if (CharacterName.TryParse(_name.value, out CharacterName name) != NameError.None)
            {
                _kit.Play(_kit.Sounds.Denied);
                ShowCategory(AppearanceCategory.Identity);
                UiKit.Focus(_name);
                return;
            }
            _kit.Play(_kit.Sounds.Collect, 0.8f);
            _confirm(name, _editor.Current);
        }

        private CharacterLook Look() => _equipment == null ? _kit.Game.StartingLook(_editor.Current) : CharacterLook.Of(_editor.Current, _equipment);

        private void OnDraftChanged()
        {
            _stage.Open(Look(), realistic: Realistic);
            RefreshControls();
        }

        // ------------------------------------------------------------ categories

        /// <summary>Once the adventure has begun, clothes are changed in the inventory.</summary>
        private IEnumerable<LookField> FieldsOf(AppearanceCategory category) =>
            Library.Fields.Where(f => f.Category == category &&
                (!Realistic || f.Id != Looks.Model && f.Id != Looks.Weapon) &&
                (_equipment == null || f.Id != Looks.Weapon && !f.Id.StartsWith(Looks.OutfitPrefix, StringComparison.Ordinal)));

        private IEnumerable<AppearanceCategory> Categories() =>
            ((AppearanceCategory[])Enum.GetValues(typeof(AppearanceCategory))).Where(c => c == AppearanceCategory.Identity || FieldsOf(c).Any());

        private void BuildNavigation()
        {
            _nav.Clear();
            foreach (AppearanceCategory category in Categories())
            {
                Button item = _kit.Button(_nav, "creator.category." + category, () => ShowCategory(category), "nav-item");
                item.name = "category-" + category;
                _kit.Box(item, "lock-mark").pickingMode = PickingMode.Ignore;
            }
        }

        public void ShowCategory(AppearanceCategory category)
        {
            if (category != _category || _stage.Framing == PreviewFraming.Back) _stage.Frame(FramingOf(category));
            _category = category;
            foreach (VisualElement item in _nav.Children()) item.EnableInClassList("selected", item.name == "category-" + category);
            _controls.Clear();
            _refresh.Clear();
            _kit.Text(_controls, "creator.category." + category, "section");
            if (category == AppearanceCategory.Identity) BuildIdentity();
            else if (Realistic)
            {
                if (category == AppearanceCategory.Accessories && _editor.Current[Looks.Model] == BlacksmithWardrobe.Model)
                    BuildBlacksmithAccessories();
                else RealisticNote();
                RefreshControls();
                return;
            }
            foreach (LookField field in FieldsOf(category)) BuildField(field);
            if (category != AppearanceCategory.Identity)
            {
                VisualElement row = _kit.Box(_controls, "creator-tools");
                Button keep = _kit.Button(row, "creator.lock", () => ToggleLock(category), "segment");
                keep.name = "lock";
                _refresh.Add(() => keep.EnableInClassList("selected", _locked.Contains(category)));
                _kit.Button(row, "creator.reset", () => _editor.ResetCategory(category), "segment");
            }
            RefreshControls();
        }

        private void BuildBlacksmithAccessories()
        {
            foreach (EquipmentSlot slot in new[] { EquipmentSlot.Scarf, EquipmentSlot.Back })
            {
                string key = Looks.OutfitOf(slot);
                if (_equipment == null)
                {
                    LookField field = Library.Fields.FirstOrDefault(candidate => candidate.Id == key);
                    if (field != null) BuildField(field);
                }
                else
                {
                    InventoryStack item = _equipment[slot];
                    VisualElement row = _kit.Box(_controls, "field-header");
                    _kit.Text(row, key, "field-label");
                    _kit.Raw(row, item.IsEmpty ? _kit["equipment.nothing"] : _kit[_kit.Game.Assets.Items.Entry(item.Item).NameKey], "field-value");
                }
            }
            if ((_equipment == null || !_equipment[EquipmentSlot.Scarf].IsEmpty) &&
                Library.Fields.FirstOrDefault(field => field.Id == Looks.ScarfDye) is LookField dye)
                BuildField(dye);
        }

        private static PreviewFraming FramingOf(AppearanceCategory category)
        {
            switch (category)
            {
                case AppearanceCategory.Face:
                case AppearanceCategory.Eyes:
                case AppearanceCategory.Skin: return PreviewFraming.Face;
                case AppearanceCategory.Hair: return PreviewFraming.Upper;
                default: return PreviewFraming.Full;
            }
        }

        private void ToggleLock(AppearanceCategory category)
        {
            if (!_locked.Remove(category)) _locked.Add(category);
            RefreshControls();
        }

        private void RefreshControls()
        {
            foreach (Action refresh in _refresh) refresh();
            _undo.SetEnabled(_editor.CanUndo);
            _redo.SetEnabled(_editor.CanRedo);
            foreach (AppearanceCategory category in Categories())
                _nav.Q("category-" + category)?.EnableInClassList("locked", _locked.Contains(category));
            NameError error = CharacterName.TryParse(_name.value, out _);
            _nameError.text = error == NameError.None ? string.Empty : _kit["creator.name_error." + error];
            _confirmButton.EnableInClassList("unavailable", error != NameError.None);
        }

        // ------------------------------------------------------------ controls

        private void BuildIdentity()
        {
            _kit.Text(_controls, "creator.name", "field-label");
            _controls.Add(_name);
            _controls.Add(_nameError);
            if (Realistic)
            {
                // The realistic characters of the catalogue, as pictures (17/12): a choice shows at once in the preview.
                LookField model = Library.Fields.FirstOrDefault(f => f.Id == Looks.Model);
                if (model != null) BuildGallery(model);
                LookField weapon = Library.Fields.FirstOrDefault(f => f.Id == Looks.Weapon);
                if (_equipment == null && weapon != null) BuildGallery(weapon);
                RealisticNote();
                return;
            }
            _kit.Text(_controls, "creator.presets", "field-label");
            VisualElement cards = _kit.Box(_controls, "cards");
            foreach (LookPreset preset in Library.Presets)
            {
                Appearance look = Library.Apply(preset);
                Button card = _kit.Button(cards, preset.LabelKey, () => ApplyPreset(look), "card", "card-wide");
                _refresh.Add(() => card.EnableInClassList("selected", _editor.Current.Equals(look)));
            }
        }

        private void ApplyPreset(Appearance look) => _editor.Replace(look);

        private void BuildGallery(LookField field)
        {
            VisualElement header = _kit.Box(_controls, "field-header");
            _kit.Text(header, field.LabelKey, "field-label");
            Label chosen = _kit.Raw(header, string.Empty, "field-value");
            VisualElement grid = _kit.Box(_controls, "gallery");
            foreach (LookOption option in field.Options)
            {
                Button card = _kit.Button(grid, option.LabelKey, () => Choose(field, option), "gallery-card");
                card.name = field.Id + "=" + option.Id;
                if (option.Thumbnail != null)
                {
                    VisualElement picture = _kit.Box(card, "gallery-picture");
                    picture.style.backgroundImage = new StyleBackground(option.Thumbnail);
                    picture.pickingMode = PickingMode.Ignore;
                    picture.SendToBack();
                }
                _refresh.Add(() =>
                {
                    bool selected = _editor.Current.Entries.Any(e => e.Key == field.Id && e.Value == option.Id);
                    card.EnableInClassList("selected", selected);
                    if (selected) chosen.text = _kit[option.LabelKey];
                });
            }
        }

        private void RealisticNote() => _kit.Text(_controls, "creator.realistic_note", "note").name = "realistic-note";

        private void BuildField(LookField field)
        {
            VisualElement header = _kit.Box(_controls, "field-header");
            _kit.Text(header, field.LabelKey, "field-label");
            Label chosen = _kit.Raw(header, string.Empty, "field-value");
            if (field.Control == AppearanceControl.Slider)
            {
                BuildSlider(field, chosen);
                return;
            }
            bool swatches = field.Control == AppearanceControl.Swatches;
            VisualElement options = _kit.Box(_controls, swatches ? "swatches" : "cards");
            foreach (LookOption option in field.Options)
            {
                VisualElement element;
                if (swatches)
                {
                    element = _kit.Box(options, "swatch");
                    element.style.backgroundColor = option.Colour;
                    element.tooltip = _kit[option.LabelKey];
                    UiKit.OnChosen(element, () => Choose(field, option));
                    if (option.Id == Looks.Original) _kit.Box(element, "swatch-original").pickingMode = PickingMode.Ignore;
                }
                else element = _kit.Button(options, option.LabelKey, () => _editor.Set(field.Id, option.Id), "card");
                element.name = field.Id + "=" + option.Id;
                _refresh.Add(() =>
                {
                    bool selected = _editor.Current[field.Id] == option.Id;
                    element.EnableInClassList("selected", selected);
                    // Colours are also named: the choice never relies on colour alone.
                    if (selected) chosen.text = _kit[option.LabelKey];
                });
            }
        }

        private void Choose(LookField field, LookOption option)
        {
            _kit.Play(_kit.Sounds.Confirm, 0.5f);
            _editor.Set(field.Id, option.Id);
        }

        private void BuildSlider(LookField field, Label chosen)
        {
            var slider = new Slider(field.Range.x, field.Range.y) { name = field.Id, pageSize = field.Range.z };
            slider.AddToClassList("creator-slider");
            slider.RegisterValueChangedCallback(e => _editor.Set(field.Id, Written(field, e.newValue), continuous: true));
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => _editor.Set(field.Id, _editor.Current[field.Id]));
            _controls.Add(slider);
            _refresh.Add(() =>
            {
                float value = _editor.Current.Amount(field.Id);
                slider.SetValueWithoutNotify(value);
                float middle = float.Parse(field.Default, CultureInfo.InvariantCulture), difference = value - middle;
                chosen.text = field.Range.y <= 1f ? Mathf.RoundToInt(Mathf.InverseLerp(field.Range.x, field.Range.y, value) * 100f) + " %" : (difference >= 0f ? "+" : "−") + Mathf.Abs(Mathf.RoundToInt(difference * 180f)) + " cm";
            });
        }

        private static string Written(LookField field, float value) =>
            (Mathf.Round((value - field.Range.x) / field.Range.z) * field.Range.z + field.Range.x).ToString("0.###", CultureInfo.InvariantCulture);

        // ------------------------------------------------------------ preview

        private void BuildPreviewBar()
        {
            Group(new (string, Action, Func<bool>)[]
            {
                ("preview.face", () => _stage.Frame(PreviewFraming.Face), () => _stage.Framing == PreviewFraming.Face),
                ("preview.upper", () => _stage.Frame(PreviewFraming.Upper), () => _stage.Framing == PreviewFraming.Upper),
                ("preview.full", () => _stage.Frame(PreviewFraming.Full), () => _stage.Framing == PreviewFraming.Full),
                ("preview.back", () => _stage.Frame(PreviewFraming.Back), () => _stage.Framing == PreviewFraming.Back),
                ("preview.reset", () => _stage.ResetView(), () => false)
            });
            Group(new (string, Action, Func<bool>)[]
            {
                ("preview.idle", () => _stage.SetGait(PreviewGait.Idle), () => _stage.Gait == PreviewGait.Idle),
                ("preview.walk", () => _stage.SetGait(PreviewGait.Walk), () => _stage.Gait == PreviewGait.Walk),
                ("preview.run", () => _stage.SetGait(PreviewGait.Run), () => _stage.Gait == PreviewGait.Run),
                ("preview.guard", () => _stage.SetGait(PreviewGait.Guard), () => _stage.Gait == PreviewGait.Guard)
            });
            Group(new (string, Action, Func<bool>)[]
            {
                ("preview.neutral", () => _stage.SetOutdoor(false), () => !_stage.IsOutdoor),
                ("preview.outdoor", () => _stage.SetOutdoor(true), () => _stage.IsOutdoor)
            });
        }

        private void Group((string key, Action action, Func<bool> isOn)[] entries)
        {
            VisualElement group = _kit.Box(_previewBar, "surface", "preview-group");
            foreach ((string key, Action action, Func<bool> isOn) in entries)
            {
                Button button = _kit.Button(group, key, action, "preview-item");
                button.schedule.Execute(() => button.EnableInClassList("selected", isOn())).Every(100);
            }
        }
    }
}
