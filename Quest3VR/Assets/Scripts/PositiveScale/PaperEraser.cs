using Oculus.Interaction;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PaperEraser : MonoBehaviour
{
    [SerializeField] private Grabbable grabbable;
    [SerializeField] private Transform contactPoint;
    [SerializeField] private BoxCollider eraserVolume;
    [SerializeField] private PaperRevealSurface[] papers;
    [SerializeField, Min(0.001f)] private float brushRadius = 0.035f;
    [SerializeField, Min(0.001f)] private float contactTolerance = 0.035f;
    [SerializeField, Min(0f)] private float penetrationTolerance = 0.015f;
    [SerializeField, Min(0.0001f)] private float minimumMovement = 0.0015f;
    [SerializeField, Min(1f)] private float samplesPerSecond = 30f;

    [Header("Erasing Sound")]
    [SerializeField] private AudioSource erasingAudioSource;
    [SerializeField] private AudioClip[] erasingClips;
    [SerializeField, Range(0f, 1f)] private float erasingVolume = 0.8f;
    [SerializeField, Min(0f)] private float motionGracePeriod = 0.15f;
    [SerializeField, Min(0.01f)] private float soundFadeDuration = 0.08f;

    private PaperRevealSurface previousPaper;
    private Vector2 previousUV;
    private float nextSample;
    private float lastEraseTime = float.NegativeInfinity;
    private int lastClipIndex = -1;
    private bool wasSoundActive;

    private void Start()
    {
        if (!eraserVolume) eraserVolume = GetComponent<BoxCollider>();
        if (!grabbable || (!eraserVolume && !contactPoint) || papers == null || papers.Length == 0)
        {
            Debug.LogError("Paper Eraser needs a Grabbable, eraser volume and paper list.", this);
            enabled = false;
            return;
        }
        foreach (var paper in papers)
        {
            if (!paper) continue;
            foreach (var eraserCollider in GetComponentsInChildren<Collider>())
                foreach (var paperCollider in paper.GetComponentsInChildren<Collider>())
                    if (!eraserCollider.isTrigger && !paperCollider.isTrigger)
                        Physics.IgnoreCollision(eraserCollider, paperCollider);
        }
    }

    private void LateUpdate()
    {
        bool held = grabbable && grabbable.GrabPoints.Count > 0;
        if (!held)
        {
            previousPaper = null;
            lastEraseTime = float.NegativeInfinity;
        }
        else if (Time.time >= nextSample) SampleStroke();
        UpdateSound(held);
    }

    private void SampleStroke()
    {
        nextSample = Time.time + 1f / Mathf.Max(1f, samplesPerSecond);
        PaperRevealSurface nearest = null;
        Vector2 uv = default;
        float nearestDistance = float.PositiveInfinity;
        foreach (var paper in papers)
        {
            if (!paper) continue;
            Vector2 candidateUV;
            float distance;
            bool contact = eraserVolume
                ? paper.TryGetContact(eraserVolume, contactTolerance, penetrationTolerance, out candidateUV, out distance)
                : paper.TryGetContact(contactPoint.position, contactTolerance, out candidateUV, out distance);
            if (contact && distance < nearestDistance)
            {
                nearest = paper;
                uv = candidateUV;
                nearestDistance = distance;
            }
        }
        if (nearest && nearest == previousPaper)
        {
            float movement = Vector3.Distance(nearest.GetWorldPoint(uv), nearest.GetWorldPoint(previousUV));
            if (movement < minimumMovement) return;
            if (movement < 0.35f)
            {
                nearest.EraseStroke(previousUV, uv, brushRadius);
                lastEraseTime = Time.time;
            }
        }
        previousPaper = nearest;
        previousUV = uv;
    }

    private void UpdateSound(bool held)
    {
        if (!erasingAudioSource) return;
        bool rubbing = held && previousPaper && previousPaper.CanErase && Time.time - lastEraseTime <= motionGracePeriod;
        if (rubbing && (!wasSoundActive || !erasingAudioSource.isPlaying)) PlayRandomSound();
        wasSoundActive = rubbing;
        float target = rubbing ? erasingVolume : 0f;
        erasingAudioSource.volume = Mathf.MoveTowards(erasingAudioSource.volume, target, Time.deltaTime / soundFadeDuration);
        if (!rubbing && erasingAudioSource.volume <= 0f && erasingAudioSource.isPlaying) erasingAudioSource.Stop();
    }

    private void PlayRandomSound()
    {
        if (!erasingAudioSource.isActiveAndEnabled || erasingClips == null) return;
        int count = 0;
        for (int i = 0; i < erasingClips.Length; i++)
            if (erasingClips[i] && i != lastClipIndex) count++;
        int pick = count > 0 ? Random.Range(0, count) : 0;
        int index = -1;
        for (int i = 0; i < erasingClips.Length; i++)
            if (erasingClips[i] && (count == 0 || i != lastClipIndex) && pick-- == 0) { index = i; break; }
        if (index < 0) return;
        lastClipIndex = index;
        erasingAudioSource.Stop();
        erasingAudioSource.clip = erasingClips[index];
        erasingAudioSource.loop = false;
        erasingAudioSource.volume = 0f;
        erasingAudioSource.Play();
    }

    private void OnDisable()
    {
        previousPaper = null;
        lastEraseTime = float.NegativeInfinity;
        wasSoundActive = false;
        if (erasingAudioSource) erasingAudioSource.Stop();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        if (eraserVolume)
        {
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = eraserVolume.transform.localToWorldMatrix;
            Gizmos.DrawWireCube(eraserVolume.center, eraserVolume.size);
            Gizmos.matrix = previous;
        }
        else if (contactPoint) Gizmos.DrawWireSphere(contactPoint.position, brushRadius);
    }
}
