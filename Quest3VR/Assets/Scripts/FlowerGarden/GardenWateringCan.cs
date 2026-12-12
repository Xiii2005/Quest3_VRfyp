using Oculus.Interaction;
using UnityEngine;

namespace ForestGarden
{
    public sealed class GardenWateringCan : MonoBehaviour
    {
        public GardenSession session;
        public Grabbable grabbable;
        public Rigidbody body;
        public Transform spout;
        public ParticleSystem waterEffect;
        public AudioSource pourSource;
        public AudioClip pourClip;
        public GameObject instructionUI;
        [Range(0, 90)] public float minimumTilt = 30f;
        [Min(0.1f)] public float maximumPourDistance = 1.2f;
        [Range(0.01f, 1f)] public float minimumDownward = 0.15f;
        public bool IsPouring { get; private set; }
        public GardenPot CurrentTarget { get; private set; }

        Vector3 home;
        Quaternion homeRotation;
        bool grabbedOnce;

        void Awake()
        {
            home = transform.position;
            homeRotation = transform.rotation;
            SetPouring(false);
        }

        void Update()
        {
            bool held = grabbable != null && grabbable.SelectingPointsCount > 0;
            if (held && !grabbedOnce)
            {
                grabbedOnce = true;
                if (instructionUI != null) instructionUI.SetActive(false);
            }
            if (held && body != null) body.useGravity = true;
            bool pouring = held && spout != null && Vector3.Angle(transform.up, Vector3.up) >= minimumTilt &&
                Vector3.Dot(spout.forward, Vector3.down) >= minimumDownward;
            SetPouring(pouring);
            var target = pouring ? FindTarget() : null;
            if (CurrentTarget != null && CurrentTarget != target) CurrentTarget.EndWatering();
            CurrentTarget = target;
            if (CurrentTarget != null) CurrentTarget.ReceiveWater(Time.deltaTime);
            if (!held && transform.position.y < home.y - 1.5f)
            {
                if (body != null)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                    body.useGravity = false;
                }
                transform.SetPositionAndRotation(home, homeRotation);
            }
        }

        GardenPot FindTarget()
        {
            if (session == null) return null;
            var ray = new Ray(spout.position, spout.forward);
            GardenPot result = null;
            float nearest = maximumPourDistance;
            foreach (var pot in session.pots)
            {
                if (pot == null || pot.soilAnchor == null) continue;
                var plane = new Plane(Vector3.up, pot.soilAnchor.position);
                if (!plane.Raycast(ray, out float distance) || distance > nearest) continue;
                var point = ray.GetPoint(distance);
                if ((point - pot.soilAnchor.position).sqrMagnitude > pot.wateringRadius * pot.wateringRadius) continue;
                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(ray, distance, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(pot.transform)) continue;
                    blocked = true;
                    break;
                }
                if (!blocked) { result = pot; nearest = distance; }
            }
            return result;
        }

        void SetPouring(bool value)
        {
            if (IsPouring == value && (value || waterEffect == null || !waterEffect.isPlaying)) return;
            IsPouring = value;
            if (waterEffect != null)
            {
                if (value) waterEffect.Play(true);
                else waterEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (pourSource != null)
            {
                if (value && pourClip != null) { pourSource.clip = pourClip; pourSource.loop = true; pourSource.Play(); }
                else pourSource.Stop();
            }
        }

        void OnDisable()
        {
            SetPouring(false);
            if (CurrentTarget != null) CurrentTarget.EndWatering();
            CurrentTarget = null;
        }
    }
}
