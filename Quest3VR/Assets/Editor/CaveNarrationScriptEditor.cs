using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CaveNarrationScript))]
public sealed class CaveNarrationScriptEditor : Editor
{
    private bool[] expanded;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var segments = serializedObject.FindProperty("segments");
        if (expanded == null || expanded.Length != segments.arraySize) expanded = new bool[segments.arraySize];
        EditorGUILayout.HelpBox("Each line has its own Audio Clip. Empty clips use silent subtitle preview timing.", MessageType.Info);
        for (int i = 0; i < segments.arraySize; i++)
        {
            var segment = segments.GetArrayElementAtIndex(i);
            var lines = segment.FindPropertyRelative("lines");
            expanded[i] = EditorGUILayout.Foldout(expanded[i], segment.FindPropertyRelative("id").stringValue, true);
            if (!expanded[i]) continue;
            EditorGUI.indentLevel++;
            for (int j = 0; j < lines.arraySize; j++)
            {
                var line = lines.GetArrayElementAtIndex(j);
                EditorGUILayout.LabelField(line.FindPropertyRelative("id").stringValue, EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(line.FindPropertyRelative("text"), new GUIContent("Subtitle"));
                EditorGUILayout.PropertyField(line.FindPropertyRelative("clip"), new GUIContent("Audio Clip"));
                EditorGUILayout.PropertyField(line.FindPropertyRelative("silentPreviewSeconds"), new GUIContent("Silent Preview Seconds"));
                EditorGUILayout.Space(8);
            }
            EditorGUI.indentLevel--;
        }
        serializedObject.ApplyModifiedProperties();
    }
}
