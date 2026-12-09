using UnityEngine;

public sealed class LinearArrowGuide : MonoBehaviour
{
    [System.Serializable]
    public class GuideStep
    {
        public string label;
        public GameObject arrows;
        public Transform arrivalPoint;
    }

    public Transform playerHead;
    public bool showFirstOnStart = true;
    [Min(0.1f)] public float arrivalRadius = 1.25f;
    [Min(0f)] public float arrivalHoldTime = 0.2f;
    public GuideStep[] guides =
    {
        new GuideStep { label = "To Balance" },
        new GuideStep { label = "To Choices" },
        new GuideStep { label = "To Clock" }
    };

    private int currentGuide = -1;
    private float insideTime;

    private void Awake() => HideAllArrows();

    private void Start()
    {
        if (showFirstOnStart && currentGuide < 0) ShowGuide(0);
    }

    [ContextMenu("Test/Show Balance Arrows")]
    public void ShowBalanceArrows() => ShowGuide(0);
    [ContextMenu("Test/Show Choices Arrows")]
    public void ShowChoicesArrows() => ShowGuide(1);
    [ContextMenu("Test/Show Clock Arrows")]
    public void ShowClockArrows() => ShowGuide(2);

    public void ShowGuide(int index)
    {
        if (!Application.isPlaying || guides == null || index < 0 || index >= guides.Length ||
            guides[index] == null || guides[index].arrows == null) return;

        HideAllArrows();
        currentGuide = index;
        guides[index].arrows.SetActive(true);
    }

    public void HideAllArrows()
    {
        currentGuide = -1;
        insideTime = 0f;
        if (guides == null) return;
        foreach (var guide in guides)
            if (guide != null && guide.arrows != null) guide.arrows.SetActive(false);
    }

    private void Update()
    {
        if (playerHead == null || guides == null || currentGuide < 0 || currentGuide >= guides.Length) return;
        var guide = guides[currentGuide];
        if (guide == null || guide.arrivalPoint == null) return;

        Vector3 offset = playerHead.position - guide.arrivalPoint.position;
        offset.y = 0f;
        float radius = Mathf.Max(0.1f, arrivalRadius);
        if (offset.sqrMagnitude > radius * radius)
        {
            insideTime = 0f;
            return;
        }
        insideTime += Time.deltaTime;
        if (insideTime >= arrivalHoldTime) HideAllArrows();
    }

    private void OnDisable()
    {
        if (Application.isPlaying) HideAllArrows();
    }

    private void OnDrawGizmosSelected()
    {
        if (guides == null) return;
        Gizmos.color = Color.cyan;
        foreach (var guide in guides)
            if (guide != null && guide.arrivalPoint != null)
                Gizmos.DrawWireSphere(guide.arrivalPoint.position, Mathf.Max(0.1f, arrivalRadius));
    }
}
