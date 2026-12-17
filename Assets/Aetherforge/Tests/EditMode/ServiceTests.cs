using System.Linq;
using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4D / 1.7F: one order logic for the inn and for a market stall.</summary>
    public sealed class ServiceTests
    {
        private static readonly Dish Stew = new Dish("dish.stew", 6, ("veg", 2), ("meat", 1));
        private static readonly Dish Bread = new Dish("dish.bread", 2, ("flour", 1));
        private static readonly Dish Fish = new Dish("dish.fish", 5, ("fish", 1));

        private Reservations _places;
        private Pantry _pantry;
        private Venue _inn;

        [SetUp]
        public void Prepare()
        {
            _places = new Reservations();
            _pantry = new Pantry();
            _pantry.Add("veg", 4);
            _pantry.Add("meat", 2);
            _pantry.Add("flour", 3);
            _inn = new Venue(VenueConfig.Inn("inn"), _places, _pantry, new[] { Stew, Bread, Fish });
        }

        private string Order(string client, string seat, Dish dish)
        {
            Assert.That(_inn.Sit(client, seat), Is.True);
            OrderResult result = _inn.Order(client, dish.Id);
            Assert.That(result.Accepted, result.Refusal);
            return result.OrderId;
        }

        [Test]
        public void AnOrderGoesThroughEveryStepAndIsPaidOnce()
        {
            string id = Order("traveller", "seat.inn.t1.a", Stew);
            Assert.That(_pantry.Available("veg"), Is.EqualTo(2), "Ingredients reserved at acceptance");
            Assert.That(_pantry.Stock("veg"), Is.EqualTo(4), "…but not yet used");
            Assert.That(_inn.StartCooking("cook", id), Is.True);
            Assert.That(_inn.FinishCooking("cook", id), Is.True);
            Assert.That(_pantry.Stock("veg"), Is.EqualTo(2), "Used once, at the preparation");
            Assert.That(_inn.FinishCooking("cook", id), Is.False, "Never cooked twice");
            Assert.That(_inn[id].Stage, Is.EqualTo(OrderStage.Ready));
            Assert.That(_inn.Claim("serving", id), Is.True);
            Assert.That(_inn.Serve("serving", id, "seat.inn.t1.b"), Is.False, "Only at the client's own place");
            Assert.That(_inn.Serve("serving", id, "seat.inn.t1.a"), Is.True);
            _inn.Eaten(id);
            Assert.That(_inn.Pay(id), Is.EqualTo(6));
            Assert.That(_inn.Pay(id), Is.Zero, "Billed once");
            Assert.That(_inn.Till, Is.EqualTo(6));
            Assert.That(_inn.Clear("serving", id), Is.True);
            Assert.That(_inn.Clean("serving", "seat.inn.t1.a"), Is.True);
            Assert.That(_places.IsFree("seat.inn.t1.a"), "The place is free again");
            Assert.That(_inn[id].Stage, Is.EqualTo(OrderStage.Closed));
        }

        [Test]
        public void TwoClientsAtOneTableOrderDifferentDishes()
        {
            string a = Order("elian", "seat.inn.t1.a", Stew);
            string b = Order("neria", "seat.inn.t1.b", Bread);
            Assert.That(_inn[a].Dish, Is.EqualTo("dish.stew"));
            Assert.That(_inn[b].Dish, Is.EqualTo("dish.bread"));
            Assert.That(_inn[a].Seat, Is.Not.EqualTo(_inn[b].Seat));
        }

        [Test]
        public void TwoWaitersClaimOneDishAndOnlyOneCarriesIt()
        {
            string id = Order("elian", "seat.inn.t1.a", Bread);
            _inn.StartCooking("cook", id);
            _inn.FinishCooking("cook", id);
            Assert.That(_inn.Claim("serving", id), Is.True);
            Assert.That(_inn.Claim("player", id), Is.False);
            Assert.That(_inn.Serve("player", id, "seat.inn.t1.a"), Is.False, "Not theirs to serve");
            Assert.That(_inn[id].Carrier, Is.EqualTo("serving"));
        }

        [Test]
        public void AWaiterCarriesNoMoreThanTheTrayHolds()
        {
            string[] ids = { Order("a", "s1", Bread), Order("b", "s2", Bread), Order("c", "s3", Bread) };
            foreach (string id in ids)
            {
                _inn.StartCooking("cook", id);
                _inn.FinishCooking("cook", id);
            }
            Assert.That(_inn.Claim("serving", ids[0]), Is.True);
            Assert.That(_inn.Claim("serving", ids[1]), Is.True);
            Assert.That(_inn.Claim("serving", ids[2]), Is.False, "Tray full: " + VenueConfig.Inn("inn").TrayCapacity);
        }

        [Test]
        public void MissingIngredientsProposeAnotherDish()
        {
            _pantry.Take("meat", 2);
            Assert.That(_inn.Sit("elian", "s1"), Is.True);
            OrderResult refused = _inn.Order("elian", Stew.Id);
            Assert.That(refused.Accepted, Is.False);
            Assert.That(refused.Refusal, Is.EqualTo("service.out_of_stock"));
            Assert.That(refused.Alternative, Is.EqualTo("dish.bread"), "Something that can still be made");
        }

        [Test]
        public void AClientWhoLeavesBeforeTheDishLeavesATraceableDishAndNoBill()
        {
            string id = Order("elian", "s1", Stew);
            _inn.StartCooking("cook", id);
            _inn.FinishCooking("cook", id);
            _inn.Leave("elian");
            Assert.That(_inn[id].Stage, Is.EqualTo(OrderStage.Abandoned));
            Assert.That(_inn.Pay(id), Is.Zero);
            Assert.That(_pantry.Stock("veg"), Is.EqualTo(2), "A cancelled dish does not give its ingredients back");
            Assert.That(_places.IsFree("s1"));
            Assert.That(_inn.Clear("serving", id), Is.True, "The abandoned plate is still cleared");
        }

        [Test]
        public void CleaningAfterAnAbandonedDishNeverRemovesTheNextClient()
        {
            string id = Order("elian", "s1", Bread);
            _inn.StartCooking("cook", id);
            _inn.Leave("elian");
            Assert.That(_inn.Sit("neria", "s1"), Is.True, "The place was freed when the client left");
            _inn.Clear("serving", id);
            _inn.Clean("serving", "s1");
            Assert.That(_places.OwnerOf("s1"), Is.EqualTo("neria"));
            Assert.That(_inn.SeatOf("neria"), Is.EqualTo("s1"));
        }

        [Test]
        public void CancellingBeforeCookingReturnsTheReservedIngredients()
        {
            string id = Order("elian", "s1", Stew);
            _inn.Leave("elian");
            Assert.That(_pantry.Available("veg"), Is.EqualTo(4));
            Assert.That(_inn[id].Stage, Is.EqualTo(OrderStage.Cancelled));
        }

        [Test]
        public void AFreedTaskIsTakenOverByAColleague()
        {
            string id = Order("elian", "s1", Bread);
            _inn.StartCooking("cook", id);
            _inn.FinishCooking("cook", id);
            _inn.Claim("serving", id);
            _inn.Drop("serving", id);
            Assert.That(_inn[id].Stage, Is.EqualTo(OrderStage.Ready));
            Assert.That(_inn.Claim("player", id), Is.True);
            Assert.That(_inn.Serve("player", id, "s1"), Is.True);
            Assert.That(_inn.WagesOf("player"), Is.EqualTo(VenueConfig.Inn("inn").WagePerTask));
            Assert.That(_inn.Serve("player", id, "s1"), Is.False);
            Assert.That(_inn.WagesOf("player"), Is.EqualTo(VenueConfig.Inn("inn").WagePerTask), "Paid once for the task");
        }

        [Test]
        public void ReloadingMidServiceKeepsOneOrderOneStockAndOnePayment()
        {
            string id = Order("elian", "s1", Stew);
            _inn.StartCooking("cook", id);
            _inn.FinishCooking("cook", id);
            var data = new SaveData();
            _inn.WriteTo(data);
            _pantry.WriteTo(data);

            var places = new Reservations();
            var pantry = new Pantry();
            pantry.ReadFrom(data);
            var loaded = new Venue(VenueConfig.Inn("inn"), places, pantry, new[] { Stew, Bread, Fish });
            loaded.ReadFrom(data);
            Assert.That(loaded.Orders.Count(), Is.EqualTo(1));
            Assert.That(loaded[id].Stage, Is.EqualTo(OrderStage.Ready));
            Assert.That(places.OwnerOf("s1"), Is.EqualTo("elian"), "The client keeps the place");
            Assert.That(pantry.Stock("veg"), Is.EqualTo(2));
            Assert.That(loaded.Claim("serving", id), Is.True);
            loaded.Serve("serving", id, "s1");
            loaded.Eaten(id);
            Assert.That(loaded.Pay(id), Is.EqualTo(6));
            var again = new SaveData();
            loaded.WriteTo(again);
            var twice = new Venue(VenueConfig.Inn("inn"), new Reservations(), pantry, new[] { Stew, Bread, Fish });
            twice.ReadFrom(again);
            Assert.That(twice.Pay(id), Is.Zero, "A reloaded paid order is not paid again");
            Assert.That(twice.Till, Is.EqualTo(6));
        }

        [Test]
        public void AStallUsesTheSameLogicWithoutKitchenOrTable()
        {
            var stall = new Venue(VenueConfig.Stall("market.orin"), _places, _pantry, new[] { Bread });
            Assert.That(stall.Sit("player", "stand.market.orin"), Is.True, "The place in front of the stall");
            OrderResult order = stall.Order("player", Bread.Id);
            Assert.That(order.Accepted);
            Assert.That(stall[order.OrderId].Stage, Is.EqualTo(OrderStage.Ready), "Nothing to cook: handed over directly");
            Assert.That(_pantry.Stock("flour"), Is.EqualTo(2), "Taken from the stock at once");
            Assert.That(stall.Claim("orin", order.OrderId), Is.True);
            Assert.That(stall.Serve("orin", order.OrderId, "stand.market.orin"), Is.True);
            Assert.That(stall.Pay(order.OrderId), Is.EqualTo(2));
            Assert.That(stall[order.OrderId].Stage, Is.EqualTo(OrderStage.Closed), "No table to clear");
            Assert.That(_places.IsFree("stand.market.orin"));
        }

        [Test]
        public void TwoClientsWantingOneChairGetOneAndTheOtherWaitsOrChoosesAnother()
        {
            Assert.That(_inn.Sit("elian", "s1"), Is.True);
            Assert.That(_inn.Sit("neria", "s1"), Is.False);
            Assert.That(_inn.Sit("neria", "s2"), Is.True);
        }

        [Test]
        public void ClosingTimeCancelsWhatIsNotCookedAndLetsTheRestBeServed()
        {
            string waiting = Order("a", "s1", Stew);
            string ready = Order("b", "s2", Bread);
            _inn.StartCooking("cook", ready);
            _inn.FinishCooking("cook", ready);
            _inn.Close();
            Assert.That(_inn[waiting].Stage, Is.EqualTo(OrderStage.Cancelled));
            Assert.That(_inn[ready].Stage, Is.EqualTo(OrderStage.Ready), "Already made: still served");
            Assert.That(_inn.Sit("c", "s3"), Is.False, "No new clients once closed");
        }
    }
}
