Play Mode 人工恢复

打开 Tools → VR → Play Mode Recovery，然后进入 Play Mode。
窗口会自动记录每个场景中纸卷的初始位置；从 MainMenu 切换进入 Cave / Forest 也会记录。

纸张掉到桌下时：先松开 Grip，可以点窗口的“暂停运行”，再点“这张纸放回原位”或批量恢复。
恢复位置、旋转、缩放和初始 Kinematic 状态，清除速度；保留展开和擦拭进度。
工具不会挪动仍被抓住或已放在任何托盘中的纸，避免破坏手柄抓取和托盘计重。
点击“继续运行”后，按正常方式完成摆放即可继续。

如果只想继续本轮测试：点“手动完成当前天平区，继续旁白”。
Cave 需已进入天平区；Forest 需正在天平交互阶段。
完成旁白会加入现有队列，播放完后才开放 Choices / Greenhouse，不中断正在播放的旁白。
这个按钮会跳过物品完成条件，只在明确点击时生效，不自动跳过交互。

也可以在 Inspector 组件菜单里操作：
- CaveNarration / CaveStoryFlow → Test → Complete Scale。
- ForestNarration / ForestStoryFlow → Test → Complete Positive Scale。

功能位于 Editor 目录和 UNITY_EDITOR 条件中，仅供 Unity Play Mode 使用，不会加入独立运行版本。
退出 Play Mode 后，本轮的位置恢复和手动完成状态会还原。
