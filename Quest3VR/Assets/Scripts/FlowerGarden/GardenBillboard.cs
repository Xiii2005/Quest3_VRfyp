using UnityEngine;

namespace ForestGarden
{
    public sealed class GardenBillboard : MonoBehaviour
    {
        public Transform playerHead;
        public bool yawOnly;
        public Canvas canvas;
        [Min(0.01f)] public float hideCloserThan = 0.12f;
        [Min(0.1f)] public float showWithin = 4f;

        void LateUpdate()
        {
            if (playerHead == null) return;
            Vector3 direction = transform.position - playerHead.position;
            float distance = direction.magnitude;
            if (canvas != null) canvas.enabled = distance >= hideCloserThan && distance <= showWithin;
            if (yawOnly) direction.y = 0;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }
}
