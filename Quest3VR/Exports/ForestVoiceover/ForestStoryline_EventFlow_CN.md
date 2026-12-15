# Forest 最终旁白触发方案

以用户最终配音稿为准，共 43 段。取消全部 06-B 绘本内容朗读；保留具体环节旁白。

当前状态：Forest 旁白与字幕已接入 Unity，并通过独立流程检查。还需在 ForestNarration 和 ForestNarration/EndingAudio 各手动添加一个 AudioSource。

## 01 Forest 开场

【触发】进入 RelaxedForest、画面淡入完成后播放一次。结束后显示前往 Bench 的指引。

**01-01**

A moment ago, you may have felt the pressure of time, along with the worries you couldn't let go of.

**01-02**

Now, we can slow down a little.

**01-03**

Here, there’s space to notice how you feel, and explore ways of making room for those feelings.

**01-04**

Follow the guides, and explore one step at a time, at your own pace.

## 02 Bench Zone

【触发】成功传送到长椅、面向 BenchZoneCanvas 后播放一次；结束后保留 8–12 秒环境声。Wood 香味独立触发，不作为旁白完成条件。

**02-01**

Time keeps moving forward.

**02-02**

And we keep hurrying along with it, filling our days to the brim.

**02-03**

Busy working, busy preparing, we forget to leave a little room for living.

**02-05**

Listen to the wind moving through the leaves.

**02-06**

Watch a leaf drift gently to the ground.

**02-08**

Life needs these little moments of “wasted” time.

## 03-INTRO 花盆区进入旁白

【触发】首次进入 Flower Pots Zone 播放；结束后显示种植／浇水图示，操作期间不持续播放长段旁白。

**03-01**

Sometimes, we want to know the outcome so badly that it becomes hard to begin.

**03-02**

But a flower cannot tell you how it will bloom the moment you plant it.

**03-03**

What we can do is care for the one small step in front of us.

**03-05**

Let’s experience this gradual process of growing together.

## 03-SPROUT 第一次浇水后

【触发】首株幼苗完成第一次浇水后的生长动画、进入 Stage2 时播放一次。

**03-06**

Look, a little change has already begun.

## 03-BLOOM 第二次浇水后的开花旁白

【触发】三朵花全部完成第二次浇水后的开花动画后播放；已摘下的成熟花也算完成。闻花保持可选。

**03-08**

Flowers take time to bloom. So do we.

**03-09**

When you keep taking action with patience and persistence, the outcome won’t be too bad.

**03-10**

Because along the way, you’ll gain something more important than the outcome itself.

## 04-INTRO Positive Scale 引导

【触发】首次进入 Positive Scale Zone 播放；04-07 后短暂停顿，再介绍橡皮擦操作。

**04-01**

Do you remember these words that made you worry?

**04-02**

When they appear in your mind, they can sound so certain.

**04-06**

Pause for a moment, and take a closer look at these thoughts.

**04-07**

What facts support this thought? And what might it be leaving out?

**04-09**

Try opening a scroll, and gently rubbing it with the eraser.

**04-10**

Let’s make room for a more complete way of seeing things.

**04-13**

You can acknowledge your worries, while still leaving room for other possibilities.

## 04-COMPLETE Positive Scale 完成

【触发】四个卷轴全部完成擦拭并放到右侧托盘后播放一次；结束后提供前往 Greenhouse 的指引。

**04-14**

Look at the scales now.

**04-15**

The worries are still there. Another way of understanding them now carries its own weight.

**04-16**

We may not be able to make anxiety disappear completely.

**04-17**

But when it returns, we can try responding to ourselves with more balance and kindness.

## 05 Greenhouse 观赏

【触发】首次进入 Greenhouse 观赏区播放一次；香味请求独立，不要求出雾成功才能继续。

**05-01**

You’ve come a long way. For now, you can give your mind a little rest.

**05-03**

Let’s think of this place as a secret garden we’ve discovered together.

**05-04**

You can stay here a little longer.

## 06-INTRO HappyBook 进入引导

【触发】首次进入 HappyBook Zone 播放一次；之后书页文字由玩家自行阅读。

**06-I01**

There’s a book here.

**06-I02**

It seems to hold some of the feelings we’ve just experienced, and the little insights we’ve found along the way.

**06-I03**

Open it and take a look.

**06-I04**

Perhaps one of its pages will remind you of a story of your own.

## 06-STARS 捕星开始引导

【触发】首次到达阅读位置 4、Page4_back 出现并开放捕星时播放一次；回翻不重复。不需要先朗读任何书页。

**06-S01**

Look at those little stars, shining with light.

**06-S02**

Try catching one, and see what everyday moment it holds.

## 07 整个体验结束

【触发】四颗星全部收集，且玩家翻到阅读位置 7（左 Page7_back、右 The End）后，留出 2 秒阅读停顿再开始。结束语第一句 07-01 开始时启动 Magic Trail 与随机 Line Chime，持续覆盖整段结束语；07-09 前保留原有短暂停顿。不等待绘本逐页朗读。

【结束】从 Magic Trail 启动时开始计时，保持循环的 FX 和随机 Chime。FX 至少展示 15 秒，且 07-09 旁白播放完成后，画面和 Forest 场景声音同步用 1.5 秒淡出；完全黑屏后停止 FX 与声音，保持黑屏并触发体验完成接口。

**07-01**

Our journey is coming to a close, for now.

**07-05**

Back in everyday life, stress may still return.

**07-06**

You can try pausing for a moment, taking care of the next small step,

**07-07**

looking at your worries from another angle, and remembering to notice the everyday moments worth cherishing.

**07-09**

May things go well for you today, tomorrow, and in all the days ahead.

## 绘本旁白已删除的部分

- 06-B01 至 06-B12，以及 06-B-EXTRA，均不再作为配音或播放条目。

- 普通翻页只播放现有翻页 SFX。

- 捕星仍解锁一张故事单面，保留捕获／解锁 SFX 和蓝色高亮；不朗读解锁后的文字。

- 第四颗星只解锁内容，不立即结束体验。

- PageSettled 翻页完成事件继续保留，用于捕星开放与最终页检测；不等于逐页朗读。

- 07-05 使用最终稿中的 “stress may still return”。
