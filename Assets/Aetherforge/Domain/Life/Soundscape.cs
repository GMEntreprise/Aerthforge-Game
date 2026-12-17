using System;
using System.Collections.Generic;
using System.Linq;

namespace Aetherforge.Domain.Life
{
    /// <summary>
    /// The bells of a town's belfry (phase 1.4E): set hours, local time of the Mac. One ring per date, place and hour,
    /// only within the first minutes of the hour: no burst of missed rings after sleep, no second ring when the clock
    /// goes back or an hour repeats.
    /// </summary>
    public sealed class Belfry
    {
        public const int WindowMinutes = 2;

        private readonly string _place;
        private readonly int[] _hours;
        private readonly HashSet<string> _rung = new HashSet<string>(StringComparer.Ordinal);

        public Belfry(string place, IEnumerable<int> hours)
        {
            _place = place;
            _hours = hours.OrderBy(h => h).ToArray();
        }

        public IReadOnlyList<int> Hours => _hours;

        /// <summary>The hour to ring now, once; null otherwise.</summary>
        public int? Check(DateTime local)
        {
            if (!_hours.Contains(local.Hour) || local.Minute >= WindowMinutes) return null;
            string key = _place + "|" + local.ToString("yyyy-MM-dd") + "|" + local.Hour;
            if (!_rung.Add(key)) return null;
            // Forget rings older than a few days.
            if (_rung.Count > 64) _rung.RemoveWhere(k => string.CompareOrdinal(k.Split('|')[1], local.AddDays(-3).ToString("yyyy-MM-dd")) < 0);
            return local.Hour;
        }
    }

    /// <summary>What a conversation needs to know about a resident nearby.</summary>
    public struct Neighbour
    {
        public string Id, Role;
        public float X, Z;
        /// <summary>Busy with a task that cannot stop (cooking, carrying a load across the square).</summary>
        public bool Busy;
        /// <summary>Both hands on a tray or a jar: a nod is all one can do.</summary>
        public bool HandsFull;
    }

    public readonly struct ChatLine
    {
        public ChatLine(string speaker, string key)
        {
            Speaker = speaker;
            Key = key;
        }

        public string Speaker { get; }
        public string Key { get; }
    }

    public sealed class Chat
    {
        internal Chat(string initiator, string responder, string topic, IReadOnlyList<ChatLine> lines)
        {
            Initiator = initiator;
            Responder = responder;
            Topic = topic;
            Lines = lines;
        }

        public string Initiator { get; }
        public string Responder { get; }
        /// <summary>Null for a mere nod.</summary>
        public string Topic { get; }
        public IReadOnlyList<ChatLine> Lines { get; }
        public bool Ended { get; internal set; }
    }

    /// <summary>
    /// Spontaneous conversations between residents (phases 1.4E and 1.7F), whether or not the player is there. One
    /// initiator, one conversation per participant, turns of speech, an end. Strangers and busy hands only nod. A pair
    /// remembers its recent greetings and the topics already discussed. A topic tied to an event is raised only once
    /// that event really happened.
    /// </summary>
    public sealed class Conversations
    {
        public const float Reach = 3f, Cooldown = 120f;

        /// <summary>Topic, the fact it needs (null for none), and its two lines.</summary>
        public static readonly (string topic, string fact)[] Topics =
        {
            ("weather", null), ("bread", null), ("bridge", null), ("fishing", null),
            ("convoy_lanterns", "event.convoy_before_rain"),
            ("horse_brushed", "event.horse_brushed")
        };

        private readonly Random _random;
        private readonly HashSet<(string, string)> _acquainted = new HashSet<(string, string)>();
        private readonly Dictionary<(string, string), float> _greeted = new Dictionary<(string, string), float>();
        private readonly Dictionary<(string, string), HashSet<string>> _discussed = new Dictionary<(string, string), HashSet<string>>();
        private readonly Dictionary<string, Chat> _talking = new Dictionary<string, Chat>(StringComparer.Ordinal);

        public Conversations(Random random) => _random = random;

        private static (string, string) Pair(string a, string b) => string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);

        public void Know(string a, string b) => _acquainted.Add(Pair(a, b));
        public bool IsTalking(string id) => _talking.ContainsKey(id);
        public Chat ChatOf(string id) => _talking.TryGetValue(id, out Chat chat) ? chat : null;

        /// <summary>The first resident noticed the second: a conversation, a nod, or nothing.</summary>
        public Chat Consider(Neighbour initiator, Neighbour other, float now, Func<string, bool> facts)
        {
            if (initiator.Id == other.Id || IsTalking(initiator.Id) || IsTalking(other.Id) || initiator.Busy || other.Busy) return null;
            float dx = initiator.X - other.X, dz = initiator.Z - other.Z;
            if (dx * dx + dz * dz > Reach * Reach) return null;
            (string, string) pair = Pair(initiator.Id, other.Id);
            if (_greeted.TryGetValue(pair, out float at) && now - at < Cooldown) return null;
            _greeted[pair] = now;

            if (!_acquainted.Contains(pair) || initiator.HandsFull || other.HandsFull)
                return Start(new Chat(initiator.Id, other.Id, null, new[] { new ChatLine(initiator.Id, "life.talk.nod") }));

            if (!_discussed.TryGetValue(pair, out HashSet<string> done)) _discussed[pair] = done = new HashSet<string>(StringComparer.Ordinal);
            (string topic, string fact)[] open = Topics.Where(t => !done.Contains(t.topic) && (t.fact == null || facts(t.fact))).ToArray();
            if (open.Length == 0) return Start(new Chat(initiator.Id, other.Id, null, new[] { new ChatLine(initiator.Id, "life.talk.nod") }));
            string chosen = open[_random.Next(open.Length)].topic;
            return Start(new Chat(initiator.Id, other.Id, chosen, new[]
            {
                new ChatLine(initiator.Id, "life.talk." + chosen + ".ask"),
                new ChatLine(other.Id, "life.talk." + chosen + ".answer")
            }));
        }

        private Chat Start(Chat chat)
        {
            _talking[chat.Initiator] = chat;
            _talking[chat.Responder] = chat;
            return chat;
        }

        public void End(Chat chat)
        {
            if (chat == null || chat.Ended) return;
            chat.Ended = true;
            if (_talking.TryGetValue(chat.Initiator, out Chat a) && a == chat) _talking.Remove(chat.Initiator);
            if (_talking.TryGetValue(chat.Responder, out Chat b) && b == chat) _talking.Remove(chat.Responder);
            if (chat.Topic != null && _discussed.TryGetValue(Pair(chat.Initiator, chat.Responder), out HashSet<string> done)) done.Add(chat.Topic);
        }

        /// <summary>A participant walks away, falls, is unloaded or is called elsewhere: the conversation ends for both.</summary>
        public void Leave(string id) => End(ChatOf(id));
    }

    public readonly struct Tune
    {
        public Tune(string id, float seconds)
        {
            Id = id;
            Seconds = seconds;
        }

        public string Id { get; }
        public float Seconds { get; }
    }

    /// <summary>The inn musician's evening (phase 1.4E): tunes in a shuffled order with pauses between, from 18 h to closing.</summary>
    public sealed class Repertoire
    {
        public const int From = 18, Until = 23;
        public const float PauseSeconds = 20f;

        private readonly Tune[] _order;

        public Repertoire(IEnumerable<Tune> tunes, Random random) => _order = tunes.OrderBy(_ => random.Next()).ToArray();

        /// <summary>The tune heard at this hour, so many seconds into the evening's set; null in a pause or outside the evening.</summary>
        public string Playing(int hour, float seconds)
        {
            if (hour < From || hour >= Until || _order.Length == 0) return null;
            float cycle = _order.Sum(t => t.Seconds + PauseSeconds);
            float t = seconds % cycle;
            foreach (Tune tune in _order)
            {
                if (t < tune.Seconds) return tune.Id;
                t -= tune.Seconds;
                if (t < PauseSeconds) return null;
                t -= PauseSeconds;
            }
            return null;
        }
    }
}
