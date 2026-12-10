using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using BitWave_Labs.AnimatedTextReveal;

public sealed class CaveNarrationPlayer : MonoBehaviour
{
    public CaveNarrationScript script;
    public AudioSource voiceSource;
    [Min(30f)] public float previewWordsPerMinute = 120f;
    [Min(0.1f)] public float minimumPreviewSeconds = 2f;
    [Min(0f)] public float gapBetweenLines = 0.25f;
    public string CurrentSegment { get; private set; }
    public string CurrentLine { get; private set; }
    public bool IsSpeaking => playing;

    private sealed class Request
    {
        public CaveNarrationScript.Segment segment;
        public TMP_Text subtitle;
        public GameObject root;
        public Action started, finished;
    }

    private readonly Queue<Request> queue = new Queue<Request>();
    private readonly HashSet<string> requested = new HashSet<string>();
    private bool playing, ownsAudio;
    private Request current;
    private Coroutine subtitleFade;

    public void Enqueue(string id, TMP_Text subtitle, GameObject root,
        Action started = null, Action finished = null)
    {
        if (!isActiveAndEnabled || requested.Contains(id)) return;
        var segment = script != null ? script.Find(id) : null;
        if (segment == null)
        {
            Debug.LogError("Missing narration segment: " + id, this);
            return;
        }
        requested.Add(id);
        queue.Enqueue(new Request { segment = segment, subtitle = subtitle,
            root = root, started = started, finished = finished });
        if (playing) return;
        playing = true;
        StartCoroutine(PlayQueue());
    }

    private IEnumerator PlayQueue()
    {
        while (queue.Count > 0)
        {
            current = queue.Dequeue();
            CurrentSegment = current.segment.id;
            current.started?.Invoke();
            if (current.segment.lines != null)
                foreach (var line in current.segment.lines)
                {
                    if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
                    CurrentLine = line.id;
                    if (current.root != null) current.root.SetActive(true);
                    if (current.subtitle != null)
                    {
                        current.subtitle.gameObject.SetActive(true);
                        current.subtitle.text = line.text;

                        var reveal = current.subtitle.GetComponent<AnimatedTextReveal>();

                        if (reveal != null &&
                            reveal.isActiveAndEnabled &&
                            reveal.TextMesh == current.subtitle)
                        {
                            subtitleFade = StartCoroutine(reveal.FadeText(true));
                        }
                    }
                    if (line.clip != null && voiceSource != null &&
                        voiceSource.isActiveAndEnabled && voiceSource.gameObject.activeInHierarchy)
                    {
                        voiceSource.clip = line.clip;
                        voiceSource.loop = false;
                        voiceSource.pitch = 1f;
                        ownsAudio = true;
                        voiceSource.Play();
                        yield return null;
                        if (voiceSource.isPlaying || AudioListener.pause)
                        {
                            while (voiceSource != null && (voiceSource.isPlaying || AudioListener.pause))
                                yield return null;
                        }
                        else yield return new WaitForSecondsRealtime(line.clip.length);
                        ownsAudio = false;
                    }
                    else
                    {
                        int words = line.text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
                        float duration = line.clip != null ? line.clip.length : line.silentPreviewSeconds > 0f ? line.silentPreviewSeconds :
                            Mathf.Max(minimumPreviewSeconds, words * 60f / Mathf.Max(30f, previewWordsPerMinute));
                        yield return new WaitForSecondsRealtime(duration);
                    }
                    HideCurrent();
                    if (gapBetweenLines > 0f) yield return new WaitForSecondsRealtime(gapBetweenLines);
                }
            var completed = current.finished;
            HideCurrent();
            current = null;
            CurrentLine = null;
            CurrentSegment = null;
            completed?.Invoke();
        }
        playing = false;
    }

    private void HideCurrent()
    {
        if (subtitleFade != null)
        {
            StopCoroutine(subtitleFade);
            subtitleFade = null;
        }

        if (current == null) return;

        if (current.subtitle != null)
            current.subtitle.text = "";

        if (current.root != null)
            current.root.SetActive(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (ownsAudio && voiceSource != null) voiceSource.Stop();
        ownsAudio = false;
        HideCurrent();
        current = null;
        queue.Clear();
        requested.Clear();
        playing = false;
        CurrentLine = CurrentSegment = null;
    }
}
