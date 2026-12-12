using UnityEngine;
using Oculus.Interaction;

namespace ForestGarden
{
    public sealed class GardenFlowerSocket : MonoBehaviour
    {
        public GardenFlower flower;
        public Transform dockPoint;
        public GameObject ghost;
        [Min(0.03f)] public float snapDistance = 0.16f;
        bool returnRequested;

        void Start()
        {
            if (flower != null && flower.grabbable != null) flower.grabbable.WhenPointerEventRaised += HandlePointer;
        }

        void HandlePointer(PointerEvent pointer)
        {
            if (!isActiveAndEnabled) return;
            if (pointer.Type == PointerEventType.Select) returnRequested = false;
            if (pointer.Type == PointerEventType.Unselect && flower.Mature && flower.Picked && !flower.IsHeld && dockPoint != null &&
                Vector3.Distance(flower.transform.position, dockPoint.position) <= snapDistance) returnRequested = true;
        }

        void LateUpdate()
        {
            bool empty = flower != null && flower.Mature && flower.Picked && !flower.Docked;
            if (empty && !flower.IsHeld && dockPoint != null &&
                (returnRequested || Vector3.Distance(flower.transform.position, dockPoint.position) <= snapDistance))
            {
                flower.DockAt(dockPoint.position, dockPoint.rotation);
                returnRequested = false;
                empty = false;
            }
            if (ghost != null && ghost.activeSelf != empty) ghost.SetActive(empty);
        }

        void OnDestroy()
        {
            if (flower != null && flower.grabbable != null) flower.grabbable.WhenPointerEventRaised -= HandlePointer;
        }
    }
}
