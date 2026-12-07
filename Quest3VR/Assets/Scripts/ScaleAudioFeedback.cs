using System.Collections.Generic;
using JusticeScale.Scripts.Scales;
using Oculus.Interaction;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class ScaleAudioFeedback : MonoBehaviour
{
    public TriggerScale leftTray;
    public TriggerScale rightTray;
    public Transform balanceBeam;
    public AudioSource leftPlacementSource;
    public AudioSource rightPlacementSource;
    public AudioSource movementSource;

    public AudioClip[] placementClips = new AudioClip[1];
    [Range(0f, 1f)] public float placementVolume = 0.6f;
    [Min(0f)] public float releaseDelay = 0.12f;
    [Min(0f)] public float placementCooldown = 0.5f;

    public AudioClip movementLoop;
    [Range(0f, 1f)] public float movementVolume = 0.15f;
    [Min(0.01f)] public float minimumAngularSpeed = 0.8f;
    [Min(0.1f)] public float fullVolumeAngularSpeed = 15f;
    [Min(0.01f)] public float movementFadeTime = 0.2f;

    private sealed class PaperState
    {
        public bool seen;
        public bool played;
        public float releasedAt = -1f;
    }

    private sealed class TrayState
    {
        public readonly List<PaperRollController> papers = new List<PaperRollController>();
        public readonly List<PaperRollController> removed = new List<PaperRollController>();
        public readonly Dictionary<PaperRollController, PaperState> states =
            new Dictionary<PaperRollController, PaperState>();
    }

    private readonly TrayState leftState = new TrayState();
    private readonly TrayState rightState = new TrayState();
    private readonly Dictionary<PaperRollController, float> lastPlacement =
        new Dictionary<PaperRollController, float>();
    private float nextSample;
    private Quaternion previousRotation;
    private bool havePreviousRotation;

    private void OnEnable()
    {
        nextSample = Time.time + 0.25f;
        havePreviousRotation = false;
    }

    private void Update()
    {
        if (Time.time < nextSample) return;
        nextSample = Time.time + 0.05f;
        SampleTray(leftTray, leftPlacementSource, leftState);
        SampleTray(rightTray, rightPlacementSource, rightState);
    }

    private void SampleTray(TriggerScale tray, AudioSource source, TrayState state)
    {
        if (tray == null) return;
        foreach (var entry in state.states) entry.Value.seen = false;
        state.papers.Clear();
        tray.GetComponentsInChildren(false, state.papers);

        foreach (var paper in state.papers)
        {
            var body = paper.GetComponent<Rigidbody>();
            if (body == null) continue;
            if (!state.states.TryGetValue(paper, out var item))
            {
                item = new PaperState();
                state.states.Add(paper, item);
            }
            item.seen = true;
            var grab = paper.GetComponent<Grabbable>();
            if (body.isKinematic || (grab != null && grab.GrabPoints.Count > 0))
            {
                item.releasedAt = -1f;
                item.played = false;
                continue;
            }
            if (item.played) continue;
            if (item.releasedAt < 0f) item.releasedAt = Time.time;
            if (Time.time - item.releasedAt < releaseDelay) continue;

            item.played = true;
            if (lastPlacement.TryGetValue(paper, out float last) && Time.time - last < placementCooldown)
                continue;
            lastPlacement[paper] = Time.time;
            PlayPlacement(source);
        }

        state.removed.Clear();
        foreach (var entry in state.states)
            if (entry.Key == null || !entry.Value.seen) state.removed.Add(entry.Key);
        foreach (var paper in state.removed) state.states.Remove(paper);
    }

    private void PlayPlacement(AudioSource source)
    {
        if (source == null || placementClips == null) return;
        int validCount = 0;
        foreach (var clip in placementClips) if (clip != null) validCount++;
        if (validCount == 0) return;
        int choice = Random.Range(0, validCount);
        foreach (var clip in placementClips)
        {
            if (clip == null) continue;
            if (choice-- != 0) continue;
            source.pitch = Random.Range(0.96f, 1.04f);
            source.PlayOneShot(clip, placementVolume);
            return;
        }
    }

    private void FixedUpdate()
    {
        if (balanceBeam == null || movementSource == null) return;
        Quaternion current = balanceBeam.localRotation;
        float speed = havePreviousRotation
            ? Quaternion.Angle(previousRotation, current) / Time.fixedDeltaTime : 0f;
        previousRotation = current;
        havePreviousRotation = true;

        if (movementLoop == null)
        {
            movementSource.Stop();
            movementSource.volume = 0f;
            return;
        }
        if (movementSource.clip != movementLoop)
        {
            movementSource.Stop();
            movementSource.clip = movementLoop;
            movementSource.volume = 0f;
        }
        movementSource.loop = true;
        float fullSpeed = Mathf.Max(minimumAngularSpeed + 0.01f, fullVolumeAngularSpeed);
        float target = Mathf.InverseLerp(minimumAngularSpeed, fullSpeed, speed) * movementVolume;
        movementSource.volume = Mathf.MoveTowards(movementSource.volume, target,
            Mathf.Max(0.01f, movementVolume) * Time.fixedDeltaTime / Mathf.Max(0.01f, movementFadeTime));
        if (target > 0f && !movementSource.isPlaying) movementSource.Play();
        if (target <= 0f && movementSource.volume <= 0.001f) movementSource.Stop();
    }

    private void OnDisable()
    {
        if (leftPlacementSource != null) leftPlacementSource.Stop();
        if (rightPlacementSource != null) rightPlacementSource.Stop();
        if (movementSource != null)
        {
            movementSource.Stop();
            movementSource.volume = 0f;
        }
        leftState.states.Clear();
        rightState.states.Clear();
        lastPlacement.Clear();
        havePreviousRotation = false;
    }
}
