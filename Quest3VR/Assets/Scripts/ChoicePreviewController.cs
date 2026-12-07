using System.Collections.Generic;
using UnityEngine;

public class ChoicePreviewController : MonoBehaviour
{
    [System.Serializable]
    public class ChoiceOption
    {
        public string optionName;
        public Transform lightTarget;
        public Transform audioOrigin;
        public AudioClip[] audioClips;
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

    public ChoiceOption[] options = new ChoiceOption[3]
    {
        new ChoiceOption { optionName = "GoToWork" },
        new ChoiceOption { optionName = "StudyFurther" },
        new ChoiceOption { optionName = "CoffeeShop" }
    };

    public bool CanPreview => isActiveAndEnabled && previewEnabled;

    private Transform currentLightTarget;
    private int currentPreview = -1;
    private readonly List<AudioSource> playingSources = new List<AudioSource>();

    private void Update()
    {
        if (spotlight == null || currentLightTarget == null) return;

        Vector3 direction =
            currentLightTarget.position - spotlight.transform.position;

        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction, Vector3.up);

        spotlight.transform.rotation = Quaternion.RotateTowards(
            spotlight.transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
    }

    public void FocusForNarration(int index)
    {
        if (!ValidIndex(index)) return;

        previewEnabled = false;
        StopPreview();
        currentLightTarget = options[index].lightTarget;
    }

    public void BeginChoosing()
    {
        previewEnabled = true;
    }

    public void PreviewChoice(int index)
    {
        if (!CanPreview || !ValidIndex(index) || currentPreview == index)
            return;

        StopPreview();

        currentPreview = index;
        ChoiceOption option = options[index];
        currentLightTarget = option.lightTarget;

        Transform origin = option.audioOrigin != null
            ? option.audioOrigin
            : option.lightTarget;

        if (origin == null) origin = transform;

        if (option.audioClips != null)
        {
            foreach (AudioClip clip in option.audioClips)
            {
                if (clip == null) continue;

                GameObject soundObject =
                    new GameObject("Choice Preview Audio");

                soundObject.transform.SetParent(origin, false);

                AudioSource source =
                    soundObject.AddComponent<AudioSource>();

                source.playOnAwake = false;
                source.clip = clip;
                source.volume = option.volume;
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

        if (option.previewEffects != null)
        {
            foreach (ParticleSystem effect in option.previewEffects)
            {
                if (effect != null) effect.Play(true);
            }
        }
    }

    public void EndChoosing()
    {
        previewEnabled = false;
        StopPreview();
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
            Destroy(source.gameObject);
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
    }
}