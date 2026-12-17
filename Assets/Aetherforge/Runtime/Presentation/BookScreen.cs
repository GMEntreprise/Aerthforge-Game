using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Quests;
using Aetherforge.Flow;
using Aetherforge.Inventory;
using Aetherforge.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>Inventory, character and journal: three tabs of one panel. Shows state and forwards commands.</summary>
    public sealed class BookScreen
    {
        private static readonly GameMode[] Tabs = { GameMode.Inventory, GameMode.Character, GameMode.Journal };
        private static readonly EquipmentSlot[] Left = { EquipmentSlot.Head, EquipmentSlot.Scarf, EquipmentSlot.Torso, EquipmentSlot.Hands };
        private static readonly EquipmentSlot[] Right = { EquipmentSlot.Back, EquipmentSlot.Legs, EquipmentSlot.Feet, EquipmentSlot.MainHand, EquipmentSlot.OffHand };

        private readonly UiKit _kit;
        private readonly PreviewStage _stage;
        private readonly GameFlow _flow;
        private readonly Action<string, Texture2D> _notify;
        private readonly Action _customize;
        private readonly VisualElement _panel, _tabs, _wardrobe, _inventoryPage, _characterPage, _journalPage, _actions, _worn, _quests;
        private readonly Label _itemName, _itemKind, _itemDescription, _itemNote, _characterName;
        private readonly List<VisualElement> _cells = new List<VisualElement>();
        private readonly Dictionary<EquipmentSlot, VisualElement> _slots = new Dictionary<EquipmentSlot, VisualElement>();

        private int _index;
        private EquipmentSlot? _slot;
        private bool _comparing, _examining;

        public BookScreen(UiKit kit, PreviewStage stage, GameFlow flow, Action<string, Texture2D> notify, Action customize)
        {
            _kit = kit;
            _stage = stage;
            stage.Prewarm(kit.Game.CurrentLook);
            _flow = flow;
            _notify = notify;
            _customize = customize;

            _panel = kit.Box(kit.Root, "surface", "panel", "book", "hidden");
            _panel.name = "inventory";
            VisualElement head = kit.Box(_panel, "book-head");
            _tabs = kit.Box(head, "book-tabs");
            foreach (GameMode tab in Tabs) kit.Button(_tabs, "book." + tab, () => _flow.Enter(tab), "book-tab").name = "tab-" + tab;
            kit.Button(head, "book.settings", () => _flow.Enter(GameMode.Settings), "book-tool").name = "book-settings";
            kit.Button(head, "book.close", () => _flow.Back(), "book-tool").name = "book-close";
            kit.Box(_panel, "rule");
            VisualElement body = kit.Box(_panel, "book-body");

            _wardrobe = kit.Box(body, "wardrobe");
            BuildSlots(kit.Box(_wardrobe, "slot-column"), Left);
            VisualElement mirror = kit.Box(_wardrobe, "mirror");
            mirror.name = "mirror";
            mirror.RegisterCallback<PointerDownEvent>(e => mirror.CapturePointer(e.pointerId));
            mirror.RegisterCallback<PointerUpEvent>(e => mirror.ReleasePointer(e.pointerId));
            mirror.RegisterCallback<PointerMoveEvent>(e => { if (mirror.HasPointerCapture(e.pointerId)) _stage.Turn(-e.deltaPosition.x * 0.6f); });
            mirror.RegisterCallback<WheelEvent>(e => { _stage.ZoomBy(-Mathf.Sign(e.delta.y) * 0.08f); e.StopPropagation(); });
            mirror.style.backgroundImage = Background.FromRenderTexture(stage.Target);
            BuildSlots(kit.Box(_wardrobe, "slot-column"), Right);

            _inventoryPage = kit.Box(body, "book-page");
            VisualElement grid = kit.Box(_inventoryPage, "slots");
            for (int i = 0; i < State.Inventory.Slots.Count; i++)
            {
                int index = i;
                VisualElement cell = Cell(grid, () => SelectIndex(index), () => ActOnIndex(index));
                cell.name = "cell-" + i;
                _cells.Add(cell);
            }
            VisualElement details = kit.Box(_inventoryPage, "details");
            _itemName = kit.Raw(details, string.Empty, "item-name");
            _itemName.name = "item-name";
            _itemKind = kit.Raw(details, string.Empty, "item-kind");
            _itemDescription = kit.Raw(details, string.Empty, "item-description");
            _itemNote = kit.Raw(details, string.Empty, "item-note");
            _actions = kit.Box(_inventoryPage, "item-actions");

            _characterPage = kit.Box(body, "book-page");
            _characterName = kit.Raw(_characterPage, string.Empty, "character-name");
            kit.Text(_characterPage, "book.worn", "section");
            _worn = kit.Box(_characterPage, "worn");
            kit.Button(_characterPage, "book.customize", () => _customize(), "book-customize").name = "customize";

            _journalPage = new ScrollView(ScrollViewMode.Vertical);
            _journalPage.AddToClassList("journal");
            body.Add(_journalPage);
            _quests = ((ScrollView)_journalPage).contentContainer;

            State.Inventory.Changed += Refresh;
            State.Equipment.Changed += OnEquipmentChanged;
            State.Quests.Changed += OnQuestChanged;
            kit.Refreshed += Refresh;
        }

        public bool IsOpen { get; private set; }
        public GameMode Page { get; private set; } = GameMode.Inventory;

        private Domain.Game.GameState State => _kit.Game.State;
        private ItemCatalogAsset Items => _kit.Game.Assets.Items;

        public void Dispose()
        {
            State.Inventory.Changed -= Refresh;
            State.Equipment.Changed -= OnEquipmentChanged;
            State.Quests.Changed -= OnQuestChanged;
        }

        public void Show(GameMode page)
        {
            bool opening = !IsOpen;
            IsOpen = true;
            Page = page;
            _comparing = _examining = false;
            if (opening) _stage.ResetView();
            UiKit.SetVisible(_panel, true);
            UiKit.SetShown(_wardrobe, page != GameMode.Journal);
            UiKit.SetShown(_inventoryPage, page == GameMode.Inventory);
            UiKit.SetShown(_characterPage, page == GameMode.Character);
            UiKit.SetShown(_journalPage, page == GameMode.Journal);
            foreach (VisualElement tab in _tabs.Children()) tab.EnableInClassList("selected", tab.name == "tab-" + page);
            if (page == GameMode.Journal) _stage.Close();
            Refresh();
            UiKit.Focus(page == GameMode.Inventory ? _cells[Mathf.Clamp(_index, 0, _cells.Count - 1)] : _tabs.Q("tab-" + page));
        }

        public void Hide()
        {
            IsOpen = false;
            UiKit.SetVisible(_panel, false);
            _stage.Close();
        }

        public void Step(int direction)
        {
            if (IsOpen) _flow.Enter(Tabs[(Array.IndexOf(Tabs, Page) + direction + Tabs.Length) % Tabs.Length]);
        }

        // ------------------------------------------------------------ cells

        private VisualElement Cell(VisualElement parent, Action select, Action act)
        {
            VisualElement cell = _kit.Box(parent, "slot");
            cell.focusable = true;
            _kit.Box(cell, "slot-icon").name = "icon";
            _kit.Raw(cell, string.Empty, "slot-count").name = "count";
            cell.Q("icon").pickingMode = PickingMode.Ignore;
            cell.RegisterCallback<FocusInEvent>(_ => select());
            cell.RegisterCallback<ClickEvent>(e => { if (e.clickCount == 2) act(); });
            cell.RegisterCallback<NavigationSubmitEvent>(_ => act());
            return cell;
        }

        private void BuildSlots(VisualElement column, IEnumerable<EquipmentSlot> slots)
        {
            foreach (EquipmentSlot slot in slots)
            {
                VisualElement cell = Cell(column, () => SelectSlot(slot), () => Unequip(slot));
                cell.name = "slot-" + slot;
                cell.AddToClassList("equipment-slot");
                _kit.Text(cell, "slot." + slot, "slot-label");
                _slots[slot] = cell;
            }
        }

        private void Fill(VisualElement cell, InventoryStack stack)
        {
            cell.EnableInClassList("slot-filled", !stack.IsEmpty);
            cell.Q("icon").style.backgroundImage = stack.IsEmpty ? new StyleBackground(StyleKeyword.None) : new StyleBackground(Items.IconOf(stack.Item));
            cell.Q<Label>("count").text = stack.IsEmpty || stack.Quantity == 1 && stack.Instance != null ? string.Empty : stack.Quantity.ToString();
        }

        private void SelectIndex(int index)
        {
            if (_slot == null && _index == index && _actions.childCount > 0) return;
            _index = index;
            _slot = null;
            _comparing = _examining = false;
            RefreshDetails();
        }

        private void SelectSlot(EquipmentSlot slot)
        {
            if (_slot == slot) return;
            _slot = slot;
            _comparing = _examining = false;
            RefreshDetails();
        }

        // ------------------------------------------------------------ commands

        private void ActOnIndex(int index)
        {
            SelectIndex(index);
            InventoryStack stack = State.Inventory.Slots[index];
            if (!stack.IsEmpty && Items.Entry(stack.Item).Wearable) Equip(index);
        }

        private void Equip(int index)
        {
            if (State.Equipment.Equip(index) == EquipmentResult.Success) _kit.Play(_kit.Sounds.Equip);
            else _kit.Play(_kit.Sounds.Denied);
        }

        private void Unequip(EquipmentSlot slot)
        {
            EquipmentResult result = State.Equipment.Unequip(slot);
            if (result == EquipmentResult.Success) _kit.Play(_kit.Sounds.Unequip);
            else if (result != EquipmentResult.Empty)
            {
                _kit.Play(_kit.Sounds.Denied);
                _notify(_kit[result == EquipmentResult.InventoryFull ? "equipment.full" : "equipment.required"], null);
            }
        }

        // ------------------------------------------------------------ display

        private void OnEquipmentChanged()
        {
            _comparing = false;
            Refresh();
        }

        private void OnQuestChanged(QuestDefinition quest) => Refresh();

        private void Refresh()
        {
            if (!IsOpen) return;
            for (int i = 0; i < _cells.Count; i++) Fill(_cells[i], State.Inventory.Slots[i]);
            foreach (KeyValuePair<EquipmentSlot, VisualElement> slot in _slots) Fill(slot.Value, State.Equipment[slot.Key]);
            RefreshDetails();
            RefreshCharacter();
            RefreshJournal();
        }

        private void RefreshDetails()
        {
            if (!IsOpen) return;
            InventoryStack stack = _slot.HasValue ? State.Equipment[_slot.Value] : State.Inventory.Slots[_index];
            for (int i = 0; i < _cells.Count; i++) _cells[i].EnableInClassList("selected", _slot == null && i == _index);
            foreach (KeyValuePair<EquipmentSlot, VisualElement> slot in _slots) slot.Value.EnableInClassList("selected", _slot == slot.Key);
            RefreshMirror(stack);
            // The actions are rebuilt below: the one in use keeps the focus.
            string focused = _actions.focusController?.focusedElement is VisualElement current && _actions.Contains(current) ? current.name : null;
            BuildDetails(stack);
            if (focused == null) return;
            VisualElement next = _actions.Q(focused) ?? (_slot.HasValue ? _slots[_slot.Value] : _cells[_index]);
            next.Focus();
        }

        private void BuildDetails(InventoryStack stack)
        {
            _actions.Clear();
            _itemNote.text = string.Empty;
            if (stack.IsEmpty)
            {
                _itemName.text = _slot.HasValue ? _kit["slot." + _slot.Value] : string.Empty;
                _itemKind.text = string.Empty;
                _itemDescription.text = _kit["inventory.empty_slot"];
                return;
            }
            ItemEntry item = Items.Entry(stack.Item);
            _itemName.text = _kit[item.NameKey];
            _itemKind.text = _kit["rarity." + item.Rarity] + (item.Wearable ? "  ·  " + _kit["slot." + item.Slot] : "  ·  " + _kit["inventory.quantity"] + " " + stack.Quantity);
            _itemDescription.text = _kit[_examining ? item.LoreKey : item.DescriptionKey];

            InventoryStack worn = item.Wearable ? State.Equipment[item.Slot] : default;
            if (_slot.HasValue)
            {
                if (State.Equipment.IsRequired(_slot.Value)) _itemNote.text = _kit["equipment.required"];
                else _kit.Button(_actions, "item.unequip", () => Unequip(_slot.Value), "item-action");
            }
            else if (item.Wearable)
            {
                _kit.Button(_actions, "item.equip", () => Equip(_index), "item-action", "primary");
                if (!worn.IsEmpty)
                {
                    _kit.Button(_actions, "item.compare", () => { _comparing = !_comparing; RefreshDetails(); }, "item-action").EnableInClassList("selected", _comparing);
                    if (_comparing) _itemNote.text = _kit["item.comparing"].Replace("{0}", _kit[item.NameKey]).Replace("{1}", _kit[Items.Entry(worn.Item).NameKey]);
                }
            }
            _kit.Button(_actions, "item.examine", () => { _examining = !_examining; RefreshDetails(); }, "item-action").EnableInClassList("selected", _examining);
        }

        /// <summary>The mirror shows what is worn, or the compared item in its place.</summary>
        private void RefreshMirror(InventoryStack selected)
        {
            if (Page == GameMode.Journal) return;
            CharacterLook look = _kit.Game.CurrentLook;
            if (_comparing && !selected.IsEmpty) look = look.Wearing(Items.Entry(selected.Item).Slot, selected.Item);
            _stage.Open(look, realistic: !_kit.Game.Settings.HasFlag(Flow.GameInstaller.LegacyBody));
        }

        private void RefreshCharacter()
        {
            _characterName.text = _kit.Game.Profile.Name.Value;
            _worn.Clear();
            foreach (EquipmentSlot slot in Left.Concat(Right))
            {
                InventoryStack stack = State.Equipment[slot];
                VisualElement row = _kit.Box(_worn, "worn-row");
                _kit.Text(row, "slot." + slot, "worn-slot");
                _kit.Raw(row, stack.IsEmpty ? _kit["equipment.nothing"] : _kit[Items.Entry(stack.Item).NameKey], stack.IsEmpty ? "worn-nothing" : "worn-item");
            }
        }

        private void RefreshJournal()
        {
            _quests.Clear();
            QuestDefinition[] accepted = State.Quests.All.Where(q => State.Quests.StatusOf(q.Id) != QuestStatus.Available).ToArray();
            Section("journal.active", accepted.Where(q => State.Quests.StatusOf(q.Id) != QuestStatus.Completed).ToArray());
            Section("journal.completed", accepted.Where(q => State.Quests.StatusOf(q.Id) == QuestStatus.Completed).ToArray());
        }

        private void Section(string key, QuestDefinition[] quests)
        {
            _kit.Text(_quests, key, "section");
            if (quests.Length == 0) _kit.Text(_quests, key + "_none", "note");
            foreach (QuestDefinition quest in quests)
            {
                QuestStep current = State.Quests.StepOf(quest.Id);
                VisualElement entry = _kit.Box(_quests, "quest");
                _kit.Text(entry, quest.Id + ".title", "quest-title");
                _kit.Text(entry, quest.Id + ".summary", "quest-summary");
                QuestStatus status = State.Quests.StatusOf(quest.Id);
                if (status == QuestStatus.Active || status == QuestStatus.ReadyToTurnIn)
                {
                    // The objective shown on the HUD, the minimap and the map.
                    bool tracked = World.QuestTracking.Current(State) == quest;
                    Button track = _kit.Button(entry, tracked ? "journal.tracked" : "journal.track", () =>
                    {
                        State.TrackedQuest = quest.Id;
                        Refresh();
                    }, "track");
                    track.name = "track-" + quest.Id;
                    track.SetEnabled(!tracked);
                }
                _kit.Text(entry, "journal.objective", "field-label");
                foreach (QuestStep step in new[] { QuestStep.Explore, QuestStep.Collect, QuestStep.Return })
                {
                    if (step > current) break;
                    VisualElement row = _kit.Box(entry, "objective");
                    _kit.Box(row, "objective-mark").EnableInClassList("done", step < current);
                    _kit.Text(row, quest.Id + ".step." + step, step < current ? "objective-done" : "objective-text");
                }
                ItemEntry reward = Items.Entry(quest.Reward.Item);
                _kit.Text(entry, "journal.reward", "field-label");
                VisualElement prize = _kit.Box(entry, "objective");
                _kit.Box(prize, "reward-icon").style.backgroundImage = reward.Icon;
                _kit.Text(prize, reward.NameKey, "objective-text");
            }
        }
    }
}
