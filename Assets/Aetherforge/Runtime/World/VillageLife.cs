using System;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.World;
using Aetherforge.Flow;
using Aetherforge.Interaction;
using Aetherforge.Presentation;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>
    /// Runs the residents: a few decisions a second near the player, one a second further away, spread over frames.
    /// Greetings are decided by the game's <see cref="GreetingDirector"/>, so only one resident speaks at a time.
    /// </summary>
    public sealed class VillageLife : MonoBehaviour
    {
        private const float NearDistance = 22f, HearDistance = 14f;

        [SerializeField] private VillageResident[] _residents;
        [SerializeField] private Transform _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameFlow _flow;
        [SerializeField] private GameHud _hud;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private VoiceCatalog _voices;

        private readonly Plane[] _view = new Plane[6];
        private float[] _nextDecision, _sinceDecision;
        private int _cursor;

        public VillageResident[] Residents => _residents;
        /// <summary>Hour of the day used by routines and greetings until the world clock provides it.</summary>
        public Func<int> Hour { get; set; } = () => 12;

        private static GameContext Game => GameContext.Current;

        private const float ChatSeconds = 2.6f;
        private float _nextChatScan;

        private void Start()
        {
            // Everyone in the village knows everyone else; travellers are strangers.
            for (int a = 0; a < _residents.Length; a++)
                for (int b = a + 1; b < _residents.Length; b++)
                    Game.State.Life.Conversations.Know(_residents[a].Id, _residents[b].Id);
            Hour = () => Game.State.Clock.Hour;
            _nextDecision = new float[_residents.Length];
            _sinceDecision = new float[_residents.Length];
            for (int i = 0; i < _residents.Length; i++) _nextDecision[i] = Time.time + 0.05f * i;
        }

        private void OnEnable()
        {
            _interactor.Greeted += OnPlayerGreeted;
            Door.Knocked += OnKnocked;
        }

        private void OnDisable()
        {
            _interactor.Greeted -= OnPlayerGreeted;
            Door.Knocked -= OnKnocked;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f || _nextDecision == null) return;
            GreetingDirector director = Game.State.Greetings;
            director.Enabled = Game.Settings.IsOn(SettingId.ResidentGreetings);
            bool exploring = _flow.Mode == GameMode.Exploring;
            Vector3 player = _player.position, eyes = player + Vector3.up * 1.45f;
            if (_camera != null) GeometryUtility.CalculateFrustumPlanes(_camera, _view);
            int hour = Hour();

            if (Time.time >= _nextChatScan)
            {
                _nextChatScan = Time.time + 0.5f;
                Chats(eyes);
            }

            for (int i = 0; i < _residents.Length; i++)
            {
                VillageResident resident = _residents[i];
                if (!resident || !resident.isActiveAndEnabled) continue;
                float distance = Vector3.Distance(resident.transform.position, player);
                bool near = distance < NearDistance;
                bool seen = _camera != null && GeometryUtility.TestPlanesAABB(_view, new Bounds(resident.transform.position + Vector3.up, new Vector3(1f, 2f, 1f)));
                _sinceDecision[i] += Time.deltaTime;
                // Near: every frame. Far: in one larger step at each decision, unseen and without animation detail.
                if (near) resident.Animate(Time.deltaTime, player, true, seen);
                if (Time.time < _nextDecision[i]) continue;
                float elapsed = _sinceDecision[i];
                _sinceDecision[i] = 0f;
                _nextDecision[i] = Time.time + (near ? 0.16f : 1f);
                if (!near) resident.Animate(elapsed, player, false, seen);
                resident.Decide(elapsed, hour);

                if (!exploring || distance > HearDistance) continue;
                var context = new GreetingContext
                {
                    Distance = distance,
                    Visible = resident.IsVisibleFrom(eyes),
                    Busy = resident.IsTalking || _interactor.IsBusy && !_interactor.IsSeated,
                    Hour = hour
                };
                string words = director.Consider(resident.Id, context, Time.time);
                if (words == null) continue;
                resident.Greet();
                Speak(resident, words);
            }
        }

        /// <summary>
        /// Residents who meet talk to each other (phase 1.4E), whether or not the player is there: the shared
        /// <see cref="Conversations"/> decides who starts, what is said and when it ends. Lines are shown only to a
        /// player close enough to hear them.
        /// </summary>
        private void Chats(Vector3 eyes)
        {
            Domain.Life.Conversations talk = Game.State.Life.Conversations;
            for (int a = 0; a < _residents.Length; a++)
            {
                VillageResident first = _residents[a];
                if (!first || first.IsHidden || first.IsTalking) continue;
                for (int b = 0; b < _residents.Length; b++)
                {
                    VillageResident second = _residents[b];
                    if (a == b || !second || second.IsHidden || second.IsTalking) continue;
                    if ((first.transform.position - second.transform.position).sqrMagnitude > Domain.Life.Conversations.Reach * Domain.Life.Conversations.Reach) continue;
                    if (Physics.Linecast(first.FocusPoint, second.FocusPoint, 1 | LayerMask.GetMask("Props"), QueryTriggerInteraction.Ignore)) continue;
                    Domain.Life.Chat chat = talk.Consider(Neighbour(first), Neighbour(second), Time.time, fact => Game.State.Life.Events.Contains(fact));
                    if (chat == null) continue;
                    StartCoroutine(Run(chat, first, second, eyes));
                    break;
                }
            }
        }

        private static Domain.Life.Neighbour Neighbour(VillageResident r) =>
            new Domain.Life.Neighbour { Id = r.Id, X = r.transform.position.x, Z = r.transform.position.z };

        private System.Collections.IEnumerator Run(Domain.Life.Chat chat, VillageResident first, VillageResident second, Vector3 eyes)
        {
            float duration = ChatSeconds * chat.Lines.Count + 0.6f;
            first.TalkWith(second, duration);
            second.TalkWith(first, duration);
            if (chat.Topic == null) first.Greet();
            foreach (Domain.Life.ChatLine line in chat.Lines)
            {
                VillageResident speaker = line.Speaker == first.Id ? first : second;
                if (!speaker || speaker.IsHidden) break;
                bool heard = Vector3.Distance(speaker.transform.position, _player.position) < 9f && speaker.IsVisibleFrom(_player.position + Vector3.up * 1.45f);
                if (heard && chat.Topic != null) Speak(speaker, line.Key);
                yield return new WaitForSeconds(ChatSeconds);
            }
            Game.State.Life.Conversations.End(chat);
        }

        private void OnPlayerGreeted()
        {
            VillageResident closest = null;
            float best = 7f;
            Vector3 eyes = _player.position + Vector3.up * 1.45f;
            foreach (VillageResident resident in _residents)
            {
                if (!resident || resident.IsHidden) continue;
                float distance = Vector3.Distance(resident.transform.position, _player.position);
                if (distance < best && resident.IsVisibleFrom(eyes))
                {
                    best = distance;
                    closest = resident;
                }
            }
            if (closest == null) return;
            string words = Game.State.Greetings.Answer(closest.Id, Time.time);
            if (words == null) return;
            closest.Greet();
            Speak(closest, words);
        }

        private void OnKnocked(Door door)
        {
            foreach (VillageResident resident in _residents)
            {
                if (resident == null || resident.HomeDoor != door.Id || !resident.AnswerDoor()) continue;
                Speak(resident, "npc.knock.answer");
                door.OpenFromInside();
                return;
            }
            _hud.Say(string.Empty, Game.Texts.Get("npc.knock.nobody"));
        }

        /// <summary>Subtitle in the chosen language, and the recorded voice of that language when it exists.</summary>
        private void Speak(VillageResident resident, string key)
        {
            if (Game.Settings.IsOn(SettingId.Subtitles)) _hud.Say(Game.Texts.Get(resident.NameKey), Game.Texts.Get(key));
            if (_voices != null)
                resident.Say(_voices.Find(resident.Id, Game.Settings.Index(SettingId.Language), key));
        }
    }
}
