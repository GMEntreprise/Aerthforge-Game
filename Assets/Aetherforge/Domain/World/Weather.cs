using System;
using Aetherforge.Domain.Persistence;

namespace Aetherforge.Domain.World
{
    public enum Weather { Clear, Cloudy, LightFog, LightRain }

    /// <summary>
    /// The weather of the valley: a spell of one kind, then a slow blend into the next. Rain only ever comes after
    /// clouds, and clears into clouds again.
    /// </summary>
    public sealed class WeatherState
    {
        public const float TransitionSeconds = 25f;

        private static readonly Weather[][] Following =
        {
            new[] { Weather.Clear, Weather.Cloudy, Weather.LightFog },
            new[] { Weather.Clear, Weather.LightRain, Weather.LightFog, Weather.Cloudy },
            new[] { Weather.Clear, Weather.Cloudy },
            new[] { Weather.Cloudy }
        };

        private readonly Random _random;
        private readonly float _minSpell, _maxSpell;
        private float _left;

        public WeatherState(Random random, float minSpell = 240f, float maxSpell = 600f)
        {
            _random = random;
            _minSpell = minSpell;
            _maxSpell = maxSpell;
            _left = NewSpell();
            Next = Current;
        }

        public Weather Current { get; private set; } = Weather.Clear;
        public Weather Next { get; private set; }
        /// <summary>Progress of the blend from the current weather to the next, 0 when settled.</summary>
        public float Blend { get; private set; }
        public bool Paused { get; set; }

        public event Action<Weather> Changed;

        public void Set(Weather weather)
        {
            Current = Next = weather;
            Blend = 0f;
            _left = NewSpell();
            Changed?.Invoke(weather);
        }

        public void Advance(float seconds)
        {
            if (Paused || !(seconds > 0f)) return;
            if (Next != Current)
            {
                Blend += seconds / TransitionSeconds;
                if (Blend < 1f) return;
                Set(Next);
                return;
            }
            _left -= seconds;
            if (_left > 0f) return;
            Weather[] options = Following[(int)Current];
            Next = options[_random.Next(options.Length)];
            Blend = 0f;
            if (Next == Current) _left = NewSpell();
        }

        private float NewSpell() => _minSpell + (float)_random.NextDouble() * (_maxSpell - _minSpell);

        public void WriteTo(SaveData data) => data.Weather = (int)Current;

        public void ReadFrom(SaveData data) => Set(Enum.IsDefined(typeof(Weather), data.Weather) ? (Weather)data.Weather : Weather.Clear);
    }
}
