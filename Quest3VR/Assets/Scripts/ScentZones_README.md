区域香味接口

RelaxedForest 已连接：
- GreenHouseZone/LakeScentTriggerZone：Scent = Ocean，保留原 BoxCollider。
- GreenHouseZone/GreenhouseTriggerZone：Scent = Flower，保留原 SphereCollider。

两个 ScentZoneTrigger 使用现有 GardenSession 的 Study Group，以及同一套玩家头部引用。
Control 只记录到访，不请求硬件；Experimental 请求对应通道。GardenSession 的分组同时适用于花盆和这两个区域。
Ignore Height 默认开启：判断头部在地面上的水平位置是否进入区域，不受玩家身高影响，也不会被手柄碰触触发。

Once Per Session 默认开启，每轮 Play 每区只处理一次到访，包括设备未连接或尚未配置的情况。
若要重复到访请求，关闭 Once Per Session，并设置 Reentry Cooldown；必须先离开区域再进入。
运行时可以用组件菜单 Reset Visit For Testing 重置该区域；重置时玩家若已在区域内，下次更新会再次处理到访。

ArduinoManager / Arduino Mist Controller 新增：
- Multi Channel Ready：目前关闭。
- Ocean Five Second Command：目前留空。
- Flower Five Second Command：目前留空。

等多通道 Arduino 固件完成后，在两个 Command 槽填入固件实际支持的单行指令，再开启 Multi Channel Ready。
当前接口约定每次请求为 5 秒；固件指令也应执行相应时长。串口波特率仍使用场景原值，不自动更改。
多通道未配置时返回 multi_channel_not_configured，不会改发旧 MIST_5S。
原 TryDiffuseForFiveSeconds(out result) 和花盆的旧单通道行为保留。

区域只尝试发送一次，不等待 Arduino 回复、不排队、不自动补喷。
设备离线、启动中、忙碌、发送失败或跳过区域均不阻止其他交互；On Entered 在处理本次到访后正常触发，对照组也一样。
On Entered 当前没有绑定主流程，也没有将区域到访或喷雾成功设为流程条件。
现有串口出口最多每 5 秒接受一次喷雾指令，花盆和新区域共用这个设备忙碌判断。

到访和请求沿用 GardenSession 的实验 CSV，事件为 zone_entered、zone_scent_request、zone_scent_output。
旧 CSV 的 flower 字段在这些区域事件中存区域名称，device_message 存 scent=ocean/flower 和请求时长。
日志中的 requested / command_sent 仅表示软件请求 / 指令已写入串口，不代表已验证实际出雾。

修改区域范围仍编辑原 Collider；ScentZoneTrigger 的 Session、Player Head、Trigger Volume 已连接。
