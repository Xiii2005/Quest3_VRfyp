using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestEndingEffects : MonoBehaviour
{
    public ParticleSystem[] trails = new ParticleSystem[0];
    public AudioSource chimeSource;
    public AudioClip[] chimeClips = new AudioClip[0];
    [Range(0f, 1f)] public float chimeVolume = .25f;
    [Min(0f)] public float chimeInterval = 1.5f;
    public bool HasPlayed { get; private set; }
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
        foreach (var trail in trails)
            if (trail) { trail.gameObject.SetActive(true); trail.Play(true); }
        chimesRunning = true; StartCoroutine(PlayChimes());
    }

    IEnumerator PlayChimes()
    {
        if (!chimeSource) chimeSource = GetComponent<AudioSource>();
        foreach (var clip in chimeClips)
        {
            if (clip && chimeSource && chimeSource.isActiveAndEnabled) chimeSource.PlayOneShot(clip, chimeVolume);
            if (chimeInterval > 0f) yield return new WaitForSecondsRealtime(chimeInterval);
        }
        chimesRunning = false;
    }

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
