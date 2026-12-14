using System.Collections.Generic;
using UnityEngine;

namespace Aetherforge.Character
{
    public enum Expression { Smile, Surprise, Curious }

    /// <summary>
    /// Blinks and brief expressions on top of the chosen face. They are separate blend shapes, so the face shape and
    /// proportions chosen in the creator are never altered. Does nothing while the head is not on screen.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class CharacterFace : MonoBehaviour
    {
        private const float BlinkDuration = 0.16f;
        private static readonly string[] Keys = { "Blink", "Smile", "Surprise", "Curious" };

        [SerializeField] private CharacterView _view;

        // For every visible part of the face, the index of each key (-1 when the part lacks it).
        private readonly List<(SkinnedMeshRenderer part, int[] keys)> _parts = new List<(SkinnedMeshRenderer, int[])>();
        private readonly float[] _weights = new float[4], _targets = new float[4];
        private float _nextBlink, _blinkTime = -1f, _expressionUntil;
        private SkinnedMeshRenderer _head;

        private void OnEnable()
        {
            _view.Applied += Collect;
            Collect();
            _nextBlink = Time.time + Random.Range(1f, 4f);
        }

        private void OnDisable() => _view.Applied -= Collect;

        /// <summary>Holds an expression for a few seconds, then lets it fade.</summary>
        public void Show(Expression expression, float seconds)
        {
            for (int i = 1; i < _targets.Length; i++) _targets[i] = 0f;
            _targets[1 + (int)expression] = expression == Expression.Smile ? 80f : 70f;
            _expressionUntil = Time.time + seconds;
        }

        /// <summary>The weights in use, for verification: blink, smile, surprise, curious.</summary>
        public float Weight(int key) => _weights[key];

        private void Collect()
        {
            _parts.Clear();
            _head = null;
            if (_view.Body == null) return;
            foreach (SkinnedMeshRenderer part in _view.Body.Parts)
            {
                if (!part.enabled || part.sharedMesh == null || part.sharedMesh.blendShapeCount == 0) continue;
                var keys = new int[Keys.Length];
                bool any = false;
                for (int k = 0; k < Keys.Length; k++)
                {
                    keys[k] = part.sharedMesh.GetBlendShapeIndex(Keys[k]);
                    any |= keys[k] >= 0;
                }
                if (!any) continue;
                _parts.Add((part, keys));
                if (part.name == "Skin_Head") _head = part;
            }
        }

        private void LateUpdate()
        {
            if (_head == null || !_head.isVisible || Time.deltaTime <= 0f) return;
            if (Time.time >= _expressionUntil)
                for (int i = 1; i < _targets.Length; i++) _targets[i] = 0f;

            // A blink: quick close, slower open, every 2.5 to 6 seconds, sometimes twice.
            if (_blinkTime < 0f && Time.time >= _nextBlink) _blinkTime = 0f;
            if (_blinkTime >= 0f)
            {
                _blinkTime += Time.deltaTime;
                float t = _blinkTime / BlinkDuration;
                _weights[0] = 100f * (t < 0.4f ? t / 0.4f : Mathf.Clamp01(1f - (t - 0.4f) / 0.6f));
                if (t >= 1f)
                {
                    _blinkTime = -1f;
                    _weights[0] = 0f;
                    _nextBlink = Time.time + (Random.value < 0.15f ? 0.25f : Random.Range(2.5f, 6f));
                }
            }
            for (int i = 1; i < _weights.Length; i++) _weights[i] = Mathf.MoveTowards(_weights[i], _targets[i], Time.deltaTime * 260f);

            foreach ((SkinnedMeshRenderer part, int[] keys) in _parts)
                for (int k = 0; k < keys.Length; k++)
                    if (keys[k] >= 0) part.SetBlendShapeWeight(keys[k], _weights[k]);
        }
    }
}
