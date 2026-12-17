using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Life
{
    /// <summary>
    /// The everyday life of the town (phases 1.4 to 1.7 in Unity), one owner per kind of data: actions in progress,
    /// firewood, kitchens and pantries, venues and their orders, door calls, privacy and windows. Part of the game
    /// state: saved and loaded with it. The scene only shows this state.
    /// </summary>
    public sealed class TownLife
    {
        private readonly Dictionary<string, Venue> _venues = new Dictionary<string, Venue>(StringComparer.Ordinal);

        public TownLife(Reservations places)
        {
            Places = places;
            Actions = new ActionLedger(places);
            Firewood = new Firewood(places, capacity: 6);
        }

        public Reservations Places { get; }
        public ActionLedger Actions { get; }
        public Firewood Firewood { get; }
        public KitchenStock Kitchens { get; } = new KitchenStock();
        public Pantry Pantry { get; } = new Pantry();
        public DoorCalls DoorCalls { get; } = new DoorCalls();
        public Privacy Privacy { get; } = new Privacy();
        public Windows Windows { get; } = new Windows();
        /// <summary>Béthel's stable: Silex, its box and its rider (phase 1.7D).</summary>
        public Stable Stable { get; } = new Stable("bethel.stable");
        /// <summary>The town's animals, the dog and the cat: place and bond with the player, by identity (phase 1.7G).</summary>
        public Stable Animals { get; } = new Stable("bethel.animals");
        /// <summary>Wetness of every garment instance (the player's clothes).</summary>
        public Wetness Wetness { get; } = new Wetness();
        public Shelters Shelters { get; } = new Shelters();
        public Conversations Conversations { get; } = new Conversations(new Random(17));
        /// <summary>Béthel's belfry: 7 h, noon and 19 h, local time of the Mac.</summary>
        public Belfry Bells { get; } = new Belfry("bethel", new[] { 7, 12, 19 });
        /// <summary>Events that really happened, which conversations may mention ("event.convoy_before_rain").</summary>
        public HashSet<string> Events { get; } = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>3.1E: every tankard of the inns, by id, with its owner, holder and volume.</summary>
        public Tankards Tankards { get; } = new Tankards();
        /// <summary>3.1F: Béthel's shops and their single stock; the player's purse (the game had no money before).</summary>
        public Market Market { get; } = new Market();
        public Purse Purse { get; } = new Purse(StartingCoins);
        public const int StartingCoins = 25;
        /// <summary>3.2 §9: wild animals by habitat zone, and the known ones kept by id.</summary>
        public Creatures.WildPopulation Wildlife { get; } = new Creatures.WildPopulation(2026);
        private SaveData _loaded;

        private readonly Dictionary<string, GateState> _gates = new Dictionary<string, GateState>(StringComparer.Ordinal);

        /// <summary>A town gate of the scene, its saved state restored at once. Declaring twice keeps the first.</summary>
        public GateState Gate(string id, float duration, bool openByDefault)
        {
            if (_gates.TryGetValue(id, out GateState gate)) return gate;
            gate = new GateState(duration, openByDefault);
            if (_loaded != null) gate.ReadFrom(_loaded, id);
            _gates[id] = gate;
            return gate;
        }

        public IEnumerable<Venue> Venues => _venues.Values;
        public Venue Venue(string id) => _venues.TryGetValue(id, out Venue v) ? v : null;

        /// <summary>Declares a venue of the scene; its saved orders are restored at once. Declaring twice keeps the first.</summary>
        public Venue Open(VenueConfig config, IEnumerable<Dish> menu)
        {
            if (_venues.TryGetValue(config.Id, out Venue existing)) return existing;
            var venue = new Venue(config, Places, Pantry, menu);
            _venues[config.Id] = venue;
            if (_loaded != null) venue.ReadFrom(_loaded);
            return venue;
        }

        public void WriteTo(SaveData data, int day)
        {
            Firewood.WriteTo(data, day);
            Windows.WriteTo(data);
            Pantry.WriteTo(data);
            Wetness.WriteTo(data);
            Stable.WriteTo(data);
            Animals.WriteTo(data);
            Tankards.WriteTo(data);
            Market.WriteTo(data);
            Purse.WriteTo(data);
            Wildlife.WriteTo(data);
            data.Events = Events.OrderBy(e => e, StringComparer.Ordinal).ToArray();
            data.Orders = _loaded?.Orders ?? Array.Empty<SavedEntry>();
            foreach (Venue venue in _venues.Values) venue.WriteTo(data);
            foreach (KeyValuePair<string, GateState> gate in _gates) gate.Value.WriteTo(data, gate.Key);
        }

        public void ReadFrom(SaveData data)
        {
            _loaded = data;
            Firewood.ReadFrom(data);
            Windows.ReadFrom(data);
            Pantry.ReadFrom(data);
            Wetness.ReadFrom(data);
            Stable.ReadFrom(data);
            Animals.ReadFrom(data);
            Tankards.ReadFrom(data);
            Market.ReadFrom(data);
            Purse.ReadFrom(data);
            Wildlife.ReadFrom(data);
            Events.Clear();
            foreach (string e in data.Events ?? Array.Empty<string>()) Events.Add(e);
            foreach (Venue venue in _venues.Values) venue.ReadFrom(data);
            foreach (KeyValuePair<string, GateState> gate in _gates) gate.Value.ReadFrom(data, gate.Key);
        }
    }
}
