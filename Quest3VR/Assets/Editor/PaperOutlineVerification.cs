using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class PaperOutlineVerification
{
    private const string DirectoryPath = "Temp/PaperOutlineVerification";
    private const string RollProperty = "Vector1_98d33b1d219b486e97f4a6d459a007a3";

    [MenuItem("Tools/Paper/Verify Rolled and Unrolled Outlines")]
    private static void Verify()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before rendering verification images.");
        var sources = UnityEngine.Object.FindObjectsByType<PaperRollController>(FindObjectsSortMode.None)
            .Select(PaperOutlineSetup.GetPaperRenderer)
            .Where(renderer => renderer != null && renderer.GetComponent<MeshFilter>() != null)
            .GroupBy(renderer => renderer.sharedMaterial.shader).Select(group => group.First()).ToArray();
        if (sources.Length == 0) throw new InvalidOperationException("No paper models found.");
        var tagAsset = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagAsset.FindProperty("m_RenderingLayers");
        int paperLayerIndex = Enumerable.Range(0, layers.arraySize)
            .First(index => layers.GetArrayElementAtIndex(index).stringValue == "PaperHoverOutline");
        uint mask = 1u << paperLayerIndex;
        Directory.CreateDirectory(DirectoryPath);
        var scene = EditorSceneManager.NewPreviewScene();
        var report = new List<string>();
        var materials = new List<Material>();
        RenderTexture target = null;
        var previousActive = RenderTexture.active;
        bool previousAsyncCompilation = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            var cameraObject = new GameObject("Paper Outline Verification Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.025f, 0.025f, 1f);
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100f;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.allowXRRendering = false;
            cameraData.renderPostProcessing = true;
            cameraData.requiresColorTexture = true;
            cameraData.requiresDepthTexture = true;
            report.Add($"Pipeline={GraphicsSettings.currentRenderPipeline.name}; cameraType={camera.cameraType}");
            target = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            target.Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(camera, request))
                throw new InvalidOperationException("The active renderer does not support a URP camera render request.");

            int sourceIndex = 0;
            foreach (var source in sources)
            {
                var model = new GameObject("Verification Paper");
                SceneManager.MoveGameObjectToScene(model, scene);
                var mesh = source.GetComponent<MeshFilter>().sharedMesh;
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = model.AddComponent<MeshRenderer>();
                var material = new Material(source.sharedMaterial);
                materials.Add(material);
                renderer.sharedMaterial = material;
                var bounds = mesh.bounds;
                bounds.Expand(new Vector3(0, Mathf.Max(bounds.size.x, bounds.size.z) * 2, 0));
                renderer.localBounds = bounds;
                float size = Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z);
                camera.orthographicSize = size * 0.7f;
                var center = mesh.bounds.center;
                camera.transform.position = center + new Vector3(0.35f, 1.8f, 1.6f) * size;
                camera.transform.LookAt(center + Vector3.up * size * 0.12f);

                foreach (float roll in new[] { 0f, 0.5f, 1f })
                {
                    material.SetFloat(RollProperty, roll);
                    renderer.renderingLayerMask = 1;
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    var normal = ReadImage(target);
                    renderer.renderingLayerMask = 1 | mask;
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    var outlined = ReadImage(target);
                    string prefix = $"paper-{sourceIndex}-roll-{roll:0.0}";
                    File.WriteAllBytes($"{DirectoryPath}/{prefix}-normal.png", normal.EncodeToPNG());
                    File.WriteAllBytes($"{DirectoryPath}/{prefix}-outlined.png", outlined.EncodeToPNG());
                    var a = normal.GetPixels32();
                    var b = outlined.GetPixels32();
                    int changed = 0;
                    for (int i = 0; i < a.Length; i++)
                    {
                        if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 12)
                            changed++;
                    }
                    report.Add($"{source.sharedMaterial.shader.name}; roll={roll}; outline pixels={changed}");
                    UnityEngine.Object.DestroyImmediate(normal);
                    UnityEngine.Object.DestroyImmediate(outlined);
                    File.WriteAllLines(DirectoryPath + "/report.txt", report);
                    if (changed == 0) throw new InvalidOperationException($"No outline was rendered for {prefix}.");
                }
                var shaderErrors = ShaderUtil.GetShaderMessages(material.shader)
                    .Where(message => message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();
                if (shaderErrors.Length != 0) throw new InvalidOperationException(string.Join("\n", shaderErrors.Select(error => error.message)));
                UnityEngine.Object.DestroyImmediate(model);
                sourceIndex++;
            }
            File.WriteAllLines(DirectoryPath + "/report.txt", report);
            Debug.Log($"Verified paper outlines at rolled, half-open, and fully-open values. Images: {DirectoryPath}");
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = previousAsyncCompilation;
            RenderTexture.active = previousActive;
            Shader.DisableKeyword("_OUTLINE_COLOR");
            if (target != null)
            {
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
            foreach (var material in materials) UnityEngine.Object.DestroyImmediate(material);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static Texture2D ReadImage(RenderTexture source)
    {
        RenderTexture.active = source;
        var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        texture.Apply();
        return texture;
    }
}
