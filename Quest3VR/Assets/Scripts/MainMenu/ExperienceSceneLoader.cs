using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class ExperienceSceneLoader : MonoBehaviour
{
    [SerializeField] private string targetScene = "StressedCave";
    [SerializeField] private AudioSource startSoundSource;
    [SerializeField] private OVRScreenFade screenFade;
    [SerializeField, Min(0f)] private float fadeOutDuration = 1f;
    [SerializeField, Min(0f)] private float blackHoldDuration = .15f;
    public bool IsLoading { get; private set; }
    public string TargetScene => targetScene;

    public void StartExperience() => StartScene(targetScene);

    public void StartScene(string sceneName)
    {
        if (IsLoading || !isActiveAndEnabled) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' must be enabled in the Build Scene List.", this);
            return;
        }
        targetScene = sceneName;
        IsLoading = true;
        StartCoroutine(PlayCueAndLoad());
    }

    private IEnumerator PlayCueAndLoad()
    {
        float soundDuration = 0f;
        if (startSoundSource && startSoundSource.isActiveAndEnabled && startSoundSource.clip)
        {
            startSoundSource.Play();
            soundDuration = startSoundSource.clip.length / Mathf.Max(.01f, Mathf.Abs(startSoundSource.pitch)) + .04f;
        }
        float startedAt = Time.realtimeSinceStartup;
        if (screenFade && screenFade.isActiveAndEnabled)
        {
            float initialAlpha = screenFade.currentAlpha;
            float duration = Mathf.Max(0f, fadeOutDuration);
            while (Time.realtimeSinceStartup - startedAt < duration)
            {
                float progress = (Time.realtimeSinceStartup - startedAt) / duration;
                screenFade.SetExplicitFade(Mathf.Lerp(initialAlpha, 1f, Mathf.SmoothStep(0f, 1f, progress)));
                yield return null;
            }
            screenFade.SetExplicitFade(1f);
        }
        float waitUntil = Mathf.Max(soundDuration, Time.realtimeSinceStartup - startedAt + Mathf.Max(0f, blackHoldDuration));
        while (Time.realtimeSinceStartup - startedAt < waitUntil) yield return null;
        yield return null;
        LoadScene();
    }

    private void LoadScene()
    {
        try
        {
            SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
        }
        catch (Exception exception)
        {
            IsLoading = false;
            if (screenFade) screenFade.SetExplicitFade(0f);
            Debug.LogError("Cannot start experience: " + exception.Message, this);
        }
    }
}
