using System;
using System.Linq;
using Aetherforge.Domain.Game;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Clock, weather, places and map of the valley: rules without Unity.</summary>
    public sealed class WorldStateTests
    {
        // ------------------------------------------------------------ clock

        [Test]
        public void TheClockAdvancesAtItsRateAndRollsOverMidnight()
        {
            var clock = new WorldClock(minutesPerRealSecond: 1f) { Day = 1, MinuteOfDay = 23 * 60 + 58 };
            clock.Advance(3f);
            Assert.That(clock.Day, Is.EqualTo(2));
            Assert.That(clock.Hour, Is.EqualTo(0));
            Assert.That(clock.Minute, Is.EqualTo(1));
        }

        [Test]
        public void AClockOnRealTimeShowsTheLocalHourWhateverTheFrameTime()
        {
            var now = new DateTime(2026, 12, 15, 21, 37, 30);
            var clock = new WorldClock(1f) { MinuteOfDay = 8 * 60, RealTime = () => now };
            clock.Advance(0.016f);
            Assert.That(clock.Time, Is.EqualTo("21:37"));
            Assert.That(clock.Period, Is.EqualTo(DayPeriod.Night));
            now = now.AddMinutes(10);
            clock.Advance(500f);
            Assert.That(clock.Time, Is.EqualTo("21:47"), "Real time, not the accelerated rate");
        }

        [Test]
        public void AClockOnRealTimeCountsTheNewDayAtMidnightAndAnnouncesTheHour()
        {
            var now = new DateTime(2026, 12, 15, 23, 59, 50);
            var clock = new WorldClock(1f) { Day = 3, RealTime = () => now };
            clock.Advance(0.016f);
            int announced = -1;
            clock.HourChanged += h => announced = h;
            now = now.AddSeconds(20);
            clock.Advance(0.016f);
            Assert.That(clock.Day, Is.EqualTo(4));
            Assert.That(clock.Hour, Is.EqualTo(0));
            Assert.That(announced, Is.EqualTo(0));
        }

        [Test]
        public void AClockOnRealTimeIgnoresTheSavedHourAndStillKeepsTheDay()
        {
            var data = new SaveData();
            new WorldClock(1f) { Day = 6, MinuteOfDay = 300 }.WriteTo(data);
            var clock = new WorldClock(1f) { RealTime = () => new DateTime(2026, 12, 15, 14, 5, 0) };
            clock.ReadFrom(data);
            Assert.That(clock.Time, Is.EqualTo("14:05"));
            Assert.That(clock.Day, Is.EqualTo(6));
        }

        [Test]
        public void APausedClockDoesNotMove()
        {
            var clock = new WorldClock(1f) { MinuteOfDay = 600 };
            clock.Paused = true;
            clock.Advance(100f);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(600f));
        }

        [Test]
        public void TheClockGivesTheSunAndThePartOfTheDay()
        {
            var clock = new WorldClock(1f) { MinuteOfDay = 12 * 60 };
            Assert.That(clock.SunElevation, Is.GreaterThan(50f));
            Assert.That(clock.Period, Is.EqualTo(DayPeriod.Day));
            clock.MinuteOfDay = 0;
            Assert.That(clock.SunElevation, Is.LessThan(0f));
            Assert.That(clock.Period, Is.EqualTo(DayPeriod.Night));
            clock.MinuteOfDay = 6 * 60 + 30;
            Assert.That(clock.Period, Is.EqualTo(DayPeriod.Dawn));
            clock.MinuteOfDay = 19 * 60;
            Assert.That(clock.Period, Is.EqualTo(DayPeriod.Dusk));
        }

        [Test]
        public void TheClockFormatsTimeWithoutLanguage()
        {
            var clock = new WorldClock(1f) { Day = 3, MinuteOfDay = 8 * 60 + 42 };
            Assert.That(clock.Time, Is.EqualTo("08:42"));
        }

        [Test]
        public void TheClockIsSavedAndRestored()
        {
            var clock = new WorldClock(1f) { Day = 4, MinuteOfDay = 1234.5f };
            var data = new SaveData();
            clock.WriteTo(data);
            var later = new WorldClock(1f);
            later.ReadFrom(data);
            Assert.That(later.Day, Is.EqualTo(4));
            Assert.That(later.MinuteOfDay, Is.EqualTo(1234.5f));
        }

        [Test]
        public void ADamagedClockInASaveIsReplacedByMorning()
        {
            var later = new WorldClock(1f);
            later.ReadFrom(new SaveData { Day = 0, MinuteOfDay = float.NaN });
            Assert.That(later.Day, Is.EqualTo(1));
            Assert.That(later.Hour, Is.EqualTo(WorldClock.StartHour));
        }

        // ------------------------------------------------------------ weather

        [Test]
        public void WeatherChangesAtItsTimeAndBlendsSmoothly()
        {
            var weather = new WeatherState(new Random(5), minSpell: 60f, maxSpell: 60f);
            Assert.That(weather.Current, Is.EqualTo(Weather.Clear));
            weather.Advance(59f);
            Assert.That(weather.Next, Is.EqualTo(weather.Current), "No change before the end of the spell");
            weather.Advance(2f);
            Assert.That(weather.Blend, Is.InRange(0f, 1f));
            for (int i = 0; i < 100; i++) weather.Advance(1f);
            Assert.That(weather.Blend, Is.EqualTo(1f).Or.EqualTo(0f));
        }

        [Test]
        public void RainNeverFollowsClearSkyDirectly()
        {
            var weather = new WeatherState(new Random(1), 10f, 10f);
            Weather previous = weather.Current;
            for (int i = 0; i < 2000; i++)
            {
                weather.Advance(1f);
                if (weather.Next == Weather.LightRain) Assert.That(weather.Current, Is.Not.EqualTo(Weather.Clear));
                previous = weather.Current;
            }
        }

        [Test]
        public void WeatherIsSaved()
        {
            var weather = new WeatherState(new Random(1), 10f, 10f);
            weather.Set(Weather.LightFog);
            var data = new SaveData();
            weather.WriteTo(data);
            var later = new WeatherState(new Random(2), 10f, 10f);
            later.ReadFrom(data);
            Assert.That(later.Current, Is.EqualTo(Weather.LightFog));
        }

        // ------------------------------------------------------------ places and discovery

        private static PlaceRegistry Valley()
        {
            var places = new PlaceRegistry();
            places.Add(new PlaceDefinition("place.bethel", "region.promise", 0f, 0f, 30f, PlaceKind.Settlement));
            places.Add(new PlaceDefinition("place.guilgal", "region.promise", 6f, 46f, 8f, PlaceKind.Landmark));
            places.Add(new PlaceDefinition("place.jabbok.pool", "region.promise", -9f, 23f, 4f, PlaceKind.Fishing, hidden: true));
            return places;
        }

        [Test]
        public void EnteringAPlaceDiscoversItOnce()
        {
            PlaceRegistry places = Valley();
            Assert.That(places.Enter(1f, 1f), Is.EqualTo("place.bethel"));
            Assert.That(places.Enter(2f, 2f), Is.Null, "Already known");
            places.Enter(100f, 100f);
            Assert.That(places.Enter(1f, 1f), Is.Null, "Crossing the edge again announces nothing");
            Assert.That(places.IsDiscovered("place.bethel"));
            Assert.That(places.Current, Is.EqualTo("place.bethel"));
        }

        [Test]
        public void TheSmallestPlaceContainingThePlayerIsCurrent()
        {
            PlaceRegistry places = Valley();
            places.Enter(1f, 1f);
            Assert.That(places.Enter(6f, 45f), Is.EqualTo("place.guilgal"));
            Assert.That(places.Current, Is.EqualTo("place.guilgal"));
        }

        [Test]
        public void HiddenPlacesStayOffTheMapUntilFound()
        {
            PlaceRegistry places = Valley();
            Assert.That(places.Visible.Select(p => p.Id), Does.Not.Contain("place.jabbok.pool"));
            places.Enter(-9f, 23f);
            Assert.That(places.Visible.Select(p => p.Id), Does.Contain("place.jabbok.pool"));
        }

        [Test]
        public void DiscoveriesAndTheWaypointAreSaved()
        {
            PlaceRegistry places = Valley();
            places.Enter(1f, 1f);
            places.Waypoint = new MapPoint(12f, -5f);
            var data = new SaveData();
            places.WriteTo(data);
            PlaceRegistry later = Valley();
            later.ReadFrom(data);
            Assert.That(later.IsDiscovered("place.bethel"));
            Assert.That(later.Waypoint, Is.EqualTo(new MapPoint(12f, -5f)));
            Assert.That(later.Enter(1f, 1f), Is.Null, "A reloaded discovery is not announced again");
        }

        // ------------------------------------------------------------ map

        [Test]
        public void WorldAndMapCoordinatesConvertBothWays()
        {
            var map = new MapProjection(minX: -100f, minZ: -50f, size: 200f);
            MapPoint uv = map.ToMap(0f, 50f);
            Assert.That(uv.X, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(uv.Z, Is.EqualTo(0.5f).Within(1e-5f));
            MapPoint world = map.ToWorld(uv);
            Assert.That(world.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(world.Z, Is.EqualTo(50f).Within(1e-4f));
        }

        [Test]
        public void AMinimapMarkerIsRotatedWithTheViewAndClippedToTheRim()
        {
            var map = new MapProjection(-100f, -100f, 200f);
            // Facing east, a point 10 m east is straight up on a map that turns with the player.
            MapPoint ahead = map.Relative(0f, 0f, 10f, 0f, headingDegrees: 90f, rotate: true, radiusMetres: 40f, out bool clipped);
            Assert.That(ahead.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(ahead.Z, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(clipped, Is.False);
            MapPoint far = map.Relative(0f, 0f, 0f, 400f, 0f, false, 40f, out clipped);
            Assert.That(clipped);
            Assert.That(Math.Sqrt(far.X * far.X + far.Z * far.Z), Is.EqualTo(1f).Within(1e-4f), "Pinned to the rim");
        }

        [Test]
        public void SavingTheWorldKeepsEverythingTogether()
        {
            var state = new GameState(new Domain.Inventory.ItemCatalog(Array.Empty<Domain.Inventory.ItemDefinition>()), 4, Array.Empty<Domain.Quests.QuestDefinition>());
            state.Clock.MinuteOfDay = 900f;
            state.Weather.Set(Weather.Cloudy);
            var data = new SaveData();
            state.WriteTo(data);
            Assert.That(data.MinuteOfDay, Is.EqualTo(900f));
            Assert.That(data.Weather, Is.EqualTo((int)Weather.Cloudy));
        }

        [Test]
        public void APhase025SaveIsUpgradedWithMorningAndClearSky()
        {
            var data = new SaveData { Version = 2, Day = 0, MinuteOfDay = 0f, Discovered = null, Tutorials = null };
            Assert.That(SaveMigrator.Default.TryUpgrade(data));
            Assert.That(data.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(data.Day, Is.EqualTo(1));
            Assert.That(data.MinuteOfDay, Is.EqualTo(WorldClock.StartHour * 60f));
            Assert.That(data.Discovered, Is.Empty);
            Assert.That(data.Tutorials, Is.Empty);
        }
    }
}
