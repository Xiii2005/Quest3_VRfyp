区域与花朵香味控制

RelaxedForest 的 ArduinoManager 已配置 9600 baud，Multi Channel Ready 开启。
端口保留 COM3；按实际设备端口修改。Arduino 需先上传五通道固件。

| 场景来源 | 香味 | 引脚 | 指令 |
| --- | --- | --- | --- |
| Persistence 生长／闻花 | Mint | D4 | MINT_5S |
| Action 生长／闻花 | Narcissus | D5 | NARCISSUS_5S |
| Patience 生长／闻花 | Jasmine | D6 | JASMINE_5S |
| GreenHouseZone/GreenhouseTriggerZone | Narcissus | D5 | NARCISSUS_5S |
| GreenHouseZone/LakeScentTriggerZone | Ocean | D3 | OCEAN_5S |
| BenchZone/Wooden Bench/ScentDiffuseTrigger | Wood | D7 | WOOD_5S |

GardenSession 的 Flower Scents 映射：
- garden_persistence → Mint
- garden_action → Narcissus
- garden_patience → Jasmine

GardenSession 的 Study Group 是统一分组入口，适用于花盆与三个区域。
Control 保留视听反馈与记录，不请求喷雾；Experimental 请求对应香味。
当前分组未修改。原来的生长喷雾策略、闻花次数限制和冷却均保留。
Growth Mist Policy 为 First Flower In Zone 时，仅区域第一朵成熟的花触发生长喷雾。
每朵花的主动闻花仍按自身映射选择香味，每朵最多两次请求。

区域使用原 Collider 与玩家头部的水平位置检测，Ignore Height 开启。
每轮 Play 每区只处理一次到访；手柄碰触不触发。
若需重复到访，关闭 Once Per Session 并设置 Reentry Cooldown，先离开再进入。
组件菜单 Reset Visit For Testing 可重置到访状态。

五个 Command 槽与五通道 Arduino 固件一致，每次请求 5 秒。
STOP 关闭所有通道。原无通道参数的 API 不再发送 MIST_5S，返回 scent_channel_required。
旧 Flower 枚举数值 1 保留以免旧场景数据错位，但不会发送命令；请改选具体香味。
未知花朵 ID 不会默认改发 Ocean 或通用喷雾。
Inspector 的 Test Scent 决定 ArduinoMistController 组件测试菜单测试哪种香味。

设备未连接、启动中、忙碌或发送失败均不阻止交互；不排队、不自动补喷。
区域 On Entered 不依赖硬件成功，不绑定主流程。
现有串口出口最多每 5 秒接受一条喷雾指令；花盆和区域共用忙碌判断。

GardenSession 的 CSV 记录请求、对应 scent 和时长；区域事件使用
zone_entered、zone_scent_request、zone_scent_output。
command_sent 仅表示指令写入串口，不代表已确认实际出雾。

Bench Hotspot 朝向

BenchZone/Wooden Bench/TeleportHotspot 的 TeleportInteractable：
- Target Point 连接其子物体 BenchSeatTarget，保持原 Hotspot 的落点位置和高度。
- Face Target Direction 开启；BenchSeatTarget 的水平朝向指向 BenchZoneCanvas 中心。
- Eye Level 保留原来的关闭状态，不改变现有落点的高度解释方式。
- 只在传送时对齐朝向，不锁住头显或持续修改相机旋转。
- 以后移动 Canvas 后，可调整 BenchSeatTarget 的 Y 轴旋转，让蓝色 Z 轴箭头指向 Canvas。
- 玩家进入 ScentDiffuseTrigger 的水平范围会处理到访，包括传送落入该区域；手柄碰触不触发。
