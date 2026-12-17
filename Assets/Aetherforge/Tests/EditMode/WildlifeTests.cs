using System.Linq;
using Aetherforge.Domain.Creatures;
using Aetherforge.Domain.Movement;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.2 §9 and tests T15/T16: one reusable wild-animal logic, profiles per species, flight that is possible.</summary>
    public sealed class WildlifeTests
    {
        private static WildBrain Deer() => new WildBrain(SpeciesBook.Get("deer"), seed: 3);
        private static WildBrain Frog() => new WildBrain(SpeciesBook.Get("frog"), seed: 3);

        /// <summary>Steps the brain for the given time at 30 frames a second with one stimulus.</summary>
        private static WildMood Run(WildBrain brain, float seconds, Stimulus s)
        {
            for (float t = 0f; t < seconds; t += 1f / 30f) brain.Tick(1f / 30f, s);
            return brain.Mood;
        }

        [Test]
        public void EveryPlannedSpeciesHasAProfileWithSaneThresholds()
        {
            string[] planned = { "dog", "cat", "hen", "horse", "donkey", "sheep", "rabbit", "deer", "fox", "boar", "frog", "trout", "pigeon" };
            foreach (string id in planned)
            {
                SpeciesProfile p = SpeciesBook.Get(id);
                Assert.That(p, Is.Not.Null, id);
                Assert.That(p.AlertOn, Is.GreaterThan(p.AlertOff), id + ": alert starts above where it ends");
                Assert.That(p.SafeDistance, Is.GreaterThan(0f).And.LessThan(p.SightRange), id);
                Assert.That(p.FleeSpeed, Is.GreaterThanOrEqualTo(p.WalkSpeed), id);
            }
            Assert.That(SpeciesBook.All.Select(p => p.Id), Is.Unique);
        }

        [Test]
        public void ASprintAlertsADeerFartherThanACrouchedApproach()
        {
            float sprint = FirstAlertDistance(Noise.Sprint), crouch = FirstAlertDistance(Noise.Crouch);
            Assert.That(sprint, Is.GreaterThan(crouch + 5f), $"sprint {sprint} m, crouch {crouch} m");
        }

        private static float FirstAlertDistance(float noise)
        {
            WildBrain deer = Deer();
            for (float d = 60f; d > 0f; d -= 0.5f)
            {
                // Approach at about 1.5 m/s: 0.33 s per half metre.
                for (int i = 0; i < 10; i++) deer.Tick(1f / 30f, new Stimulus(d, visible: true, noise));
                if (deer.Mood >= WildMood.Alert) return d;
            }
            return 0f;
        }

        [Test]
        public void NoiseAloneAlertsButAHiddenSilentWalkerDoesNot()
        {
            Assert.That(Run(Deer(), 3f, new Stimulus(12f, visible: false, Noise.Sprint)), Is.GreaterThanOrEqualTo(WildMood.Alert), "Heard behind the trees");
            Assert.That(Run(Deer(), 3f, new Stimulus(12f, visible: false, Noise.Crouch)), Is.LessThan(WildMood.Alert), "Unseen and quiet");
        }

        [Test]
        public void TheReactionTakesItsDelayAndTheAlertEndsLowerThanItStarts()
        {
            WildBrain deer = Deer();
            var near = new Stimulus(14f, true, Noise.Walk);
            deer.Tick(0.05f, near);
            Assert.That(deer.Mood, Is.LessThan(WildMood.Alert), "Not on the very first frame");
            Run(deer, 1.5f, near);
            Assert.That(deer.Mood, Is.EqualTo(WildMood.Alert));
            // Just below the start threshold: still alert (hysteresis).
            float between = 60f;
            while (WildBrain.Threat(deer.Profile, new Stimulus(between, true, Noise.Walk)) <= (deer.Profile.AlertOn + deer.Profile.AlertOff) / 2f) between -= 0.25f;
            Assert.That(WildBrain.Threat(deer.Profile, new Stimulus(between, true, Noise.Walk)), Is.LessThan(deer.Profile.AlertOn));
            Assert.That(Run(deer, 3f, new Stimulus(between, true, Noise.Walk)), Is.EqualTo(WildMood.Alert));
            Assert.That(Run(deer, 12f, new Stimulus(80f, false, 0f)), Is.LessThanOrEqualTo(WildMood.Calming).And.Not.EqualTo(WildMood.Flee));
            Assert.That(Run(deer, 30f, new Stimulus(80f, false, 0f)), Is.EqualTo(WildMood.Rest).Or.EqualTo(WildMood.Feed).Or.EqualTo(WildMood.Wander));
        }

        [Test]
        public void TooCloseMeansFlightAndTheFrogFleesSoonerThanItFeels()
        {
            Assert.That(Run(Deer(), 2f, new Stimulus(5f, true, Noise.Walk)), Is.EqualTo(WildMood.Flee));
            Assert.That(Run(Frog(), 1f, new Stimulus(1.2f, true, Noise.Walk)), Is.EqualTo(WildMood.Flee));
            Assert.That(Run(Frog(), 3f, new Stimulus(9f, true, Noise.Walk)), Is.LessThan(WildMood.Flee), "A frog ignores a walker far off");
        }

        [Test]
        public void FlightGoesAwayFromTheThreatAndAroundAWall()
        {
            var me = new PlanarVector(0f, 0f);
            var threat = new PlanarVector(0f, -5f);
            PlanarVector? free = FleeRoute.Choose(me, threat, 6f, (a, b) => true);
            Assert.That(free.HasValue);
            Assert.That(free.Value.Z, Is.GreaterThan(5f), "Straight away from the threat");

            // A wall north of the animal (z > 1): it takes a side, never through the wall.
            PlanarVector? side = FleeRoute.Choose(me, threat, 6f, (a, b) => b.Z <= 1f);
            Assert.That(side.HasValue, "A lateral way out");
            Assert.That(side.Value.Z, Is.LessThanOrEqualTo(1f));
            Assert.That(Distance(side.Value, threat), Is.GreaterThan(Distance(me, threat)), "Still farther from the threat");
        }

        [Test]
        public void CornedBetweenABankAndAWallTheAnimalWaitsInsteadOfPassingThroughEither()
        {
            // T16: wall to the north, river to the east and west, the player south. Only towards the player is free.
            var me = new PlanarVector(0f, 0f);
            var threat = new PlanarVector(0f, -3f);
            PlanarVector? way = FleeRoute.Choose(me, threat, 6f, (a, b) => b.Z < a.Z - 0.5f && System.Math.Abs(b.X) < 0.5f);
            Assert.That(way.HasValue, Is.False, "No exit that increases the distance: hold still");
        }

        [Test]
        public void SpawnsKeepToTheirHabitatTheCapAndOutOfSight()
        {
            var population = new WildPopulation(seed: 5);
            population.Zone(new WildZone("meadow.east", Habitat.Meadow, new PlanarVector(100f, 0f), radius: 40f, cap: 3), "rabbit", "deer");
            // Standing south of the meadow and looking at its middle: half of it is in view.
            var camera = new Viewer(new PlanarVector(100f, -100f), new PlanarVector(0f, 1f), fieldOfViewDegrees: 30f, sight: 300f);
            int spawned = 0;
            for (int i = 0; i < 50; i++)
                if (population.TrySpawn("meadow.east", camera, p => true, out WildSpawn spawn))
                {
                    spawned++;
                    Assert.That(camera.Sees(spawn.Position), Is.False, "Never in front of the player");
                    Assert.That(Distance(spawn.Position, new PlanarVector(100f, 0f)), Is.LessThanOrEqualTo(40f));
                }
            Assert.That(spawned, Is.EqualTo(3), "Up to the habitat's cap, no more");
            Assert.That(population.TrySpawn("meadow.east", camera, p => false, out _), Is.False, "No spawn on an invalid spot (wall, roof)");
        }

        [Test]
        public void NearAnimalsAreDetailedFarOnesSimplified()
        {
            Assert.That(WildPopulation.DetailAt(10f), Is.EqualTo(WildDetail.Full));
            Assert.That(WildPopulation.DetailAt(70f), Is.EqualTo(WildDetail.Simple));
            Assert.That(WildPopulation.DetailAt(400f), Is.EqualTo(WildDetail.Dormant));
        }

        [Test]
        public void ATameAnimalKeepsItsIdentityTrustAndPlaceAcrossASave()
        {
            var population = new WildPopulation(seed: 1);
            WildAnimal hen = population.Adopt("hen.bethel.1", "hen", new PlanarVector(3f, 4f));
            hen.Trust = 0.7f;
            var data = new SaveData();
            population.WriteTo(data);
            var again = new WildPopulation(seed: 9);
            again.ReadFrom(data);
            WildAnimal back = again.Adopt("hen.bethel.1", "hen", new PlanarVector(0f, 0f));
            Assert.That(back.Trust, Is.EqualTo(0.7f).Within(1e-3f));
            Assert.That(back.Position.X, Is.EqualTo(3f).Within(1e-3f));
            Assert.That(again.Tame.Count(), Is.EqualTo(1));
        }

        private static float Distance(PlanarVector a, PlanarVector b) => (a - b).Magnitude;
    }
}
