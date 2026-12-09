using UnityEngine;

[CreateAssetMenu(menuName = "Cave/Narration Script")]
public sealed class CaveNarrationScript : ScriptableObject
{
    [System.Serializable]
    public class Line
    {
        public string id;
        [TextArea(2, 4)] public string text;
        public AudioClip clip;
        [Min(0f)] public float silentPreviewSeconds;
    }

    [System.Serializable]
    public class Segment
    {
        public string id;
        public Line[] lines;
    }

    public Segment[] segments;

    public Segment Find(string id)
    {
        if (segments != null)
            foreach (var segment in segments)
                if (segment != null && segment.id == id) return segment;
        return null;
    }
}
