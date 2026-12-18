using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Game;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Persistence;
using Aetherforge.Localization;
using Aetherforge.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Aetherforge.Session
{
    public enum ContinueResult { Ready, NoProfile, Damaged, TooRecent }

    /// <summary>
    /// The running adventure, shared by the title screen and the valley. Sole owner of the profile,
    /// the confirmed appearance, the game state and the save file.
    /// </summary>
    public sealed class GameContext
    {
        private static Func<SaveVault> s_vault;
        private static Func<ISettingsStore> s_store;
        /// <summary>The player's local time drives the world. Isolated tests run the accelerated day instead.</summary>
        private static Func<DateTime> s_realTime = () => DateTime.Now;

        private readonly SaveVault _vault;

        private GameContext(GameAssets assets, SaveVault vault, ISettingsStore store)
        {
            Assets = assets;
            _vault = vault;
            Catalog = assets.Items.Build();
            Controls = new InputBindings(assets.Controls, store);
            Settings = new GameSettings(assets.Sounds.Mixer, store);
            Look = assets.Characters.Schema.Default;
        }

        public static GameContext Current { get; private set; }

        public GameAssets Assets { get; }
        public ItemCatalog Catalog { get; }
        public GameSettings Settings { get; }
        public InputBindings Controls { get; }
        public TextTable Texts => Settings.Index(SettingId.Language) switch { 2 => Assets.Spanish, 1 => Assets.English, _ => Assets.French };

        public PlayerProfile Profile { get; private set; }
        public Appearance Look { get; private set; }
        public GameState State { get; private set; }
        public Vector3? Position { get; private set; }
        public float Yaw { get; private set; }
        public SaveStatus LastRead { get; private set; }

        /// <summary>Appearance fields that no longer existed and were replaced while loading.</summary>
        public IReadOnlyList<string> ReplacedFields { get; private set; } = Array.Empty<string>();

        public CharacterLook CurrentLook => CharacterLook.Of(Look, State.Equipment);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Release();

        /// <summary>Replaces the real save folder and preferences. Automated tests always call this first.</summary>
        public static void Isolate(string folder, ISettingsStore store)
        {
            Release();
            s_vault = () => new SaveVault(folder, "profile");
            s_store = () => store;
            s_realTime = null;
        }

        public static void Release()
        {
            Current?.Controls.Dispose();
            Current = null;
            s_vault = null;
            s_store = null;
            s_realTime = () => DateTime.Now;
        }

        public static GameContext Ensure(GameAssets assets) => Current ??= new GameContext(assets,
            s_vault?.Invoke() ?? new SaveVault(Path.Combine(Application.persistentDataPath, "Saves"), "profile"), s_store?.Invoke() ?? new PlayerPrefsStore());

        /// <summary>The valley asked for the wardrobe: the title scene opens the creator directly, then returns.</summary>
        public bool CustomizeRequested { get; set; }

        public bool HasProfile => _vault.Exists;

        public ContinueResult Continue()
        {
            SaveReadResult read = _vault.Read();
            LastRead = read.Status;
            if (read.Status == SaveStatus.None) return ContinueResult.NoProfile;
            if (read.Status == SaveStatus.Corrupted) return ContinueResult.Damaged;

            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(read.Payload); }
            catch (ArgumentException) { return ContinueResult.Damaged; }
            if (data == null || string.IsNullOrWhiteSpace(data.ProfileId)) return ContinueResult.Damaged;
            if (!SaveMigrator.Default.TryUpgrade(data)) return ContinueResult.TooRecent;

            if (CharacterName.TryParse(data.Name, out CharacterName name) != NameError.None) CharacterName.TryParse(DefaultName, out name);
            var replaced = new List<string>();
            Profile = new PlayerProfile(data.ProfileId, name);
            Look = Assets.Characters.Schema.Create((data.Appearance ?? Array.Empty<SavedEntry>()).Where(e => e.Key != null).Select(e => new KeyValuePair<string, string>(e.Key, e.Value)), replaced);
            ReplacedFields = replaced;
            State = NewState();
            State.ReadFrom(data);
            DressRequiredSlots();
            Position = data.HasPosition ? new Vector3(data.X, data.Y, data.Z) : (Vector3?)null;
            Yaw = data.Yaw;
            return ContinueResult.Ready;
        }

        public const string DefaultName = "Aubin";

        /// <summary>Starts an adventure. An existing profile is archived, never erased.</summary>
        public void StartNew(CharacterName name, Appearance look)
        {
            Begin(PlayerProfile.Create(name), look);
            _vault.Archive();
            Save();
        }

        /// <summary>Plays without a profile: opening the valley directly in the editor never writes a save.</summary>
        public void StartUnsaved()
        {
            CharacterName.TryParse(DefaultName, out CharacterName name);
            Begin(new PlayerProfile("unsaved", name), Assets.Characters.Schema.Default);
        }

        public void Customize(CharacterName name, Appearance look)
        {
            Profile = Profile.Rename(name);
            Look = look;
            Save();
        }

        public void RememberPosition(Vector3 position, float yaw)
        {
            Position = position;
            Yaw = yaw;
        }

        public void Save()
        {
            if (Profile == null || Profile.Id == "unsaved") return;
            var data = new SaveData
            {
                ProfileId = Profile.Id, Name = Profile.Name.Value, SavedAtUtc = DateTime.UtcNow.ToString("O"),
                Appearance = Look.Entries.Select(e => new SavedEntry { Key = e.Key, Value = e.Value }).ToArray(),
                HasPosition = Position.HasValue, X = Position.GetValueOrDefault().x, Y = Position.GetValueOrDefault().y, Z = Position.GetValueOrDefault().z, Yaw = Yaw
            };
            State.WriteTo(data);
            _vault.Write(JsonUtility.ToJson(data, true));
        }

        private void Begin(PlayerProfile profile, Appearance look)
        {
            Profile = profile;
            Look = look;
            Position = null;
            State = NewState();
            State.Wear(StartingLook(look).Worn);
        }

        public CharacterLook StartingLook(Appearance appearance)
        {
            CharacterLook look = CharacterLook.StartingOutfit(appearance);
            string weapon = appearance.Entries.FirstOrDefault(e => e.Key == Looks.Weapon).Value;
            if (string.IsNullOrEmpty(weapon) || weapon == Looks.None) return look;
            var item = new ItemId(StartingWeapons.ItemPrefix + weapon);
            return Catalog.TryGet(item, out ItemDefinition definition) && definition.Slot is EquipmentSlot slot
                ? look.Wearing(slot, item) : look;
        }

        /// <summary>A removed garment must not leave the character half dressed.</summary>
        private void DressRequiredSlots()
        {
            CharacterLook starting = CharacterLook.StartingOutfit(Assets.Characters.Schema.Default);
            State.Wear(new[] { EquipmentSlot.Torso, EquipmentSlot.Legs }.Where(s => State.Equipment[s].IsEmpty)
                .Select(s => starting.TryGet(s, out ItemId item) ? item : throw new InvalidOperationException("The default outfit has no " + s)));
        }

        private GameState NewState()
        {
            var state = new GameState(Catalog, Assets.Items.InventorySlots, Assets.BuildQuests());
            state.Clock.RealTime = s_realTime;
            return state;
        }
    }
}
