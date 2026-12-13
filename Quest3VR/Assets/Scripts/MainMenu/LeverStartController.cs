using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class LeverStartController : MonoBehaviour
{
    [SerializeField] private Grabbable grabbable;
    [SerializeField] private Transform movingLever;
    [SerializeField] private Transform rotationFrame;
    [SerializeField] private float travelAngle = -60f;
    [SerializeField, Range(.5f, 1f)] private float activationProgress = .94f;
    [SerializeField, Min(0f)] private float endHoldTime = .12f;
    [SerializeField] private UnityEvent onPulled = new UnityEvent();
    [SerializeField] private AudioSource movementSource;

    public bool Activated { get; private set; }
    public float Progress { get; private set; }
    private Vector3 startDirection;
    private float heldAtEnd;
    private Vector3 lastDirection;
    private bool movementSoundPlayed;

    private void Awake()
    {
        if (!grabbable || !movingLever || !rotationFrame || Mathf.Abs(travelAngle) < .01f)
        {
            Debug.LogError("Lever Start Controller needs its grab, moving lever, rotation frame and travel angle.", this);
            enabled = false;
            return;
        }
        startDirection = Quaternion.Inverse(rotationFrame.rotation) * movingLever.up;
        lastDirection = movingLever.up;
    }

    private void Update()
    {
        if (Activated || !grabbable || !movingLever || !rotationFrame) return;
        Vector3 axis = rotationFrame.forward;
        Vector3 initial = Vector3.ProjectOnPlane(rotationFrame.rotation * startDirection, axis);
        Vector3 current = Vector3.ProjectOnPlane(movingLever.up, axis);
        Progress = Mathf.Clamp01(Vector3.SignedAngle(initial, current, axis) / travelAngle);
        bool held = grabbable.SelectingPointsCount > 0;
        if (!held) movementSoundPlayed = false;
        if (held && !movementSoundPlayed && movementSource && movementSource.isActiveAndEnabled &&
            Mathf.Abs(Vector3.SignedAngle(lastDirection, current, axis)) > .05f)
        {
            movementSource.Play();
            movementSoundPlayed = true;
        }
        lastDirection = current;
        if (!held || Progress < activationProgress)
        {
            heldAtEnd = 0f;
            return;
        }
        heldAtEnd += Time.deltaTime;
        if (heldAtEnd < endHoldTime) return;
        Activated = true;
        onPulled.Invoke();
    }
}
