using Aetherforge.Domain.Interaction;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.1: one press of E is enough, even when the action is not ready on that very frame.</summary>
    public sealed class PressBufferTests
    {
        [Test]
        public void APressRefusedOnItsFrameIsUsedWhenTheActionBecomesPossible()
        {
            var buffer = new PressBuffer();
            int uses = 0;
            bool ready = false;
            buffer.Press(10f);
            Assert.That(buffer.TryUse(10f, () => ready && ++uses > 0), Is.False);
            ready = true;
            Assert.That(buffer.TryUse(10.1f, () => ready && ++uses > 0), Is.True);
            Assert.That(uses, Is.EqualTo(1));
        }

        [Test]
        public void OnePressNeverActsTwice()
        {
            var buffer = new PressBuffer();
            int uses = 0;
            buffer.Press(0f);
            for (float t = 0f; t < 0.3f; t += 0.016f) buffer.TryUse(t, () => ++uses > 0);
            Assert.That(uses, Is.EqualTo(1));
        }

        [Test]
        public void AnOldPressExpiresInsteadOfFiringLater()
        {
            var buffer = new PressBuffer();
            int uses = 0;
            buffer.Press(0f);
            Assert.That(buffer.TryUse(PressBuffer.Window + 0.05f, () => ++uses > 0), Is.False);
            Assert.That(uses, Is.Zero);
        }
    }
}
