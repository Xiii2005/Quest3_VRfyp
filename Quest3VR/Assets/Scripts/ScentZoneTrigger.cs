using ForestGarden;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class ScentZoneTrigger : MonoBehaviour
{
    [SerializeField] private Collider triggerVolume;
    [SerializeField] private Transform playerHead;
    [SerializeField] private GardenSession session;
    [SerializeField] private ArduinoMistController.ScentChannel scent;
    [SerializeField] private bool ignoreHeight = true;
    [SerializeField] private bool oncePerSession = true;
    [SerializeField, Min(0f)] private float reentryCooldown = 30f;
    [SerializeField] private UnityEvent onEntered = new UnityEvent();

    public int EntryCount { get; private set; }
    public int RequestCount { get; private set; }
    public int CommandsSent { get; private set; }
    public string LastResult { get; private set; } = "not_entered";
    public bool HasVisited => EntryCount > 0;
    public ArduinoMistController.ScentChannel Scent => scent;

    private bool wasInside;
    private float nextEntryTime = float.NegativeInfinity;

    private void Update()
    {
        var head = playerHead ? playerHead : session ? session.playerHead : null;
        if (!triggerVolume || !triggerVolume.enabled || !triggerVolume.gameObject.activeInHierarchy || !head)
        {
            wasInside = false;
            return;
        }
        Vector3 point = head.position;
        if (ignoreHeight) point.y = triggerVolume.bounds.center.y;
        bool inside = (triggerVolume.ClosestPoint(point) - point).sqrMagnitude <= .000001f;
        if (!inside) { wasInside = false; return; }
        if (wasInside) return;
        wasInside = true;
        if (oncePerSession && HasVisited || Time.realtimeSinceStartup < nextEntryTime) return;

        EntryCount++;
        nextEntryTime = Time.realtimeSinceStartup + reentryCooldown;
        RequestScent();
        onEntered.Invoke();
    }

    private void RequestScent()
    {
        string channel = "scent=" + scent.ToString().ToLowerInvariant() + ";duration_seconds=5";
        if (session) session.Record("zone_entered", name, EntryCount, "entered", channel);
        if (!session)
        {
            LastResult = "study_group_not_configured";
        }
        else if (session.studyGroup == GardenSession.StudyGroup.Control)
        {
            LastResult = "control_no_mist";
        }
        else
        {
            RequestCount++;
            session.Record("zone_scent_request", name, RequestCount, "requested", channel);
            string result = "controller_not_assigned";
            bool sent = session.mistController && session.mistController.isActiveAndEnabled &&
                session.mistController.TryDiffuseForFiveSeconds(scent, out result);
            if (sent) CommandsSent++;
            else if (session.mistController && !session.mistController.isActiveAndEnabled) result = "controller_disabled";
            LastResult = sent ? "command_sent" : result;
        }
        if (session) session.Record("zone_scent_output", name, EntryCount, LastResult, channel);
        Debug.Log($"Scent zone {name}: {scent}, {LastResult}. Visit continues.", this);
    }

    [ContextMenu("Reset Visit For Testing")]
    public void ResetVisitForTesting()
    {
        EntryCount = RequestCount = CommandsSent = 0;
        LastResult = "not_entered";
        nextEntryTime = float.NegativeInfinity;
        wasInside = false;
    }

    private void OnDisable() { wasInside = false; }
}
