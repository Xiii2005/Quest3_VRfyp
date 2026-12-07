using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class VRStartHeadingSetup
{
    [MenuItem("Tools/VR/Configure Start Heading")]
    private static void Configure()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before configuring the starting heading.");
        var rigs = UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None);
        if (rigs.Length != 1) throw new InvalidOperationException("Expected one active OVRCameraRig in the scene.");
        VerifyYawAlignment();
        var rig = rigs[0];
        var scene = rig.gameObject.scene;
        Directory.CreateDirectory("Temp/VRStartHeading");
        const string backup = "Temp/VRStartHeading/before-heading-alignment.unity";
        if (!File.Exists(backup)) EditorSceneManager.SaveScene(scene, backup, true);
        if (rig.GetComponent<VRStartHeadingAligner>() == null)
            Undo.AddComponent<VRStartHeadingAligner>(rig.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string report = $"Rig: {rig.name}\nScene start yaw: {rig.transform.eulerAngles.y:0.0}\nYaw and head-position checks passed: 6\n";
        File.WriteAllText("Temp/VRStartHeading/setup-report.txt", report);
        Debug.Log(report);
    }

    private static void VerifyYawAlignment()
    {
        var root = new GameObject("Heading Verification");
        var head = new GameObject("Tracked Head");
        head.transform.SetParent(root.transform, false);
        try
        {
            foreach (float localYaw in new[] { -170f, -110f, -30f, 0f, 75f, 170f })
            {
                root.transform.SetPositionAndRotation(new Vector3(12, 4, -8), Quaternion.Euler(0, 110, 0));
                head.transform.localPosition = new Vector3(0.4f, 1.7f, -0.3f);
                head.transform.localRotation = Quaternion.Euler(-20, localYaw, 0);
                var positionBefore = head.transform.position;
                float verticalBefore = head.transform.forward.y;
                var desired = Quaternion.Euler(0, 110, 0) * Vector3.forward;
                bool aligned = VRStartHeadingAligner.AlignHeading(root.transform, head.transform, desired);
                float positionError = Vector3.Distance(positionBefore, head.transform.position);
                // Vector3.Angle uses float acos; identical directions can report approximately 0.02 degrees.
                float yawError = Mathf.Abs(Vector3.SignedAngle(Vector3.ProjectOnPlane(head.transform.forward, Vector3.up), desired, Vector3.up));
                float verticalError = Mathf.Abs(verticalBefore - head.transform.forward.y);
                if (!aligned || positionError > 0.0001f || yawError > 0.05f || verticalError > 0.0001f)
                    throw new InvalidOperationException($"Heading check failed for yaw {localYaw}: aligned={aligned}, position error={positionError}, yaw error={yawError}, vertical error={verticalError}.");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
