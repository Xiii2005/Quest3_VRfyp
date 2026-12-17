Forest 旁白与字幕

场景根物体 ForestNarration：
- ForestNarrationPlayer 管理单一旁白队列、配音与字幕，避免声音叠在一起。
- ForestStoryFlow 管理区域顺序和完成条件。
- ForestBenchTeleportListener 确认真实的 Bench Hotspot 传送已经完成；只指向或选中 Hotspot 不算到达。
- 文案资产为 Assets/NarrativeData/ForestNarration.asset，共 11 组、43 段，配音已按文件名自动匹配。
- 文本采用最终的 ForestStoryline_English_VoiceOnly.txt，包括 07-05 中的 stress。
- 没有 06-B 绘本朗读条目。

需要在 Inspector 手动添加的音源

1. 选中 ForestNarration，Add Component → Audio Source：
   Play On Awake 关闭，Loop 关闭，Spatial Blend 为 0（2D），Volume 为 1。
   Audio Clip 留空；脚本逐句设置。组件会自动获取同物体的 AudioSource，也可以拖到 Voice Source。
2. 选中 ForestNarration/EndingAudio，添加另一个 Audio Source：
   同样关闭 Play On Awake、Loop，Spatial Blend 为 0。拖到 Chime Source 或使用同物体自动获取。
   四个 LineChime 已连接；Chime Volume 为 0.25，间隔 1.5 秒。

代码不会创建 AudioSource。缺少 Voice Source 时，仍按已连接音频的时长显示字幕并推进，方便先检查字幕。

流程与可调时间

- 开场：等待淡入，Opening Delay 默认 0.8 秒，然后播放 01。
- Bench：真实传送完成后播放 02；结束后保留 10 秒环境声，再显示前往花盆区的箭头。
- 花盆区：进入范围播放 03-INTRO；首株 Stage2 播放一次 03-SPROUT；三株全部开花后播放 03-BLOOM，再显示天平区箭头。已经摘下的成熟花仍算完成。
- Positive Scale：进入范围播放 04-INTRO；四张卷轴都已擦拭完成、松手且在右托盘内稳定 0.5 秒，才播放 04-COMPLETE。
- Greenhouse：前一阶段完成后，进入 ForestGuidance/Arrival_Greenhouse 的水平半径范围播放 05；Greenhouse Area 的 Volume 留空，Center 绑定该 Arrival 点，Radius 为 1.5 米。移动 Arrival 点会同时改变旁白触发位置。原 GreenhouseTriggerZone 继续独立控制香味。旁白结束后保留 Greenhouse Rest Seconds 的观赏时间，再显示书本区箭头。
- HappyBook：进入范围播放 06-INTRO；首次捕星开放时播放 06-STARS。普通翻页、回翻和解锁单面均不朗读书页文字。
- 结尾：四颗星收集完，并且在书本附近停留于阅读位置 7（左 Page7_back、右 The End）2 秒后播放 07。提前离开或继续翻页会重新计时。
- 结束语第一句 07-01 开始时启动 FinalFX 和随机 Chime，覆盖整段结束语。07-09 前原有的 1.2 秒停顿保留。
- 结尾 Final FX 默认持续循环；四段 Chime 随机播放，不连续重复，上一段播完后再等 Chime Interval 秒。
- Final FX 启动时开始真实时间计时。最后一组旁白播放结束且 FX 已展示至少 Minimum Ending Effect Seconds（15 秒）后，开始结束渐黑。旁白音频和播放速度保持原样。
- Ending Fade Out Seconds（1.5 秒）控制画面与本 Forest 场景所有 AudioSource 同步淡出；使用相机已有 ExperienceEntryFade，不创建音源或改变系统音量。
- 完全黑屏后停止 FX、chime 和环境声，保持黑屏，触发 On Experience Completed；不再显示旧的 Experience complete 面板，不自动切场景或退出程序。
- EndingAudio 上的 Loop Effects 继续控制黑屏前的特效和随机 chime 循环。旧 Maximum Effect Tail Seconds 已由上述明确的展示时长与渐黑时长替代。
- 同组旁白每轮只播放一次，所有完成提示进入同一队列，不打断正在播放的区域引导。

字幕

使用六个原有面板，不改变它们的位置、旋转、大小或字体：
StartZone/OpeningCanvas/OpenningPanel；BenchZone/BenchZoneCanvas/SubtitlePanel；
FlowerPotsZone/FlowerPotCanvas/SubtitleCanvas；PositiveScaleZone/BalanceScaleCanvas/SubtitlePanel；
GreenHouseZone/GreenhouseCanvas/SubtitlePanel；HappyBookZone/DiaryZoneCanvas/DiaryPanel。

每个字幕 TMP 已绑定 BitWave AnimatedTextReveal，Fade Speed 为 26，Character Spread 为 5。
每句话开始时重新淡入，声音结束后隐藏。结束字幕复用书本区面板，完成提示为单独的 ForestCompletionPanel。
Canvas 内其他操作说明不由旁白播放器隐藏。

指引

ForestNarration/ForestGuidance 包含五个下一站箭头，复用项目现有 FX_Direction_Arrows_02。
每站触发旁白时隐藏该站箭头，完成规定动作和收尾旁白后显示下一站。
位置可在 Inspector 单独移动；进入检测范围可在 ForestStoryFlow 的各 Area 中调整。

香味与其他交互

ForestStoryFlow 不调用 Arduino，不以香味成功为进度条件。
实验分组、五种香味、闻花次数及生长策略仍由现有 GardenSession / ScentZoneTrigger 控制。
翻页、捕星、蓝色高亮、纸张展开和擦拭逻辑继续使用原组件。
PositiveScaleZone/Eraser 使用 EraserHoverTarget 检测射线，RayHoverOutline 控制原网格的蓝色 HoverOutline 层；移开射线后清除，不改变近距离抓取或擦拭设置。

Forest 入口关闭

Play Mode 测试恢复：Tools → VR → Play Mode Recovery 可把未放上托盘的纸卷放回原位，或在天平阶段手动播放完成旁白后继续流程。展开和擦拭进度保留；正式正常流程不自动跳过。详见 Assets/Editor/PlayModeRecovery_README.md。

StartZone/PortalCloseAudio 上的 ForestEntrancePortalClose 在场景开始后等待 2 秒真实时间，
然后播放 PortalClose.wav，同时把 PortalFromPreviousLevel 根物体及其子特效平滑缩小，完成后隐藏。
AudioSource 通过 Inspector 添加，位于门外的兄弟物体上，因此门隐藏后声音仍会播完。
Close Delay 可修改等待时间；Shrink Duration 为缩小过程时长，默认 1.2 秒，使用真实时间。
缩小完成后恢复隐藏物体的原始 Scale，不改变编辑模式下门的大小。
音量在同物体 AudioSource 调整，当前 0.65，3D 范围 1.5～12 米。
Play On Awake、Loop 关闭，每轮场景只关闭并播放一次。
