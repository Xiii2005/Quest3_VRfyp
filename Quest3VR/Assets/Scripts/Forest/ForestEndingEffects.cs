using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestEndingEffects : MonoBehaviour
{
    public ParticleSystem[] trails = new ParticleSystem[0];
    public AudioSource chimeSource;
    public AudioClip[] chimeClips = new AudioClip[0];
    [Range(0f, 1f)] public float chimeVolume = .25f;
    [Min(0f)] public float chimeInterval = 1.5f;
    public bool loopEffects = true;
    public bool HasPlayed { get; private set; }
    public float StartedAt { get; private set; }
    bool chimesRunning;

    void Reset() => chimeSource = GetComponent<AudioSource>();
    void OnValidate() { if (!chimeSource) chimeSource = GetComponent<AudioSource>(); }
    void Awake()
    {
        foreach (var trail in trails) if (trail) trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void PlayEnding()
    {
        if (HasPlayed || !isActiveAndEnabled) return;
        HasPlayed = true;
        StartedAt = Time.realtimeSinceStartup;
        foreach (var trail in trails)
        {
            if (!trail) continue;
            trail.gameObject.SetActive(true);
            foreach (var system in trail.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.loop = loopEffects;
                main.stopAction = ParticleSystemStopAction.None;
            }
            trail.Play(true);
        }
        chimesRunning = true; StartCoroutine(PlayChimes());
    }

    IEnumerator PlayChimes()
    {
        if (!chimeSource) chimeSource = GetComponent<AudioSource>();
        var clips = new List<AudioClip>();
        foreach (var clip in chimeClips)
            if (clip && !clips.Contains(clip)) clips.Add(clip);
        int last = -1;
        for (int played = 0; clips.Count > 0 && (loopEffects || played < clips.Count); played++)
        {
            int index = Random.Range(0, clips.Count - (clips.Count > 1 && last >= 0 ? 1 : 0));
            if (clips.Count > 1 && index >= last && last >= 0) index++;
            var clip = clips[index];
            last = index;
            if (clip && chimeSource && chimeSource.isActiveAndEnabled) chimeSource.PlayOneShot(clip, chimeVolume);
            float pitch = chimeSource ? Mathf.Max(.01f, Mathf.Abs(chimeSource.pitch)) : 1f;
            yield return new WaitForSecondsRealtime(clip.length / pitch + Mathf.Max(0f, chimeInterval));
        }
        chimesRunning = false;
    }

    public void StopEnding()
    {
        StopAllCoroutines();
        chimesRunning = false;
        if (chimeSource) chimeSource.Stop();
        foreach (var trail in trails)
            if (trail) trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void OnDisable() => StopEnding();

    public bool IsPlaying
    {
        get
        {
            if (chimesRunning) return true;
            foreach (var trail in trails) if (trail && trail.IsAlive(true)) return true;
            return chimeSource && chimeSource.isPlaying;
        }
    }
}
