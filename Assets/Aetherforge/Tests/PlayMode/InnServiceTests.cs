using System.Collections;
using System.Linq;
using Aetherforge.Domain.Life;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Phase 1.4D on the real scene: the inn serves its clients with nobody's help. The run is accelerated with
    /// Unity's time scale only (the Mac's clock is never touched); the world clock is held at noon.
    /// </summary>
    public sealed class InnServiceTests : BrumevalSession
    {
        private InnService Inn => Object.FindAnyObjectByType<InnService>();

        private IEnumerator Noon()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            // The player waits on the square, out of everyone's way.
            yield return StandAt(4f, -6f, 0f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AClientIsServedPaysAndLeavesWithoutThePlayer()
        {
            yield return Noon();
            Venue venue = Inn.Venue;
            Time.timeScale = 4f;
            try
            {
                float limit = Time.realtimeSinceStartup + 240f;
                while (!venue.Orders.Any(o => o.Stage >= OrderStage.Cleared && o.Stage != OrderStage.Abandoned && o.Stage != OrderStage.Cancelled) && Time.realtimeSinceStartup < limit)
                    yield return null;
            }
            finally
            {
                Time.timeScale = 1f;
            }
            Order[] orders = venue.Orders.ToArray();
            Assert.That(orders, Is.Not.Empty, "Somebody ordered");
            Order done = orders.FirstOrDefault(o => o.Stage == OrderStage.Cleared || o.Stage == OrderStage.Closed);
            Assert.That(done, Is.Not.Null, "A whole service, from the order to the cleared table: " + string.Join(", ", orders.Select(o => o.Id + " " + o.Stage)));
            Assert.That(done.ServedBy, Is.EqualTo("inn.waitress"), "Served by the waitress");
            Assert.That(done.Cook, Is.EqualTo("inn.cook"), "Cooked by the cook");
            int billed = orders.Where(o => o.Stage >= OrderStage.Paid && o.Stage <= OrderStage.Closed).Sum(o => o.Price);
            Assert.That(venue.Till, Is.EqualTo(billed), "Each order paid once");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheDishIsSetDownInFrontOfItsOwnClient()
        {
            yield return Noon();
            Venue venue = Inn.Venue;
            Time.timeScale = 4f;
            Order served = null;
            try
            {
                float limit = Time.realtimeSinceStartup + 200f;
                while (served == null && Time.realtimeSinceStartup < limit)
                {
                    served = venue.Orders.FirstOrDefault(o => o.Stage == OrderStage.Served);
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }
            Assert.That(served, Is.Not.Null, "A dish was served");
            Transform dish = GameObject.Find("Dish " + served.Id)?.transform;
            Assert.That(dish, Is.Not.Null, "The dish is in the world");
            Interaction.Seat seat = Object.FindObjectsByType<Interaction.Seat>(FindObjectsInactive.Exclude).Single(s => s.Id == served.Seat);
            Vector3 offset = dish.position - seat.Surface;
            offset.y = 0f;
            Assert.That(offset.magnitude, Is.LessThan(0.75f), "On the table in front of the client's own stool");
            Assert.That(dish.position.y - seat.Surface.y, Is.InRange(0.15f, 0.45f), "On the table top, not on the floor or in the air");
            LifeActor client = Object.FindObjectsByType<LifeActor>(FindObjectsInactive.Exclude).Single(a => a.Id == served.Client);
            Assert.That(client.IsSeated, "The client is seated at the table");
        }
    }
}
