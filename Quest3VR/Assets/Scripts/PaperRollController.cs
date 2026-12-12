using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Connect a UI Button's OnClick event to Unroll(). Each paper owns its runtime material.
/// </summary>
[DisallowMultipleComponent]
public sealed class PaperRollController : MonoBehaviour
{
    [Header("Paper")]
    [SerializeField] private Renderer paperRenderer;
    [SerializeField, Min(0)] private int materialIndex = 0;
    [SerializeField] private string rollProperty =
        "Vector1_98d33b1d219b486e97f4a6d459a007a3";

    [Header("Unroll Animation")]
    [SerializeField, Range(0f, 1f)] private float rolledValue = 0f;
    [SerializeField, Range(0f, 1f)] private float unrolledValue = 1f;
    [SerializeField, Min(0f)] private float unrollDuration = 1.2f;

    [Header("Unroll Sound")]
    [Tooltip("Optional AudioSource on the paper. If missing, one is created when a sound is assigned.")]
    [SerializeField] private AudioSource unrollAudioSource = null;
    [SerializeField] private AudioClip unrollClip = null;
    [SerializeField, Range(0f, 1f)] private float unrollVolume = 0.7f;

    [Header("Button")]
    [Tooltip("Optional: the child Canvas or button to hide after unrolling. Do not assign the paper itself.")]
    [SerializeField] private GameObject buttonRoot = null;

    [Header("Events")]
    [SerializeField] private UnityEvent onUnrolled = new UnityEvent();

    public bool IsUnrolled { get; private set; }
    public Material RuntimeMaterial => runtimeMaterial;

    private Material originalMaterial;
    private Material runtimeMaterial;
    private int rollPropertyId;
    private float elapsed;
    private float animationStartValue;
    private bool isUnrolling;

    private void Reset()
    {
        paperRenderer = GetComponent<Renderer>();
        if (paperRenderer == null)
            paperRenderer = GetComponentInChildren<Renderer>();
        unrollAudioSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (paperRenderer == null)
            paperRenderer = GetComponent<Renderer>();
        if (paperRenderer == null)
            paperRenderer = GetComponentInChildren<Renderer>();

        if (paperRenderer == null || string.IsNullOrWhiteSpace(rollProperty))
        {
            Debug.LogError("PaperRollController needs a paper Renderer and Roll Property.", this);
            enabled = false;
            return;
        }

        Material[] materials = paperRenderer.sharedMaterials;
        if (materialIndex < 0 || materialIndex >= materials.Length || materials[materialIndex] == null)
        {
            Debug.LogError("PaperRollController has an invalid Material Index.", this);
            enabled = false;
            return;
        }

        rollPropertyId = Shader.PropertyToID(rollProperty);
        originalMaterial = materials[materialIndex];
        if (!originalMaterial.HasProperty(rollPropertyId))
        {
            Debug.LogError($"Paper material does not contain '{rollProperty}'. Check Roll Property.", this);
            enabled = false;
            return;
        }

        // Avoid changing the asset or unrolling other papers that share this material.
        runtimeMaterial = new Material(originalMaterial)
        {
            name = originalMaterial.name + " (Paper Roll Instance)"
        };
        materials[materialIndex] = runtimeMaterial;
        paperRenderer.sharedMaterials = materials;
        runtimeMaterial.SetFloat(rollPropertyId, rolledValue);
    }

    /// <summary>Call from a Unity Button OnClick or a Meta interaction UnityEvent.</summary>
    [ContextMenu("Unroll (Play Mode)")]
    public void Unroll()
    {
        if (!isActiveAndEnabled || runtimeMaterial == null || isUnrolling || IsUnrolled)
            return;

        animationStartValue = runtimeMaterial.GetFloat(rollPropertyId);
        elapsed = 0f;
        isUnrolling = true;
        PlayUnrollSound();

        if (unrollDuration <= 0f)
            CompleteUnroll();
    }

    private void PlayUnrollSound()
    {
        if (unrollClip == null)
            return;

        if (unrollAudioSource == null)
            unrollAudioSource = GetComponent<AudioSource>();

        if (unrollAudioSource == null)
        {
            unrollAudioSource = gameObject.AddComponent<AudioSource>();
            unrollAudioSource.playOnAwake = false;
            unrollAudioSource.loop = false;
            unrollAudioSource.spatialBlend = 1f;
            unrollAudioSource.dopplerLevel = 0f;
            unrollAudioSource.minDistance = 0.5f;
            unrollAudioSource.maxDistance = 5f;
        }

        if (!unrollAudioSource.isActiveAndEnabled)
        {
            Debug.LogWarning("The paper's Unroll Audio Source must be active and enabled.", this);
            return;
        }

        // Let the clip finish naturally, even after the button is hidden.
        unrollAudioSource.PlayOneShot(unrollClip, unrollVolume);
    }

    private void Update()
    {
        if (!isUnrolling)
            return;

        elapsed += Time.deltaTime;
        float progress = unrollDuration > 0f ? Mathf.Clamp01(elapsed / unrollDuration) : 1f;
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
        runtimeMaterial.SetFloat(rollPropertyId,
            Mathf.Lerp(animationStartValue, unrolledValue, easedProgress));

        if (progress >= 1f)
            CompleteUnroll();
    }

    private void CompleteUnroll()
    {
        runtimeMaterial.SetFloat(rollPropertyId, unrolledValue);
        isUnrolling = false;
        IsUnrolled = true;

        // An accidental reference to the paper or an ancestor must not hide the paper.
        if (buttonRoot != null && !transform.IsChildOf(buttonRoot.transform))
            buttonRoot.SetActive(false);

        onUnrolled.Invoke();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial == null)
            return;

        if (paperRenderer != null)
        {
            Material[] materials = paperRenderer.sharedMaterials;
            if (materialIndex >= 0 && materialIndex < materials.Length &&
                materials[materialIndex] == runtimeMaterial)
            {
                materials[materialIndex] = originalMaterial;
                paperRenderer.sharedMaterials = materials;
            }
        }

        Destroy(runtimeMaterial);
    }
}
