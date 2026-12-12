using Oculus.Interaction;
using TMPro;
using UnityEngine;

namespace ForestGarden
{
    public sealed class GardenFlower : MonoBehaviour
    {
        public GardenPot pot;
        public GardenSession session;
        public Grabbable grabbable;
        public GrabInteractable grabInteractable;
        public Rigidbody body;
        public Collider[] grabColliders = new Collider[0];
        public Transform bloomPoint;
        public Transform visual;
        public GameObject hintRoot;
        public TMP_Text hintText;
        public GardenFlowerSocket socket;
        public GameObject hoverTarget;
        [Min(1)] public int smellRequestLimit = 2;
        [Min(0.1f)] public float smellDwell = 0.8f;
        [Min(0.05f)] public float smellRadius = 0.2f;
        [Min(0.01f)] public float exitMargin = 0.08f;
        public Vector3 noseOffset = new Vector3(0, -0.08f, 0.10f);
        public bool Mature { get; private set; }
        public bool Picked { get; private set; }
        public bool Docked { get; private set; }
        public int UsedRequests { get; private set; }
        public int RemainingRequests => Mathf.Max(0, smellRequestLimit - UsedRequests);
        public bool IsHeld => grabbable != null && grabbable.SelectingPointsCount > 0;

        float dwell;
        bool mustMoveAway;
        Vector3 home;
        Quaternion homeRotation;
        string lastHint;

        void Awake()
        {
            home = transform.position;
            homeRotation = transform.rotation;
        }

        public void SetMature(bool value)
        {
            Mature = value;
            Docked = value && !Picked;
            if (grabInteractable != null) grabInteractable.enabled = value;
            if (hoverTarget != null) hoverTarget.SetActive(value);
            foreach (var collider in grabColliders) if (collider != null) collider.enabled = value;
            if (body != null) { body.isKinematic = true; body.useGravity = false; }
            RefreshFeedback();
        }

        void Update()
        {
            bool held = IsHeld;
            if (held && Mature)
            {
                Docked = false;
                if (body != null) body.useGravity = true;
                if (!Picked)
                {
                    Picked = true;
                    if (pot != null) pot.MarkPicked();
                }
            }
            if (Picked && !held && transform.position.y < home.y - 1.5f) ReturnToPot();
            TickSmell(held);
            RefreshFeedback();
        }

        void TickSmell(bool held)
        {
            if (session == null || session.playerHead == null || bloomPoint == null) return;
            Vector3 nose = session.playerHead.TransformPoint(noseOffset);
            float distance = Vector3.Distance(bloomPoint.position, nose);
            if (distance > smellRadius + exitMargin) { mustMoveAway = false; dwell = 0f; }
            if (!held || !Picked || !Mature || RemainingRequests == 0 || mustMoveAway || distance > smellRadius || !session.CanRequestSmell)
            {
                dwell = 0f;
                return;
            }
            dwell += Time.deltaTime;
            if (dwell < smellDwell) return;
            if (session.TrySmell(pot != null ? pot.flowerId : name, UsedRequests + 1))
            {
                UsedRequests++;
                mustMoveAway = true;
            }
            dwell = 0f;
        }

        void RefreshFeedback()
        {
            bool show = Mature && Picked && IsHeld;
            if (hintRoot != null && hintRoot.activeSelf != show) hintRoot.SetActive(show);
            string message = RemainingRequests == 0 ? "Take this moment with you." :
                session != null && !session.CanRequestSmell ? "A little pause...\n" + RemainingRequests + " / " + smellRequestLimit + " remaining" :
                mustMoveAway ? "Move the flower away before smelling again\n" + RemainingRequests + " / " + smellRequestLimit + " remaining" :
                "Bring the bloom near your nose and pause\n" + RemainingRequests + " / " + smellRequestLimit + " remaining";
            if (hintText != null && lastHint != message) hintText.text = message;
            lastHint = message;
        }

        public void DockAt(Vector3 position, Quaternion rotation)
        {
            if (body != null)
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
                body.useGravity = false;
                body.position = position;
                body.rotation = rotation;
            }
            transform.SetPositionAndRotation(position, rotation);
            Docked = true;
            if (session != null) session.Record("flower_returned", pot != null ? pot.flowerId : name, UsedRequests, "counts_preserved");
        }

        void ReturnToPot()
        {
            Transform target = socket != null ? socket.dockPoint : null;
            DockAt(target != null ? target.position : home, target != null ? target.rotation : homeRotation);
        }
    }
}
