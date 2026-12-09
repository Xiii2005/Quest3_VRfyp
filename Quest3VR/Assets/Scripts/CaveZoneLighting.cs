using UnityEngine;

public sealed class CaveZoneLighting : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string label;
        public Light[] lights;
        public BoxCollider bounds;
        public Transform center;
        [Min(0.1f)] public float radius = 4f;
    }

    public Transform playerHead;
    public ChoicePreviewController choices;
    public bool turnOffOutsideZone = true;
    public Zone[] zones;
    private int activeZone = 0;

    private void Awake() => Refresh();
    private void LateUpdate() => Refresh();
    public void ShowWake() => ShowZone(0);
    public void ShowScale() => ShowZone(1);
    public void ShowChoices() => ShowZone(2);
    public void ShowClocks() => ShowZone(3);
    public void HideAll() => ShowZone(-1);

    private void ShowZone(int index)
    {
        activeZone = index;
        Refresh();
    }

    private void Refresh()
    {
        if (zones == null) return;
        for (int i = 0; i < zones.Length; i++)
        {
            var zone = zones[i];
            if (zone == null || zone.lights == null) continue;
            bool closingChoices = i == 2 && choices != null && choices.SessionCompleted && !choices.LightsFinished;
            bool on = i == activeZone && (closingChoices || !turnOffOutsideZone || Contains(zone));
            if (i == 2 && choices != null && choices.LightsFinished) on = false;
            foreach (var light in zone.lights)
                if (light != null) light.enabled = on;
        }
    }

    private bool Contains(Zone zone)
    {
        if (playerHead == null) return false;
        if (zone.bounds != null)
        {
            Vector3 offset = zone.bounds.transform.InverseTransformPoint(playerHead.position) - zone.bounds.center;
            Vector3 half = zone.bounds.size * .5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z;
        }
        if (zone.center == null) return false;
        Vector3 delta = playerHead.position - zone.center.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= zone.radius * zone.radius;
    }

    private void OnDisable()
    {
        if (zones == null) return;
        foreach (var zone in zones)
            if (zone != null && zone.lights != null)
                foreach (var light in zone.lights)
                    if (light != null) light.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (zones == null) return;
        Gizmos.color = Color.yellow;
        foreach (var zone in zones)
            if (zone != null && zone.bounds == null && zone.center != null)
            {
                Vector3 origin = zone.center.position;
                origin.y = playerHead != null ? playerHead.position.y : origin.y;
                Vector3 previous = origin + Vector3.right * zone.radius;
                for (int i = 1; i <= 48; i++)
                {
                    float angle = i * Mathf.PI * 2f / 48f;
                    Vector3 next = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * zone.radius;
                    Gizmos.DrawLine(previous, next);
                    previous = next;
                }
            }
    }
}
