using System;
using System.IO;
using System.Linq;
using Linework.SoftOutline;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Outline = Linework.SoftOutline.Outline;

/// <summary>Connects the scene's animated papers to Linework without replacing their grab or button setup.</summary>
internal static class PaperOutlineSetup
{
    private const string LayerName = "PaperHoverOutline";
    private const string SettingsPath = "Assets/Soft Outline Settings.asset";

    [MenuItem("Tools/Paper/Configure Scene Hover Outlines")]
    private static void ConfigureScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before configuring papers.");
        var scene = EditorSceneManager.GetActiveScene();
        var papers = UnityEngine.Object.FindObjectsByType<PaperRollController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(paper => paper.gameObject.scene == scene).ToArray();
        var settings = AssetDatabase.LoadAssetAtPath<SoftOutlineSettings>(SettingsPath);
        if (papers.Length == 0 || settings == null) throw new InvalidOperationException("No scene papers or Soft Outline Settings were found.");

        foreach (var paper in papers)
        {
            var renderer = GetPaperRenderer(paper);
            if (renderer == null || paper.GetComponent<Collider>() == null)
                throw new InvalidOperationException($"{paper.name} needs its existing paper Renderer and Collider.");
            if (!renderer.sharedMaterials.Any(material => material != null && material.HasProperty("_PaperOutlineColor")))
                throw new InvalidOperationException($"{paper.name}: the adapted Paper Outline Color shader has not been imported yet.");
        }

        const string backupDirectory = "Temp/PaperOutlineOriginals";
        Directory.CreateDirectory(backupDirectory);
        var sceneBackup = backupDirectory + "/StressedCave.before-paper-outline.unity";
        if (!File.Exists(sceneBackup)) EditorSceneManager.SaveScene(scene, sceneBackup, true);
        if (!File.Exists(backupDirectory + "/Soft Outline Settings.asset"))
            File.Copy(SettingsPath, backupDirectory + "/Soft Outline Settings.asset");
        if (!File.Exists(backupDirectory + "/TagManager.asset"))
            File.Copy("ProjectSettings/TagManager.asset", backupDirectory + "/TagManager.asset");

        Undo.SetCurrentGroupName("Configure paper hover outlines");
        uint paperLayer = EnsureRenderingLayer(LayerName);
        uint oldLayer = FindRenderingLayer("HoverOutline");
        Undo.RecordObject(settings, "Add animated paper outline");
        var outline = settings.Outlines.FirstOrDefault(item => (uint)item.RenderingLayer == paperLayer);
        if (outline == null)
        {
            outline = ScriptableObject.CreateInstance<Outline>();
            outline.name = "Paper Outline (Animated)";
            AssetDatabase.AddObjectToAsset(outline, settings);
            Undo.RegisterCreatedObjectUndo(outline, "Add animated paper outline");
            settings.Outlines.Add(outline);
        }
        Undo.RecordObject(outline, "Configure animated paper outline");
        outline.RenderingLayer = paperLayer;
        outline.vertexAnimation = true;
        outline.renderQueue = Linework.Common.Utils.OutlineRenderQueue.Opaque;
        outline.occlusion = SoftOutlineOcclusion.WhenNotOccluded;
        outline.cullingMode = Linework.Common.Utils.CullingMode.Off;
        outline.layerMask = ~0;
        outline.SetActive(true);
        EditorUtility.SetDirty(outline);

        foreach (var paper in papers)
        {
            var root = paper.gameObject;
            var renderer = GetPaperRenderer(paper);
            var child = root.transform.Find("RayHoverTarget");
            if (child == null)
            {
                var newTarget = new GameObject("RayHoverTarget");
                Undo.RegisterCreatedObjectUndo(newTarget, "Add paper ray target");
                newTarget.transform.SetParent(root.transform, false);
                child = newTarget.transform;
            }
            var surface = child.GetComponent<ColliderSurface>() ?? Undo.AddComponent<ColliderSurface>(child.gameObject);
            Undo.RecordObject(surface, "Connect paper ray collider");
            surface.InjectCollider(root.GetComponent<Collider>());
            var ray = child.GetComponent<RayInteractable>() ?? Undo.AddComponent<RayInteractable>(child.gameObject);
            Undo.RecordObject(ray, "Connect paper ray surface");
            ray.InjectSurface(surface);

            var hover = root.GetComponent<RayHoverOutline>() ?? Undo.AddComponent<RayHoverOutline>(root);
            var config = new SerializedObject(hover);
            config.FindProperty("rayInteractable").objectReferenceValue = ray;
            config.FindProperty("outlineLayer").FindPropertyRelative("m_Bits").longValue = paperLayer;
            var renderers = config.FindProperty("targetRenderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            var extra = root.GetComponentsInChildren<RayInteractable>(true).Where(other => other != ray).ToArray();
            var extraProperty = config.FindProperty("additionalRayInteractables");
            extraProperty.arraySize = extra.Length;
            for (int i = 0; i < extra.Length; i++) extraProperty.GetArrayElementAtIndex(i).objectReferenceValue = extra[i];
            config.ApplyModifiedProperties();
            Undo.RecordObject(renderer, "Use animated paper outline layer");
            renderer.renderingLayerMask &= ~(paperLayer | oldLayer);
            foreach (var changed in new UnityEngine.Object[] { surface, ray, hover, renderer })
            {
                EditorUtility.SetDirty(changed);
                if (PrefabUtility.IsPartOfPrefabInstance(changed)) PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            }
        }
        settings.Changed();
        EditorUtility.SetDirty(settings);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Temp/PaperOutlineSetupReport.txt", $"Configured {papers.Length} papers. Rendering layer mask: {paperLayer}\n" +
            string.Join("\n", papers.Select(p => p.name)));
        Debug.Log($"Configured animated hover outlines for {papers.Length} papers.");
    }

    internal static Renderer GetPaperRenderer(PaperRollController paper) =>
        new SerializedObject(paper).FindProperty("paperRenderer").objectReferenceValue as Renderer;

    private static uint FindRenderingLayer(string layerName)
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("m_RenderingLayers");
        for (int i = 0; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return 1u << i;
        return 0;
    }

    private static uint EnsureRenderingLayer(string layerName)
    {
        uint existing = FindRenderingLayer(layerName);
        if (existing != 0) return existing;
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("m_RenderingLayers");
        if (layers.arraySize >= 32) throw new InvalidOperationException("There are no free rendering layer bits.");
        int index = layers.arraySize;
        layers.InsertArrayElementAtIndex(index);
        layers.GetArrayElementAtIndex(index).stringValue = layerName;
        tags.ApplyModifiedProperties();
        return 1u << index;
    }
}
