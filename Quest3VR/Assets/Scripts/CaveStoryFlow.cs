using System.Collections;
using JusticeScale.Scripts.Scales;
using Oculus.Interaction;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class CaveStoryFlow : MonoBehaviour
{
    [System.Serializable]
    public class SubtitleView
    {
        public GameObject root;
        public TMP_Text text;
        public void Hide() { if (root != null) root.SetActive(false); }
    }

    public CaveNarrationPlayer narrator;
    public Transform playerHead;
    public LinearArrowGuide arrows;
    public Transform balanceArrivalPoint;
    [Min(0.1f)] public float balanceArrivalRadius = 1.25f;
    [Min(0f)] public float openingDelay = 0.75f;
    public TriggerScale leftTray;
    public PaperRollController[] targetPapers;
    [Min(0.1f)] public float placementHoldTime = 0.35f;
    public ChoiceZoneTrigger choiceTrigger;
    public ChoicePreviewController choices;
    public ClockZoneSequence clocks;
    public EnvironmentExitSequence environment;
    public CaveZoneLighting zoneLighting;
    public SubtitleView wakeSubtitle, balanceSubtitle, choicesSubtitle, clockSubtitle, boatSubtitle;

    private bool openingQueued, balanceEntered, firstPaperPlaced, scaleComplete;
    private float allPlacedTime;
    private float[] releasedTimes;

#if UNITY_EDITOR
    public bool CanRecoverScale => balanceEntered && !scaleComplete;
#endif

    private void Awake()
    {
        if (zoneLighting != null) zoneLighting.ShowWake();
        foreach (var view in new[] { wakeSubtitle, balanceSubtitle, choicesSubtitle, clockSubtitle, boatSubtitle })
            view?.Hide();
        releasedTimes = new float[targetPapers == null ? 0 : targetPapers.Length];
        if (arrows != null) arrows.showFirstOnStart = false;
        if (choiceTrigger != null) choiceTrigger.enabled = false;
        if (choices != null)
        {
            choices.previewEnabled = false;
            if (choices.choosingPrompt != null) choices.choosingPrompt.SetActive(false);
            choices.onZoneEntered.AddListener(StartChoices);
            choices.whenAllCardsExplored.AddListener(CompleteChoices);
        }
        if (clocks != null)
        {
            clocks.entryEnabled = false;
            clocks.onZoneEntered.AddListener(EnterClocks);
            clocks.onNarrationReady.AddListener(StartClocks);
            clocks.onTimeUp.AddListener(CompleteClocks);
        }
        if (environment != null) environment.onPlayerBoarded.AddListener(OnBoarded);
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(openingDelay);
        Speak("VO_CAVE_01_INTRO", wakeSubtitle, finished: () => arrows?.ShowBalanceArrows());
        openingQueued = true;
    }

    private void Update()
    {
        if (openingQueued && !balanceEntered && playerHead != null && balanceArrivalPoint != null)
        {
            Vector3 delta = playerHead.position - balanceArrivalPoint.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= balanceArrivalRadius * balanceArrivalRadius)
            {
                balanceEntered = true;
                if (zoneLighting != null) zoneLighting.ShowScale();
                Speak("VO_CAVE_02_INTRO", balanceSubtitle);
            }
        }
        if (!balanceEntered || scaleComplete || leftTray == null || releasedTimes.Length == 0) return;
        bool all = true;
        for (int i = 0; i < targetPapers.Length; i++)
        {
            var paper = targetPapers[i];
            var body = paper != null ? paper.GetComponent<Rigidbody>() : null;
            var grab = paper != null ? paper.GetComponent<Grabbable>() : null;
            bool placed = paper != null && paper.isActiveAndEnabled && body != null &&
                !body.isKinematic && (grab == null || grab.GrabPoints.Count == 0) &&
                paper.transform.IsChildOf(leftTray.transform);
            releasedTimes[i] = placed ? releasedTimes[i] + Time.deltaTime : 0f;
            bool stable = releasedTimes[i] >= placementHoldTime;
            all &= stable;
            if (!stable || firstPaperPlaced) continue;
            firstPaperPlaced = true;
            Speak("VO_CAVE_02_FIRST_PLACEMENT", balanceSubtitle);
        }
        allPlacedTime = all ? allPlacedTime + Time.deltaTime : 0f;
        if (allPlacedTime >= placementHoldTime) CompleteScale();
    }

    [ContextMenu("Test/Complete Scale")]
    public void CompleteScale()
    {
        if (!Application.isPlaying || scaleComplete) return;
        scaleComplete = true;
        Speak("VO_CAVE_02_COMPLETE", balanceSubtitle, finished: () =>
        {
            if (choiceTrigger != null) choiceTrigger.enabled = true;
            arrows?.ShowChoicesArrows();
        });
    }

    private void StartChoices()
    {
        if (zoneLighting != null) zoneLighting.ShowChoices();
        Speak("VO_CAVE_03_OPENING", choicesSubtitle);
        Speak("VO_CAVE_03_WORK", choicesSubtitle, started: choices.NarrateWork, finished: choices.StopNarrationAudio);
        Speak("VO_CAVE_03_STUDY", choicesSubtitle, started: choices.NarrateStudy, finished: choices.StopNarrationAudio);
        Speak("VO_CAVE_03_OTHER", choicesSubtitle, started: choices.NarrateCoffee, finished: choices.StopNarrationAudio);
        Speak("VO_CAVE_03_REFLECTION", choicesSubtitle, finished: choices.BeginChoosing);
    }

    private void CompleteChoices()
    {
        Speak("VO_CAVE_03_COMPLETE", choicesSubtitle, started: () =>
        {
            if (choices.completionReminder != null) choices.completionReminder.SetActive(false);
        }, finished: () =>
        {
            choices.FinishClosingNarration();
            if (clocks != null) clocks.entryEnabled = true;
            arrows?.ShowClockArrows();
        });
    }

    private void StartClocks()
    {
        Speak("VO_CAVE_04_INTRO", clockSubtitle);
        Speak("VO_CAVE_04_URGENCY", clockSubtitle, started: clocks.StartUrgency);
    }

    private void EnterClocks()
    {
        if (zoneLighting != null) zoneLighting.ShowClocks();
    }

    private void CompleteClocks() => Speak("VO_CAVE_04_TIME_UP", clockSubtitle,
        finished: clocks.NotifyNarrationFinished);

    private void OnBoarded()
    {
        if (zoneLighting != null) zoneLighting.HideAll();
        Speak("VO_CAVE_05_BOARDED", boatSubtitle);
    }

    private void Speak(string id, SubtitleView view, System.Action started = null, System.Action finished = null)
        => narrator.Enqueue(id, view.text, view.root, started, finished);

    private void OnDestroy()
    {
        if (choices != null)
        {
            choices.onZoneEntered.RemoveListener(StartChoices);
            choices.whenAllCardsExplored.RemoveListener(CompleteChoices);
        }
        if (clocks != null)
        {
            clocks.onZoneEntered.RemoveListener(EnterClocks);
            clocks.onNarrationReady.RemoveListener(StartClocks);
            clocks.onTimeUp.RemoveListener(CompleteClocks);
        }
        if (environment != null) environment.onPlayerBoarded.RemoveListener(OnBoarded);
    }
}
