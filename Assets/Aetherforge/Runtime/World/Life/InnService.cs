using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Life;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// The inn at work without the player (phase 1.4D): travellers come in, take a free place, order; the waitress
    /// takes the order to the kitchen, the cook prepares it at the hearth and sets it on the pass, the waitress
    /// carries it to the right place; the client eats, pays and leaves; the table is cleared and the place freed.
    /// Every step goes through the shared <see cref="Venue"/> of the game state, so a reload resumes the same service.
    /// </summary>
    public sealed class InnService : MonoBehaviour
    {
        public const string VenueId = "inn";
        public const int OpensAt = 7, ClosesAt = 23;
        private const float HearDistance = 9f;

        public static readonly Dish[] Menu =
        {
            new Dish("dish.stew", 6, ("veg", 2), ("meat", 1)),
            new Dish("dish.bread", 2, ("flour", 1)),
            new Dish("dish.fish", 5, ("fish", 1))
        };

        [SerializeField] private LifeActor _waiter;
        [SerializeField] private LifeActor _cook;
        [SerializeField] private LifeActor[] _patrons;
        [SerializeField] private Seat[] _seats;
        /// <summary>For each seat: where the dish goes on the table, and where the waitress stands to serve it.</summary>
        [SerializeField] private Transform[] _plates;
        [SerializeField] private Transform[] _servePoints;
        [SerializeField] private Transform _pass, _passStand, _hearthStand, _waiterRest;
        [SerializeField] private Transform _doorInside, _doorOutside, _street;
        /// <summary>Walking points through the room, from the door to the back.</summary>
        [SerializeField] private Transform[] _aisle;
        [SerializeField] private GameObject _dish;
        [SerializeField] private GameHud _hud;
        [SerializeField] private Transform _player;
        [SerializeField] private Door _door;
        /// <summary>The evening musician and the stool by the hearth where he plays.</summary>
        [SerializeField] private LifeActor _musician;
        [SerializeField] private Seat _musicianSeat;

        private Venue _venue;
        private readonly Dictionary<string, Transform> _dishes = new Dictionary<string, Transform>();
        private readonly HashSet<string> _waitingToOrder = new HashSet<string>();
        private readonly Dictionary<string, string> _wants = new Dictionary<string, string>();
        private System.Random _random;
        private int _stockedDay;

        private static GameContext Game => GameContext.Current;
        public Venue Venue => _venue;
        public IReadOnlyCollection<string> WaitingToOrder => _waitingToOrder;
        /// <summary>True while the musician sits at his place in the evening: the only time the inn's music plays.</summary>
        public bool MusicianIsPlaying { get; private set; }
        /// <summary>Speeds the whole service up, for accelerated tests; 1 in the game.</summary>
        public float Pace { get; set; } = 1f;

        private bool IsOpenHour
        {
            get
            {
                int hour = Game.State.Clock.Hour;
                return hour >= OpensAt && hour < ClosesAt;
            }
        }

        private void Start()
        {
            _random = new System.Random(1234);
            _venue = Game.State.Life.Open(VenueConfig.Inn(VenueId), Menu);
            Restock();
            Reconcile();
            StartCoroutine(Cook());
            StartCoroutine(Wait());
            for (int i = 0; i < _patrons.Length; i++) StartCoroutine(Visit(_patrons[i], 20f + 15f * i));
            if (_musician != null) StartCoroutine(Play());
        }

        /// <summary>Morning deliveries: the pantry is filled once a day.</summary>
        private void Restock()
        {
            int day = Game.State.Clock.Day;
            if (_stockedDay == day) return;
            _stockedDay = day;
            Pantry pantry = Game.State.Life.Pantry;
            foreach ((string item, int quantity) in new[] { ("veg", 12), ("meat", 6), ("flour", 10), ("fish", 5) })
                if (pantry.Stock(item) < quantity) pantry.Add(item, quantity - pantry.Stock(item));
        }

        /// <summary>After loading: dishes on the tables where the state says, carried dishes back on the pass, clients in their places.</summary>
        private void Reconcile()
        {
            foreach (Order o in _venue.Orders.ToArray())
            {
                if (o.Stage == OrderStage.Carried) _venue.Drop(o.Carrier, o.Id);
                int seat = SeatIndex(o.Seat);
                if (o.Stage == OrderStage.Ready) ShowDish(o.Id, _pass.position, _pass);
                else if ((o.Stage == OrderStage.Served || o.Stage == OrderStage.Eaten || o.Stage == OrderStage.Paid || o.Stage == OrderStage.Abandoned) && seat >= 0)
                    ShowDish(o.Id, _plates[seat].position, _plates[seat]);
            }
        }

        private int SeatIndex(string id)
        {
            for (int i = 0; i < _seats.Length; i++) if (_seats[i].Id == id) return i;
            return -1;
        }

        private void ShowDish(string order, Vector3 at, Transform parent)
        {
            if (_dishes.ContainsKey(order) || _dish == null) return;
            GameObject dish = Instantiate(_dish, at, Quaternion.identity, parent);
            dish.name = "Dish " + order;
            _dishes[order] = dish.transform;
        }

        private void RemoveDish(string order)
        {
            if (!_dishes.TryGetValue(order, out Transform dish)) return;
            _dishes.Remove(order);
            if (dish) Destroy(dish.gameObject);
        }

        private WaitForSeconds Pause(float seconds) => new WaitForSeconds(seconds / Mathf.Max(0.01f, Pace));

        private Vector3[] RouteTo(Vector3 destination, bool fromDoor)
        {
            var route = new List<Vector3>();
            if (fromDoor) route.Add(_doorInside.position);
            route.AddRange(_aisle.Select(a => a.position).OrderBy(a => (a - destination).sqrMagnitude).Take(1));
            route.Add(destination);
            return route.ToArray();
        }

        // ------------------------------------------------------------ kitchen

        private IEnumerator Cook()
        {
            yield return _cook.Walk(_hearthStand.position);
            while (true)
            {
                if (Game.State.Clock.Day != _stockedDay && IsOpenHour) Restock();
                Order order = _venue.Next(OrderStage.Cooking) is Order mine && mine.Cook == _cook.Id ? mine : _venue.Next(OrderStage.Ordered);
                if (order == null)
                {
                    _cook.Work(false);
                    yield return Pause(1f);
                    continue;
                }
                if (order.Stage == OrderStage.Ordered && !_venue.StartCooking(_cook.Id, order.Id)) continue;
                yield return _cook.Walk(_hearthStand.position);
                _cook.Face(_hearthStand.position + _hearthStand.forward);
                _cook.Work(true);
                yield return Pause(8f);
                _cook.Work(false);
                if (!_venue.FinishCooking(_cook.Id, order.Id)) continue;
                yield return _cook.Walk(_passStand.position + _pass.right * 0.6f);
                _cook.Face(_pass.position);
                ShowDish(order.Id, _pass.position, _pass);
                Speak(_cook, "inn.cook.ready");
                yield return Pause(1f);
                yield return _cook.Walk(_hearthStand.position);
            }
        }

        // ------------------------------------------------------------ waitress

        private IEnumerator Wait()
        {
            while (true)
            {
                // Serve before taking new orders, take orders before clearing.
                Order ready = _venue.Next(OrderStage.Ready);
                if (ready != null && _dishes.ContainsKey(ready.Id))
                {
                    yield return Serve(ready);
                    continue;
                }
                string client = _waitingToOrder.FirstOrDefault();
                if (client != null)
                {
                    yield return TakeOrder(client);
                    continue;
                }
                Order done = _venue.Orders.FirstOrDefault(o => o.Stage == OrderStage.Paid || o.Stage == OrderStage.Abandoned);
                if (done != null)
                {
                    yield return ClearTable(done);
                    continue;
                }
                if ((_waiter.transform.position - _waiterRest.position).sqrMagnitude > 0.3f) yield return _waiter.Walk(RouteTo(_waiterRest.position, false));
                _waiter.Face(_waiterRest.position + _waiterRest.forward);
                yield return Pause(0.5f);
            }
        }

        private IEnumerator TakeOrder(string client)
        {
            string seatId = _venue.SeatOf(client);
            int seat = SeatIndex(seatId);
            if (seat < 0)
            {
                _waitingToOrder.Remove(client);
                yield break;
            }
            yield return _waiter.Walk(RouteTo(_servePoints[seat].position, false));
            if (!_waitingToOrder.Contains(client)) yield break;
            _waiter.Face(_seats[seat].Surface);
            Speak(_waiter, "inn.waiter.what");
            yield return Pause(1.5f);
            string wanted = _wants.TryGetValue(client, out string dish) ? dish : Menu[0].Id;
            OrderResult result = _venue.Order(client, wanted);
            if (!result.Accepted && result.Alternative != null)
            {
                Speak(_waiter, "inn.waiter.out_of_stock");
                yield return Pause(1.2f);
                result = _venue.Order(client, result.Alternative);
            }
            _waitingToOrder.Remove(client);
            LifeActor patron = _patrons.FirstOrDefault(p => p.Id == client);
            if (result.Accepted && patron != null) Speak(patron, "inn.client." + wanted.Substring(5));
            yield return Pause(1f);
            // The order goes to the kitchen.
            yield return _waiter.Walk(RouteTo(_passStand.position, false));
            _waiter.Face(_pass.position);
            Speak(_waiter, "inn.waiter.to_kitchen");
            yield return Pause(1f);
        }

        private IEnumerator Serve(Order order)
        {
            yield return _waiter.Walk(RouteTo(_passStand.position, false));
            _waiter.Face(_pass.position);
            if (!_venue.Claim(_waiter.Id, order.Id)) yield break;
            _waiter.Carry(_dishes[order.Id]);
            int seat = SeatIndex(order.Seat);
            yield return _waiter.Walk(RouteTo(_servePoints[seat].position, false));
            _waiter.Face(_seats[seat].Surface);
            yield return Pause(0.4f);
            if (_venue.Serve(_waiter.Id, order.Id, order.Seat))
            {
                _waiter.PutDown(_plates[seat].position, _plates[seat]);
                Speak(_waiter, "inn.waiter.enjoy");
            }
            else
            {
                // The client left meanwhile: the dish goes back to the pass.
                yield return _waiter.Walk(RouteTo(_passStand.position, false));
                _waiter.PutDown(_pass.position, _pass);
                _venue.Drop(_waiter.Id, order.Id);
            }
            yield return Pause(0.6f);
        }

        private IEnumerator ClearTable(Order order)
        {
            int seat = SeatIndex(order.Seat);
            if (seat >= 0)
            {
                yield return _waiter.Walk(RouteTo(_servePoints[seat].position, false));
                _waiter.Face(_seats[seat].Surface);
                yield return Pause(0.8f);
            }
            if (_dishes.TryGetValue(order.Id, out Transform dish)) _waiter.Carry(dish);
            _venue.Clear(_waiter.Id, order.Id);
            yield return _waiter.Walk(RouteTo(_passStand.position, false));
            RemoveDish(order.Id);
            _waiter.PutDown(_pass.position, _pass);
            _venue.Clean(_waiter.Id, order.Seat);
        }

        // ------------------------------------------------------------ clients

        private IEnumerator Visit(LifeActor patron, float delay)
        {
            patron.Show(false);
            patron.Place(_street.position, Quaternion.identity);
            // A client who was seated when the game was saved is back at the place.
            string seated = _venue.SeatOf(patron.Id);
            if (seated != null) yield return Resume(patron, seated);
            yield return Pause(delay);
            while (true)
            {
                if (!IsOpenHour || _venue.IsClosed)
                {
                    if (!IsOpenHour && !_venue.IsClosed) _venue.Close();
                    if (IsOpenHour && _venue.IsClosed) _venue.Open();
                    if (!IsOpenHour && _door != null) _door.Close();
                    yield return Pause(5f);
                    continue;
                }
                Seat seat = _seats.Where(s => s.IsFree).OrderBy(_ => _random.Next()).FirstOrDefault();
                if (seat == null)
                {
                    yield return Pause(15f);
                    continue;
                }
                // From the street, where travellers come from.
                patron.Place(_street.position, Quaternion.LookRotation(_doorOutside.position - _street.position));
                patron.Show(true);
                if (!_venue.Sit(patron.Id, seat.Id))
                {
                    patron.Show(false);
                    continue;
                }
                yield return patron.Walk(_doorOutside.position);
                // Through the door, opened inwards and closed again once inside.
                yield return ThroughDoor(patron, _doorOutside.position, _doorInside.position);
                yield return patron.Walk(RouteTo(seat.Approach, false));
                if (patron.WasBlocked)
                {
                    _venue.Leave(patron.Id);
                    yield return Leave(patron);
                    continue;
                }
                yield return patron.SitOn(seat);
                yield return Dine(patron);
            }
        }

        private IEnumerator Resume(LifeActor patron, string seatId)
        {
            int seat = SeatIndex(seatId);
            if (seat < 0)
            {
                _venue.Leave(patron.Id);
                yield break;
            }
            patron.Place(_seats[seat].Approach, _seats[seat].transform.rotation);
            patron.Show(true);
            yield return null;
            yield return patron.SitOn(_seats[seat]);
            yield return Dine(patron);
        }

        private IEnumerator Dine(LifeActor patron)
        {
            Order order = _venue.Orders.LastOrDefault(o => o.Client == patron.Id && o.IsOpen);
            if (order == null)
            {
                _wants[patron.Id] = Menu[_random.Next(Menu.Length)].Id;
                _waitingToOrder.Add(patron.Id);
                float limit = Time.time + 90f / Pace;
                while (_waitingToOrder.Contains(patron.Id) && Time.time < limit) yield return null;
                _waitingToOrder.Remove(patron.Id);
                order = _venue.Orders.LastOrDefault(o => o.Client == patron.Id && o.IsOpen);
            }
            if (order != null)
            {
                float limit = Time.time + 180f / Pace;
                while (order.Stage < OrderStage.Served && order.IsOpen && Time.time < limit && IsOpenHour) yield return null;
                if (order.Stage == OrderStage.Served || order.Stage == OrderStage.Eaten)
                {
                    patron.LookAt = _dishes.TryGetValue(order.Id, out Transform dish) ? dish.position : (Vector3?)null;
                    patron.Work(true);
                    yield return Pause(18f);
                    patron.Work(false);
                    patron.LookAt = null;
                    _venue.Eaten(order.Id);
                    if (_venue.Pay(order.Id) > 0) Speak(patron, "inn.client.thanks");
                    yield return Pause(1.5f);
                }
            }
            yield return patron.StandUp();
            _venue.Leave(patron.Id);
            yield return Leave(patron);
        }

        private IEnumerator Leave(LifeActor patron)
        {
            yield return patron.Walk(RouteTo(_doorInside.position, false));
            yield return ThroughDoor(patron, _doorInside.position, _doorOutside.position);
            yield return patron.Walk(_street.position);
            patron.Show(false);
            yield return Pause(20f + (float)_random.NextDouble() * 40f);
        }

        // ------------------------------------------------------------ music

        private IEnumerator Play()
        {
            _musician.Show(false);
            _musician.Place(_street.position, Quaternion.identity);
            while (true)
            {
                int hour = Game.State.Clock.Hour;
                bool evening = hour >= Repertoire.From && hour < Repertoire.Until && !_venue.IsClosed;
                if (evening && !_musician.IsSeated && _musicianSeat.TryReserve(_musician.Id))
                {
                    _musician.Place(_street.position, Quaternion.LookRotation(_doorOutside.position - _street.position));
                    _musician.Show(true);
                    yield return _musician.Walk(_doorOutside.position);
                    yield return ThroughDoor(_musician, _doorOutside.position, _doorInside.position);
                    yield return _musician.Walk(RouteTo(_musicianSeat.Approach, false));
                    yield return _musician.SitOn(_musicianSeat);
                    MusicianIsPlaying = true;
                }
                else if (!evening && _musician.IsSeated)
                {
                    // Closing time: the last tune ends, he stands and goes home.
                    MusicianIsPlaying = false;
                    yield return _musician.StandUp();
                    _musicianSeat.Release(_musician.Id);
                    yield return _musician.Walk(RouteTo(_doorInside.position, false));
                    yield return ThroughDoor(_musician, _doorInside.position, _doorOutside.position);
                    yield return _musician.Walk(_street.position);
                    _musician.Show(false);
                }
                yield return Pause(5f);
            }
        }

        /// <summary>Opens the door if needed, walks through, and closes it behind when nobody else stands in its way.</summary>
        private IEnumerator ThroughDoor(LifeActor actor, Vector3 from, Vector3 to)
        {
            if (_door == null)
            {
                yield return actor.Walk(to);
                yield break;
            }
            if (_door.Phase == Domain.Interaction.DoorPhase.Closed) _door.OpenFromInside();
            float limit = Time.time + 5f;
            while (_door.Phase != Domain.Interaction.DoorPhase.Open && Time.time < limit) yield return null;
            yield return actor.Walk(to);
            _door.Close();
        }

        /// <summary>Lines are heard near the speaker only; subtitles follow the player's setting.</summary>
        private void Speak(LifeActor actor, string key)
        {
            if (_player == null || _hud == null || actor.IsHidden) return;
            if ((actor.transform.position - _player.position).sqrMagnitude > HearDistance * HearDistance) return;
            if (Game.Settings.IsOn(SettingId.Subtitles)) _hud.Say(Game.Texts.Get(actor.NameKey), Game.Texts.Get(key));
        }
    }
}
