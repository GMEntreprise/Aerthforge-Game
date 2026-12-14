using UnityEngine;

namespace Aetherforge.Interaction
{
    /// <summary>The top of a table or a shelf: small objects can be set down on it.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PlacementSurface : MonoBehaviour
    {
        [SerializeField] private string _id;

        public string Id => _id;
        public BoxCollider Box => GetComponent<BoxCollider>();
        public float Top => Box.bounds.max.y;

        /// <summary>
        /// True when a footprint of this radius around the point stays on the top. Works whatever the model's own
        /// axes: imported models often stand on their local Z axis.
        /// </summary>
        public bool Holds(Vector3 point, float radius)
        {
            BoxCollider box = Box;
            Vector3 offset = point - transform.TransformPoint(box.center);
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 direction = transform.TransformVector(Axis(axis) * box.size[axis] * 0.5f);
                if (Mathf.Abs(direction.normalized.y) > 0.7f) continue;
                float half = new Vector3(direction.x, 0f, direction.z).magnitude;
                Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
                if (Mathf.Abs(Vector3.Dot(new Vector3(offset.x, 0f, offset.z), flat)) > half - radius) return false;
            }
            return true;
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
    }
}
