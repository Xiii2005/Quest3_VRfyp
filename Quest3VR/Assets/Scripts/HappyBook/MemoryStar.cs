using UnityEngine;

[DisallowMultipleComponent]
public sealed class MemoryStar : MonoBehaviour
{
    [SerializeField] private BookMemoryProgress book;
    [SerializeField, Min(0f)] private float floatHeight = .07f;
    [SerializeField, Min(0f)] private float floatSpeed = 1.3f;
    [SerializeField] private float spinSpeed = 25f;
    [SerializeField] private float phase;

    public bool Collected { get; private set; }
    private Vector3 home;
    private Quaternion rotation;

    private void Awake() { home = transform.localPosition; rotation = transform.localRotation; }
    private void Update()
    {
        transform.localPosition = home + Vector3.up * (Mathf.Sin(Time.time * floatSpeed + phase) * floatHeight);
        transform.localRotation = rotation * Quaternion.Euler(0f, Time.time * spinSpeed, 0f);
    }

    public void SetAvailable(bool available) { gameObject.SetActive(available && !Collected); }
    internal bool TryCapture() { return book && book.TryCollect(this); }
    internal void MarkCollected() { Collected = true; gameObject.SetActive(false); }
}
