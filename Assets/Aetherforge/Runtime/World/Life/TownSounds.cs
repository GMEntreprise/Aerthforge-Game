using System;
using System.Collections;
using System.Linq;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Life;
using Aetherforge.Domain.World;
using Aetherforge.Flow;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// The sounds of the town that come from somewhere (phase 1.4E): the belfry rings at its hours, from the tower;
    /// the inn's musician plays in the evening while seated, heard through the walls from outside, and the music
    /// softens while someone speaks to the player. One music source for the inn.
    /// </summary>
    public sealed class TownSounds : MonoBehaviour
    {
        [SerializeField] private AudioSource _bell;
        [SerializeField] private AudioSource _music;
        [SerializeField] private AudioLowPassFilter _wall;
        [SerializeField] private AudioClip[] _tunes;
        /// <summary>The inn's room, in its own frame: the listener inside hears the music without the wall.</summary>
        [SerializeField] private Transform _room;
        [SerializeField] private Vector3 _roomHalfSize = new Vector3(3.9f, 3f, 4.9f);
        [SerializeField] private Transform _listener;
        [SerializeField] private InnService _inn;
        [SerializeField] private GameFlow _flow;

        private Repertoire _repertoire;
        private float _nextCheck;
        private string _playing;
        private float _musicVolume;

        private static GameContext Game => GameContext.Current;
        public int Rings { get; private set; }
        public string Playing => _playing;

        private void Start()
        {
            _repertoire = new Repertoire(_tunes.Select(t => new Tune(t.name, t.length)), new System.Random(Game.State.Clock.Day));
            _musicVolume = _music.volume;
            _music.volume = 0f;
        }

        /// <summary>Local date and time of the world: the Mac's clock in the game, the world clock in tests.</summary>
        /// <remarks>The hour always comes from the world clock, which follows the Mac in the game; only the date does not.</remarks>
        public static DateTime LocalNow(WorldClock clock) =>
            (clock.RealTime != null ? clock.RealTime().Date : new DateTime(2026, 1, 1).AddDays(clock.Day - 1)).AddMinutes(clock.MinuteOfDay);

        private void Update()
        {
            WorldClock clock = Game.State.Clock;
            // Game time: nothing rings or changes while the game is paused.
            if (Time.time >= _nextCheck)
            {
                _nextCheck = Time.time + 0.5f;
                int? hour = Game.State.Life.Bells.Check(LocalNow(clock));
                if (hour.HasValue) StartCoroutine(Ring(hour.Value % 12 == 0 ? 12 : hour.Value % 12));
                Music(clock);
            }
            // Through the inn's walls the music is muffled; it softens while someone talks to the player.
            bool inside = _room != null && _listener != null && Inside(_room.InverseTransformPoint(_listener.position));
            _wall.cutoffFrequency = Mathf.MoveTowards(_wall.cutoffFrequency, inside ? 22000f : 900f, 40000f * Time.unscaledDeltaTime);
            bool speaking = _flow != null && _flow.Mode == GameMode.Dialogue;
            float target = _playing != null ? _musicVolume * (speaking ? 0.35f : 1f) : 0f;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * 0.5f);
            if (_music.volume <= 0f && _playing == null && _music.isPlaying) _music.Stop();
        }

        private bool Inside(Vector3 local) => Mathf.Abs(local.x) < _roomHalfSize.x && local.y > -0.5f && local.y < _roomHalfSize.y && Mathf.Abs(local.z) < _roomHalfSize.z;

        private void Music(WorldClock clock)
        {
            string tune = _inn != null && _inn.MusicianIsPlaying ? _repertoire.Playing(clock.Hour, (clock.MinuteOfDay - Repertoire.From * 60f) * 60f) : null;
            if (tune == _playing) return;
            _playing = tune;
            if (tune == null) return;
            _music.clip = _tunes.First(t => t.name == tune);
            _music.time = 0f;
            _music.Play();
        }

        /// <summary>The hour's strokes, a few seconds apart, at the volume chosen for the bells.</summary>
        private IEnumerator Ring(int strokes)
        {
            Rings++;
            for (int i = 0; i < strokes; i++)
            {
                _bell.PlayOneShot(_bell.clip, Game.Settings[SettingId.BellVolume]);
                yield return new WaitForSeconds(2.2f);
            }
        }
    }
}
