MainMenu Lever

使用手柄靠近 StartButton/Lever/Sphere 顶端圆球，按住 Grip 并向另一侧拉动。
它使用 Meta OneGrabRotateTransformer，只能绕固定的 LeverAxis 转动，不会随手柄自由移动或旋转。
松手保留当前角度，可以再次抓住继续拉。大底座 StartButton/Base 保持原位。

StartButton/Lever 上的 LeverStartController：
- Grabbable：同物体上的 Meta Grabbable。
- Moving Lever：Lever 根节点。
- Rotation Frame：StartButton/LeverAxis，固定铰链方向。
- Travel Angle：从初始姿态到另一端的相对转角，当前 -30 度（模型初始 +30 度，结束约 0 度）。总拉动范围为 30 度。
- Activation Progress：默认 0.94，拉到接近另一端才触发。
- End Hold Time：默认 0.12 秒；需要仍然抓住把手。
- On Pulled：已经连接 StartButton 上的 ExperienceSceneLoader.StartExperience。

StartButton 上的 ExperienceSceneLoader：
- Target Scene：StressedCave。这个场景已经在启用的 Build Scene List 中。
- 使用 LoadSceneAsync / Single 切换，LeverStartController 和 Loader 都有重复触发保护。

OneGrabRotateTransformer 的 Min / Max Angle 是相对开始抓取前的初始化状态，当前为 -30 / 0，不是模型 Inspector 中的绝对 Z 角度。按 Activation Progress=0.94，约拉动 28.2 度并保持 0.12 秒即可触发。
场景保持原模型的位置、大小和起始倾斜。仅圆球 Collider 用于抓取；杆和小铰链的原 Collider 已禁用。
GrabInteractable 的 Grab Source 指向顶端 Sphere，避免抓取源落在铰链中心而无法顺畅转动。
手柄射线指向圆球时使用已有蓝色 HoverOutline 提示；实际拉动使用近距离 Grip。

音效组件均通过 Inspector 添加：
- Lever/LeverMoveSFX：Lever.wav；实际拉动后播放，每次抓取最多播放一次，单纯抓住或转动手腕不响。
- StartButton/LeverSwitchSFX：LeverSwitch.wav；到位后与渐黑同时播放，完整播完才允许进入 StressedCave。
- 音量在各自 AudioSource 的 Volume 调整，当前为 0.65 / 0.8；Play On Awake 和 Loop 均关闭。

CaveNarration 的 AudioSource 已路由到 Assets/Audio/CaveNarration.mixer 的 Master，增益 +3 dB，音频文件不变。
之后双击这个 Mixer，选中 Master，在 Inspector 的 Attenuation / Volume 修改分贝。AudioSource.Volume 仍为 1。

场景过渡：
- StartButton / ExperienceSceneLoader 的 Screen Fade 已连接 CenterEyeAnchor/MainMenuTransitionFade 上的 OVRScreenFade。
- Fade Out Duration：画面渐黑时长，当前 1 秒。使用真实时间，不受 Time.timeScale 影响。
- Black Hold Duration：完全变黑后最少停留时长，当前 0.15 秒。若到位音效更长，会等待音效播完。
- 画面完全变黑并渲染一帧后才加载场景，加载期间保持黑屏，重复拉动不会重复切换。
- StressedCave 的 CenterEyeAnchor/ExperienceEntryFade：Fade On Start 开启，Fade Time 为 0.65 秒，从黑色淡入场景。
- 两个遮罩都是相机子物体，跟随头显转头；不使用世界空间 Canvas，不添加音源或碰撞体。
