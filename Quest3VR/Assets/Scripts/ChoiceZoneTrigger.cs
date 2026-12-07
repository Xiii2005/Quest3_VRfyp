using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChoiceZoneTrigger : MonoBehaviour
{
    public BoxCollider triggerZone;
    public Transform playerHead;
    public ChoicePreviewController choices;

    private void Update()
    {
        if (choices == null || choices.ZoneEntered || choices.SessionCompleted ||
            triggerZone == null || !triggerZone.enabled || !triggerZone.gameObject.activeInHierarchy ||
            playerHead == null)
            return;

        Vector3 offset = triggerZone.transform.InverseTransformPoint(playerHead.position) - triggerZone.center;
        Vector3 halfSize = triggerZone.size * 0.5f;
        if (Mathf.Abs(offset.x) <= halfSize.x && Mathf.Abs(offset.y) <= halfSize.y &&
            Mathf.Abs(offset.z) <= halfSize.z)
            choices.EnterZone();
    }
}
