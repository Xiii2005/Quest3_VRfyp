using System.Collections;
using UnityEngine;

public sealed class LightningStrikeCue : MonoBehaviour
{
    public ParticleSystem effect;
    public Light flashLight;
    [Min(0f)] public float repeatDelay = 0.3f;
    [Min(0f)] public float flashDuration = 0.18f;
    private Coroutine strike;

    private void Awake()
    {
        if (flashLight != null) flashLight.enabled = false;
    }

    [ContextMenu("Test/Play Lightning Strike")]
    public void PlayStrike()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || effect == null) return;
        if (strike != null) StopCoroutine(strike);
        strike = StartCoroutine(Strike());
    }

    private IEnumerator Strike()
    {
        for (int i = 0; i < 2; i++)
        {
            effect.gameObject.SetActive(true);
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.Play(true);
            if (flashLight != null)
            {
                flashLight.gameObject.SetActive(true);
                flashLight.enabled = true;
            }
            yield return new WaitForSeconds(flashDuration);
            if (flashLight != null) flashLight.enabled = false;
            if (i == 0) yield return new WaitForSeconds(Mathf.Max(0f, repeatDelay - flashDuration));
        }
        strike = null;
    }

    private void OnDisable()
    {
        if (strike != null) StopCoroutine(strike);
        strike = null;
        if (flashLight != null) flashLight.enabled = false;
    }
}
