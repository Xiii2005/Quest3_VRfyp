using UnityEngine;
using UnityEngine.XR;

/// <summary>Aligns the first tracked view to the scene's intended heading, then leaves head tracking alone.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(OVRCameraRig))]
public sealed class VRStartHeadingAligner : MonoBehaviour
{
    [Tooltip("Optional world-facing reference. If empty, uses this rig's forward direction when the scene starts.")]
    [SerializeField] private Transform startDirection;
    [Tooltip("Time to wait after the headset has valid tracking and input focus, before aligning once.")]
    [SerializeField, Min(0f)] private float trackingSettlingTime = 0.25f;

    private OVRCameraRig cameraRig;
    private Vector3 desiredForward;
    private float trackingReadySince = -1f;
    public bool HasAligned { get; private set; }

    private void Awake()
    {
        cameraRig = GetComponent<OVRCameraRig>();
        desiredForward = Vector3.ProjectOnPlane(startDirection != null ? startDirection.forward : transform.forward, Vector3.up);
    }

    private void OnEnable()
    {
        if (cameraRig == null) cameraRig = GetComponent<OVRCameraRig>();
        trackingReadySince = -1f;
        cameraRig.UpdatedAnchors += HandleUpdatedAnchors;
    }

    private void OnDisable()
    {
        if (cameraRig != null) cameraRig.UpdatedAnchors -= HandleUpdatedAnchors;
        trackingReadySince = -1f;
    }

    private void HandleUpdatedAnchors(OVRCameraRig rig)
    {
        if (HasAligned || !Application.isPlaying) return;
        var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!OVRManager.isHmdPresent || !OVRManager.hasInputFocus || !device.isValid ||
            !device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked || rig.centerEyeAnchor == null)
        {
            trackingReadySince = -1f;
            return;
        }

        if (trackingReadySince < 0f) trackingReadySince = Time.unscaledTime;
        if (Time.unscaledTime - trackingReadySince < trackingSettlingTime) return;
        if (!AlignHeading(transform, rig.centerEyeAnchor, desiredForward)) return;

        HasAligned = true;
        Debug.Log($"VR start heading aligned to {Quaternion.LookRotation(desiredForward, Vector3.up).eulerAngles.y:0.0} degrees.", this);
    }

    /// <summary>Yaw-only rotation about the tracked head keeps its world position and viewing pitch intact.</summary>
    public static bool AlignHeading(Transform rigRoot, Transform head, Vector3 targetForward)
    {
        var currentForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        targetForward = Vector3.ProjectOnPlane(targetForward, Vector3.up);
        // Looking almost vertically has no stable horizontal heading. Wait for a usable view.
        if (currentForward.sqrMagnitude < 0.01f || targetForward.sqrMagnitude < 0.01f) return false;
        float deltaYaw = Vector3.SignedAngle(currentForward, targetForward, Vector3.up);
        rigRoot.RotateAround(head.position, Vector3.up, deltaYaw);
        return true;
    }

    [ContextMenu("Realign To Start Heading (Play Mode)")]
    public void RealignToStartHeading()
    {
        if (!Application.isPlaying) return;
        HasAligned = false;
        trackingReadySince = -1f;
    }
}
