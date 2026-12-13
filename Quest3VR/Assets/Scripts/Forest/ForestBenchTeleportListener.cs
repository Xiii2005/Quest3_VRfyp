using System;
using System.Linq;
using Oculus.Interaction.Locomotion;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestBenchTeleportListener : MonoBehaviour
{
    public ForestStoryFlow flow;
    public TeleportInteractable benchTarget;
    public TeleportInteractor[] teleporters = Array.Empty<TeleportInteractor>();
    public MonoBehaviour[] locomotionHandlers = Array.Empty<MonoBehaviour>();
    bool pending;
    int identifier;
    float expires;

    void OnEnable()
    {
        foreach (var teleporter in teleporters)
            if (teleporter) teleporter.WhenLocomotionPerformed += Requested;
        foreach (var handler in locomotionHandlers.OfType<ILocomotionEventHandler>().Distinct())
            handler.WhenLocomotionEventHandled += Completed;
    }

    void Requested(LocomotionEvent request)
    {
        foreach (var teleporter in teleporters)
            if (teleporter && teleporter.Identifier == request.Identifier)
            {
                pending = teleporter.Interactable == benchTarget && IsTeleport(request);
                identifier = request.Identifier; expires = Time.unscaledTime + 2f; return;
            }
    }

    void Completed(LocomotionEvent request, Pose delta)
    {
        if (!pending || request.Identifier != identifier || !IsTeleport(request)) return;
        pending = false;
        if (Time.unscaledTime <= expires && flow) flow.NotifyBenchArrived();
    }

    static bool IsTeleport(LocomotionEvent request) => request.Translation == LocomotionEvent.TranslationType.Absolute || request.Translation == LocomotionEvent.TranslationType.AbsoluteEyeLevel;

    void OnDisable()
    {
        pending = false;
        foreach (var teleporter in teleporters)
            if (teleporter) teleporter.WhenLocomotionPerformed -= Requested;
        foreach (var handler in locomotionHandlers.OfType<ILocomotionEventHandler>().Distinct())
            handler.WhenLocomotionEventHandled -= Completed;
    }
}
