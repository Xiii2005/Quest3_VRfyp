using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(100)]
public sealed class BoatRowingController : MonoBehaviour
{
    public Transform boat;
    public OVRCameraRig cameraRig;
    public Transform[] rowingWaypoints = new Transform[0];
    public Behaviour[] suspendLocomotion = new Behaviour[0];
    public GameObject[] suspendLocomotionInputs = new GameObject[0];
    public bool faceRouteOnBoarding = true;
    public bool requireBothGrips = true;
    [Range(0f, 1f)] public float gripThreshold = 0.55f;
    [Min(0.01f)] public float minimumPullSpeed = 0.12f;
    [Min(0.01f)] public float minimumStrokeDistance = 0.06f;
    [Min(0f)] public float movementGain = 5f;
    [Min(0f)] public float maximumSpeed = 1f;
    [Tooltip("Speed lost per second while the boat glides. Smaller values give longer coasting.")]
    [Min(0.01f)] public float coastDeceleration = 0.35f;
    public UnityEvent onStroke = new UnityEvent();
    public UnityEvent onRouteFinished = new UnityEvent();

    public bool IsRowing { get; private set; }
    [SerializeField] private float distanceTravelled;
    [SerializeField] private float currentSpeed;
    private readonly TwoHandRowingGesture gesture = new TwoHandRowingGesture();
    private Vector3[] positions;
    private Quaternion[] rotations;
    private float[] lengths;
    private float totalLength;
    private Vector3 previousLeft;
    private Vector3 previousRight;
    private bool haveSamples;
    private bool[] locomotionStates;
    private bool[] inputStates;
    private Oculus.Interaction.Locomotion.CharacterController ridingCharacter;
    private Pose characterPoseInRig;

    [ContextMenu("Test/Begin Rowing")]
    public void BeginRowing()
    {
        if (!Application.isPlaying || IsRowing) return;
        if (boat == null || cameraRig == null || rowingWaypoints.Length == 0 ||
            System.Array.Exists(rowingWaypoints, point => point == null || point.IsChildOf(boat)))
        {
            Debug.Log("Boat rowing is waiting for its boat, Camera Rig and rowing waypoints.", this);
            return;
        }
        if (boat.IsChildOf(cameraRig.transform))
        {
            Debug.LogError("The boat must be outside the Camera Rig hierarchy.", this);
            return;
        }

        positions = new Vector3[rowingWaypoints.Length + 1];
        rotations = new Quaternion[positions.Length];
        lengths = new float[rowingWaypoints.Length];
        positions[0] = boat.position;
        rotations[0] = boat.rotation;
        totalLength = 0f;
        for (int i = 0; i < rowingWaypoints.Length; i++)
        {
            positions[i + 1] = rowingWaypoints[i].position;
            rotations[i + 1] = Quaternion.Euler(0f, rowingWaypoints[i].eulerAngles.y, 0f);
            lengths[i] = Vector3.Distance(positions[i], positions[i + 1]);
            totalLength += lengths[i];
        }
        if (totalLength < 0.01f) return;
        distanceTravelled = 0f;
        currentSpeed = 0f;
        ridingCharacter = null;
        foreach (var component in suspendLocomotion)
        {
            if (component is Oculus.Interaction.Locomotion.CharacterController character)
            {
                ridingCharacter = character;
                Pose pose = character.Pose;
                characterPoseInRig = new Pose(cameraRig.transform.InverseTransformPoint(pose.position),
                    Quaternion.Inverse(cameraRig.transform.rotation) * pose.rotation);
                break;
            }
        }
        if (faceRouteOnBoarding)
            VRStartHeadingAligner.AlignHeading(cameraRig.transform, cameraRig.centerEyeAnchor, GetRowingDirection());
        SyncRidingCharacter();
        Physics.SyncTransforms();
        haveSamples = false;
        gesture.Reset();
        IsRowing = true;
        locomotionStates = new bool[suspendLocomotion.Length];
        inputStates = new bool[suspendLocomotionInputs.Length];
        for (int i = 0; i < suspendLocomotion.Length; i++)
        {
            if (suspendLocomotion[i] == null || suspendLocomotion[i] == this) continue;
            locomotionStates[i] = suspendLocomotion[i].enabled;
            suspendLocomotion[i].enabled = false;
        }
        for (int i = 0; i < suspendLocomotionInputs.Length; i++)
        {
            if (suspendLocomotionInputs[i] == null) continue;
            inputStates[i] = suspendLocomotionInputs[i].activeSelf;
            suspendLocomotionInputs[i].SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!IsRowing) return;
        if (!OVRManager.hasInputFocus ||
            !OVRInput.IsControllerConnected(OVRInput.Controller.LTouch) ||
            !OVRInput.IsControllerConnected(OVRInput.Controller.RTouch) ||
            !OVRInput.GetControllerPositionTracked(OVRInput.Controller.LTouch) ||
            !OVRInput.GetControllerPositionTracked(OVRInput.Controller.RTouch))
        {
            haveSamples = false;
            gesture.Reset();
            currentSpeed = 0f;
            return;
        }

        var space = cameraRig.trackingSpace;
        Vector3 head = space.InverseTransformPoint(cameraRig.centerEyeAnchor.position);
        Vector3 left = space.InverseTransformPoint(cameraRig.leftControllerAnchor.position) - head;
        Vector3 right = space.InverseTransformPoint(cameraRig.rightControllerAnchor.position) - head;
        Vector3 leftDelta = left - previousLeft;
        Vector3 rightDelta = right - previousRight;
        previousLeft = left;
        previousRight = right;
        float pull = 0f;
        if (!haveSamples || leftDelta.magnitude > 0.3f || rightDelta.magnitude > 0.3f)
        {
            haveSamples = true;
            gesture.Reset();
        }
        else
        {
            bool grips = !requireBothGrips ||
                (OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.LTouch) >= gripThreshold &&
                 OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.RTouch) >= gripThreshold);
            Vector3 forward = space.InverseTransformDirection(GetRowingDirection());
            gesture.minimumSpeed = minimumPullSpeed;
            gesture.minimumStroke = minimumStrokeDistance;
            pull = gesture.Sample(-Vector3.Dot(leftDelta, forward), -Vector3.Dot(rightDelta, forward), Time.deltaTime, grips);
        }
        if (gesture.StrokeStarted) onStroke.Invoke();
        if (!IsRowing) return;
        float movement = CalculateMovement(pull, Mathf.Min(Time.deltaTime, 0.1f));
        if (movement <= 0f) return;
        distanceTravelled = Mathf.Min(totalLength, distanceTravelled + movement);
        ApplyProgress();
        if (distanceTravelled >= totalLength)
        {
            StopRowing();
            onRouteFinished.Invoke();
        }
    }

    private float CalculateMovement(float pull, float deltaTime)
    {
        if (deltaTime <= 0f) return 0f;
        float speedLimit = Mathf.Max(0f, maximumSpeed);
        float previousSpeed = Mathf.Clamp(currentSpeed, 0f, speedLimit);
        float acceleratedSpeed = Mathf.Clamp(previousSpeed + Mathf.Max(0f, pull) * Mathf.Max(0f, movementGain), 0f, speedLimit);
        currentSpeed = Mathf.MoveTowards(acceleratedSpeed, 0f, Mathf.Max(0.01f, coastDeceleration) * deltaTime);
        return (previousSpeed + currentSpeed) * 0.5f * deltaTime;
    }

    private void ApplyProgress()
    {
        Pose pose = EvaluatePath(distanceTravelled);
        MoveBoatAndRig(boat, cameraRig.transform, pose.position, pose.rotation);
        SyncRidingCharacter();
        Physics.SyncTransforms();
    }

    private void SyncRidingCharacter()
    {
        if (ridingCharacter == null || cameraRig == null) return;
        Transform rig = cameraRig.transform;
        ridingCharacter.SetPose(new Pose(rig.TransformPoint(characterPoseInRig.position),
            rig.rotation * characterPoseInRig.rotation));
    }

    private Vector3 GetRowingDirection()
    {
        float travel = distanceTravelled;
        for (int i = 0; i < lengths.Length; i++)
        {
            if (travel > lengths[i] && i < lengths.Length - 1)
            {
                travel -= lengths[i];
                continue;
            }
            Vector3 direction = Vector3.ProjectOnPlane(positions[i + 1] - positions[i], Vector3.up);
            if (direction.sqrMagnitude > 0.0001f) return direction.normalized;
        }
        return Vector3.ProjectOnPlane(boat.forward, Vector3.up).normalized;
    }

    private Pose EvaluatePath(float distance)
    {
        float travel = Mathf.Clamp(distance, 0f, totalLength);
        int segment = 0;
        while (segment < lengths.Length - 1 && (lengths[segment] <= 0f || travel > lengths[segment])) travel -= lengths[segment++];
        float t = lengths[segment] > 0f ? Mathf.Clamp01(travel / lengths[segment]) : 1f;
        Vector3 position = Vector3.Lerp(positions[segment], positions[segment + 1], t);
        Quaternion rotation = Quaternion.Slerp(rotations[segment], rotations[segment + 1], t);
        return new Pose(position, rotation);
    }

    private static void MoveBoatAndRig(Transform boat, Transform rig, Vector3 position, Quaternion rotation)
    {
        Vector3 oldPosition = boat.position;
        Quaternion oldRotation = boat.rotation;
        boat.SetPositionAndRotation(position, rotation);
        if (!rig.IsChildOf(boat))
        {
            Quaternion turn = rotation * Quaternion.Inverse(oldRotation);
            rig.SetPositionAndRotation(position + turn * (rig.position - oldPosition), turn * rig.rotation);
        }
    }

    public void StopRowing()
    {
        if (!IsRowing) return;
        IsRowing = false;
        currentSpeed = 0f;
        haveSamples = false;
        gesture.Reset();
        SyncRidingCharacter();
        Physics.SyncTransforms();
        for (int i = 0; i < inputStates.Length; i++)
            if (suspendLocomotionInputs[i] != null) suspendLocomotionInputs[i].SetActive(inputStates[i]);
        for (int i = 0; i < locomotionStates.Length; i++)
            if (suspendLocomotion[i] != null && suspendLocomotion[i] != this) suspendLocomotion[i].enabled = locomotionStates[i];
    }

    private void OnDisable() => StopRowing();
}
