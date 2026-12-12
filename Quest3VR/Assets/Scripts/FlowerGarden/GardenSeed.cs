using Oculus.Interaction;
using UnityEngine;

namespace ForestGarden
{
    public sealed class GardenSeed : MonoBehaviour
    {
        public string seedId;
        public string matchingFlowerId;
        public Grabbable grabbable;
        public Rigidbody body;
        public GardenSession session;
        [Min(1f)] public float returnDistance = 4f;
        [Min(1f)] public float returnAfterDrop = 12f;
        public bool Consumed { get; private set; }
        public bool HasBeenHeld { get; private set; }
        public bool IsHeld => grabbable != null && grabbable.SelectingPointsCount > 0;
        public bool CanPlant => isActiveAndEnabled && HasBeenHeld && !IsHeld && !Consumed;

        Vector3 home;
        Quaternion homeRotation;
        bool wasHeld;
        float releasedAt = -1f;

        void Awake() { home = transform.position; homeRotation = transform.rotation; }

        void Update()
        {
            bool held = IsHeld;
            if (held)
            {
                HasBeenHeld = true;
                releasedAt = -1f;
                if (body != null) body.useGravity = true;
            }
            if (wasHeld && !held) releasedAt = Time.time;
            wasHeld = held;
            if (Consumed || held || !HasBeenHeld) return;
            if (Vector3.Distance(transform.position, home) > returnDistance || transform.position.y < home.y - 1.5f ||
                (releasedAt >= 0f && Time.time - releasedAt > returnAfterDrop)) ReturnHome();
        }

        public bool Consume()
        {
            if (!CanPlant) return false;
            Consumed = true;
            if (body != null) { body.isKinematic = true; body.useGravity = false; }
            gameObject.SetActive(false);
            return true;
        }

        void ReturnHome()
        {
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
                body.useGravity = false;
            }
            transform.SetPositionAndRotation(home, homeRotation);
            releasedAt = -1f;
            HasBeenHeld = false;
            if (session != null) session.Record("seed_returned", seedId, 0, "available");
        }
    }
}
