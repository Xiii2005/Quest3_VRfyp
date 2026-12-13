using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Forest/Narration Script")]
public sealed class ForestNarrationScript : ScriptableObject
{
    [Serializable]
    public class Line
    {
        public string id;
        [TextArea(2, 5)] public string text;
        public AudioClip clip;
        [Min(0f)] public float pauseBefore;
    }

    [Serializable]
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
