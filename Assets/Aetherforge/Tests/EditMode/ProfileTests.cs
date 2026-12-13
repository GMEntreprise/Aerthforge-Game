using System;
using System.IO;
using System.Linq;
using Aetherforge.Domain.Character;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class ProfileTests
    {
        private string _folder;
        private SaveVault _vault;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "aetherforge-tests-" + Guid.NewGuid().ToString("N"));
            _vault = new SaveVault(_folder, "profile");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [TestCase("  Éloïse  ", "Éloïse")]
        [TestCase("Jean-Noël d'Ys", "Jean-Noël d'Ys")]
        [TestCase("さくら", "さくら")]
        [TestCase("Œdipe  II", "Œdipe II")]
        public void UnicodeNamesArePreservedAndTrimmed(string raw, string expected)
        {
            Assert.That(CharacterName.TryParse(raw, out CharacterName name), Is.EqualTo(NameError.None));
            Assert.That(name.Value, Is.EqualTo(expected));
        }

        [TestCase(null, NameError.Empty)]
        [TestCase("   ", NameError.Empty)]
        [TestCase("a\u0007b", NameError.UnsupportedCharacter)]
        [TestCase("a\nb", NameError.UnsupportedCharacter)]
        [TestCase("a‮b", NameError.UnsupportedCharacter)]
        [TestCase("-- '", NameError.Empty)]
        [TestCase("abcdefghijklmnopqrstuvwxy", NameError.TooLong)]
        public void InvalidNamesAreRejected(string raw, NameError expected) =>
            Assert.That(CharacterName.TryParse(raw, out _), Is.EqualTo(expected));

        [Test]
        public void IdentifierIsIndependentFromTheName()
        {
            CharacterName.TryParse("Maëlys", out CharacterName first);
            CharacterName.TryParse("Aubin", out CharacterName second);
            var a = new PlayerProfile("profile-1", first);
            PlayerProfile renamed = a.Rename(second);
            Assert.That(renamed.Id, Is.EqualTo(a.Id));
            Assert.That(renamed.Name.Value, Is.EqualTo("Aubin"));
            Assert.That(PlayerProfile.Create(first).Id, Is.Not.EqualTo(PlayerProfile.Create(first).Id));
        }

        [Test]
        public void EmptyVaultHasNothingToLoad()
        {
            Assert.That(_vault.Read().Status, Is.EqualTo(SaveStatus.None));
            Assert.That(_vault.Exists, Is.False);
        }

        [Test]
        public void WrittenDataIsReadBack()
        {
            _vault.Write("{\"name\":\"Éloïse\"}");
            SaveReadResult result = new SaveVault(_folder, "profile").Read();
            Assert.That(result.Status, Is.EqualTo(SaveStatus.Loaded));
            Assert.That(result.Payload, Is.EqualTo("{\"name\":\"Éloïse\"}"));
            Assert.That(Directory.GetFiles(_folder, "*.tmp"), Is.Empty);
        }

        [Test]
        public void CorruptedFileFallsBackToTheLastValidBackup()
        {
            _vault.Write("first");
            _vault.Write("second");
            File.WriteAllText(Path.Combine(_folder, "profile.save"), "garbage");
            SaveReadResult result = _vault.Read();
            Assert.That(result.Status, Is.EqualTo(SaveStatus.RecoveredFromBackup));
            Assert.That(result.Payload, Is.EqualTo("first"));
        }

        [Test]
        public void CorruptedFileNeverReplacesAValidBackup()
        {
            _vault.Write("first");
            _vault.Write("second");
            File.WriteAllText(Path.Combine(_folder, "profile.save"), "garbage");
            _vault.Write("third");
            File.WriteAllText(Path.Combine(_folder, "profile.save"), "garbage again");
            Assert.That(_vault.Read().Payload, Is.EqualTo("first"));
            Assert.That(Directory.GetFiles(_folder, "*.corrupt*"), Is.Not.Empty, "The damaged file is kept for inspection");
        }

        [Test]
        public void TruncatedWriteIsDetected()
        {
            _vault.Write("a long enough payload to be cut in half");
            string path = Path.Combine(_folder, "profile.save");
            string text = File.ReadAllText(path);
            File.WriteAllText(path, text.Substring(0, text.Length - 5));
            Assert.That(_vault.Read().Status, Is.EqualTo(SaveStatus.Corrupted));
        }

        [Test]
        public void ArchivingKeepsTheOldProfileOnDisk()
        {
            _vault.Write("old adventure");
            string archived = _vault.Archive();
            Assert.That(_vault.Read().Status, Is.EqualTo(SaveStatus.None));
            Assert.That(File.ReadAllText(archived), Does.Contain("old adventure"));
        }

        [Test]
        public void MigrationUpgradesStepByStepAndPreservesData()
        {
            var migrator = new SaveMigrator(3, new Action<SaveData>[] { d => d.Name += "+1", d => d.Name += "+2" });
            var data = new SaveData { Version = 1, Name = "Éloïse", ProfileId = "p", CollectedNodes = new[] { "n" } };
            Assert.That(migrator.TryUpgrade(data));
            Assert.That(data.Version, Is.EqualTo(3));
            Assert.That(data.Name, Is.EqualTo("Éloïse+1+2"));
            Assert.That(data.CollectedNodes.Single(), Is.EqualTo("n"));
        }

        [Test]
        public void SavesFromANewerGameAreRefusedUntouched()
        {
            var data = new SaveData { Version = SaveData.CurrentVersion + 1, Name = "Futur" };
            Assert.That(SaveMigrator.Default.TryUpgrade(data), Is.False);
            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion + 1));
        }
    }
}
