using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestEntrancePortalClose : MonoBehaviour
{
    public GameObject portalRoot;
    public AudioSource closeSource;
    [Min(0f)] public float closeDelay = 2f;
    [Min(0f)] public float shrinkDuration = 1.2f;
    public bool Closed { get; private set; }

    void Reset() => closeSource = GetComponent<AudioSource>();
    void OnValidate() { if (!closeSource) closeSource = GetComponent<AudioSource>(); }

    IEnumerator Start()
    {
        if (!portalRoot || transform.IsChildOf(portalRoot.transform))
        {
            Debug.LogError("Portal closing controller must be outside the portal it hides.", this);
            yield break;
        }
        if (closeDelay > 0f) yield return new WaitForSecondsRealtime(closeDelay);
        ClosePortal();
    }

    [ContextMenu("Test/Close Portal In Play Mode")]
    public void ClosePortal()
    {
        if (!Application.isPlaying || Closed || !isActiveAndEnabled || !portalRoot || transform.IsChildOf(portalRoot.transform)) return;
        Closed = true;
        if (!closeSource) closeSource = GetComponent<AudioSource>();
        if (closeSource && closeSource.isActiveAndEnabled && closeSource.clip)
        {
            closeSource.loop = false;
            closeSource.Play();
        }
        StartCoroutine(ShrinkAndHide());
    }

    IEnumerator ShrinkAndHide()
    {
        var portal = portalRoot.transform;
        Vector3 originalScale = portal.localScale;
        float elapsed = 0f;
        while (portal && elapsed < shrinkDuration)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / shrinkDuration);
            portal.localScale = originalScale * Mathf.Lerp(1f, .001f, progress);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        if (!portal) yield break;
        portal.gameObject.SetActive(false);
        portal.localScale = originalScale;
    }
}
