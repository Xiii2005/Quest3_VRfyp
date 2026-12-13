using Oculus.Interaction;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NetStarCatcher : MonoBehaviour
{
    [SerializeField] private Grabbable grabbable;
    [SerializeField] private SphereCollider catchVolume;
    [SerializeField] private GameObject grabInstruction;
    [SerializeField, Min(.1f)] private float catchInterval = .7f;

    public bool IsHeld => grabbable && grabbable.SelectingPointsCount > 0;
    private readonly Collider[] overlaps = new Collider[32];
    private Vector3 previousCentre;
    private bool wasHeld;
    private float nextCatchAt;

    private void FixedUpdate()
    {
        bool held = IsHeld;
        if (!held || !catchVolume) { wasHeld = false; return; }
        if (grabInstruction && grabInstruction.activeSelf) grabInstruction.SetActive(false);
        Vector3 centre = catchVolume.transform.TransformPoint(catchVolume.center);
        if (!wasHeld) previousCentre = centre;
        var scale = catchVolume.transform.lossyScale;
        float radius = catchVolume.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        if (Time.time >= nextCatchAt)
        {
            int count = Physics.OverlapCapsuleNonAlloc(previousCentre, centre, radius, overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var star = overlaps[i].GetComponentInParent<MemoryStar>();
                if (!star || !star.TryCapture()) continue;
                nextCatchAt = Time.time + catchInterval;
                break;
            }
        }
        previousCentre = centre;
        wasHeld = true;
    }

    private void OnDisable() { wasHeld = false; }
}
