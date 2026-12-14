using System;
using System.Collections;
using ForestGarden;
using JusticeScale.Scripts.Scales;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class ForestStoryFlow : MonoBehaviour
{
    public enum Stage { Opening, Bench, Flowers, Scale, Greenhouse, Book, Ending, Complete }
    [Serializable]
    public class Area
    {
        public Collider volume;
        public Transform center;
        [Min(.1f)] public float radius = 2.5f;
        public bool Contains(Transform head)
        {
            if (!head) return false;
            if (volume)
            {
                if (!volume.enabled || !volume.gameObject.activeInHierarchy) return false;
                var point = head.position; point.y = volume.bounds.center.y;
                return (volume.ClosestPoint(point) - point).sqrMagnitude <= .0001f;
            }
            if (!center) return false;
            var offset = head.position - center.position; offset.y = 0;
            return offset.sqrMagnitude <= radius * radius;
        }
    }

    public ForestNarrationPlayer narrator;
    public Transform playerHead;
    public LinearArrowGuide arrows;
    public Area flowersArea = new Area(), scaleArea = new Area(), greenhouseArea = new Area(), bookArea = new Area();
    public ForestNarrationPlayer.SubtitleView openingSubtitle, benchSubtitle, flowersSubtitle, scaleSubtitle, greenhouseSubtitle, bookSubtitle;
    public GardenPot[] pots = new GardenPot[0];
    public PaperRevealSurface[] papers = new PaperRevealSurface[0];
    public TriggerScale rightTray;
    public BookPageController book;
    public BookMemoryProgress memories;
    public ForestEndingEffects endingEffects;
    public GameObject completionPanel;
    [Min(0f)] public float openingDelay = .8f;
    [Min(0f)] public float benchRestSeconds = 10f;
    [Min(0f)] public float greenhouseRestSeconds = 8f;
    [Min(.1f)] public float placementHoldSeconds = .5f;
    [Min(0f)] public float finalReadingSeconds = 6f;
    [Min(0f)] public float maximumEffectTailSeconds = 15f;
    public UnityEvent onExperienceCompleted = new UnityEvent();
    public Stage CurrentStage { get; private set; }
    public bool BenchArrived { get; private set; }
    bool entered, sproutQueued, bloomQueued, scaleCompleteQueued, starsQueued, endingQueued;
    float placedTime, finalReadTime;

    void Awake()
    {
        foreach (var view in new[] { openingSubtitle, benchSubtitle, flowersSubtitle, scaleSubtitle, greenhouseSubtitle, bookSubtitle }) view?.Hide();
        if (completionPanel) completionPanel.SetActive(false);
        if (arrows) { arrows.showFirstOnStart = false; arrows.HideAllArrows(); }
    }

    void OnEnable() { if (narrator) narrator.LinePreparing += PrepareLine; }
    void OnDisable() { if (narrator) narrator.LinePreparing -= PrepareLine; StopAllCoroutines(); }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(openingDelay);
        Speak("01", openingSubtitle, () => Advance(Stage.Bench, 0));
    }

    public void NotifyBenchArrived() => BenchArrived = true;

    void Update()
    {
        switch (CurrentStage)
        {
            case Stage.Bench:
                if (!entered && BenchArrived)
                {
                    entered = true; HideArrows();
                    Speak("02", benchSubtitle, () => StartCoroutine(RestThenAdvance(benchRestSeconds, Stage.Flowers, 1)));
                }
                break;
            case Stage.Flowers:
                if (!Enter(flowersArea, "03-INTRO", flowersSubtitle)) break;
                bool sprouted = false, allBloomed = pots.Length > 0;
                foreach (var pot in pots)
                {
                    bool mature = pot && (pot.Stage == GardenPot.PlantStage.Bloomed || pot.Stage == GardenPot.PlantStage.Picked);
                    sprouted |= pot && (pot.Stage == GardenPot.PlantStage.Sprouted || mature);
                    allBloomed &= mature;
                }
                if (sprouted && !sproutQueued) { sproutQueued = true; Speak("03-SPROUT", flowersSubtitle); }
                if (allBloomed && !bloomQueued)
                {
                    bloomQueued = true; Speak("03-BLOOM", flowersSubtitle, () => Advance(Stage.Scale, 2));
                }
                break;
            case Stage.Scale:
                if (!Enter(scaleArea, "04-INTRO", scaleSubtitle)) break;
                placedTime = AllReframedAndPlaced() ? placedTime + Time.deltaTime : 0f;
                if (placedTime >= placementHoldSeconds && !scaleCompleteQueued)
                {
                    scaleCompleteQueued = true; Speak("04-COMPLETE", scaleSubtitle, () => Advance(Stage.Greenhouse, 3));
                }
                break;
            case Stage.Greenhouse:
                if (!entered && greenhouseArea.Contains(playerHead))
                {
                    entered = true; HideArrows();
                    Speak("05", greenhouseSubtitle, () => StartCoroutine(RestThenAdvance(greenhouseRestSeconds, Stage.Book, 4)));
                }
                break;
            case Stage.Book:
                if (!Enter(bookArea, "06-INTRO", bookSubtitle)) break;
                if (memories && memories.CollectionStarted && !starsQueued)
                {
                    starsQueued = true; Speak("06-STARS", bookSubtitle);
                }
                bool canEnd = memories && memories.TotalStars > 0 && memories.CollectedStars == memories.TotalStars &&
                    book && !book.IsTurning && book.CurrentPage == 7 && bookArea.Contains(playerHead) && narrator && !narrator.IsSpeaking;
                finalReadTime = canEnd ? finalReadTime + Time.unscaledDeltaTime : 0f;
                if (canEnd && finalReadTime >= finalReadingSeconds && !endingQueued)
                {
                    endingQueued = true; CurrentStage = Stage.Ending;
                    Speak("07", bookSubtitle, () => StartCoroutine(FinishExperience()));
                }
                break;
        }
    }

    bool Enter(Area area, string segment, ForestNarrationPlayer.SubtitleView view)
    {
        if (entered) return true;
        if (!area.Contains(playerHead)) return false;
        entered = true; HideArrows(); Speak(segment, view); return true;
    }

    public bool AllReframedAndPlaced()
    {
        if (!rightTray || papers.Length == 0) return false;
        foreach (var paper in papers)
        {
            if (!paper || !paper.IsRevealed || !paper.transform.IsChildOf(rightTray.transform)) return false;
            var grab = paper.GetComponent<Grabbable>(); var body = paper.GetComponent<Rigidbody>();
            if (grab && grab.SelectingPointsCount > 0 || !body || body.isKinematic) return false;
        }
        return true;
    }

    void Advance(Stage stage, int arrow)
    {
        CurrentStage = stage; entered = false;
        if (arrows) arrows.ShowGuide(arrow);
    }
    void HideArrows() { if (arrows) arrows.HideAllArrows(); }
    void Speak(string id, ForestNarrationPlayer.SubtitleView view, Action finished = null)
    {
        if (narrator) narrator.Enqueue(id, view, finished);
    }
    IEnumerator RestThenAdvance(float seconds, Stage stage, int arrow)
    {
        if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
        Advance(stage, arrow);
    }
    void PrepareLine(string id) { if (id == "07-09" && endingEffects) endingEffects.PlayEnding(); }
    IEnumerator FinishExperience()
    {
        float until = Time.realtimeSinceStartup + maximumEffectTailSeconds;
        while (endingEffects && !endingEffects.loopEffects && endingEffects.IsPlaying && Time.realtimeSinceStartup < until) yield return null;
        CurrentStage = Stage.Complete;
        if (completionPanel) completionPanel.SetActive(true);
        onExperienceCompleted.Invoke();
    }
}
