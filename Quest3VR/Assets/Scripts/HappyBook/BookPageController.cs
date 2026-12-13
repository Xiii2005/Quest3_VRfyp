using MegaBook;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class BookPageController : MonoBehaviour
{
    [SerializeField] private MegaBookBuilder book;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageNumberText;
    [SerializeField, Min(0)] private int firstPage = 0;
    [SerializeField, Min(0)] private int lastPage = 7;
    [SerializeField, Min(0)] private int initialPage = 0;
    [SerializeField, Min(0.1f)] private float turnDuration = 0.9f;
    [SerializeField] private AudioSource flipAudioSource;
    [SerializeField] private AudioClip[] flipClips;
    [SerializeField, Range(0f, 1f)] private float flipVolume = 0.8f;
    [SerializeField] private UnityEvent<int> onPageSettled = new UnityEvent<int>();
    [SerializeField] private BookMemoryProgress memoryProgress;

    public event System.Action<int> PageSettled;

    public int CurrentPage { get; private set; }
    public int TargetPage { get; private set; }
    public bool IsTurning { get; private set; }
    public int InputVersion { get; private set; }
    public MegaBookBuilder Book => book;

    private bool initialized;
    private float elapsed;
    private float turnStart;
    private int previousClip = -1;

    private void Start()
    {
        if (!book || !previousButton || !nextButton || firstPage > lastPage || lastPage > book.NumPages)
        {
            Debug.LogError("Book Page Controller needs its book, two buttons and a valid page range.", this);
            enabled = false;
            return;
        }
        book.Snap = false;
        CurrentPage = TargetPage = Mathf.Clamp(initialPage, firstPage, lastPage);
        book.SetPage(CurrentPage, true);
        initialized = true;
        RefreshButtons();
    }

    public bool CanTurn(int direction)
    {
        if (!initialized || !isActiveAndEnabled || IsTurning || direction == 0) return false;
        int target = CurrentPage + (direction > 0 ? 1 : -1);
        return target >= firstPage && target <= lastPage &&
            (!memoryProgress || !memoryProgress.isActiveAndEnabled || memoryProgress.CanVisitReadingPosition(target));
    }

    public void Next() { TryTurn(1); }
    public void Previous() { TryTurn(-1); }

    public bool TryTurn(int direction)
    {
        if (!CanTurn(direction)) return false;
        TargetPage = CurrentPage + (direction > 0 ? 1 : -1);
        turnStart = book.GetPage();
        elapsed = 0f;
        IsTurning = true;
        InputVersion++;
        RefreshButtons();
        PlayFlipSound();
        return true;
    }

    private void Update()
    {
        if (!IsTurning || !book) return;
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, turnDuration));
        book.SetPage(Mathf.Lerp(turnStart, TargetPage, Mathf.SmoothStep(0f, 1f, progress)), true);
    }

    private void LateUpdate()
    {
        if (!IsTurning || elapsed < turnDuration || Mathf.Abs(book.GetPage() - TargetPage) > 0.001f) return;
        book.SetPage(TargetPage, true);
        CurrentPage = TargetPage;
        IsTurning = false;
        RefreshButtons();
        onPageSettled.Invoke(CurrentPage);
        PageSettled?.Invoke(CurrentPage);
    }

    public void RefreshPageAccess()
    {
        InputVersion++;
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        if (previousButton) previousButton.interactable = CanTurn(-1);
        if (nextButton) nextButton.interactable = CanTurn(1);
        if (pageNumberText && initialized) pageNumberText.text = $"Page {CurrentPage - firstPage + 1} / {lastPage - firstPage + 1}";
    }

    private void PlayFlipSound()
    {
        if (!flipAudioSource || !flipAudioSource.isActiveAndEnabled || flipClips == null) return;
        int available = 0;
        for (int i = 0; i < flipClips.Length; i++) if (flipClips[i] && i != previousClip) available++;
        int pick = available > 0 ? Random.Range(0, available) : 0;
        for (int i = 0; i < flipClips.Length; i++)
        {
            if (!flipClips[i] || available > 0 && i == previousClip) continue;
            if (pick-- != 0) continue;
            previousClip = i;
            flipAudioSource.PlayOneShot(flipClips[i], flipVolume);
            return;
        }
    }

    private void OnEnable()
    {
        if (initialized) RefreshButtons();
    }

    private void OnDisable()
    {
        InputVersion++;
        if (initialized && book)
        {
            book.SetPage(TargetPage, true);
            CurrentPage = TargetPage;
        }
        IsTurning = false;
        RefreshButtons();
        if (flipAudioSource) flipAudioSource.Stop();
    }
}
