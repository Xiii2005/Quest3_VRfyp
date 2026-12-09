using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class ChoicePreviewController : MonoBehaviour
{
    [System.Serializable]
    public class ChoiceOption
    {
        public string optionName;
        public Transform lightTarget;
        public Transform audioOrigin;
        public AudioClip[] audioClips;
        public AudioSource[] audioSources = new AudioSource[0];
        [Range(0f, 1f)] public float volume = 0.4f;
        public bool loopAudio = true;
        public ParticleSystem[] previewEffects;
    }

    public Light spotlight;
    public float turnSpeed = 90f;
    public bool previewEnabled = true;
    [Range(0f, 1f)] public float spatialBlend = 1f;
    public float minAudioDistance = 1f;
    public float maxAudioDistance = 20f;
    [Range(0f, 1f)] public float narrationSfxVolumeMultiplier = 0.45f;

    public bool requireZoneEntry = true;
    public Vector3 defaultLocalEulerAngles = Vector3.zero;
    public ChoiceCard[] cards;
    public AudioSource switchSfxSource;
    public AudioSource rotationSfxSource;
    public AudioClip spotlightOnClip;
    public AudioClip spotlightRotatingClip;
    public AudioClip spotlightOffClip;
    [Range(0f, 1f)] public float switchSfxVolume = 0.6f;
    [Range(0f, 1f)] public float rotationSfxVolume = 0.3f;
    [Min(0.01f)] public float rotationSfxFadeTime = 0.15f;
    public GameObject choosingPrompt;
    public GameObject completionReminder;
    public UnityEvent onZoneEntered = new UnityEvent();
    public UnityEvent whenAllCardsExplored = new UnityEvent();

    public ChoiceOption[] options = new ChoiceOption[3]
    {
        new ChoiceOption { optionName = "GoToWork" },
        new ChoiceOption { optionName = "StudyFurther" },
        new ChoiceOption { optionName = "CoffeeShop" }
    };

    public bool CanPreview => isActiveAndEnabled && previewEnabled && SessionActive;
    public bool ZoneEntered => zoneEntered;
    public bool SessionCompleted => sessionCompleted;
    public bool LightsFinished => lightsFinished;

    private bool SessionActive => !sessionCompleted && (!requireZoneEntry || zoneEntered);

    private Transform currentLightTarget;
    private int currentPreview = -1;
    private readonly List<AudioSource> playingSources = new List<AudioSource>();
    private readonly HashSet<int> exploredChoices = new HashSet<int>();
    private bool zoneEntered;
    private bool sessionCompleted;
    private bool lightsFinished;

    private void Awake()
    {
        if (spotlight != null)
        {
            spotlight.transform.localRotation = Quaternion.Euler(defaultLocalEulerAngles);
            spotlight.enabled = !requireZoneEntry;
        }

        if (choosingPrompt != null) choosingPrompt.SetActive(true);
        if (completionReminder != null) completionReminder.SetActive(false);
        StopRotationSound();
    }

    private void OnEnable()
    {
        if (spotlight != null) spotlight.enabled = !lightsFinished && (zoneEntered || !requireZoneEntry);
    }

    public void EnterZone()
    {
        if (!isActiveAndEnabled || zoneEntered || sessionCompleted) return;

        zoneEntered = true;
        currentLightTarget = null;
        if (spotlight != null)
        {
            spotlight.transform.localRotation = Quaternion.Euler(defaultLocalEulerAngles);
            spotlight.enabled = true;
        }

        StopRotationSound();
        PlaySwitchSound(spotlightOnClip);
        onZoneEntered.Invoke();
    }

    private void Update()
    {
        UpdateLight(Time.deltaTime);
    }

    private void UpdateLight(float deltaTime)
    {
        if (!SessionActive || spotlight == null || !spotlight.enabled || currentLightTarget == null)
        {
            UpdateRotationSound(false, deltaTime);
            return;
        }

        Vector3 direction =
            currentLightTarget.position - spotlight.transform.position;

        if (direction.sqrMagnitude < 0.001f)
        {
            UpdateRotationSound(false, deltaTime);
            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction, Vector3.up);

        Quaternion previousRotation = spotlight.transform.rotation;
        spotlight.transform.rotation = Quaternion.RotateTowards(
            previousRotation,
            targetRotation,
            Mathf.Max(0f, turnSpeed) * deltaTime
        );
        UpdateRotationSound(Quaternion.Angle(previousRotation, spotlight.transform.rotation) > 0.001f, deltaTime);
    }

    private void LateUpdate()
    {
        if (!CanPreview || options == null || options.Length == 0 || cards == null || cards.Length == 0)
            return;

        int requiredChoices = 0;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == null) continue;
            requiredChoices++;
            if (!exploredChoices.Contains(i)) return;
        }
        if (requiredChoices == 0) return;

        foreach (var card in cards)
        {
            if (card != null && (card.IsFlipping ||
                card.IsHeldByController(Oculus.Interaction.Input.Handedness.Left) ||
                card.IsHeldByController(Oculus.Interaction.Input.Handedness.Right)))
                return;
        }

        EndChoosing();
    }

    public void FocusForNarration(int index)
    {
        if (!isActiveAndEnabled || !SessionActive || !ValidIndex(index)) return;

        previewEnabled = false;
        PlayOption(index, narrationSfxVolumeMultiplier, false);
    }

    public void NarrateWork() => FocusForNarration(0);
    public void NarrateStudy() => FocusForNarration(1);
    public void NarrateCoffee() => FocusForNarration(2);

    public void BeginChoosing()
    {
        StopPreview();
        if (!sessionCompleted) previewEnabled = true;
    }

    public void StopNarrationAudio() => StopPreview();

    public void PreviewChoice(int index)
    {
        if (!CanPreview || !ValidIndex(index) || currentPreview == index)
            return;

        PlayOption(index, 1f, true);
    }

    private void PlayOption(int index, float volumeMultiplier, bool playEffects)
    {
        StopPreview();

        currentPreview = index;
        ChoiceOption option = options[index];
        currentLightTarget = option.lightTarget;

        if (option.audioClips != null && option.audioSources != null)
        {
            for (int i = 0; i < option.audioClips.Length && i < option.audioSources.Length; i++)
            {
                AudioClip clip = option.audioClips[i];
                AudioSource source = option.audioSources[i];
                if (clip == null || source == null) continue;
                source.playOnAwake = false;
                source.clip = clip;
                source.volume = option.volume * volumeMultiplier;
                source.loop = option.loopAudio;
                source.spatialBlend = spatialBlend;
                source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = Mathf.Max(0.01f, minAudioDistance);
                source.maxDistance = Mathf.Max(
                    source.minDistance + 0.01f,
                    maxAudioDistance
                );

                playingSources.Add(source);
                source.Play();
            }
        }

        if (playEffects && option.previewEffects != null)
        {
            foreach (ParticleSystem effect in option.previewEffects)
            {
                if (effect != null) effect.Play(true);
            }
        }
    }

    public void EndChoosing()
    {
        if (sessionCompleted) return;
        sessionCompleted = true;
        previewEnabled = false;
        StopPreview();
        currentLightTarget = null;
        StopRotationSound();
        if (choosingPrompt != null) choosingPrompt.SetActive(false);
        if (completionReminder != null) completionReminder.SetActive(true);
        whenAllCardsExplored.Invoke();
    }

    public void FinishClosingNarration()
    {
        if (!sessionCompleted || lightsFinished) return;
        lightsFinished = true;
        if (spotlight != null) spotlight.enabled = false;
        if (zoneEntered || !requireZoneEntry) PlaySwitchSound(spotlightOffClip);
    }

    public void NotifyCardFlipped(int index)
    {
        if (CanPreview && ValidIndex(index)) exploredChoices.Add(index);
    }

    private void PlaySwitchSound(AudioClip clip)
    {
        if (switchSfxSource == null || clip == null) return;
        switchSfxSource.Stop();
        switchSfxSource.PlayOneShot(clip, switchSfxVolume);
    }

    private void UpdateRotationSound(bool moving, float deltaTime)
    {
        if (rotationSfxSource == null) return;
        if (spotlightRotatingClip == null)
        {
            StopRotationSound();
            return;
        }

        if (rotationSfxSource.clip != spotlightRotatingClip)
        {
            rotationSfxSource.Stop();
            rotationSfxSource.clip = spotlightRotatingClip;
        }

        rotationSfxSource.loop = true;
        float targetVolume = moving ? rotationSfxVolume : 0f;
        rotationSfxSource.volume = Mathf.MoveTowards(rotationSfxSource.volume, targetVolume,
            Mathf.Max(0.01f, rotationSfxVolume) * deltaTime / Mathf.Max(0.01f, rotationSfxFadeTime));
        if (moving && !rotationSfxSource.isPlaying) rotationSfxSource.Play();
        if (!moving && rotationSfxSource.volume <= 0f) rotationSfxSource.Stop();
    }

    private void StopRotationSound()
    {
        if (rotationSfxSource == null) return;
        rotationSfxSource.Stop();
        rotationSfxSource.volume = 0f;
    }

    private bool ValidIndex(int index)
    {
        return options != null &&
               index >= 0 &&
               index < options.Length &&
               options[index] != null;
    }

    private void StopPreview()
    {
        foreach (AudioSource source in playingSources)
        {
            if (source == null) continue;

            source.Stop();
        }

        playingSources.Clear();

        if (ValidIndex(currentPreview) &&
            options[currentPreview].previewEffects != null)
        {
            foreach (ParticleSystem effect in
                     options[currentPreview].previewEffects)
            {
                if (effect != null)
                {
                    effect.Stop(
                        true,
                        ParticleSystemStopBehavior.StopEmittingAndClear
                    );
                }
            }
        }

        currentPreview = -1;
    }

    private void OnDisable()
    {
        StopPreview();
        currentLightTarget = null;
        StopRotationSound();
        if (switchSfxSource != null) switchSfxSource.Stop();
        if (spotlight != null) spotlight.enabled = false;
    }
}
