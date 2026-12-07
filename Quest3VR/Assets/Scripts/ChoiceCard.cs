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

    private Quaternion frontRotation;
    private IController lastController;
    private bool lastButton;
    private bool showingBack;
    private bool isFlipping;
    public bool IsFlipping => isFlipping;

    private void Awake()
    {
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

    private void OnDisable()
    {
        StopAllCoroutines();
        isFlipping = false;
        lastController = null;
        lastButton = false;

        if (cardVisual != null)
            cardVisual.localRotation = TargetRotation();
    }
}
