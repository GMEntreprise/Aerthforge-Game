using Aetherforge.Settings;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.1G: the game no longer runs flat out on a 120 Hz Mac ("Game Using Significant Energy").</summary>
    public sealed class FramePacingTests
    {
        [Test]
        public void ANewPlayerIsCappedAt60ImagesPerSecond()
        {
            Assert.That(FramePacing.Limits[(int)SettingsCatalog.Of(SettingId.FrameLimit).Default], Is.EqualTo(60));
        }

        [Test]
        public void WithVSyncA120HzScreenShowsEveryOtherRefreshTo60()
        {
            Assert.That(FramePacing.Resolve(true, 60, 120.0), Is.EqualTo((2, -1)));
            Assert.That(FramePacing.Resolve(true, 30, 120.0), Is.EqualTo((4, -1)));
            Assert.That(FramePacing.Resolve(true, 60, 60.0), Is.EqualTo((1, -1)));
        }

        [Test]
        public void WithoutALimitVSyncFollowsTheScreen()
        {
            Assert.That(FramePacing.Resolve(true, -1, 120.0), Is.EqualTo((1, -1)));
            Assert.That(FramePacing.Resolve(false, -1, 120.0), Is.EqualTo((0, -1)));
        }

        [Test]
        public void WithoutVSyncTheLimitIsATargetFrameRate()
        {
            Assert.That(FramePacing.Resolve(false, 60, 120.0), Is.EqualTo((0, 60)));
        }

        [Test]
        public void AnOddScreenRateFallsBackToATargetRatherThanTooSlowAnInterval()
        {
            // 75 Hz cannot be divided into 60: keep VSync at every refresh and let the target cap the rest.
            Assert.That(FramePacing.Resolve(true, 60, 75.0), Is.EqualTo((1, 60)));
            Assert.That(FramePacing.Resolve(true, 60, 0.0), Is.EqualTo((1, 60)));
        }

        [Test]
        public void AnOldSavedUnlimitedMovesOnceTo60ThenAChoiceIsKept()
        {
            var store = new MemoryStore();
            string key = SettingsCatalog.Of(SettingId.FrameLimit).StoreKey;
            store.SetNumber(key, 0f);

            var first = new GameSettings(null, store);
            Assert.That(FramePacing.Limits[first.Index(SettingId.FrameLimit)], Is.EqualTo(60));

            store.SetNumber(key, 0f); // the player picks "unlimited" afterwards
            var second = new GameSettings(null, store);
            Assert.That(second.Index(SettingId.FrameLimit), Is.EqualTo(0), "a deliberate unlimited survives the next launch");
        }
    }
}
