using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>Walks a character over real ground towards a point, with acceleration, progressive turning and bounded reach.</summary>
    public sealed class GroundWalker
    {
        private static readonly Collider[] Hits = new Collider[8];

        private readonly Transform _body;
        private readonly LayerMask _ground;
        private readonly LayerMask _bodies;
        private readonly float _radius, _waterLevel;
        private Vector3? _destination;
        private float _stuck;

        public GroundWalker(Transform body, LayerMask ground, LayerMask bodies, float radius, float waterLevel)
        {
            _body = body;
            _ground = ground;
            _bodies = bodies;
            _radius = radius;
            _waterLevel = waterLevel;
            if (TryGround(body.position, out RaycastHit hit)) body.position = hit.point;
        }

        public float Speed { get; private set; }
        public float TurnRate { get; private set; }
        public bool HasArrived => !_destination.HasValue;

        public void GoTo(Vector3 destination)
        {
            _destination = destination;
            _stuck = 0f;
        }

        public void Stop() => _destination = null;

        /// <param name="facing">Direction to turn to while standing still.</param>
        public void Step(float deltaTime, float pace, float turnSpeed, Vector3? facing = null)
        {
            float target = 0f;
            Vector3 direction = facing ?? _body.forward;
            if (_destination.HasValue)
            {
                Vector3 offset = _destination.Value - _body.position;
                offset.y = 0f;
                if (offset.magnitude < 0.25f) _destination = null;
                else
                {
                    direction = offset.normalized;
                    float aligned = Mathf.Clamp01(Vector3.Dot(_body.forward, direction) * 1.4f);
                    target = pace * aligned * Mathf.Clamp01(offset.magnitude / 0.9f + 0.25f);
                }
            }
            direction.y = 0f;
            float before = _body.eulerAngles.y;
            if (direction.sqrMagnitude > 0.001f)
                _body.rotation = Quaternion.RotateTowards(_body.rotation, Quaternion.LookRotation(direction), turnSpeed * deltaTime * Mathf.Clamp01(Vector3.Angle(_body.forward, direction) / 25f));
            TurnRate = Mathf.DeltaAngle(before, _body.eulerAngles.y) / Mathf.Max(deltaTime, 1e-5f);

            Speed = Mathf.MoveTowards(Speed, target, (target > Speed ? 4f : 7f) * deltaTime);
            if (Speed < 0.01f) return;
            Vector3 next = _body.position + _body.forward * (Speed * deltaTime);
            if (CanStand(next, out RaycastHit hit)) _body.position = hit.point;
            else
            {
                // Something is in the way: give up on this point instead of pushing against it forever.
                Speed = 0f;
                if ((_stuck += deltaTime) > 0.4f) _destination = null;
            }
        }

        /// <summary>Dry, gentle, unobstructed ground.</summary>
        public bool CanStand(Vector3 position, out RaycastHit hit)
        {
            if (!TryGround(position, out hit) || hit.normal.y < 0.8f || hit.point.y < _waterLevel) return false;
            int count = Physics.OverlapSphereNonAlloc(hit.point + Vector3.up * (_radius + 0.35f), _radius, Hits, _ground | _bodies, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(Hits[i] is TerrainCollider) && !Hits[i].transform.IsChildOf(_body)) return false;
            return true;
        }

        /// <summary>Checks a straight walk, metre by metre.</summary>
        public bool IsPathClear(Vector3 destination)
        {
            Vector3 start = _body.position, offset = destination - start;
            offset.y = 0f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(offset.magnitude / 0.8f));
            for (int i = 1; i <= steps; i++)
                if (!CanStand(start + offset * ((float)i / steps), out _)) return false;
            return true;
        }

        private bool TryGround(Vector3 position, out RaycastHit hit) =>
            Physics.Raycast(new Vector3(position.x, _body.position.y + 2.5f, position.z), Vector3.down, out hit, 8f, _ground, QueryTriggerInteraction.Ignore);
    }
}
