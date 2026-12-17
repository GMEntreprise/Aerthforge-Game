using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Life
{
    /// <summary>A dish of a menu: its price and what it takes from the pantry.</summary>
    public sealed class Dish
    {
        public Dish(string id, int price, params (string item, int quantity)[] ingredients)
        {
            Id = id;
            Price = price;
            Ingredients = ingredients;
        }

        public string Id { get; }
        public int Price { get; }
        public (string item, int quantity)[] Ingredients { get; }
    }

    /// <summary>Ingredients of a place: what is in stock and what is already promised to accepted orders.</summary>
    public sealed class Pantry
    {
        private readonly Dictionary<string, int> _stock = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _reserved = new Dictionary<string, int>(StringComparer.Ordinal);

        public int Stock(string item) => _stock.TryGetValue(item, out int n) ? n : 0;
        public int Reserved(string item) => _reserved.TryGetValue(item, out int n) ? n : 0;
        public int Available(string item) => Stock(item) - Reserved(item);

        public void Add(string item, int quantity) => _stock[item] = Stock(item) + quantity;

        public bool Take(string item, int quantity)
        {
            if (Available(item) < quantity) return false;
            _stock[item] = Stock(item) - quantity;
            return true;
        }

        internal bool CanReserve((string item, int quantity)[] need) => need.All(n => Available(n.item) >= n.quantity);

        internal bool Reserve((string item, int quantity)[] need)
        {
            if (!CanReserve(need)) return false;
            foreach ((string item, int q) in need) _reserved[item] = Reserved(item) + q;
            return true;
        }

        internal void Release((string item, int quantity)[] need)
        {
            foreach ((string item, int q) in need) _reserved[item] = Math.Max(0, Reserved(item) - q);
        }

        /// <summary>Uses reserved ingredients: they leave the stock and the promise at once.</summary>
        internal void Consume((string item, int quantity)[] need)
        {
            foreach ((string item, int q) in need)
            {
                _stock[item] = Math.Max(0, Stock(item) - q);
                _reserved[item] = Math.Max(0, Reserved(item) - q);
            }
        }

        public void WriteTo(SaveData data) =>
            data.Pantry = _stock.Keys.Union(_reserved.Keys).OrderBy(k => k, StringComparer.Ordinal)
                .Select(k => new SavedEntry { Key = k, Value = Stock(k) + "|" + Reserved(k) }).ToArray();

        public void ReadFrom(SaveData data)
        {
            _stock.Clear();
            _reserved.Clear();
            foreach (SavedEntry e in data.Pantry ?? Array.Empty<SavedEntry>())
            {
                string[] p = e?.Value?.Split('|');
                if (p == null || p.Length != 2 || !int.TryParse(p[0], out int s) || !int.TryParse(p[1], out int r)) continue;
                _stock[e.Key] = Math.Max(0, s);
                _reserved[e.Key] = Math.Max(0, Math.Min(s, r));
            }
        }
    }

    /// <summary>What distinguishes one venue from another; the logic is the same for all (an inn, a market stall).</summary>
    public sealed class VenueConfig
    {
        public string Id;
        /// <summary>Dishes are cooked: ingredients are reserved at the order and used at the preparation.</summary>
        public bool HasKitchen;
        /// <summary>Clients sit at tables that are cleared and cleaned after them.</summary>
        public bool HasTables;
        public int TrayCapacity = 2;
        /// <summary>Paid to someone who takes a temporary task (the player), once per validated task.</summary>
        public int WagePerTask = 1;

        public static VenueConfig Inn(string id) => new VenueConfig { Id = id, HasKitchen = true, HasTables = true };
        public static VenueConfig Stall(string id) => new VenueConfig { Id = id, HasKitchen = false, HasTables = false, TrayCapacity = 4 };
    }

    public enum OrderStage { Ordered, Cooking, Ready, Carried, Served, Eaten, Paid, Cleared, Closed, Abandoned, Cancelled }

    public sealed class Order
    {
        public string Id, Client, Seat, Dish, Cook, Carrier, ServedBy;
        public int Price;
        public OrderStage Stage;
        public bool IsOpen => Stage != OrderStage.Closed && Stage != OrderStage.Cancelled;
    }

    public readonly struct OrderResult
    {
        public OrderResult(string orderId, string refusal, string alternative)
        {
            OrderId = orderId;
            Refusal = refusal;
            Alternative = alternative;
        }

        public string OrderId { get; }
        public bool Accepted => OrderId != null;
        public string Refusal { get; }
        public string Alternative { get; }
    }

    /// <summary>
    /// The service of a place (phases 1.4D and 1.7F): welcome, seat, order, reserve ingredients, cook, ready, carry,
    /// serve at the right place, eat, pay, clear, clean, free the place. The same actions for staff, clients and the
    /// player. Each step happens once: one carrier per dish, one bill, one wage per task; saved and reloaded as is.
    /// </summary>
    public sealed class Venue
    {
        private readonly VenueConfig _config;
        private readonly Reservations _places;
        private readonly Pantry _pantry;
        private readonly Dictionary<string, Dish> _menu;
        private readonly Dictionary<string, Order> _orders = new Dictionary<string, Order>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _seated = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _wages = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _next = 1;

        public Venue(VenueConfig config, Reservations places, Pantry pantry, IEnumerable<Dish> menu)
        {
            _config = config;
            _places = places;
            _pantry = pantry;
            _menu = menu.ToDictionary(d => d.Id, StringComparer.Ordinal);
        }

        public event Action<Order> Changed;

        public string Id => _config.Id;
        public VenueConfig Config => _config;
        public bool IsClosed { get; private set; }
        public int Till { get; private set; }
        public Order this[string id] => _orders[id];
        public IEnumerable<Order> Orders => _orders.Values;
        public IEnumerable<Dish> Menu => _menu.Values;
        public int WagesOf(string actor) => _wages.TryGetValue(actor, out int w) ? w : 0;
        public string SeatOf(string client) => _seated.TryGetValue(client, out string seat) ? seat : null;

        /// <summary>The first order waiting for a given step, for whoever looks for work.</summary>
        public Order Next(OrderStage stage) => _orders.Values.Where(o => o.Stage == stage).OrderBy(o => Number(o.Id)).FirstOrDefault();

        public void Open() => IsClosed = false;

        public bool Sit(string client, string seat)
        {
            if (IsClosed || _seated.ContainsKey(client) || !_places.TryReserve(seat, client)) return false;
            _seated[client] = seat;
            return true;
        }

        public OrderResult Order(string client, string dishId)
        {
            if (IsClosed) return new OrderResult(null, "service.closed", null);
            if (!_seated.TryGetValue(client, out string seat)) return new OrderResult(null, "service.not_seated", null);
            if (!_menu.TryGetValue(dishId, out Dish dish)) return new OrderResult(null, "service.unknown_dish", null);
            if (!_pantry.CanReserve(dish.Ingredients))
                return new OrderResult(null, "service.out_of_stock", _menu.Values.FirstOrDefault(d => d != dish && _pantry.CanReserve(d.Ingredients))?.Id);
            var order = new Order { Id = _config.Id + ".order." + _next++, Client = client, Seat = seat, Dish = dish.Id, Price = dish.Price };
            _pantry.Reserve(dish.Ingredients);
            if (_config.HasKitchen) order.Stage = OrderStage.Ordered;
            else
            {
                _pantry.Consume(dish.Ingredients);
                order.Stage = OrderStage.Ready;
            }
            _orders[order.Id] = order;
            Changed?.Invoke(order);
            return new OrderResult(order.Id, null, null);
        }

        public bool StartCooking(string cook, string id) => Step(id, OrderStage.Ordered, OrderStage.Cooking, o => o.Cook = cook);

        public bool FinishCooking(string cook, string id)
        {
            if (!_orders.TryGetValue(id, out Order o) || o.Stage != OrderStage.Cooking || o.Cook != cook) return false;
            _pantry.Consume(_menu[o.Dish].Ingredients);
            return Step(id, OrderStage.Cooking, OrderStage.Ready, null);
        }

        /// <summary>Takes a ready dish on the tray. One carrier per dish, no more dishes than the tray holds.</summary>
        public bool Claim(string waiter, string id)
        {
            if (_orders.Values.Count(o => o.Stage == OrderStage.Carried && o.Carrier == waiter) >= _config.TrayCapacity) return false;
            return Step(id, OrderStage.Ready, OrderStage.Carried, o => o.Carrier = waiter);
        }

        /// <summary>Puts a carried dish back on the pass: a colleague may take it.</summary>
        public bool Drop(string waiter, string id) =>
            _orders.TryGetValue(id, out Order o) && o.Carrier == waiter && Step(id, OrderStage.Carried, OrderStage.Ready, x => x.Carrier = null);

        /// <summary>Sets the dish down at the client's own place. The server is paid once for the task.</summary>
        public bool Serve(string waiter, string id, string seat)
        {
            if (!_orders.TryGetValue(id, out Order o) || o.Carrier != waiter || o.Seat != seat) return false;
            if (!Step(id, OrderStage.Carried, OrderStage.Served, x => x.ServedBy = waiter)) return false;
            _wages[waiter] = WagesOf(waiter) + _config.WagePerTask;
            return true;
        }

        public bool Eaten(string id) => Step(id, OrderStage.Served, OrderStage.Eaten, null);

        /// <summary>Settles the bill: the price the first time, nothing after. At a stall, the hand-over is the meal.</summary>
        public int Pay(string id)
        {
            if (!_orders.TryGetValue(id, out Order o)) return 0;
            OrderStage from = _config.HasTables ? OrderStage.Eaten : OrderStage.Served;
            if (!Step(id, from, OrderStage.Paid, null)) return 0;
            Till += o.Price;
            if (!_config.HasTables)
            {
                Step(id, OrderStage.Paid, OrderStage.Closed, null);
                Free(o.Client);
            }
            return o.Price;
        }

        public bool Clear(string waiter, string id) =>
            _orders.TryGetValue(id, out Order o) && (o.Stage == OrderStage.Paid || o.Stage == OrderStage.Abandoned) && Step(id, o.Stage, OrderStage.Cleared, null);

        /// <summary>Wipes a place whose plates were cleared: the place is free for the next client.</summary>
        public bool Clean(string worker, string seat)
        {
            Order[] done = _orders.Values.Where(o => o.Seat == seat && o.Stage == OrderStage.Cleared).ToArray();
            if (done.Length == 0) return false;
            foreach (Order o in done) Step(o.Id, OrderStage.Cleared, OrderStage.Closed, null);
            // Frees the place of the clients whose plates these were, never of someone who sat down since.
            string owner = _places.OwnerOf(seat);
            if (owner != null && done.Any(o => o.Client == owner) && _seated.TryGetValue(owner, out string s) && s == seat) Free(owner);
            return true;
        }

        /// <summary>The client goes: nothing cooked yet is cancelled (ingredients back), anything else is abandoned unbilled.</summary>
        public void Leave(string client)
        {
            foreach (Order o in _orders.Values.Where(o => o.Client == client).ToArray())
            {
                if (o.Stage == OrderStage.Ordered)
                {
                    _pantry.Release(_menu[o.Dish].Ingredients);
                    Step(o.Id, OrderStage.Ordered, OrderStage.Cancelled, null);
                }
                else if (o.Stage >= OrderStage.Cooking && o.Stage <= OrderStage.Eaten) Step(o.Id, o.Stage, OrderStage.Abandoned, x => x.Carrier = null);
            }
            Free(client);
        }

        /// <summary>Closing time: no new client, orders not yet cooked are cancelled, the rest is still served.</summary>
        public void Close()
        {
            IsClosed = true;
            foreach (Order o in _orders.Values.Where(o => o.Stage == OrderStage.Ordered).ToArray())
            {
                _pantry.Release(_menu[o.Dish].Ingredients);
                Step(o.Id, OrderStage.Ordered, OrderStage.Cancelled, null);
            }
        }

        private void Free(string client)
        {
            if (!_seated.TryGetValue(client, out string seat)) return;
            _seated.Remove(client);
            _places.Release(seat, client);
        }

        private bool Step(string id, OrderStage from, OrderStage to, Action<Order> change)
        {
            if (!_orders.TryGetValue(id, out Order o) || o.Stage != from) return false;
            o.Stage = to;
            change?.Invoke(o);
            Changed?.Invoke(o);
            return true;
        }

        private static int Number(string id) => int.TryParse(id.Substring(id.LastIndexOf('.') + 1), out int n) ? n : 0;

        // ------------------------------------------------------------ saving

        public void WriteTo(SaveData data)
        {
            var list = (data.Orders ?? Array.Empty<SavedEntry>()).Where(e => !e.Key.StartsWith(_config.Id + ".", StringComparison.Ordinal)).ToList();
            list.AddRange(_orders.Values.Select(o => new SavedEntry
            {
                Key = o.Id,
                Value = string.Join("|", o.Client, o.Seat, o.Dish, o.Price.ToString(CultureInfo.InvariantCulture), (int)o.Stage, o.Cook ?? "", o.Carrier ?? "", o.ServedBy ?? "")
            }));
            list.Add(new SavedEntry { Key = _config.Id + ".till", Value = Till + "|" + (IsClosed ? 1 : 0) + "|" + string.Join(",", _wages.Select(w => w.Key + "=" + w.Value)) });
            data.Orders = list.OrderBy(e => e.Key, StringComparer.Ordinal).ToArray();
        }

        public void ReadFrom(SaveData data)
        {
            _orders.Clear();
            _seated.Clear();
            _wages.Clear();
            foreach (SavedEntry e in data.Orders ?? Array.Empty<SavedEntry>())
            {
                if (e?.Key == null || e.Value == null || !e.Key.StartsWith(_config.Id + ".", StringComparison.Ordinal)) continue;
                string[] p = e.Value.Split('|');
                if (e.Key == _config.Id + ".till")
                {
                    Till = int.TryParse(p[0], out int till) ? till : 0;
                    IsClosed = p.Length > 1 && p[1] == "1";
                    if (p.Length > 2)
                        foreach (string w in p[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string[] kv = w.Split('=');
                            if (kv.Length == 2 && int.TryParse(kv[1], out int wage)) _wages[kv[0]] = wage;
                        }
                    continue;
                }
                if (p.Length != 8 || !_menu.ContainsKey(p[2]) || !int.TryParse(p[4], out int stage) || !Enum.IsDefined(typeof(OrderStage), stage)) continue;
                var o = new Order
                {
                    Id = e.Key, Client = p[0], Seat = p[1], Dish = p[2], Price = int.TryParse(p[3], out int price) ? price : 0, Stage = (OrderStage)stage,
                    Cook = p[5].Length == 0 ? null : p[5], Carrier = p[6].Length == 0 ? null : p[6], ServedBy = p[7].Length == 0 ? null : p[7]
                };
                _orders[o.Id] = o;
                _next = Math.Max(_next, Number(o.Id) + 1);
            }
            // Clients still at their table keep their place.
            foreach (Order o in _orders.Values.Where(o => o.Stage < OrderStage.Cleared))
                if (!_seated.ContainsKey(o.Client) && _places.TryReserve(o.Seat, o.Client)) _seated[o.Client] = o.Seat;
        }
    }
}
