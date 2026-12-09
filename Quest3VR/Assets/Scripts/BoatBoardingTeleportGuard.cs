using Oculus.Interaction.Locomotion;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BoatBoardingTeleportGuard : MonoBehaviour
{
    public EnvironmentExitSequence environment;
    public TeleportInteractable boardingTarget;
    public FirstPersonLocomotor locomotor;
    public TeleportInteractor[] teleporters = new TeleportInteractor[0];

    private bool pending;
    private int pendingIdentifier;
    private float pendingUntil;

    private void OnEnable()
    {
        foreach (var teleporter in teleporters)
            if (teleporter != null) teleporter.WhenLocomotionPerformed += HandleRequest;
        if (locomotor != null) locomotor.WhenLocomotionEventHandled += HandleCompleted;
    }

    private void HandleRequest(LocomotionEvent request)
    {
        foreach (var teleporter in teleporters)
        {
            if (teleporter == null || teleporter.Identifier != request.Identifier) continue;
            pending = boardingTarget != null && teleporter.Interactable == boardingTarget &&
                IsTeleport(request);
            pendingIdentifier = request.Identifier;
            pendingUntil = Time.unscaledTime + 2f;
            return;
        }
    }

    private void HandleCompleted(LocomotionEvent request, Pose actualPose)
    {
        if (!pending || request.Identifier != pendingIdentifier || !IsTeleport(request)) return;
        pending = false;
        if (Time.unscaledTime <= pendingUntil && environment != null)
            environment.ConfirmBoardingTeleport();
    }

    private static bool IsTeleport(LocomotionEvent request) =>
        request.Translation == LocomotionEvent.TranslationType.Absolute ||
        request.Translation == LocomotionEvent.TranslationType.AbsoluteEyeLevel;

    private void OnDisable()
    {
        pending = false;
        foreach (var teleporter in teleporters)
            if (teleporter != null) teleporter.WhenLocomotionPerformed -= HandleRequest;
        if (locomotor != null) locomotor.WhenLocomotionEventHandled -= HandleCompleted;
    }
}
