Happy Book 翻页

ForestCollectionBook 根物体上的 BookPageController 管理翻页；BookPages 仍使用原 MegaBookBuilder 的纸张变形。
PageFlipCanvas 保留原布局，新增官方 Meta Ray Canvas 交互目标，使用场景中已有的 PointableCanvasModule。

操作：手柄射线指向星形箭头，按下并松开食指扳机后翻一张纸。动画期间按钮变淡，输入被忽略，不会排队。
持续按住不会连续翻页。动画中按下、动画结束后才松开的输入也不会触发补翻；需要重新点击。
左右按钮 OnClick 连接各自的 BookPageButton.Click；请保留这个入口，以便检查按下和松开是否属于有效的一次点击。

Controller 参数：
- Book：BookPages 上的 MegaBookBuilder。
- First Page / Last Page：默认 0 / 7，表示八个阅读位置，并非实体纸张数量。
- Initial Page：默认 0，右页显示 Page1_front 的操作说明。
- Turn Duration：默认 0.9 秒，控制完整翻页动画。
- Flip Audio Source：通过 Inspector 添加的固定 AudioSource，无运行时创建。
- Flip Clips：BookPageFlip1～3，成功翻页时随机播放，避免紧邻重复。
- Flip Volume：默认 0.8。
- On Page Settled(int)：页面动画完成后触发，编号从 0 开始。不连接逐页朗读。BookMemoryProgress 仍通过 PageSettled 事件检测何时开放捕星，保留这个事件。

贴图对应（编辑任意内容仍使用 MegaBook 的 Page Params）：
- Sheet 0：Page1_front / Page1_back。
- Sheet 1：Page2_front / Page2_back，之后依次类推。
- Sheet 7：Page8_front / Page_plain。
- 阅读位置 0：右边为 Sheet 0 Front。
- 阅读位置 1：左边为 Sheet 0 Back，右边为 Sheet 1 Front。
- 阅读位置 7：左边为 Page7_back，右边为 Page8_front（The End）。

实体书仍保留原来的 12 张纸和厚度，翻页范围止于已有内容。其余纸张不会被翻到。
这本书的 Cover Auto Fit Size Y 为 0.35，Turn Spread Read / Read1 均为 4。
这两个设置分别让打开的封面低于左侧纸页，并保持翻后纸页的间距；不要套用其他封面的数值，否则前几张背面可能被封面遮住。
捕星解锁：
- 翻到阅读位置 4（左页 Page4_back、右页 Page5_front）后，四颗星才出现。
- 右页先显示 Page_unlock。每次抓着网，用网口碰到一颗星，按顺序揭开一个故事单面。
- 第 1 颗：Page5_front，蛋糕。
- 第 2 颗：Page5_back，电影；此时允许翻到下一个阅读位置。
- 第 3 颗：Page6_front，游戏，与电影共用一个跨页。
- 第 4 颗：Page6_back，朋友；同时开放后面的总结与 The End。
- 可以往回翻。已捕获的星不再出现，重新经过 Page4_back 不会重置进度。
- 星星可任意顺序捕获，书里的故事按上述固定顺序揭开；一次捕获只计一次，两次捕获至少间隔 0.7 秒。

ForestCollectionBook 上的 BookMemoryProgress：
- Locked Faces 保存单面、原内容贴图和所需星数。原 Page Params 和贴图资源保持原内容，运行时用 MaterialPropertyBlock 显示锁图。
- Stars 是四个 MemoryStar 场景对象；不要把这个数组改成同一个对象的重复引用。
- Unlock Outline Layer 使用现有 HoverOutline。Flash Duration 默认 1.25 秒，仅成功捕获时短暂描边。
- MegaBookBuilder 的 Render Layers 平时只保留 Default；不要再默认勾 HoverOutline。
- On Memory Unlocked(int) 已连接捕星音效与延迟 0.15 秒的解锁音效；不播放书页文字旁白。
- On All Memories Unlocked 目前没有流程监听。后续结尾旁白还要结合末页到达条件，避免刚捕获第四颗星就打断玩家阅读。

StarNet 使用手柄近距离 Grip 抓取。NetCatchVolume 位于网口，只用于捕获；手柄碰到星星、未抓网时碰到星星都不会解锁。
NetStarCatcher 的 Grab Instruction 在第一次抓起网时隐藏。网使用现有 Meta Grabbable / GrabInteractable，自由旋转，松手后恢复物理。
星星保持原模型大小，MemoryStar 仅添加小幅漂浮和旋转。重进 Play 会重置本轮收集进度。

Forest 旁白方案（以最终配音稿为准）：
- 取消全部 06-B 开头的绘本逐页旁白，包括额外的绘本结尾朗读。
- 保留 06-I01～06-I04：首次进入 HappyBook 区域时播放。
- 保留 06-S01～06-S02：首次到达 Page4_back、捕星开始时播放一次；回翻不重复。
- 捕星、翻页、解锁、高亮及对应 SFX 均保留。书页解锁只显示文字供玩家阅读。
- 整体结尾使用 07 系列。流程方案为四颗星全部收集后，玩家翻到阅读位置 7（左 Page7_back、右 The End），留出阅读停顿再开始；不等待任何书页朗读完成。
- 43 段最终文案已通过 ForestNarration/ForestStoryFlow 接入，资产为 Assets/NarrativeData/ForestNarration.asset。完整说明见 Assets/Scripts/Forest/README.md；两个旁白／结尾音源由用户在 Inspector 添加。
