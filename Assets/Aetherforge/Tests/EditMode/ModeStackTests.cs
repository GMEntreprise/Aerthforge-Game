using Aetherforge.Domain.Flow;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class ModeStackTests
    {
        private ModeStack _modes;

        [SetUp]
        public void SetUp() => _modes = new ModeStack();

        [Test]
        public void NestedContextsRestoreInOrder()
        {
            Assert.That(_modes.Push(GameMode.Inventory));
            Assert.That(_modes.Push(GameMode.Settings));
            Assert.That(_modes.Push(GameMode.Rebinding));
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Rebinding));
            _modes.Pop();
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Settings));
            _modes.Pop();
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Inventory));
            _modes.Pop();
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Exploring));
            Assert.That(_modes.Pop(), Is.False, "Exploration is the bottom of the stack");
        }

        [Test]
        public void ContradictoryContextsAreRefused()
        {
            Assert.That(_modes.Push(GameMode.Rebinding), Is.False, "Only from the settings");
            Assert.That(_modes.Push(GameMode.Dialogue));
            Assert.That(_modes.Push(GameMode.Inventory), Is.False);
            Assert.That(_modes.Push(GameMode.Dialogue), Is.False);
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Dialogue));
        }

        [Test]
        public void PanelsReplaceEachOther()
        {
            _modes.Push(GameMode.Inventory);
            Assert.That(_modes.Push(GameMode.Journal));
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Journal));
            _modes.Pop();
            Assert.That(_modes.Current, Is.EqualTo(GameMode.Exploring));
        }

        [Test]
        public void EachTransitionIsAnnouncedOnce()
        {
            int count = 0;
            _modes.Changed += (_, _) => count++;
            _modes.Push(GameMode.Paused);
            _modes.Push(GameMode.Paused);
            _modes.Pop();
            Assert.That(count, Is.EqualTo(2));
        }
    
        [Test]
        public void TheMapIsAPanelLikeTheBook()
        {
            var modes = new ModeStack();
            Assert.That(modes.Push(GameMode.Inventory));
            Assert.That(modes.Push(GameMode.Map), "Switching from the inventory to the map");
            Assert.That(modes.Contains(GameMode.Inventory), Is.False, "The map replaces the inventory");
            Assert.That(modes.Push(GameMode.Settings), "Settings open from the map");
            modes.Pop();
            Assert.That(modes.Current, Is.EqualTo(GameMode.Map));
            modes.Pop();
            Assert.That(modes.Current, Is.EqualTo(GameMode.Exploring));
        }
    }
}
