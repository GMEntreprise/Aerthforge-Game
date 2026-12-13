using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Character;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class AppearanceTests
    {
        private AppearanceSchema _schema;
        private AppearanceEditor _editor;

        [SetUp]
        public void SetUp()
        {
            _schema = new AppearanceSchema(new[]
            {
                AppearanceField.Choice("hair.style", AppearanceCategory.Hair, "short", "short", "long", "curly"),
                AppearanceField.Choice("hair.colour", AppearanceCategory.Hair, "brown", "brown", "black", "red"),
                AppearanceField.Choice("eyes.colour", AppearanceCategory.Eyes, "hazel", "hazel", "blue"),
                AppearanceField.Range("body.height", AppearanceCategory.Silhouette, 0.95f, 1.05f, 0.01f, 1f)
            });
            _editor = new AppearanceEditor(_schema, _schema.Default);
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => AppearanceField.Choice("a", AppearanceCategory.Hair, "missing", "x"));
            Assert.Throws<ArgumentException>(() => AppearanceField.Choice("a", AppearanceCategory.Hair, "x", "x", "x"));
            Assert.Throws<ArgumentException>(() => AppearanceField.Choice(" ", AppearanceCategory.Hair, "x", "x"));
            Assert.Throws<ArgumentException>(() => AppearanceField.Range("a", AppearanceCategory.Silhouette, 2f, 1f, 0.1f, 1f));
            AppearanceField field = AppearanceField.Choice("same", AppearanceCategory.Hair, "x", "x");
            Assert.Throws<ArgumentException>(() => new AppearanceSchema(new[] { field, field }));
        }

        [Test]
        public void MissingOrUnknownContentFallsBackAndIsReported()
        {
            var replaced = new List<string>();
            Appearance loaded = _schema.Create(new Dictionary<string, string>
            {
                ["hair.style"] = "removed-in-an-update", ["hair.colour"] = "red", ["body.height"] = "not a number", ["unknown.field"] = "x"
            }, replaced);
            Assert.That(loaded["hair.style"], Is.EqualTo("short"));
            Assert.That(loaded["hair.colour"], Is.EqualTo("red"));
            Assert.That(loaded.Amount("body.height"), Is.EqualTo(1f));
            Assert.That(replaced, Is.EquivalentTo(new[] { "hair.style", "body.height" }));
        }

        [Test]
        public void RangesAreClampedAndQuantised()
        {
            Assert.That(_schema.Default.With("body.height", "9").Amount("body.height"), Is.EqualTo(1.05f).Within(1e-5f));
            Assert.That(_schema.Default.With("body.height", "1.0234").Amount("body.height"), Is.EqualTo(1.02f).Within(1e-5f));
            Assert.Throws<ArgumentException>(() => _schema.Default.With("hair.style", "nope"));
        }

        [Test]
        public void ChangingADraftDoesNotMutateTheConfirmedAppearance()
        {
            Appearance confirmed = _schema.Default;
            _editor.Set("hair.style", "long");
            Assert.That(confirmed["hair.style"], Is.EqualTo("short"));
            Assert.That(_editor.Current["hair.style"], Is.EqualTo("long"));
            Assert.That(_editor.IsDirty);
        }

        [Test]
        public void CancellingRestoresThePreviousAppearance()
        {
            _editor.Set("hair.style", "long");
            _editor.Set("eyes.colour", "blue");
            _editor.Cancel();
            Assert.That(_editor.Current, Is.EqualTo(_schema.Default));
            Assert.That(_editor.IsDirty, Is.False);
            Assert.That(_editor.CanUndo, Is.False);
        }

        [Test]
        public void APresetIsASingleUndoStep()
        {
            Appearance before = _editor.Current;
            _editor.Randomize(new Random(4), null);
            Appearance preset = _editor.Current;
            _editor.Undo();
            _editor.Replace(preset);
            Assert.That(_editor.Current, Is.EqualTo(preset));
            Assert.That(_editor.Undo());
            Assert.That(_editor.Current, Is.EqualTo(before));
        }

        [Test]
        public void UndoAndRedoWalkThroughTheChoices()
        {
            _editor.Set("hair.style", "long");
            _editor.Set("hair.style", "curly");
            Assert.That(_editor.Undo());
            Assert.That(_editor.Current["hair.style"], Is.EqualTo("long"));
            Assert.That(_editor.Redo());
            Assert.That(_editor.Current["hair.style"], Is.EqualTo("curly"));
            Assert.That(_editor.Redo(), Is.False);
            _editor.Undo();
            _editor.Set("eyes.colour", "blue");
            Assert.That(_editor.CanRedo, Is.False, "A new choice starts a new future");
        }

        [Test]
        public void ChoosingTheSameValueRecordsNothing()
        {
            int changes = 0;
            _editor.Changed += () => changes++;
            Assert.That(_editor.Set("hair.style", "short"), Is.False);
            Assert.That(_editor.CanUndo, Is.False);
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void DraggingASliderIsOneUndoStep()
        {
            _editor.Set("body.height", "1.01", continuous: true);
            _editor.Set("body.height", "1.02", continuous: true);
            _editor.Set("body.height", "1.03", continuous: true);
            _editor.Undo();
            Assert.That(_editor.Current.Amount("body.height"), Is.EqualTo(1f));
        }

        [Test]
        public void ResetCategoryAffectsOnlyThatCategory()
        {
            _editor.Set("hair.style", "long");
            _editor.Set("hair.colour", "red");
            _editor.Set("eyes.colour", "blue");
            _editor.ResetCategory(AppearanceCategory.Hair);
            Assert.That(_editor.Current["hair.style"], Is.EqualTo("short"));
            Assert.That(_editor.Current["hair.colour"], Is.EqualTo("brown"));
            Assert.That(_editor.Current["eyes.colour"], Is.EqualTo("blue"));
            _editor.Undo();
            Assert.That(_editor.Current["hair.style"], Is.EqualTo("long"), "A reset is undone as a whole");
            _editor.ResetAll();
            Assert.That(_editor.Current, Is.EqualTo(_schema.Default));
        }

        [Test]
        public void RandomizationOnlyPicksValidValuesAndRespectsLocks()
        {
            var random = new Random(4);
            var locked = new HashSet<AppearanceCategory> { AppearanceCategory.Hair };
            _editor.Set("hair.style", "curly");
            var seen = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                _editor.Randomize(random, locked);
                Assert.That(_editor.Current["hair.style"], Is.EqualTo("curly"));
                var replaced = new List<string>();
                Assert.That(_schema.Create(_editor.Current.Entries, replaced), Is.EqualTo(_editor.Current));
                Assert.That(replaced, Is.Empty);
                seen.Add(_editor.Current["eyes.colour"]);
            }
            Assert.That(seen.Count, Is.EqualTo(2));
        }

        [Test]
        public void RandomizationIsReproducibleWithTheSameSeed()
        {
            var other = new AppearanceEditor(_schema, _schema.Default);
            _editor.Randomize(new Random(12), null);
            other.Randomize(new Random(12), null);
            Assert.That(other.Current, Is.EqualTo(_editor.Current));
        }

        [Test]
        public void EntriesRebuildTheSameAppearance()
        {
            _editor.Set("body.height", "0.97");
            _editor.Set("hair.colour", "black");
            Appearance copy = _schema.Create(_editor.Current.Entries.ToDictionary(e => e.Key, e => e.Value));
            Assert.That(copy, Is.EqualTo(_editor.Current));
            Assert.That(copy.GetHashCode(), Is.EqualTo(_editor.Current.GetHashCode()));
        }
    }
}
