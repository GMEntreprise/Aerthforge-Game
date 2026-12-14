using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.World;

namespace Aetherforge.Domain.Activities
{
    [Flags]
    public enum Waters { Calm = 1, Running = 2, Spring = 4, Deep = 8 }

    public enum FishRarity { Common, Uncommon, Rare, VeryRare }

    public enum FishingPhase { Idle, Waiting, Bite, Reeling, Caught, Failed }

    public sealed class FishDefinition
    {
        public FishDefinition(ItemId item, FishRarity rarity, Waters waters, int fromHour = -1, int toHour = -1, Weather? weather = null, float strength = 0.5f)
        {
            Item = item;
            Rarity = rarity;
            Waters = waters;
            FromHour = fromHour;
            ToHour = toHour;
            Weather = weather;
            Strength = strength;
        }

        public ItemId Item { get; }
        public FishRarity Rarity { get; }
        public Waters Waters { get; }
        public int FromHour { get; }
        public int ToHour { get; }
        /// <summary>Only bites in this weather, when set.</summary>
        public Weather? Weather { get; }
        /// <summary>0 docile, 1 fights hard: how fast the line tightens while reeling.</summary>
        public float Strength { get; }

        public bool Lives(FishingConditions where)
        {
            if ((Waters & where.Water) == 0) return false;
            if (Weather.HasValue && Weather.Value != where.Weather) return false;
            if (FromHour < 0 || ToHour < 0) return true;
            return FromHour <= ToHour ? where.Hour >= FromHour && where.Hour < ToHour : where.Hour >= FromHour || where.Hour < ToHour;
        }
    }

    public struct FishingConditions
    {
        public Waters Water;
        public int Hour;
        public Weather Weather;
    }

    public sealed class FishingRules
    {
        /// <summary>Seconds to strike once the float dips.</summary>
        public const float BiteWindow = 1.2f;
        public float MinWait = 2f, MaxWait = 7f;
        /// <summary>Accessibility: the bite waits for the player, and the line never snaps.</summary>
        public bool Assisted;
    }

    /// <summary>Which fish live where and how often they bite.</summary>
    public sealed class FishTable
    {
        private static readonly float[] Weights = { 60f, 28f, 10f, 2f };
        private readonly FishDefinition[] _fish;

        public FishTable(IEnumerable<FishDefinition> fish) => _fish = fish.ToArray();

        public IEnumerable<FishDefinition> All => _fish;
        public IEnumerable<FishDefinition> Possible(FishingConditions where) => _fish.Where(f => f.Lives(where));

        public FishDefinition Pick(FishingConditions where, Random random)
        {
            FishDefinition[] possible = Possible(where).ToArray();
            if (possible.Length == 0) return null;
            float total = possible.Sum(f => Weights[(int)f.Rarity]), roll = (float)random.NextDouble() * total;
            foreach (FishDefinition fish in possible)
            {
                roll -= Weights[(int)fish.Rarity];
                if (roll <= 0f) return fish;
            }
            return possible[possible.Length - 1];
        }
    }

    /// <summary>
    /// One attempt at fishing, from the cast to the catch. The player waits, strikes when the float dips, then reels
    /// while watching the line's tension. The catch goes to the bag exactly once; a full bag keeps it on the line.
    /// </summary>
    public sealed class FishingSession
    {
        private readonly FishTable _table;
        private readonly InventoryState _bag;
        private readonly Random _random;
        private readonly FishingRules _rules;
        private FishDefinition _fish;
        private float _timer, _tug;
        private bool _collected;

        public FishingSession(FishTable table, InventoryState bag, Random random, FishingRules rules)
        {
            _table = table;
            _bag = bag;
            _random = random;
            _rules = rules;
        }

        public FishingPhase Phase { get; private set; }
        /// <summary>0 slack, 1 the line snaps.</summary>
        public float Tension { get; private set; }
        /// <summary>0 at the hook, 1 landed.</summary>
        public float Progress { get; private set; }
        public FishDefinition Fish => Phase == FishingPhase.Caught ? _fish : null;
        public InventoryResult? LastRefusal { get; private set; }
        public FishingRules Rules => _rules;

        public event Action<FishingPhase> PhaseChanged;

        /// <summary>A fish was landed but the bag had no room: it stays on the line until there is.</summary>
        public bool HasCatchOnLine => Phase == FishingPhase.Caught && !_collected;

        public bool Cast(FishingConditions where)
        {
            if (HasCatchOnLine) return false;
            if (Phase != FishingPhase.Idle && Phase != FishingPhase.Caught && Phase != FishingPhase.Failed) return false;
            FishDefinition fish = _table.Pick(where, _random);
            if (fish == null) return false;
            _fish = fish;
            _collected = false;
            LastRefusal = null;
            Tension = Progress = 0f;
            _timer = _rules.MinWait + (float)_random.NextDouble() * (_rules.MaxWait - _rules.MinWait);
            Enter(FishingPhase.Waiting);
            return true;
        }

        /// <summary>Strike: only a bite can be hooked; striking too early scares the fish away.</summary>
        public bool Hook()
        {
            if (Phase == FishingPhase.Bite)
            {
                Tension = 0.15f;
                Enter(FishingPhase.Reeling);
                return true;
            }
            if (Phase == FishingPhase.Waiting) Enter(FishingPhase.Failed);
            return false;
        }

        public void Tick(float seconds, bool reeling)
        {
            if (!(seconds > 0f)) return;
            switch (Phase)
            {
                case FishingPhase.Waiting:
                    _timer -= seconds;
                    if (_timer > 0f) break;
                    _timer = FishingRules.BiteWindow;
                    Enter(FishingPhase.Bite);
                    break;
                case FishingPhase.Bite:
                    if (_rules.Assisted) break;
                    _timer -= seconds;
                    if (_timer < 0f) Enter(FishingPhase.Failed);
                    break;
                case FishingPhase.Reeling:
                    Reel(seconds, reeling);
                    break;
            }
        }

        private void Reel(float seconds, bool reeling)
        {
            // The fish pulls in bursts; reeling gains line and tightens it, resting lets it go slack.
            _tug += seconds * (2.5f + (float)_random.NextDouble());
            float pull = 0.15f * (1f + (float)Math.Sin(_tug)) * (0.5f + _fish.Strength);
            if (reeling)
            {
                Tension += seconds * (0.28f + 0.22f * _fish.Strength + 0.6f * pull);
                Progress += seconds * 0.26f;
            }
            else
            {
                Tension -= seconds * 0.55f;
                Progress -= seconds * 0.03f * (0.5f + _fish.Strength);
            }
            Tension = Math.Max(0f, Math.Min(1f, Tension));
            Progress = Math.Max(0f, Math.Min(1f, Progress));
            if (Tension >= 1f)
            {
                if (_rules.Assisted) Tension = 0.95f;
                else
                {
                    Enter(FishingPhase.Failed);
                    return;
                }
            }
            if (Progress >= 1f) Enter(FishingPhase.Caught);
        }

        /// <summary>Puts the catch in the bag. Once only; a full bag leaves the fish on the line.</summary>
        public ItemId? Collect()
        {
            if (Phase != FishingPhase.Caught || _collected) return null;
            InventoryResult result = _bag.Add(_fish.Item, 1);
            if (result != InventoryResult.Success)
            {
                LastRefusal = result;
                return null;
            }
            _collected = true;
            return _fish.Item;
        }

        /// <summary>Reels in and stops, whatever the moment: nothing is gained, nothing is lost.</summary>
        public void Cancel()
        {
            _fish = null;
            Tension = Progress = 0f;
            Enter(FishingPhase.Idle);
        }

        private void Enter(FishingPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
