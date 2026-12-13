using Aetherforge.Character;
using Aetherforge.Domain.Movement;
using UnityEngine;

namespace Aetherforge.Audio
{
    /// <summary>Plays a footstep when the animation actually plants a foot, matched to the ground and the effort.</summary>
    public sealed class FootstepAudio : MonoBehaviour
    {
        // Order of the terrain layers: grass, dirt, cobble, forest floor, rock.
        private static readonly GroundSurface[] TerrainSurfaces = { GroundSurface.Grass, GroundSurface.Dirt, GroundSurface.Stone, GroundSurface.Grass, GroundSurface.Stone };
        // Two blended cycles can plant the same foot twice within a stride.
        private const float ShortestStep = 0.14f;

        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private CharacterView _view;
        [SerializeField] private AudioSource _source;
        [SerializeField] private SoundBank _bank;
        [SerializeField] private LayerMask _groundLayers = 1;

        private BodyPlacement _placement;
        private float _lastStep = -1f;
        private int _last = -1;

        /// <summary>Number of steps heard so far, for verification.</summary>
        public int Steps { get; private set; }
        public GroundSurface LastSurface { get; private set; }

        private void OnEnable()
        {
            _motor.Landed += OnLanded;
            _view.BodyChanged += Follow;
            if (_view.Body != null) Follow(_view.Body);
        }

        private void OnDisable()
        {
            _motor.Landed -= OnLanded;
            _view.BodyChanged -= Follow;
            if (_placement != null) _placement.FootPlanted -= OnFootPlanted;
        }

        private void Follow(CharacterBody body)
        {
            if (_placement != null) _placement.FootPlanted -= OnFootPlanted;
            _placement = body.GetComponent<BodyPlacement>();
            _placement.FootPlanted += OnFootPlanted;
        }

        private void OnFootPlanted(int foot, Collider surface)
        {
            if (!_motor.IsGrounded || _motor.Speed < 0.3f || Time.time - _lastStep < ShortestStep) return;
            float effort = Mathf.InverseLerp(_motor.Settings.SlowWalkSpeed, _motor.Settings.SprintSpeed, _motor.Speed);
            float volume = _motor.Posture == Posture.Crouching ? 0.14f : Mathf.Lerp(0.26f, 0.75f, effort);
            Play(volume, surface);
        }

        private void OnLanded(float impact)
        {
            if (impact > 3f) Play(Mathf.Clamp01(0.5f + impact * 0.05f), null);
        }

        private void Play(float volume, Collider surface)
        {
            _lastStep = Time.time;
            Steps++;
            LastSurface = SurfaceBelow(surface);
            AudioClip[] clips = _bank.StepsFor(LastSurface);
            int index = Random.Range(0, clips.Length - 1);
            if (index >= _last) index++;
            _last = index = Mathf.Min(index, clips.Length - 1);
            _source.pitch = Random.Range(0.92f, 1.08f);
            _source.PlayOneShot(clips[index], volume * Random.Range(0.85f, 1f));
        }

        private GroundSurface SurfaceBelow(Collider known)
        {
            if (known == null && Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1f, _groundLayers, QueryTriggerInteraction.Ignore)) known = hit.collider;
            if (known == null) return GroundSurface.Grass;
            if (known.TryGetComponent(out SurfaceMarker marker)) return marker.Surface;
            if (!known.TryGetComponent(out Terrain terrain)) return GroundSurface.Stone;

            TerrainData data = terrain.terrainData;
            Vector3 local = transform.position - terrain.transform.position;
            int x = Mathf.Clamp((int)(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp((int)(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < weights.GetLength(2); i++)
                if (weights[0, 0, i] > weights[0, 0, best]) best = i;
            return TerrainSurfaces[best];
        }
    }
}
