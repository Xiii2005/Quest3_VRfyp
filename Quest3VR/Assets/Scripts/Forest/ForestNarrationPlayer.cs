using System;
using System.Collections;
using System.Collections.Generic;
using BitWave_Labs.AnimatedTextReveal;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestNarrationPlayer : MonoBehaviour
{
    [Serializable]
    public class SubtitleView
    {
        public GameObject root;
        public TextMeshProUGUI text;
        public void Hide()
        {
            if (text) text.text = "";
            if (root) root.SetActive(false);
        }
    }

    public ForestNarrationScript script;
    public AudioSource voiceSource;
    [Min(0f)] public float gapBetweenLines = .25f;
    public bool IsSpeaking { get; private set; }
    public string CurrentSegment { get; private set; }
    public string CurrentLine { get; private set; }
    public event Action<string> LinePreparing;
    public event Action<string> LineStarted;

    sealed class Request
    {
        public ForestNarrationScript.Segment segment;
        public SubtitleView view;
        public Action finished;
    }
    readonly Queue<Request> queue = new Queue<Request>();
    readonly HashSet<string> requested = new HashSet<string>();
    Request current;
    Coroutine revealRoutine;
    bool ownsVoice;

    void Reset() => voiceSource = GetComponent<AudioSource>();
    void OnValidate() { if (!voiceSource) voiceSource = GetComponent<AudioSource>(); }

    public bool Enqueue(string id, SubtitleView view, Action finished = null)
    {
        if (!isActiveAndEnabled || requested.Contains(id)) return false;
        var segment = script ? script.Find(id) : null;
        if (segment == null)
        {
            Debug.LogError("Missing Forest narration segment: " + id, this);
            return false;
        }
        requested.Add(id);
        queue.Enqueue(new Request { segment = segment, view = view, finished = finished });
        if (!IsSpeaking)
        {
            IsSpeaking = true;
            StartCoroutine(PlayQueue());
        }
        return true;
    }

    IEnumerator PlayQueue()
    {
        while (queue.Count > 0)
        {
            current = queue.Dequeue(); CurrentSegment = current.segment.id;
            if (current.segment.lines != null)
                foreach (var line in current.segment.lines)
                {
                    if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
                    CurrentLine = line.id; LinePreparing?.Invoke(line.id);
                    if (line.pauseBefore > 0f) yield return new WaitForSecondsRealtime(line.pauseBefore);
                    ShowLine(line.text);
                    LineStarted?.Invoke(line.id);
                    if (!voiceSource) voiceSource = GetComponent<AudioSource>();
                    if (voiceSource && voiceSource.isActiveAndEnabled && line.clip)
                    {
                        voiceSource.clip = line.clip; voiceSource.loop = false; voiceSource.pitch = 1f;
                        ownsVoice = true; voiceSource.Play(); yield return null;
                        if (voiceSource.isPlaying || AudioListener.pause)
                            while (voiceSource && (voiceSource.isPlaying || AudioListener.pause)) yield return null;
                        else yield return new WaitForSecondsRealtime(line.clip.length);
                        ownsVoice = false;
                    }
                    else
                    {
                        float duration = line.clip ? line.clip.length : Mathf.Max(2f, line.text.Split(' ').Length * .5f);
                        yield return new WaitForSecondsRealtime(duration);
                    }
                    HideCurrent();
                    if (gapBetweenLines > 0f) yield return new WaitForSecondsRealtime(gapBetweenLines);
                }
            var finished = current.finished;
            HideCurrent(); current = null; CurrentSegment = CurrentLine = null;
            finished?.Invoke();
        }
        IsSpeaking = false;
    }

    void ShowLine(string text)
    {
        var view = current.view;
        if (view == null || !view.text) return;
        if (view.root) view.root.SetActive(true);
        view.text.gameObject.SetActive(true); view.text.text = text;
        var reveal = view.text.GetComponent<AnimatedTextReveal>();
        if (reveal && reveal.isActiveAndEnabled && reveal.TextMesh == view.text)
            revealRoutine = StartCoroutine(reveal.FadeText(true));
    }

    void HideCurrent()
    {
        if (revealRoutine != null) { StopCoroutine(revealRoutine); revealRoutine = null; }
        current?.view?.Hide();
    }

    void OnDisable()
    {
        StopAllCoroutines(); if (ownsVoice && voiceSource) voiceSource.Stop();
        ownsVoice = false; HideCurrent(); current = null; queue.Clear(); requested.Clear();
        IsSpeaking = false; CurrentSegment = CurrentLine = null;
    }
}
