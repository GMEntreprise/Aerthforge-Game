using UnityEngine;

namespace Aetherforge.Audio
{
    /// <summary>Slides one emitter along the stream so that it always sounds from its nearest bank.</summary>
    public sealed class StreamAudioFollower : MonoBehaviour
    {
        [SerializeField] private Transform _listener;
        [SerializeField] private Vector3[] _course;

        private void LateUpdate()
        {
            Vector3 ear = _listener.position, best = transform.position;
            float bestDistance = float.MaxValue;
            for (int i = 0; i + 1 < _course.Length; i++)
            {
                Vector3 edge = _course[i + 1] - _course[i];
                Vector3 point = _course[i] + edge * Mathf.Clamp01(Vector3.Dot(ear - _course[i], edge) / edge.sqrMagnitude);
                float distance = (point - ear).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = point;
            }
            transform.position = best;
        }
    }
}
