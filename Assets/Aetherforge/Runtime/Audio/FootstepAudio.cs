using Aetherforge.Character;
using UnityEngine;

namespace Aetherforge.Audio
{
    /// <summary>Plays footsteps from travelled distance, matched to the ground under the player.</summary>
    public sealed class FootstepAudio : MonoBehaviour
    {
        // Order of the terrain layers: grass, dirt, cobble, forest floor, rock.
        private static readonly GroundSurface[] TerrainSurfaces = { GroundSurface.Grass, GroundSurface.Dirt, GroundSurface.Stone, GroundSurface.Grass, GroundSurface.Stone };

        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private AudioSource _source;
        [SerializeField] private SoundBank _bank;
        [SerializeField] private LayerMask _groundLayers = 1;
        [SerializeField] private float _walkStride = 0.75f;
        [SerializeField] private float _runStride = 1.45f;

        private float _distance;
        private int _last = -1;

        private void OnEnable() => _motor.Landed += OnLanded;
        private void OnDisable() => _motor.Landed -= OnLanded;

        private void Update()
        {
            if (!_motor.IsGrounded || _motor.Speed < 0.3f)
            {
                _distance = 0f;
                return;
            }
            _distance += _motor.Speed * Time.deltaTime;
            float effort = Mathf.InverseLerp(_motor.Settings.WalkSpeed, _motor.Settings.SprintSpeed, _motor.Speed);
            if (_distance < Mathf.Lerp(_walkStride, _runStride * 1.25f, effort)) return;
            _distance = 0f;
            Play(Mathf.Lerp(0.35f, 0.75f, effort));
        }

        private void OnLanded(float impact)
        {
            if (impact > 3f) Play(Mathf.Clamp01(0.5f + impact * 0.05f));
        }

        private void Play(float volume)
        {
            AudioClip[] clips = _bank.StepsFor(SurfaceBelow());
            int index = Random.Range(0, clips.Length - 1);
            if (index >= _last) index++;
            _last = index = Mathf.Min(index, clips.Length - 1);
            _source.pitch = Random.Range(0.92f, 1.08f);
            _source.PlayOneShot(clips[index], volume * Random.Range(0.85f, 1f));
        }

        private GroundSurface SurfaceBelow()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1f, _groundLayers, QueryTriggerInteraction.Ignore)) return GroundSurface.Grass;
            if (hit.collider.TryGetComponent(out SurfaceMarker marker)) return marker.Surface;
            if (!hit.collider.TryGetComponent(out Terrain terrain)) return GroundSurface.Stone;

            TerrainData data = terrain.terrainData;
            Vector3 local = hit.point - terrain.transform.position;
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
