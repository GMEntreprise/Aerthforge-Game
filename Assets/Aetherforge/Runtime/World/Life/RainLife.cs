using System.Collections.Generic;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Life;
using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World.Life
{
    /// <summary>
    /// What the rain changes in town (phase 1.4F): residents book a place under a real shelter and wait for a long
    /// enough lull before going back to their day; the player's clothes get wet where they are exposed and dry under a
    /// roof; boots leave prints where the ground keeps them (mud in the rain, wet soles on stone after the river).
    /// Everything is decided by the shared rules of the game state; this component only applies them.
    /// </summary>
    public sealed class RainLife : MonoBehaviour
    {
        [SerializeField] private VillageLife _village;
        [SerializeField] private Transform[] _shelters;
        [SerializeField] private int[] _capacities;
        [SerializeField] private Transform _player;
        [SerializeField] private Material _print;
        [SerializeField] private LayerMask _roofs = 1;
        [SerializeField] private float _waterLevel = -0.5f;
        [SerializeField] private int _prints = 48;

        private BodyPlacement _playerBody;
        private readonly Lull _lull = new Lull(60f);
        private readonly Footprints _feet = new Footprints();
        private Trail _trail;
        private readonly Queue<(Transform quad, float at)> _quads = new Queue<(Transform, float)>();
        private bool _sheltering;
        private float _nextUpdate;

        private static GameContext Game => GameContext.Current;
        private TownLife Life => Game.State.Life;

        /// <summary>0 dry, 1 full rain, blending with the weather's transitions.</summary>
        public float Rain
        {
            get
            {
                WeatherState w = Game.State.Weather;
                float now = w.Current == Weather.LightRain ? 1f : 0f, next = w.Next == Weather.LightRain ? 1f : 0f;
                return Mathf.Lerp(now, next, w.Blend);
            }
        }

        public bool Sheltering => _sheltering;
        public int PrintCount => _quads.Count;

        private void Start()
        {
            for (int i = 0; i < _shelters.Length; i++)
                Life.Shelters.Add(_shelters[i].name, _capacities[i], _shelters[i].position.x, _shelters[i].position.z);
            _trail = new Trail(_prints);
        }

        private void OnDestroy()
        {
            if (_playerBody != null) _playerBody.FootPlanted -= OnFootPlanted;
        }

        private void Update()
        {
            // The player's body is assembled at start: listen to its steps as soon as it exists.
            if (_playerBody == null && _player != null && (_playerBody = _player.GetComponentInChildren<BodyPlacement>()) != null)
                _playerBody.FootPlanted += OnFootPlanted;
            if (Time.time < _nextUpdate) return;
            float elapsed = 0.5f + (Time.time - _nextUpdate);
            _nextUpdate = Time.time + 0.5f;
            bool raining = Rain > 0.5f;
            Residents(raining, Mathf.Min(elapsed, 2f));
            Clothes(raining, Mathf.Min(elapsed, 2f));
            Life.Firewood.Weather(raining, Mathf.Min(elapsed, 2f));
            Life.Firewood.Regrow(Game.State.Clock.Day);
            FadePrints(raining);
        }

        // ------------------------------------------------------------ residents

        private void Residents(bool raining, float seconds)
        {
            bool over = _lull.Update(raining, seconds);
            // Those who reached an indoor shelter go in, out of sight; they come out again after the rain.
            if (_sheltering)
                foreach (VillageResident r in _village.Residents)
                {
                    string booked = r != null ? Life.Shelters.Of(r.Id) : null;
                    if (booked == null || !booked.StartsWith("shelter.inside.") || r.IsHidden) continue;
                    Vector3 door = _shelters.First(s => s.name == booked).position;
                    if ((r.transform.position - door).sqrMagnitude < 1.2f * 1.2f) r.GoIndoors(true);
                }
            if (raining && !_sheltering)
            {
                _sheltering = true;
                foreach (VillageResident r in _village.Residents)
                {
                    if (r == null || r.IsHidden || r.IsSeated) continue;
                    // Someone who lives nearby just goes home; the others book the nearest shelter with room.
                    string shelter = Life.Shelters.Book(r.Id, r.transform.position.x, r.transform.position.z,
                        id => r.CanWalkTo(_shelters.First(s => s.name == id).position));
                    if (shelter == null) continue;
                    Transform place = _shelters.First(s => s.name == shelter);
                    int slot = Life.Shelters.Occupancy(shelter) - 1;
                    bool indoors = shelter.StartsWith("shelter.inside.");
                    r.Shelter(indoors ? place.position : place.position + Quaternion.Euler(0f, 70f * slot, 0f) * place.right * 0.55f * Mathf.Min(slot, 1));
                }
            }
            else if (_sheltering && over)
            {
                _sheltering = false;
                foreach (VillageResident r in _village.Residents)
                {
                    if (r == null) continue;
                    Life.Shelters.Release(r.Id);
                    r.GoIndoors(false);
                    r.Shelter(null);
                }
            }
        }

        // ------------------------------------------------------------ clothes

        private void Clothes(bool raining, float seconds)
        {
            if (_player == null) return;
            bool roof = Physics.Raycast(_player.position + Vector3.up * 1.9f, Vector3.up, 30f, _roofs, QueryTriggerInteraction.Ignore);
            bool wading = _player.position.y < _waterLevel + 0.05f;
            bool swimming = _player.position.y < _waterLevel - 0.9f;
            EquipmentState worn = Game.State.Equipment;
            foreach (EquipmentSlot slot in (EquipmentSlot[])System.Enum.GetValues(typeof(EquipmentSlot)))
            {
                InventoryStack item = worn[slot];
                if (item.IsEmpty || item.Instance == null) continue;
                ClothPart part = Part(slot);
                Exposure exposure = swimming ? Exposure.Swimming : wading && (part == ClothPart.Feet || part == ClothPart.Legs) ? Exposure.Wading
                    : raining && !roof ? Exposure.Rain : Exposure.Sheltered;
                if (exposure == Exposure.Sheltered)
                    Life.Wetness.Dry(item.Instance, seconds, new DryingWeather { Sun = raining || roof ? 0f : Mathf.Clamp01(Game.State.Clock.SunElevation / 40f), Wind = 0.3f });
                else Life.Wetness.Expose(item.Instance, part, exposure, seconds);
            }
        }

        public static ClothPart Part(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Head: return ClothPart.Head;
                case EquipmentSlot.Legs: return ClothPart.Legs;
                case EquipmentSlot.Feet: return ClothPart.Feet;
                case EquipmentSlot.Hands: return ClothPart.Hands;
                case EquipmentSlot.Back: return ClothPart.Back;
                default: return ClothPart.Torso;
            }
        }

        /// <summary>How wet the player's garment in this slot is, for the clothes' look (0 to 1).</summary>
        public float WetnessOf(EquipmentSlot slot)
        {
            InventoryStack item = Game.State.Equipment[slot];
            return item.IsEmpty || item.Instance == null ? 0f : Life.Wetness[item.Instance];
        }

        // ------------------------------------------------------------ footprints

        private void OnFootPlanted(int foot, Collider surface)
        {
            if (_player == null || _print == null) return;
            Animator body = _playerBody.GetComponentInParent<Animator>() ?? _playerBody.GetComponentInChildren<Animator>();
            Transform sole = body != null ? body.GetBoneTransform(foot == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot) : null;
            Vector3 at = sole != null ? sole.position : _player.position;
            bool inWater = at.y < _waterLevel + 0.03f, deep = at.y < _waterLevel - 0.6f;
            PrintKind kind = _feet.Step(GroundOf(surface, at), inWater, deep);
            if (kind == PrintKind.None) return;
            if (!Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore)) return;
            // Walls and steep faces keep no print.
            if (Vector3.Angle(hit.normal, Vector3.up) > 35f) return;
            Transform quad = _trail.Add(hit.point.x, hit.point.z, Time.time) && _quads.Count > 0 ? _quads.Dequeue().quad : NewPrint();
            quad.gameObject.SetActive(true);
            quad.SetPositionAndRotation(hit.point + hit.normal * 0.012f, Quaternion.LookRotation(Vector3.ProjectOnPlane(_player.forward, hit.normal), hit.normal) * Quaternion.Euler(90f, 0f, 0f));
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", kind == PrintKind.Mud ? new Color(0.18f, 0.12f, 0.07f, 0.55f) : new Color(0.05f, 0.05f, 0.06f, 0.35f));
            quad.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            _quads.Enqueue((quad, Time.time));
        }

        private Transform NewPrint()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.name = "Footprint";
            quad.transform.SetParent(transform, false);
            quad.transform.localScale = new Vector3(0.11f, 0.27f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _print;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad.transform;
        }

        private void FadePrints(bool raining)
        {
            _trail.Expire(Time.time, raining);
            while (_quads.Count > _trail.Count)
            {
                (Transform quad, _) = _quads.Dequeue();
                if (quad) quad.gameObject.SetActive(false);
            }
        }

        private Ground GroundOf(Collider surface, Vector3 at)
        {
            if (surface == null) return Ground.Grass;
            if (surface.TryGetComponent(out Audio.SurfaceMarker marker)) return marker.Surface == Audio.GroundSurface.Wood ? Ground.Wood : Ground.Stone;
            if (!surface.TryGetComponent(out Terrain terrain)) return Ground.Stone;
            TerrainData data = terrain.terrainData;
            Vector3 local = at - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.RoundToInt(local.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(local.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < weights.GetLength(2); i++) if (weights[0, 0, i] > weights[0, 0, best]) best = i;
            // Layers of the valley: grass, path, paving, meadow, rock (see TerrainBuilder).
            bool soft = best == 1;
            if (soft) return Rain > 0.3f ? Ground.Mud : Ground.Dirt;
            return best == 2 || best == 4 ? Ground.Stone : Ground.Grass;
        }
    }
}
