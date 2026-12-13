using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ForestNarrationScript))]
public sealed class ForestNarrationScriptEditor : Editor
{
    bool[] expanded;
    public override void OnInspectorGUI()
    {
        serializedObject.Update(); var segments = serializedObject.FindProperty("segments");
        if (expanded == null || expanded.Length != segments.arraySize) expanded = new bool[segments.arraySize];
        EditorGUILayout.HelpBox("43 event narration clips. Book pages are not read aloud. Each line owns its subtitle, clip and optional pause.", MessageType.Info);
        for (int i = 0; i < segments.arraySize; i++)
        {
            var segment = segments.GetArrayElementAtIndex(i);
            expanded[i] = EditorGUILayout.Foldout(expanded[i], segment.FindPropertyRelative("id").stringValue, true);
            if (!expanded[i]) continue;
            EditorGUI.indentLevel++;
            var lines = segment.FindPropertyRelative("lines");
            for (int j = 0; j < lines.arraySize; j++)
            {
                var line = lines.GetArrayElementAtIndex(j);
                EditorGUILayout.LabelField(line.FindPropertyRelative("id").stringValue, EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(line.FindPropertyRelative("text"), new GUIContent("Subtitle"));
                EditorGUILayout.PropertyField(line.FindPropertyRelative("clip"), new GUIContent("Audio Clip"));
                EditorGUILayout.PropertyField(line.FindPropertyRelative("pauseBefore"), new GUIContent("Pause Before"));
                EditorGUILayout.Space(6);
            }
            EditorGUI.indentLevel--;
        }
        serializedObject.ApplyModifiedProperties();
    }
}
