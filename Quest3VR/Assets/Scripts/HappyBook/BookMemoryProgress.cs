using System;
using MegaBook;
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(20)]
[DisallowMultipleComponent]
public sealed class BookMemoryProgress : MonoBehaviour
{
    [Serializable]
    public sealed class LockedFace
    {
        [Min(0)] public int paperIndex;
        public bool front;
        [Min(1)] public int requiredStars = 1;
        public Texture2D content;
    }

    [SerializeField] private BookPageController controller;
    [SerializeField, Min(0)] private int collectionStartsAt = 4;
    [SerializeField] private Texture2D lockedTexture;
    [SerializeField] private LockedFace[] lockedFaces;
    [SerializeField] private MemoryStar[] stars;
    [SerializeField] private RenderingLayerMask unlockOutlineLayer;
    [SerializeField, Min(.1f)] private float flashDuration = 1.25f;
    [SerializeField] private UnityEvent<int> onMemoryUnlocked = new UnityEvent<int>();
    [SerializeField] private UnityEvent onAllMemoriesUnlocked = new UnityEvent();

    public int CollectedStars { get; private set; }
    public bool CollectionStarted { get; private set; }
    public int TotalStars => stars == null ? 0 : stars.Length;
    public int UnlockFlashCount { get; private set; }
    private float flashEndsAt = -1f;
    private bool initialized;
    private MaterialPropertyBlock properties;

    private void Awake() { properties = new MaterialPropertyBlock(); }

    private void OnEnable()
    {
        if (!controller) return;
        controller.PageSettled += OnPageSettled;
        if (controller.Book && controller.Book.bookBuiltEvent != null) controller.Book.bookBuiltEvent.AddListener(OnBookBuilt);
        if (initialized) { ApplyPages(); controller.RefreshPageAccess(); }
    }

    private void Start()
    {
        if (!controller || !lockedTexture || TotalStars == 0)
        {
            Debug.LogError("Book memories need a page controller, lock texture and stars.", this);
            enabled = false;
            return;
        }
        StopFlash();
        foreach (var star in stars) if (star) star.SetAvailable(false);
        initialized = true;
        ApplyPages();
        controller.RefreshPageAccess();
        OnPageSettled(controller.CurrentPage);
    }

    private void OnBookBuilt(MegaBookBuilder book)
    {
        if (!initialized) return;
        ApplyPages();
        SetOutline(flashEndsAt > Time.time);
    }

    private void OnPageSettled(int page)
    {
        if (!initialized || CollectionStarted || page < collectionStartsAt) return;
        CollectionStarted = true;
        foreach (var star in stars) if (star && !star.Collected) star.SetAvailable(true);
    }

    public bool CanVisitReadingPosition(int page)
    {
        if (page <= collectionStartsAt) return true;
        int required = int.MaxValue;
        if (lockedFaces != null)
            foreach (var face in lockedFaces)
                if (face != null && (face.front ? face.paperIndex == page : face.paperIndex == page - 1))
                    required = Mathf.Min(required, face.requiredStars);
        return required != int.MaxValue && CollectedStars >= required;
    }

    internal bool TryCollect(MemoryStar star)
    {
        if (!isActiveAndEnabled || !initialized || !CollectionStarted || !star || star.Collected ||
            !star.gameObject.activeInHierarchy || stars == null || Array.IndexOf(stars, star) < 0 || CollectedStars >= TotalStars) return false;
        star.MarkCollected();
        CollectedStars++;
        ApplyPages();
        controller.RefreshPageAccess();
        PlayFlash();
        onMemoryUnlocked.Invoke(CollectedStars);
        if (CollectedStars == TotalStars) onAllMemoriesUnlocked.Invoke();
        return true;
    }

    private void ApplyPages()
    {
        var book = controller ? controller.Book : null;
        if (!book || lockedFaces == null) return;
        foreach (var face in lockedFaces)
        {
            if (face == null || face.paperIndex < 0 || face.paperIndex >= book.pages.Count) continue;
            var page = book.pages[face.paperIndex];
            if (page.obj == null || !page.obj.TryGetComponent<Renderer>(out var renderer)) continue;
            int slot = face.front ? 0 : 1;
            renderer.GetPropertyBlock(properties, slot);
            properties.SetTexture(book.shaderTexture, CollectedStars >= face.requiredStars ? face.content : lockedTexture);
            renderer.SetPropertyBlock(properties, slot);
            properties.Clear();
        }
    }

    private void PlayFlash()
    {
        UnlockFlashCount++;
        SetOutline(true);
        flashEndsAt = Time.time + flashDuration;
    }

    private void Update()
    {
        if (flashEndsAt >= 0f && Time.time >= flashEndsAt) StopFlash();
    }

    private void StopFlash()
    {
        SetOutline(false);
        flashEndsAt = -1f;
    }

    private void SetOutline(bool visible)
    {
        if (!controller || !controller.Book) return;
        uint mask = unlockOutlineLayer;
        foreach (var page in controller.Book.pages)
            if (page.obj && page.obj.TryGetComponent<Renderer>(out var renderer))
                renderer.renderingLayerMask = visible ? renderer.renderingLayerMask | mask : renderer.renderingLayerMask & ~mask;
    }

    private void OnDisable()
    {
        if (controller)
        {
            controller.PageSettled -= OnPageSettled;
            if (controller.Book && controller.Book.bookBuiltEvent != null) controller.Book.bookBuiltEvent.RemoveListener(OnBookBuilt);
        }
        StopFlash();
    }
}
