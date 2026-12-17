using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.Life
{
    /// <summary>
    /// The player's coins (3.1F). The game had no money before Béthel's shops: this is the one purse, saved with the
    /// game; an economy added later should take its place rather than sit beside it.
    /// </summary>
    public sealed class Purse
    {
        public Purse(int coins) => Coins = Math.Max(0, coins);

        public int Coins { get; private set; }

        public bool CanPay(int amount) => amount >= 0 && Coins >= amount;

        public bool Spend(int amount)
        {
            if (!CanPay(amount)) return false;
            Coins -= amount;
            return true;
        }

        public void Earn(int amount) => Coins += Math.Max(0, amount);

        public void WriteTo(SaveData data) => data.Coins = Coins;

        /// <summary>A save written before the purse existed keeps the starting coins.</summary>
        public void ReadFrom(SaveData data)
        {
            if (data.Coins >= 0) Coins = data.Coins;
        }
    }

    public enum SaleRefusal { None, Unknown, Closed, OutOfStock, NotEnoughMoney, BagFull }

    public sealed class ShopConfig
    {
        /// <param name="closedOn">Day of the week (day % 7) the shop rests, or -1.</param>
        public ShopConfig(string id, string keeper, int opensAt, int closesAt, int closedOn)
        {
            Id = id;
            Keeper = keeper;
            OpensAt = opensAt;
            ClosesAt = closesAt;
            ClosedOn = closedOn;
        }

        public string Id { get; }
        public string Keeper { get; }
        public int OpensAt { get; }
        public int ClosesAt { get; }
        public int ClosedOn { get; }
    }

    public sealed class Sale
    {
        internal Sale(string id, string buyer, string item, int count, int price)
        {
            Id = id;
            Buyer = buyer;
            Item = item;
            Count = count;
            Price = price;
        }

        public string Id { get; }
        public string Buyer { get; }
        public string Item { get; }
        public int Count { get; }
        public int Price { get; }
    }

    /// <summary>
    /// One shop: its hours and its single stock. The stall, the counter and the trade screen are views of this stock,
    /// never copies. A sale reserves the goods while the buyer decides, and is paid once or abandoned.
    /// </summary>
    public sealed class Shop
    {
        private readonly Dictionary<string, (int count, int price)> _stock = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sale> _sales = new Dictionary<string, Sale>(StringComparer.Ordinal);
        private int _next = 1;

        internal Shop(ShopConfig config) => Config = config;

        public ShopConfig Config { get; }
        public string Id => Config.Id;
        public int Till { get; private set; }
        public IEnumerable<string> Items => _stock.Keys;

        /// <summary>Sets what the shop starts with; a loaded save then replaces the counts.</summary>
        public void Stock(string item, int count, int price) => _stock[item] = (Math.Max(0, count), Math.Max(0, price));

        public int Count(string item) => _stock.TryGetValue(item, out var s) ? s.count : 0;
        public int Price(string item) => _stock.TryGetValue(item, out var s) ? s.price : 0;
        public int Available(string item) => Count(item) - _sales.Values.Where(s => s.Item == item).Sum(s => s.Count);

        public bool IsOpen(int day, int minute) => !Rests(day) && minute >= Config.OpensAt && minute < Config.ClosesAt;

        private bool Rests(int day) => Config.ClosedOn >= 0 && ((day % 7) + 7) % 7 == Config.ClosedOn;

        /// <summary>The day and minute of the next opening from now (now itself if open).</summary>
        public (int day, int minute) NextOpening(int day, int minute)
        {
            if (IsOpen(day, minute)) return (day, minute);
            for (int d = day; d < day + 8; d++)
            {
                if (Rests(d)) continue;
                if (d > day || minute < Config.OpensAt) return (d, Config.OpensAt);
            }
            return (day + 1, Config.OpensAt);
        }

        public SaleRefusal Begin(string buyer, string item, int count, Purse purse, int minute, out Sale sale, int day = 1)
        {
            sale = null;
            if (!IsOpen(day, minute)) return SaleRefusal.Closed;
            if (count <= 0 || !_stock.ContainsKey(item) || Available(item) < count) return SaleRefusal.OutOfStock;
            int price = Price(item) * count;
            if (!purse.CanPay(price)) return SaleRefusal.NotEnoughMoney;
            sale = new Sale(Id + ".sale." + _next++, buyer, item, count, price);
            _sales[sale.Id] = sale;
            return SaleRefusal.None;
        }

        /// <summary>
        /// Pays and hands over the goods together. If the bag refuses them, nothing is paid and the goods stay.
        /// </summary>
        public SaleRefusal Confirm(Sale sale, Purse purse, Func<string, int, bool> receive)
        {
            if (sale == null || !_sales.ContainsKey(sale.Id)) return SaleRefusal.Unknown;
            if (!purse.CanPay(sale.Price))
            {
                _sales.Remove(sale.Id);
                return SaleRefusal.NotEnoughMoney;
            }
            if (!receive(sale.Item, sale.Count))
            {
                _sales.Remove(sale.Id);
                return SaleRefusal.BagFull;
            }
            _sales.Remove(sale.Id);
            purse.Spend(sale.Price);
            Till += sale.Price;
            (int count, int price) s = _stock[sale.Item];
            _stock[sale.Item] = (s.count - sale.Count, s.price);
            return SaleRefusal.None;
        }

        public void Abandon(Sale sale)
        {
            if (sale != null) _sales.Remove(sale.Id);
        }

        internal string Save() =>
            string.Join(";", _stock.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value.count.ToString(CultureInfo.InvariantCulture)))
            + "|" + Till.ToString(CultureInfo.InvariantCulture);

        internal void Load(string value)
        {
            _sales.Clear();
            string[] parts = value.Split('|');
            if (parts.Length != 2) return;
            foreach (string pair in parts[0].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = pair.Split('=');
                if (kv.Length == 2 && _stock.TryGetValue(kv[0], out var s) && int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                    _stock[kv[0]] = (Math.Max(0, n), s.price);
            }
            if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int till)) Till = Math.Max(0, till);
        }
    }

    /// <summary>Every shop of the world by stable id. Saved by id: a shop moved to another building keeps its stock.</summary>
    public sealed class Market
    {
        private readonly Dictionary<string, Shop> _shops = new Dictionary<string, Shop>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _pending = new Dictionary<string, string>(StringComparer.Ordinal);

        public IEnumerable<Shop> Shops => _shops.Values;
        public Shop this[string id] => _shops.TryGetValue(id, out Shop s) ? s : null;

        public Shop Open(ShopConfig config)
        {
            if (_shops.TryGetValue(config.Id, out Shop existing)) return existing;
            var shop = new Shop(config);
            _shops[config.Id] = shop;
            return shop;
        }

        /// <summary>Applies a saved state to a shop whose stock is now declared (shops are declared, then read).</summary>
        public void Settle(string id)
        {
            if (_pending.TryGetValue(id, out string saved) && _shops.TryGetValue(id, out Shop shop))
            {
                _pending.Remove(id);
                shop.Load(saved);
            }
        }

        public void WriteTo(SaveData data) =>
            data.Shops = _shops.Values.Select(s => new SavedEntry { Key = s.Id, Value = s.Save() })
                .Concat(_pending.Select(p => new SavedEntry { Key = p.Key, Value = p.Value }))
                .OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _pending.Clear();
            foreach (SavedEntry entry in data.Shops ?? Array.Empty<SavedEntry>())
            {
                if (string.IsNullOrWhiteSpace(entry?.Key) || entry.Value == null) continue;
                if (_shops.TryGetValue(entry.Key, out Shop shop)) shop.Load(entry.Value);
                else _pending[entry.Key] = entry.Value;
            }
        }
    }
}
