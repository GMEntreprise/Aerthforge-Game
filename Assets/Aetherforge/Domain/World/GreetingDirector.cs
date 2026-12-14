using System;
using System.Collections.Generic;
using System.Linq;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.World
{
    public sealed class GreetingRules
    {
        /// <summary>Within this distance a visible player may be greeted.</summary>
        public float Distance = 5.5f;
        /// <summary>Beyond this distance the visit is over and a later return counts as a new one.</summary>
        public float ForgetDistance = 9f;
        public float PersonalCooldown = 75f;
        /// <summary>Silence between two greetings by anyone, so residents never speak over each other.</summary>
        public float SharedCooldown = 6f;
    }

    /// <summary>What a resident perceives at the moment of deciding.</summary>
    public struct GreetingContext
    {
        public float Distance;
        public bool Visible;
        /// <summary>Talking, working on something that cannot be interrupted, or the player is in a conversation.</summary>
        public bool Busy;
        public int Hour;
    }

    /// <summary>
    /// Decides who greets the player and with which words. Times are in seconds of game time;
    /// words are localisation keys, never text.
    /// </summary>
    public sealed class GreetingDirector
    {
        public const string Hello = "npc.greeting.hello", GoodMorning = "npc.greeting.good_morning", GoodEvening = "npc.greeting.good_evening",
            WelcomeBack = "npc.greeting.welcome_back", EnjoyWalk = "npc.greeting.enjoy_walk", Goodbye = "npc.greeting.goodbye";

        private readonly GreetingRules _rules;
        private readonly HashSet<string> _met = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _present = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _nextAllowed = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _lastWords = new Dictionary<string, string>(StringComparer.Ordinal);
        private float _silenceUntil = float.NegativeInfinity;

        public GreetingDirector(GreetingRules rules) => _rules = rules ?? throw new ArgumentNullException(nameof(rules));

        public bool Enabled { get; set; } = true;

        public bool HasMet(string resident) => _met.Contains(resident);

        /// <summary>The words this resident says now, or null to stay silent.</summary>
        public string Consider(string resident, GreetingContext context, float now)
        {
            if (context.Distance > _rules.ForgetDistance) _present.Remove(resident);
            if (!Enabled || context.Busy || !context.Visible || context.Distance > _rules.Distance) return null;
            if (_present.Contains(resident) || now < _silenceUntil) return null;
            if (_nextAllowed.TryGetValue(resident, out float allowed) && now < allowed) return null;

            string words = Choose(resident, context.Hour);
            _present.Add(resident);
            _met.Add(resident);
            _lastWords[resident] = words;
            _nextAllowed[resident] = now + _rules.PersonalCooldown;
            _silenceUntil = now + _rules.SharedCooldown;
            return words;
        }

        /// <summary>
        /// The player waved first: the resident answers whatever its own cooldown, but never over somebody else's words.
        /// </summary>
        public string Answer(string resident, float now)
        {
            if (!Enabled || now < _silenceUntil) return null;
            string words = Choose(resident, 12);
            _present.Add(resident);
            _met.Add(resident);
            _lastWords[resident] = words;
            _nextAllowed[resident] = now + _rules.PersonalCooldown;
            _silenceUntil = now + _rules.SharedCooldown;
            return words;
        }

        private string Choose(string resident, int hour)
        {
            if (_met.Contains(resident))
                return _lastWords.TryGetValue(resident, out string last) && last == WelcomeBack ? EnjoyWalk : WelcomeBack;
            if (hour >= 5 && hour < 11) return GoodMorning;
            if (hour >= 18 || hour < 5) return GoodEvening;
            return Hello;
        }

        public void WriteTo(SaveData data) => data.MetResidents = _met.OrderBy(r => r, StringComparer.Ordinal).ToArray();

        public void ReadFrom(SaveData data)
        {
            _met.Clear();
            foreach (string resident in data.MetResidents ?? Array.Empty<string>())
                if (!string.IsNullOrWhiteSpace(resident)) _met.Add(resident);
        }
    }
}
