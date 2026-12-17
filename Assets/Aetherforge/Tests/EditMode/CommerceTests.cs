using Aetherforge.Domain.Life;
using Aetherforge.Domain.Persistence;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    /// <summary>3.1F and test V03: shops with hours, one stock, a purse, and transactions that never duplicate anything.</summary>
    public sealed class CommerceTests
    {
        private static Market Town(out Shop baker, out Purse purse)
        {
            var market = new Market();
            baker = market.Open(new ShopConfig("shop.baker", "resident.mael", opensAt: 7 * 60, closesAt: 18 * 60, closedOn: -1));
            baker.Stock("bread", count: 2, price: 3);
            baker.Stock("pie", count: 1, price: 9);
            purse = new Purse(10);
            return market;
        }

        [Test]
        public void BuyingTakesTheCoinsOnceAndTheItemFromTheOneStock()
        {
            Market market = Town(out Shop baker, out Purse purse);
            Assert.That(baker.Begin("player", "bread", 1, purse, 8 * 60, out Sale sale), Is.EqualTo(SaleRefusal.None));
            Assert.That(baker.Available("bread"), Is.EqualTo(1), "Reserved while the player decides");
            int received = 0;
            Assert.That(baker.Confirm(sale, purse, (item, n) => { received += n; return true; }), Is.EqualTo(SaleRefusal.None));
            Assert.That(baker.Confirm(sale, purse, (item, n) => { received += n; return true; }), Is.EqualTo(SaleRefusal.Unknown), "Twice confirmed, once paid");
            Assert.That(purse.Coins, Is.EqualTo(7));
            Assert.That(received, Is.EqualTo(1));
            Assert.That(baker.Count("bread"), Is.EqualTo(1));
            Assert.That(baker.Till, Is.EqualTo(3));
        }

        [Test]
        public void OutOfStockAndNotEnoughMoneyAreRefusedWithoutAnyChange()
        {
            Market market = Town(out Shop baker, out Purse purse);
            Assert.That(baker.Begin("player", "bread", 3, purse, 8 * 60, out _), Is.EqualTo(SaleRefusal.OutOfStock));
            purse.Spend(5);
            Assert.That(baker.Begin("player", "pie", 1, purse, 8 * 60, out _), Is.EqualTo(SaleRefusal.NotEnoughMoney));
            Assert.That(baker.Available("pie"), Is.EqualTo(1));
            Assert.That(purse.Coins, Is.EqualTo(5));
        }

        [Test]
        public void LeavingDuringTheSaleGivesTheReservationBack()
        {
            Market market = Town(out Shop baker, out Purse purse);
            baker.Begin("player", "pie", 1, purse, 8 * 60, out Sale sale);
            Assert.That(baker.Begin("mira", "pie", 1, new Purse(20), 8 * 60, out _), Is.EqualTo(SaleRefusal.OutOfStock), "Reserved for the player");
            baker.Abandon(sale);
            Assert.That(baker.Available("pie"), Is.EqualTo(1));
            Assert.That(purse.Coins, Is.EqualTo(10));
            Assert.That(baker.Confirm(sale, purse, (i, n) => true), Is.EqualTo(SaleRefusal.Unknown), "An abandoned sale cannot be paid");
        }

        [Test]
        public void ABagThatRefusesTheItemCancelsThePayment()
        {
            Market market = Town(out Shop baker, out Purse purse);
            baker.Begin("player", "bread", 1, purse, 8 * 60, out Sale sale);
            Assert.That(baker.Confirm(sale, purse, (i, n) => false), Is.EqualTo(SaleRefusal.BagFull));
            Assert.That(purse.Coins, Is.EqualTo(10));
            Assert.That(baker.Count("bread"), Is.EqualTo(2));
        }

        [Test]
        public void AClosedShopSaysWhenItOpensNext()
        {
            Market market = Town(out Shop baker, out Purse purse);
            Assert.That(baker.IsOpen(day: 3, minute: 6 * 60), Is.False);
            Assert.That(baker.Begin("player", "bread", 1, purse, 6 * 60, out _), Is.EqualTo(SaleRefusal.Closed));
            Assert.That(baker.NextOpening(day: 3, minute: 6 * 60), Is.EqualTo((3, 7 * 60)));
            Assert.That(baker.NextOpening(day: 3, minute: 19 * 60), Is.EqualTo((4, 7 * 60)));
            Shop smith = market.Open(new ShopConfig("shop.smith", "resident.tobias", 8 * 60, 17 * 60, closedOn: 6));
            Assert.That(smith.IsOpen(day: 6, minute: 10 * 60), Is.False, "Day of rest");
            Assert.That(smith.NextOpening(day: 5, minute: 18 * 60), Is.EqualTo((7, 8 * 60)));
        }

        [Test]
        public void OpeningTwiceGivesTheSameShopAndTheStockSurvivesASave()
        {
            Market market = Town(out Shop baker, out Purse purse);
            Assert.That(market.Open(new ShopConfig("shop.baker", "resident.mael", 0, 0, -1)), Is.SameAs(baker), "No duplicate shop, no duplicate stock");
            baker.Begin("player", "bread", 1, purse, 8 * 60, out Sale sale);
            baker.Confirm(sale, purse, (i, n) => true);
            baker.Begin("player", "pie", 1, purse, 8 * 60, out Sale pending);
            var data = new SaveData();
            market.WriteTo(data);
            purse.WriteTo(data);

            var again = new Market();
            Shop loaded = again.Open(new ShopConfig("shop.baker", "resident.mael", 7 * 60, 18 * 60, -1));
            loaded.Stock("bread", 2, 3);
            loaded.Stock("pie", 1, 9);
            again.ReadFrom(data);
            var purseAgain = new Purse(10);
            purseAgain.ReadFrom(data);
            Assert.That(loaded.Count("bread"), Is.EqualTo(1));
            Assert.That(loaded.Available("pie"), Is.EqualTo(1), "A reservation is not saved");
            Assert.That(loaded.Till, Is.EqualTo(3));
            Assert.That(purseAgain.Coins, Is.EqualTo(7));
        }
    }
}
