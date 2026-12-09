using UnityEngine;

[DefaultExecutionOrder(200)]
public class BoatWaterFX : MonoBehaviour
{
    public BoatRowingController rowing;
    public ParticleSystem leftRipple;
    public ParticleSystem rightRipple;
    public ParticleSystem wake;
    public AudioSource strokeAudioSource;
    public AudioClip[] strokeClips = new AudioClip[3];
    [Range(0f, 1f)] public float strokeVolume = 0.7f;

    private Vector3 previousPosition;
    private bool havePosition;
    private bool wakePlaying;
    private AudioClip lastStrokeClip;

    private void Awake()
    {
        Clear(leftRipple);
        Clear(rightRipple);
        Clear(wake);
    }

    public void PlayStrokeRipples()
    {
        Replay(leftRipple);
        Replay(rightRipple);
        PlayStrokeSound();
    }

    [ContextMenu("Test/Play Stroke Sound")]
    public void PlayStrokeSound()
    {
        if (!Application.isPlaying || strokeAudioSource == null || strokeClips == null)
            return;

        AudioClip chosen = null;
        int count = 0;
        foreach (var clip in strokeClips)
        {
            if (clip == null || clip == lastStrokeClip) continue;
            if (Random.Range(0, ++count) == 0) chosen = clip;
        }

        if (chosen == null)
            foreach (var clip in strokeClips)
                if (clip != null) { chosen = clip; break; }

        if (chosen == null) return;
        lastStrokeClip = chosen;
        strokeAudioSource.PlayOneShot(chosen, strokeVolume);
    }

    private void LateUpdate()
    {
        if (rowing == null || rowing.boat == null || wake == null)
            return;

        Vector3 position = rowing.boat.position;
        Vector3 delta = position - previousPosition;
        delta.y = 0f;

        float speed = havePosition && Time.deltaTime > 0f
            ? delta.magnitude / Time.deltaTime
            : 0f;

        previousPosition = position;
        havePosition = true;

        bool moving = rowing.IsRowing && speed > 0.02f;
        if (moving == wakePlaying) return;

        wakePlaying = moving;

        if (moving)
            wake.Play(true);
        else
            wake.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private static void Replay(ParticleSystem effect)
    {
        if (effect == null) return;

        effect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        effect.Play(true);
    }

    private static void Clear(ParticleSystem effect)
    {
        if (effect != null)
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDisable()
    {
        if (wake != null)
            wake.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        wakePlaying = false;
        havePosition = false;
    }
}
