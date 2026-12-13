Cave 到 Forest 的过渡

StressedCave / PortalTo NextLevel 内原来挂 ScenePortal 的物体：
- 原来的 BoxCollider 和 Player Head 检测保持不变。
- Scene Loader 已连接同物体的 ExperienceSceneLoader，目标由 ScenePortal 的 Target Scene 传入：RelaxedForest。
- ExperienceSceneLoader 的 Fade Out Duration 为 1 秒，Black Hold Duration 为 0.15 秒。
- Screen Fade 复用 Cave / CenterEyeAnchor / ExperienceEntryFade，不叠加第二个黑色遮罩。
- 头部进入 Portal 区域后只触发一次；全黑后开始加载，加载期间保持黑屏。

RelaxedForest / CenterEyeAnchor / ExperienceEntryFade：
- OVRScreenFade 的 Fade On Start 开启。
- Fade Time 为 0.65 秒，从黑色淡入森林。

倒计时结束音效

StressedCave / ClocksZone / ClockAudioSources / AlarmTimeupAudio：
- 保留原来的 AudioSource、音量与位置，连接 AlarmTimeup.wav。
- Play On Awake 关闭，Loop 关闭，Spatial Blend 为 0（2D）。
- ClocksZone / ClockZoneSequence / On Time Up 已连接这个 AudioSource.Play。
- 归零时先停止普通与紧迫滴答声，再播放一次 AlarmTimeup。
- 00:00:00 保持显示，旁白继续；仍然等旁白完成后才触发石门／船的后续流程。

MainMenu 的 Lever 仍调用 ExperienceSceneLoader.StartExperience；Portal 使用 StartScene(targetScene)，共用相同的渐黑逻辑。
