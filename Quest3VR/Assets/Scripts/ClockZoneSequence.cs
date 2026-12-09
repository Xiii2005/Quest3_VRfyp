using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public sealed class ClockZoneSequence : MonoBehaviour
{
    public BoxCollider triggerZone;
    public Transform playerHead;
    public bool entryEnabled = true;
    public Light[] zoneLights = new Light[0];
    public ClockHandRotator[] clockHands = new ClockHandRotator[0];
    public CountdownDisplay countdown;
    public GameObject countdownCanvas;
    public AudioSource tickingSource;
    public AudioSource urgentSource;
    public AudioSource[] clockTickSources = new AudioSource[0];

    [Min(0f)] public float lightLeadTime = 1f;
    [Min(0f)] public float clockStartDuration = 2f;
    [Min(0f)] public float countdownDelay = 1f;
    [Min(0f)] public float normalCountdownRate = 1f;
    [Min(0f)] public float urgentStartHours = 6f;
    [Min(0f)] public float urgentCountdownRate = 1800f;
    [Min(0f)] public float urgentHandMultiplier = 4f;
    [Min(0f)] public float speedChangeDuration = 2f;
    public UnityEvent onZoneEntered = new UnityEvent();
    public UnityEvent onNarrationReady = new UnityEvent();
    public UnityEvent onTimeUp = new UnityEvent();
    public UnityEvent onReadyForNextFlow = new UnityEvent();

    private float[] originalSpeeds;
    private float handRate;
    private bool entered;
    private bool counting;
    private bool urgent;
    private bool finished;
    private bool narrationFinished;
    private bool nextFlowStarted;
    private Coroutine speedRoutine;

    private void Awake()
    {
        originalSpeeds = new float[clockHands.Length];
        for (int i = 0; i < clockHands.Length; i++)
            if (clockHands[i] != null) originalSpeeds[i] = clockHands[i].baseSpeed;

        ApplySpeed(0f, normalCountdownRate);
        if (countdown != null) countdown.isTimerRunning = false;
        if (countdownCanvas != null) countdownCanvas.SetActive(false);
        foreach (var light in zoneLights)
            if (light != null) light.enabled = false;
        StopSounds();
    }

    private void Update()
    {
        if (counting && !finished && countdown != null && countdown.timeRemaining <= 0f)
        {
            finished = true;
            counting = false;
            if (speedRoutine != null) StopCoroutine(speedRoutine);
            ApplySpeed(0f, 0f);
            StopSounds();
            onTimeUp.Invoke();
            TryStartNextFlow();
        }

        if (!entryEnabled || entered || triggerZone == null || playerHead == null ||
            !triggerZone.enabled || !triggerZone.gameObject.activeInHierarchy) return;
        Vector3 offset = triggerZone.transform.InverseTransformPoint(playerHead.position) - triggerZone.center;
        Vector3 half = triggerZone.size * 0.5f;
        if (Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z)
        {
            entered = true;
            StartCoroutine(EnterSequence());
        }
    }

    private IEnumerator EnterSequence()
    {
        onZoneEntered.Invoke();
        foreach (var light in zoneLights)
            if (light != null) light.enabled = true;
        yield return new WaitForSeconds(lightLeadTime);
        foreach (var source in clockTickSources)
            if (source != null) source.Play();
        yield return ChangeSpeed(1f, normalCountdownRate, clockStartDuration);
        yield return new WaitForSeconds(countdownDelay);
        if (countdown == null) yield break;
        if (countdownCanvas != null) countdownCanvas.SetActive(true);
        countdown.isTimerRunning = true;
        counting = true;
        if (tickingSource != null) tickingSource.Play();
        onNarrationReady.Invoke();
    }

    [ContextMenu("Test/Start Urgency")]
    public void StartUrgency()
    {
        if (!Application.isPlaying || !counting || finished || urgent) return;
        urgent = true;
        StopSounds();
        if (countdown != null && urgentStartHours > 0f)
            countdown.timeRemaining = Mathf.Min(countdown.timeRemaining, urgentStartHours * 3600f);
        if (urgentSource != null)
        {
            urgentSource.loop = true;
            urgentSource.Play();
        }
        StartSpeedChange(urgentHandMultiplier, urgentCountdownRate);
    }

    [ContextMenu("Test/Return To Normal")]
    public void ReturnToNormal()
    {
        if (!Application.isPlaying || !counting || finished || !urgent) return;
        urgent = false;
        if (urgentSource != null) urgentSource.Stop();
        foreach (var source in clockTickSources)
            if (source != null) source.Play();
        if (tickingSource != null) tickingSource.Play();
        StartSpeedChange(1f, normalCountdownRate);
    }

    [ContextMenu("Test/Mark Narration Finished")]
    public void NotifyNarrationFinished()
    {
        if (!Application.isPlaying || !entered) return;
        narrationFinished = true;
        TryStartNextFlow();
    }

    private void TryStartNextFlow()
    {
        if (!finished || !narrationFinished || nextFlowStarted) return;
        nextFlowStarted = true;
        onReadyForNextFlow.Invoke();
    }

    private void StartSpeedChange(float targetHands, float targetTimer)
    {
        if (speedRoutine != null) StopCoroutine(speedRoutine);
        speedRoutine = StartCoroutine(ChangeSpeed(targetHands, targetTimer, speedChangeDuration));
    }

    private IEnumerator ChangeSpeed(float targetHands, float targetTimer, float duration)
    {
        float startHands = handRate;
        float startTimer = countdown != null ? countdown.speedMultiplier : normalCountdownRate;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            ApplySpeed(Mathf.Lerp(startHands, targetHands, t), Mathf.Lerp(startTimer, targetTimer, t));
            yield return null;
        }
        ApplySpeed(targetHands, targetTimer);
    }

    private void ApplySpeed(float hands, float timer)
    {
        handRate = hands;
        for (int i = 0; i < clockHands.Length; i++)
            if (clockHands[i] != null) clockHands[i].baseSpeed = originalSpeeds[i] * hands;
        if (countdown != null) countdown.speedMultiplier = timer;
    }

    private void StopSounds()
    {
        if (tickingSource != null) tickingSource.Stop();
        if (urgentSource != null) urgentSource.Stop();
        foreach (var source in clockTickSources)
            if (source != null) source.Stop();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        StopSounds();
        if (countdown != null) countdown.isTimerRunning = false;
        if (originalSpeeds != null) ApplySpeed(0f, 0f);
    }
}
