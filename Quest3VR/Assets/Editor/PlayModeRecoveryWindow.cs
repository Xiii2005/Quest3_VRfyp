using System.Collections.Generic;
using System.Linq;
using JusticeScale.Scripts.Scales;
using Oculus.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class PlayModePaperRecovery
{
    internal sealed class Home
    {
        public PaperRollController paper;
        public Transform parent;
        public Vector3 position, scale;
        public Quaternion rotation;
        public bool kinematic;
    }

    internal static readonly List<Home> Homes = new List<Home>();

    static PlayModePaperRecovery()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredEditMode) Homes.Clear();
            if (state == PlayModeStateChange.EnteredPlayMode)
                for (int i = 0; i < SceneManager.sceneCount; i++) Capture(SceneManager.GetSceneAt(i));
        };
        SceneManager.sceneLoaded += (scene, mode) => { if (Application.isPlaying) Capture(scene); };
    }

    internal static void Capture(Scene scene)
    {
        foreach (var paper in Object.FindObjectsByType<PaperRollController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (paper.gameObject.scene != scene || Homes.Any(home => home.paper == paper)) continue;
            var t = paper.transform;
            var body = paper.GetComponent<Rigidbody>();
            Homes.Add(new Home { paper = paper, parent = t.parent, position = t.localPosition, rotation = t.localRotation, scale = t.localScale, kinematic = body && body.isKinematic });
        }
    }

    internal static string Status(PaperRollController paper, TriggerScale target)
    {
        if (!paper) return "物体已丢失";
        var grab = paper.GetComponent<Grabbable>();
        if (grab && grab.SelectingPointsCount > 0) return "抓取中：先松开 Grip";
        var tray = paper.GetComponentInParent<TriggerScale>();
        if (tray && target && tray != target) return "放在另一侧托盘";
        if (tray)
        {
            var body = paper.GetComponent<Rigidbody>();
            if (body && body.isKinematic) return "托盘内，但 Rigidbody 仍为 Kinematic";
            var reveal = paper.GetComponent<PaperRevealSurface>();
            return reveal && !reveal.IsRevealed ? "已放托盘，尚未擦拭完成" : "已在托盘";
        }
        return "尚未放上托盘／已掉落";
    }

    internal static bool CanReturn(Home home)
    {
        if (!Application.isPlaying || !home.paper || home.paper.GetComponentInParent<TriggerScale>()) return false;
        var grab = home.paper.GetComponent<Grabbable>();
        return !grab || grab.SelectingPointsCount == 0;
    }

    internal static bool Return(Home home)
    {
        if (!CanReturn(home)) return false;
        var t = home.paper.transform;
        var body = home.paper.GetComponent<Rigidbody>();
        bool wasKinematic = body && body.isKinematic;
        if (body)
        {
            if (!wasKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            body.isKinematic = true;
        }
        t.SetParent(home.parent, false);
        t.localPosition = home.position; t.localRotation = home.rotation; t.localScale = home.scale;
        if (body)
        {
            body.position = t.position; body.rotation = t.rotation;
            body.isKinematic = home.kinematic;
            if (!home.kinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.WakeUp(); }
        }
        Physics.SyncTransforms();
        Debug.Log("Manual Play Mode recovery: returned paper to its starting position.", home.paper);
        return true;
    }
}

public sealed class PlayModeRecoveryWindow : EditorWindow
{
    Vector2 scroll;

    [MenuItem("Tools/VR/Play Mode Recovery")]
    public static void Open()
    {
        var window = GetWindow<PlayModeRecoveryWindow>("Play Mode Recovery");
        window.minSize = new Vector2(420f, 300f);
    }

    void OnInspectorUpdate() { Repaint(); }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Play Mode 人工恢复：先松开纸张，再放回原位。展开和擦拭进度会保留。工具只在 Unity 编辑器中使用。", MessageType.Info);
        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.LabelField("进入 Play Mode 后自动记录纸张的初始位置。");
            return;
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(EditorApplication.isPaused ? "继续运行" : "暂停运行")) EditorApplication.isPaused = !EditorApplication.isPaused;
            if (GUILayout.Button("将未上托盘的纸放回原位"))
                foreach (var home in PlayModePaperRecovery.Homes.ToArray()) PlayModePaperRecovery.Return(home);
        }
        EditorGUILayout.Space();
        var cave = Object.FindFirstObjectByType<CaveStoryFlow>();
        var forest = Object.FindFirstObjectByType<ForestStoryFlow>();
        TriggerScale target = cave ? cave.leftTray : forest ? forest.rightTray : null;
        EditorGUILayout.LabelField("当前旁白", cave && cave.narrator ? cave.narrator.CurrentSegment ?? "空闲" : forest && forest.narrator ? forest.narrator.CurrentSegment ?? "空闲" : "未找到流程");
        if (forest) EditorGUILayout.LabelField("Forest 阶段", forest.CurrentStage.ToString());
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var home in PlayModePaperRecovery.Homes.Where(h => h.paper))
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.ObjectField(home.paper, typeof(PaperRollController), true);
                EditorGUILayout.LabelField(PlayModePaperRecovery.Status(home.paper, target));
                using (new EditorGUI.DisabledScope(!PlayModePaperRecovery.CanReturn(home)))
                    if (GUILayout.Button("这张纸放回原位")) PlayModePaperRecovery.Return(home);
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("如果需要继续本轮测试：手动完成会跳过天平的物品判定，排队播放该区完成旁白，然后开放下一阶段。暂停状态下需点“继续运行”后才会播放。", MessageType.None);
        using (new EditorGUI.DisabledScope(!(cave && cave.CanRecoverScale || forest && forest.CanRecoverScale)))
            if (GUILayout.Button("手动完成当前天平区，继续旁白", GUILayout.Height(30f)))
            {
                if (cave && cave.CanRecoverScale) cave.CompleteScale();
                else if (forest && forest.CanRecoverScale) forest.CompleteScaleForTesting();
            }
    }
}
