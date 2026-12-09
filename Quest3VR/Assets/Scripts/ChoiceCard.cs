using System.Collections;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using UnityEngine;

public class ChoiceCard : MonoBehaviour
{
    public ChoicePreviewController previewController;
    public int optionIndex;
    public Transform cardVisual;
    public GrabInteractable grabInteractable;
    public Vector3 flipAxis = Vector3.right;
    [Min(0.05f)] public float flipDuration = 0.5f;
    public AudioSource audioSource;
    public AudioClip flipClip;
    public AudioClip putOnTableClip;
    public Collider[] tableColliders = new Collider[0];
    [Range(0f, 1f)] public float flipVolume = 0.5f;
    [Range(0f, 1f)] public float putOnTableVolume = 0.6f;

    private Quaternion frontRotation;
    private IController lastController;
    private bool lastButton;
    private bool showingBack;
    private bool isFlipping;
    private bool placementArmed;
    private float lastPlacementSound = float.NegativeInfinity;
    public bool IsFlipping => isFlipping;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (cardVisual == null)
        {
            Debug.LogError("ChoiceCard: assign Card Visual.", this);
            enabled = false;
            return;
        }

        frontRotation = cardVisual.localRotation;
    }

    private void Update()
    {
        if (IsGrabbed()) placementArmed = true;
        IController controller = FindController(grabInteractable);

        if (controller == null || !controller.IsConnected)
        {
            lastController = null;
            lastButton = false;
            return;
        }

        bool pressed = controller.ControllerInput.PrimaryButton;

        if (!ReferenceEquals(controller, lastController))
        {
            lastController = controller;
            lastButton = pressed;
            return;
        }

        if (pressed && !lastButton)
            Flip();

        lastButton = pressed;
    }

    private static IController FindController(IInteractableView interactable)
    {
        if (interactable == null) return null;

        foreach (var interactor in interactable.SelectingInteractorViews)
        {
            if (InteractorControllerDecorator.TryGetControllerForInteractor(
                interactor, out IController controller))
                return controller;
        }

        return null;
    }

    public bool IsHeldByController(Handedness hand)
    {
        if (!isActiveAndEnabled || grabInteractable == null ||
            !grabInteractable.isActiveAndEnabled)
            return false;

        foreach (var interactor in grabInteractable.SelectingInteractorViews)
        {
            if (InteractorControllerDecorator.TryGetControllerForInteractor(
                    interactor, out IController controller) &&
                controller != null && controller.IsConnected &&
                controller.Handedness == hand)
                return true;
        }

        return false;
    }

    public void Preview()
    {
        if (isActiveAndEnabled && previewController != null)
            previewController.PreviewChoice(optionIndex);
    }

    public void Flip()
    {
        if (!isActiveAndEnabled || isFlipping ||
            (previewController != null && !previewController.CanPreview))
            return;

        Preview();
        showingBack = !showingBack;
        StartCoroutine(FlipRoutine());
    }

    private Quaternion TargetRotation()
    {
        Vector3 axis = flipAxis.sqrMagnitude > 0.001f
            ? flipAxis.normalized : Vector3.right;

        return frontRotation *
            Quaternion.AngleAxis(showingBack ? 180f : 0f, axis);
    }

    private IEnumerator FlipRoutine()
    {
        isFlipping = true;
        PlaySound(flipClip, flipVolume);

        Quaternion start = cardVisual.localRotation;
        Quaternion end = TargetRotation();
        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, flipDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);

            cardVisual.localRotation =
                Quaternion.Slerp(start, end, progress);

            yield return null;
        }

        cardVisual.localRotation = end;
        isFlipping = false;
        if (previewController != null) previewController.NotifyCardFlipped(optionIndex);
    }

    private bool IsGrabbed() => grabInteractable != null &&
        grabInteractable.State == InteractableState.Select;

    private void OnCollisionEnter(Collision collision) => TryPlayPlacement(collision);
    private void OnCollisionStay(Collision collision) => TryPlayPlacement(collision);

    private void TryPlayPlacement(Collision collision)
    {
        if (!isActiveAndEnabled || !placementArmed || IsGrabbed() ||
            Time.time - lastPlacementSound < 0.25f || tableColliders == null)
            return;

        bool isTable = false;
        foreach (var table in tableColliders)
            if (table != null && collision.collider == table) { isTable = true; break; }
        if (!isTable) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < 0.5f) continue;
            placementArmed = false;
            lastPlacementSound = Time.time;
            PlaySound(putOnTableClip, putOnTableVolume);
            return;
        }
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isFlipping = false;
        placementArmed = false;
        lastController = null;
        lastButton = false;

        if (cardVisual != null)
            cardVisual.localRotation = TargetRotation();
    }
}
