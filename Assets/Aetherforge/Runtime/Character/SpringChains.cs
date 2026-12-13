using System;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Light secondary motion for scarf tails, hair and satchel: damped pendulums with a fixed internal step.</summary>
    public sealed class SpringChains : MonoBehaviour
    {
        private const float Step = 1f / 60f;

        [Serializable]
        public sealed class Chain
        {
            public Transform[] Bones;
            [Range(0f, 1f)] public float Stiffness = 0.1f;
            [Range(0f, 1f)] public float Drag = 0.12f;
            public float Gravity = 4f;
            public float Wind = 1f;
            /// <summary>Widest swing away from rest, in degrees: a sudden turn can never push a tail through the body.</summary>
            public float MaxSwing = 55f;
        }

        [Serializable]
        public struct Obstacle
        {
            public Transform Bone;
            public Vector3 Offset;
            public float Radius;
        }

        private struct Link
        {
            public Transform Bone;
            public Quaternion Rest;
            public Vector3 Axis;
            public float Length;
            /// <summary>Away from the body, in the space of the parent bone.</summary>
            public Vector3 Outward;
            public Vector3 Tail, Previous;
        }

        [SerializeField] private Chain[] _chains = Array.Empty<Chain>();
        [SerializeField] private Obstacle[] _obstacles = Array.Empty<Obstacle>();

        private Link[][] _links;
        private Vector3 _last;
        private float _remainder;

        private void Awake()
        {
            _links = new Link[_chains.Length][];
            for (int c = 0; c < _chains.Length; c++)
            {
                Transform[] bones = _chains[c].Bones;
                Vector3 outward = Outward(bones[0]);
                _links[c] = new Link[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    // The last bone has no child: it continues in the direction of its predecessor.
                    Vector3 end = i + 1 < bones.Length ? bones[i + 1].localPosition : i > 0 ? bones[i].localPosition : new Vector3(0f, 0.17f, 0f);
                    _links[c][i] = new Link { Bone = bones[i], Rest = bones[i].localRotation, Axis = end.normalized, Outward = bones[0].parent.InverseTransformDirection(outward), Length = Mathf.Max(0.02f, Vector3.Scale(end, bones[i].lossyScale).magnitude) };
                }
            }
        }

        /// <summary>Horizontal direction from the closest body volume to the chain.</summary>
        private Vector3 Outward(Transform root)
        {
            Vector3 best = Vector3.zero;
            float nearest = float.MaxValue;
            foreach (Obstacle obstacle in _obstacles)
            {
                Vector3 away = root.position - obstacle.Bone.TransformPoint(obstacle.Offset);
                if (Mathf.Abs(away.y) >= nearest) continue;
                nearest = Mathf.Abs(away.y);
                best = Vector3.ProjectOnPlane(away, Vector3.up).normalized;
            }
            return best;
        }

        private void OnEnable() => Settle();

        /// <summary>Brings every chain back to rest, after a teleport or when a body appears.</summary>
        public void Settle()
        {
            _last = transform.position;
            foreach (Link[] chain in _links)
                for (int i = 0; i < chain.Length; i++)
                {
                    chain[i].Bone.localRotation = chain[i].Rest;
                    chain[i].Tail = chain[i].Previous = chain[i].Bone.position + chain[i].Bone.TransformDirection(chain[i].Axis) * chain[i].Length;
                }
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            if ((transform.position - _last).sqrMagnitude > 1f) Settle();
            _last = transform.position;
            _remainder = Mathf.Min(_remainder + Time.deltaTime, Step * 4f);
            int steps = Mathf.FloorToInt(_remainder / Step);
            _remainder -= steps * Step;

            Vector3 wind = WindAt(transform.position);
            for (int c = 0; c < _links.Length; c++)
            {
                for (int i = 0; i < _links[c].Length; i++) _links[c][i].Bone.localRotation = _links[c][i].Rest;
                for (int s = 0; s < steps; s++) Integrate(_chains[c], _links[c], wind);
                Pose(_links[c]);
            }
        }

        private void Integrate(Chain chain, Link[] links, Vector3 wind)
        {
            Vector3 force = (Vector3.down * chain.Gravity + wind * chain.Wind) * (Step * Step);
            for (int i = 0; i < links.Length; i++)
            {
                ref Link link = ref links[i];
                Vector3 origin = i == 0 ? link.Bone.position : links[i - 1].Tail;
                Vector3 rest = link.Bone.TransformDirection(link.Axis);
                Vector3 velocity = (link.Tail - link.Previous) * (1f - chain.Drag);
                Vector3 next = link.Tail + velocity + force + (origin + rest * link.Length - link.Tail) * chain.Stiffness;
                // Never further inside than the resting pose: past that point the body would push the tail out through the chest.
                Vector3 outward = links[0].Bone.parent.TransformDirection(link.Outward);
                float inside = Vector3.Dot(next - origin - rest * link.Length, outward);
                if (inside < -0.01f) next -= outward * (inside + 0.01f);
                foreach (Obstacle obstacle in _obstacles)
                {
                    Vector3 centre = obstacle.Bone.TransformPoint(obstacle.Offset);
                    Vector3 away = next - centre;
                    if (away.sqrMagnitude < obstacle.Radius * obstacle.Radius) next = centre + away.normalized * obstacle.Radius;
                }
                link.Previous = link.Tail;
                link.Tail = origin + Vector3.RotateTowards(rest, (next - origin).normalized, chain.MaxSwing * Mathf.Deg2Rad, 0f) * link.Length;
            }
        }

        private static void Pose(Link[] links)
        {
            for (int i = 0; i < links.Length; i++)
            {
                Transform bone = links[i].Bone;
                Vector3 direction = links[i].Tail - bone.position;
                if (direction.sqrMagnitude < 1e-8f) continue;
                bone.rotation = Quaternion.FromToRotation(bone.TransformDirection(links[i].Axis), direction) * bone.rotation;
            }
        }

        /// <summary>Same slow breeze as the vegetation: a steady push with irregular gusts.</summary>
        private static Vector3 WindAt(Vector3 position)
        {
            float t = Time.time;
            float gust = Mathf.PerlinNoise(t * 0.35f, position.x * 0.05f) * 1.6f + 0.35f * Mathf.Sin(t * 2.1f + position.z * 0.2f);
            return new Vector3(0.8f, 0.05f, 0.45f) * gust;
        }
    }
}
