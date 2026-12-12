using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class PaperRevealSurface : MonoBehaviour
{
    [SerializeField] private PaperRollController paper;
    [SerializeField] private Renderer paperRenderer;
    [SerializeField] private Texture2D revisedTexture;
    [SerializeField, Range(64, 512)] private int maskResolution = 256;
    [SerializeField] private Rect contentRegion = new Rect(0.1f, 0.12f, 0.8f, 0.76f);
    [SerializeField, Range(0.1f, 1f)] private float completionCoverage = 0.8f;
    [SerializeField, Min(0f)] private float completionFadeDuration = 0.4f;
    [SerializeField] private Vector3 uvOrigin = new Vector3(1.3f, 0f, 1f);
    [SerializeField] private Vector3 uvAxisU = new Vector3(-2.6f, 0f, 0f);
    [SerializeField] private Vector3 uvAxisV = new Vector3(0f, 0f, -2f);
    [SerializeField] private UnityEvent onRevealed = new UnityEvent();

    public bool IsRevealed { get; private set; }
    public float Coverage => regionPixels > 0 ? (float)(coveredAmount / (regionPixels * 255.0)) : 0f;
    public bool CanErase => isActiveAndEnabled && material && paper && paper.IsUnrolled && !finishing && !IsRevealed;
    public Renderer PaperRenderer => paperRenderer;

    private Material material;
    private Texture previousMask;
    private Texture2D mask;
    private Color32[] pixels;
    private Color32[] finishStart;
    private int regionPixels;
    private double coveredAmount;
    private bool dirty;
    private bool finishing;
    private float finishElapsed;
    private static readonly int MaskId = Shader.PropertyToID("_EraseMask");
    private static readonly int RevisedId = Shader.PropertyToID("_RevisedTex");

    private void Start()
    {
        material = paper ? paper.RuntimeMaterial : null;
        if (!material || !paperRenderer || !revisedTexture || !material.HasProperty(MaskId) || !material.HasProperty(RevisedId))
        {
            Debug.LogError("Paper Reveal needs its paper, renderer, revised texture and Positive Scale shader.", this);
            enabled = false;
            return;
        }
        int size = Mathf.Clamp(maskResolution, 64, 512);
        mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = name + " Erase Mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = new Color32(0, 0, 0, 255);
                if (InContent(x, y, size)) regionPixels++;
            }
        previousMask = material.GetTexture(MaskId);
        material.SetTexture(RevisedId, revisedTexture);
        material.SetTexture(MaskId, mask);
        Upload();
    }

    public bool TryGetContact(Vector3 worldPoint, float tolerance, out Vector2 uv, out float distance)
    {
        uv = default;
        distance = float.PositiveInfinity;
        if (!CanErase || !TryProject(worldPoint, out uv, out float height)) return false;
        distance = Mathf.Abs(height);
        return height >= -0.008f && height <= tolerance && uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
    }

    public bool TryGetContact(BoxCollider volume, float tolerance, float penetrationTolerance, out Vector2 uv, out float distance)
    {
        uv = default;
        distance = float.PositiveInfinity;
        if (!CanErase || !volume || !volume.enabled) return false;
        Vector3 center = volume.transform.TransformPoint(volume.center);
        if (!TryProject(center, out uv, out float height)) return false;
        Transform surface = paperRenderer.transform;
        Vector3 u = surface.TransformVector(uvAxisU), v = surface.TransformVector(uvAxisV);
        Vector3 normal = Vector3.Cross(v, u).normalized;
        Vector3 extentX = volume.transform.TransformVector(Vector3.right * volume.size.x * 0.5f);
        Vector3 extentY = volume.transform.TransformVector(Vector3.up * volume.size.y * 0.5f);
        Vector3 extentZ = volume.transform.TransformVector(Vector3.forward * volume.size.z * 0.5f);
        float extent = Mathf.Abs(Vector3.Dot(normal, extentX)) + Mathf.Abs(Vector3.Dot(normal, extentY)) + Mathf.Abs(Vector3.Dot(normal, extentZ));
        if (height < -penetrationTolerance || height - extent > tolerance) return false;
        float uu = Vector3.Dot(u, u), vv = Vector3.Dot(v, v), uvDot = Vector3.Dot(u, v);
        float determinant = uu * vv - uvDot * uvDot;
        Vector2 ProjectExtent(Vector3 axis) => new Vector2(
            Mathf.Abs((Vector3.Dot(axis, u) * vv - Vector3.Dot(axis, v) * uvDot) / determinant),
            Mathf.Abs((Vector3.Dot(axis, v) * uu - Vector3.Dot(axis, u) * uvDot) / determinant));
        Vector2 margin = ProjectExtent(extentX) + ProjectExtent(extentY) + ProjectExtent(extentZ);
        if (uv.x < -margin.x || uv.x > 1f + margin.x || uv.y < -margin.y || uv.y > 1f + margin.y) return false;
        uv = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
        distance = Mathf.Abs(height);
        return true;
    }

    public Vector3 GetWorldPoint(Vector2 uv) => paperRenderer.transform.TransformPoint(uvOrigin + uvAxisU * uv.x + uvAxisV * uv.y);

    private bool TryProject(Vector3 worldPoint, out Vector2 uv, out float height)
    {
        uv = default;
        Transform surface = paperRenderer.transform;
        Vector3 u = surface.TransformVector(uvAxisU);
        Vector3 v = surface.TransformVector(uvAxisV);
        Vector3 delta = worldPoint - surface.TransformPoint(uvOrigin);
        Vector3 normal = Vector3.Cross(v, u).normalized;
        height = Vector3.Dot(delta, normal);
        float uu = Vector3.Dot(u, u), vv = Vector3.Dot(v, v), uvDot = Vector3.Dot(u, v);
        float determinant = uu * vv - uvDot * uvDot;
        if (determinant < 1e-10f) return false;
        float du = Vector3.Dot(delta, u), dv = Vector3.Dot(delta, v);
        uv = new Vector2((du * vv - dv * uvDot) / determinant, (dv * uu - du * uvDot) / determinant);
        return true;
    }

    public void EraseStroke(Vector2 from, Vector2 to, float worldRadius)
    {
        if (!CanErase || worldRadius <= 0f) return;
        Vector3 u = paperRenderer.transform.TransformVector(uvAxisU);
        Vector3 v = paperRenderer.transform.TransformVector(uvAxisV);
        float ru = worldRadius / u.magnitude, rv = worldRadius / v.magnitude;
        int size = mask.width;
        int xmin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(from.x, to.x) - ru) * size), 0, size - 1);
        int xmax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(from.x, to.x) + ru) * size), 0, size - 1);
        int ymin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(from.y, to.y) - rv) * size), 0, size - 1);
        int ymax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(from.y, to.y) + rv) * size), 0, size - 1);
        Vector3 segment = u * (to.x - from.x) + v * (to.y - from.y);
        float lengthSquared = segment.sqrMagnitude;
        for (int y = ymin; y <= ymax; y++)
            for (int x = xmin; x <= xmax; x++)
            {
                Vector3 point = u * ((x + 0.5f) / size - from.x) + v * ((y + 0.5f) / size - from.y);
                float t = lengthSquared > 1e-10f ? Mathf.Clamp01(Vector3.Dot(point, segment) / lengthSquared) : 0f;
                float distance = (point - segment * t).magnitude / worldRadius;
                if (distance >= 1f) continue;
                float edge = Mathf.InverseLerp(0.65f, 1f, distance);
                byte value = (byte)Mathf.RoundToInt(255f * (1f - Mathf.SmoothStep(0f, 1f, edge)));
                int index = y * size + x;
                if (value <= pixels[index].r) continue;
                if (InContent(x, y, size)) coveredAmount += value - pixels[index].r;
                pixels[index] = new Color32(value, value, value, 255);
                dirty = true;
            }
        if (Coverage >= completionCoverage)
        {
            finishing = true;
            finishStart = (Color32[])pixels.Clone();
        }
    }

    private bool InContent(int x, int y, int size) => contentRegion.Contains(new Vector2((x + 0.5f) / size, (y + 0.5f) / size));

    private void LateUpdate()
    {
        if (finishing)
        {
            finishElapsed += Time.deltaTime;
            float t = completionFadeDuration > 0f ? Mathf.SmoothStep(0f, 1f, finishElapsed / completionFadeDuration) : 1f;
            for (int i = 0; i < pixels.Length; i++)
            {
                byte value = (byte)Mathf.RoundToInt(Mathf.Lerp(finishStart[i].r, 255f, t));
                pixels[i] = new Color32(value, value, value, 255);
            }
            dirty = true;
            if (t >= 1f)
            {
                finishing = false;
                finishStart = null;
                IsRevealed = true;
                coveredAmount = regionPixels * 255.0;
                Upload();
                onRevealed.Invoke();
            }
        }
        if (dirty) Upload();
    }

    private void Upload()
    {
        mask.SetPixels32(pixels);
        mask.Apply(false, false);
        dirty = false;
    }

    private void OnDestroy()
    {
        if (material && material.GetTexture(MaskId) == mask) material.SetTexture(MaskId, previousMask);
        if (mask) Destroy(mask);
    }
}
