Positive Scale 卷轴擦拭

场景中的四张卷轴使用 Materials/PositivePaper_1～4，旧贴图与 Revised Content 一一对应。
Shaders 中的两个独立 Shader Graph 分别复制自原有单向／双向卷轴，只改正面颜色的混合。
原有 Roll Value、背面、Alpha 裁剪、顶点变形和 _OUTLINE_COLOR 分支保留。

Shader 连接：MainTex RGBA → Lerp A；Revised Content RGBA → Lerp B；Erase Mask R → Lerp T。
Lerp 输出接回原来的正面颜色路径。原 MainTex Alpha 仍控制纸张边缘。
Revised Content 与 MainTex 共用原有 Tiling / Offset；Erase Mask 使用原始 UV0。
黑色遮罩显示旧内容，白色显示新内容。每张纸进入 Play 时创建独立的 256×256 线性遮罩。

Paper Reveal Surface：
- Revised Texture：对应的新内容图片。
- Completion Coverage：默认 0.8，文字区域覆盖到 80% 后完成。
- Completion Fade Duration：默认 0.4 秒，收尾渐变时长。
- Content Region：按 UV 指定进度统计区域，避免要求玩家擦装饰边框。
- On Revealed：完成事件预留；当前没有自动移动、称重或场景流程调用。
- UV Origin / Axis U / Axis V：对应原有 MapPlane 模型，请保留。

Eraser 上的 Paper Eraser：
- Brush Radius：默认 0.035 米。
- Eraser Volume：使用橡皮擦现有 BoxCollider 的整个范围检测接触，支持侧面、边角和倒过来握持。
- Contact Tolerance：默认 0.035 米，橡皮擦外缘到纸面的接触容差。
- Penetration Tolerance：默认 0.015 米，允许小幅穿入；橡皮擦中心明显落到纸下仍不接受。
- Minimum Movement：默认 0.0015 米；握住橡皮擦后沿纸面移动才擦拭。上下移动或只转动橡皮擦不累计擦痕。
- Samples Per Second：默认 30，连续两点之间自动连接擦痕。
- EraserContactPoint：保留作未配置 BoxCollider 时的单点检测后备。
- Erasing Audio Source：Inspector 中固定添加的专用 AudioSource，不在运行时创建。
- Erasing Clips：四个 Erasing 音效，每段有效擦拭开始时随机播放，避免连续选中同一个。持续擦拭时，当前片段结束后继续随机换一段，不叠加。
- Motion Grace Period：默认 0.15 秒，超过此时间没有有效移动就淡出；Sound Fade Duration 默认为 0.08 秒。

测试：打开卷轴 → 放在石桌上 → Grip 抓住橡皮擦 → 底部贴着纸面来回擦 → 阅读新内容 → 自己把纸放上右侧托盘。
只有完全展开的纸接受擦拭。橡皮擦与这四张纸忽略实体碰撞，桌面碰撞仍保留。
擦拭不修改 Rigidbody 质量或天平逻辑。一次 Play 内保留结果；重新进入 Play 会恢复旧内容。
