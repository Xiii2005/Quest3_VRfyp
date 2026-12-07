using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

/// <summary>Enables a reserved Linework rendering layer while a Meta ray targets this object.</summary>
[DisallowMultipleComponent]
public sealed class RayHoverOutline : MonoBehaviour
{
    [SerializeField] private RayInteractable rayInteractable;
    [Tooltip("Optional additional ray targets, such as this paper's Unroll Canvas.")]
    [SerializeField] private RayInteractable[] additionalRayInteractables;
    [Tooltip("Select only the reserved rendering layer used by your Linework outline.")]
    [SerializeField] private RenderingLayerMask outlineLayer;
    [Tooltip("Leave empty to find all child Mesh Renderers and Skinned Mesh Renderers.")]
    [SerializeField] private Renderer[] targetRenderers;

    private readonly List<RayInteractable> subscribedRays = new List<RayInteractable>();
    private uint activeMask;

    private void Reset()
    {
        rayInteractable = GetComponentInChildren<RayInteractable>(true);
    }

    private void OnEnable()
    {
        activeMask = outlineLayer;
        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            var meshes = new List<Renderer>();
            foreach (var candidate in GetComponentsInChildren<Renderer>(true))
            {
                if (candidate is MeshRenderer || candidate is SkinnedMeshRenderer)
                    meshes.Add(candidate);
            }
            targetRenderers = meshes.ToArray();
        }

        SetHighlighted(false);
        if (rayInteractable == null || activeMask == 0)
        {
            Debug.LogWarning("RayHoverOutline: assign a Ray Interactable and a dedicated Outline Layer.", this);
            return;
        }

        Subscribe(rayInteractable);
        if (additionalRayInteractables != null)
        {
            foreach (var additionalRay in additionalRayInteractables)
                Subscribe(additionalRay);
        }
        RefreshHighlight();
    }

    private void Subscribe(RayInteractable ray)
    {
        if (ray == null || subscribedRays.Contains(ray)) return;
        subscribedRays.Add(ray);
        ray.WhenStateChanged += HandleStateChanged;
    }

    private void HandleStateChanged(InteractableStateChangeArgs args)
    {
        RefreshHighlight();
    }

    private void RefreshHighlight()
    {
        foreach (var ray in subscribedRays)
        {
            if (ray == null || !ray.isActiveAndEnabled) continue;
            var state = ray.State;
            if (state == InteractableState.Hover || state == InteractableState.Select)
            {
                SetHighlighted(true);
                return;
            }
        }
        SetHighlighted(false);
    }

    private void SetHighlighted(bool highlighted)
    {
        if (targetRenderers == null) return;
        foreach (var target in targetRenderers)
        {
            if (target == null) continue;
            target.renderingLayerMask = highlighted
                ? target.renderingLayerMask | activeMask
                : target.renderingLayerMask & ~activeMask;
        }
    }

    private void OnDisable()
    {
        foreach (var ray in subscribedRays)
        {
            if (ray != null) ray.WhenStateChanged -= HandleStateChanged;
        }
        subscribedRays.Clear();
        SetHighlighted(false);
    }
}
