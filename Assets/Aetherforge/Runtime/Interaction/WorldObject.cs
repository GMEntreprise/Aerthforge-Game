using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;
using Pose = Aetherforge.Domain.World.Pose;

namespace Aetherforge.Interaction
{
    /// <summary>
    /// A jar, a mug or a chair the player can carry. Where it stands is decided by <see cref="WorldObjects"/>;
    /// this component only shows that state and describes how the object is held.
    /// </summary>
    public sealed class WorldObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _id;
        [SerializeField] private ObjectKind _kind;
        /// <summary>Text key of the name, for instance "object.jar".</summary>
        [SerializeField] private string _nameKey;
        /// <summary>Held in one hand (small) or in both (jar, chair).</summary>
        [SerializeField] private bool _twoHanded;
        /// <summary>Radius of the footprint, used to keep it clear of walls and other objects when set down.</summary>
        [SerializeField] private float _radius = 0.15f;
        [SerializeField] private float _height = 0.3f;
        /// <summary>Rotation that stands the model upright facing north; the saved heading is applied on top of it.</summary>
        [SerializeField] private Quaternion _upright = Quaternion.identity;

        private Collider[] _colliders;
        private WorldObjects _objects;
        private bool _carried;

        public string Id => _id;
        public ObjectKind Kind => _kind;
        public bool TwoHanded => _twoHanded;
        public float Radius => _radius;
        public float Height => _height;
        public string NameKey => _nameKey;
        public bool IsCarried => _carried;
        public Quaternion Upright => _upright;
        /// <summary>Heading of the object around the vertical, whatever the model's own axes.</summary>
        public float Heading => (transform.rotation * Quaternion.Inverse(_upright)).eulerAngles.y;

        public string PromptKey => "interaction.take." + _nameKey;
        public Vector3 FocusPoint => transform.position + Vector3.up * (_height * 0.5f);
        public bool IsAvailable => _kind == ObjectKind.Portable && !_carried && isActiveAndEnabled;
        public float Duration => 0f;
        public InteractionGesture Gesture => InteractionGesture.None;
        public bool Begin(InteractionAttempt attempt) => IsAvailable && attempt.HasLineOfSight && attempt.Distance <= attempt.Gather.Range;
        public InteractionReport Complete() => InteractionReport.Silent;
        public void Cancel() { }

        private void Awake() => _colliders = GetComponentsInChildren<Collider>();

        private void Start()
        {
            _objects = GameContext.Current.State.Objects;
            _objects.Register(_id, _kind, ToPose(transform.position, Heading));
            _objects.Changed += OnChanged;
            OnChanged(_objects[_id]);
        }

        private void OnDestroy()
        {
            if (_objects != null) _objects.Changed -= OnChanged;
        }

        private void OnChanged(ObjectState state)
        {
            if (state.Id != _id) return;
            _carried = state.Holder != null;
            foreach (Collider part in _colliders) part.enabled = !_carried;
            if (!_carried) transform.SetPositionAndRotation(new Vector3(state.Pose.X, state.Pose.Y, state.Pose.Z), Quaternion.Euler(0f, state.Pose.Yaw, 0f) * _upright);
        }

        public static Pose ToPose(Vector3 position, float yaw) => new Pose(position.x, position.y, position.z, Mathf.Repeat(yaw, 360f));
    }
}
