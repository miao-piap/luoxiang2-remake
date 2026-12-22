# 甲方问题整改总清单（V11 活文档）

> 规则：每彻底解决并经实机验证（自动化校验 + 1080p 截图目检）一项，就在此处画删除线 `~~...~~` 并标 `[x]`。  
> 生图模型额度受限时无法重绘的项目保持 `[ ]`，并注明预计恢复时间与交付标准。

---

## 一、甲方提出的 9 项核心问题

- [ ] **1. 背景太烂（同质化贴图重复铺设）**
  - 当前进度（V11）：已完成 3 段无缝色温灯光氛围分区（`1-1` 暖琥珀暮色街口 / `1-2` 青紫霓虹夜市 / `1-3` 深绯红何岗广场），并彻底移除杂乱浮空雨棚平台。
  - 待生图额度恢复（预计 `04:05` 后）：重新绘制 3 张风格统一、完全不重复的 AI 全景长街视差背景贴图（`bg_zone1_dusk.png`, `bg_zone2_nightmarket.png`, `bg_zone3_plaza.png`）。
- [x] ~~**2. UI 和 UI 布局太烂**~~ — V11 重构为极简干净 HUD：删除固定左上角新手卡与顶部计数框，修复血条/怒气/必杀/Boss 名称居中对齐与边框留白，并按解锁进度渐显图标/怒气条/必杀条（已目检 [v11_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV11/v11_01_clean_start_minimal_ui.png)、[v11_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV11/v11_04_zone3_boss_clean_presentation.png)）。
- [x] ~~**3. 无意义的东西太多（右上角评分字母、地上电箱、消防栓、电瓶车）**~~ — V11 彻底移除 `StyleRank` 评分字母、`PatrolCounterPill` 巡逻数盒子、10 个 `StreetHazard2D` 街边机关及 10 个浮空雨棚（`haz=True awn=True noRank=True noPatrol=True`）。
- [x] ~~**4. 场景切换突兀不能往回走、地图太短、一条线走到底（改为 2.5D XY 轴可上下走位）**~~ — V11 扩展为 `220` 单位无缝长街（三段街区自然过渡无瞬切），波次清完后左侧边界立即释放回 `x = 0` 支持自由回头探索；实装经典 2.5D XY 街机纵深移动（`W/S` 上下走位、`Space` 跳跃高度与阴影分离、动态 Y 排序，`8 PASS, 0 FAIL`）。
- [x] ~~**5. 敌人没有差异（除了盾都差不多）**~~ — V11 重构 4 种差异化战术：广场舞阿姨（紫色加速光环舞 + 扇风突进）、持盾保安（正面格挡 + 直线红闪冲锋需 Y 轴绕后）、狂飙外卖员（拉距风筝 + 抛掷辣油减速区 `StreetGroundHazard2D`）、吴书睿（P1 三路火球+闪现 / P2 召唤保安+地面延迟业火法阵）。
- [x] ~~**6. 怒气条 / 另一角色能量值和大招涨太快**~~ — V11 攒能速度下调约 3.5 倍（普攻怒气 `+2.5`、必杀 `+1.8`，已验证 `trait=2.5 ult=1.8`），移除进关白送能量与空枪白嫖能量。
- [x] ~~**7. 特效还是垃圾（贴纸黄星、过于糊的发光叠加）**~~ — V11 重绘 7 张粗黑描边赛璐璐漫画风刀光与 6 角锋利撞击星爆（改用 `Sprites/Default` 保证黑边锐利清晰），仅保留柔和光晕/余烬/电弧/枪口焰/法阵使用 Additive 发光；新增辣油滩、Boss 法阵与阿姨舞步光环（已目检 [v11_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV11/v11_02_xy_depth_and_comic_vfx.png)、[v11_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV11/v11_04_zone3_boss_clean_presentation.png)）。
- [x] ~~**8. 机制一开始给太多（学育碧式渐进解锁）**~~ — V11 实现分阶段解锁：1-1 开局仅开放移动+普攻+拾取，遇盾解锁蓄力破盾；1-2 解锁夏威松换人+弹反；1-3 解锁专属怒气/锻炉条，Boss 战解锁必杀技；顶部 HUD 与手机触屏按钮同步渐显。
- [x] ~~**9. 其他遗留与自查缺陷**~~ — 已完成 #11、#12，#10 因生图额度受限继续保留待办（见下方）。

---

## 二、制作人自查补录的 3 项硬伤

- [ ] **10. 武器与手部握持依旧像皮影戏**
  - 待生图额度恢复（预计 `04:05` 后）：彻底下线抠图直臂拼接系统，重绘 **罗想/夏威松 × 管钳/八角锤/射钉枪** 6 套一体化动作表（含双手扛锤、曲肘垂持、侧身架枪 + 3 帧发力/残影攻击帧），并补齐其余 5 角色自然交替跑步帧。
- [x] ~~**11. 演出弹窗叠罗汉挡住角色**~~ — V11 上线演出互斥调度：Boss 登场横幅期间自动隐藏对话框、金闪教学框与顶部播报（`card=True noDlg=True noParry=True noCallout=True`），黑边特写结束后再接 Boss 台词。
- [x] ~~**12. 武器打击音效干瘪无差异**~~ — V11 接入项目内置真实武器 `.wav` 音效：管钳铁击 `sfx_pipe_hit_01~03`、重锤重砸 `sfx_roadsign_slam_01~03`、射钉枪实音 `sfx_pistol_fire_01~02`。

---

## 三、V12 开场剧情与何岗村大门新手引导（2026-12-21）

- [x] ~~**开场漫画分镜播放器 (`OpeningCutsceneView`) 与剧情串接**~~ — 12 拍双语 EN/ZH 演出：前情提要（公交被何霸凌→异界三年后→无限轮回与恶作剧之神→放归现实）→ 居家打《原神》→ 弹窗故障虚影恶作剧之神突袭与兽人/矮人再变身 → 何岗村铁门紧闭。支持镜头推拉、故障闪烁、震屏、逐字打字机、`[空格/点击]` 推进与右上角 `[跳过剧情 >>]`（`12 PASS, 0 FAIL`，已目检 [v12_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_01_cutscene_recap.png)、[v12_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_03_cutscene_glitch_trickster.png)、[v12_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_04_cutscene_hegang_gate.png)）。
- [x] ~~**实装何岗村紧闭大门与失控保安大爷新手教学**~~ — 进关默认大门上锁（边界锁在 `x = 12.6`），走近 `x >= 6.8` 触发保安大爷金光失控暴起并解锁蓄力破盾；击败保安大爷后恢复神智、大门升起半透开启并放通全长 `220` 街区，紧接拾取门内【重型管钳】（已目检 [v12_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_05_hegang_gate_locked.png)、[v12_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_06_guard_tutorial_fight.png)、[v12_07](file:///D:/luoxiang2-remake/Logs/VerifyShotsV12/v12_07_gate_unlocked_go.png)）。
- [x] ~~**已通过 AI 精绘与目检的 V12 美术资产**~~ — `cg_01_bus_isekai.png`、`cg_02_loop_deaths.png`、`portrait_trickster.png`（恶作剧之神圆形故障鬼火头像）、`portrait_guard.png`（保安大爷圆形头像，由 `guard_idle.png` 精准裁切对齐）。
- [x] ~~**V12–V14 开场剧情 CG（全部 6 张均已替换为怒之铁拳 4 级手绘精绘）**~~ — `cg_01_bus_isekai.png`、`cg_02_loop_deaths.png`、`cg_03_return_home.png`、`cg_04_genshin_home.png`、`cg_05_transform_glitch.png`、`cg_06_hegang_gate.png` + `portrait_trickster.png` + `portrait_guard.png` 全部就位并目检通过。

---

## 四、V13 文案去梗化、新做小区大门外地图与 60 岁保安大爷（2026-12-21）

- [x] ~~**1. 称呼统一为全名「何尚聖」**~~ — `Loc.cs` 全部剧情、吴书睿简介与挑衅台词统一改为「何尚聖」。
- [x] ~~**2–6. 全面重写开场与门卫文案（去游戏术语、去比喻尬词、去多余描写、去谜语人）**~~ — 精简为 10 拍自然直白的口语与叙述（移除「第一部 / 第二季 / 第N次 / 重开 / 保底 / 电子斗蛐蛐 / 撕碎的卡牌 / 打手柄的手 / 括号动作提示」），并隐藏左上角 `11 / 12` 计数文字（`noCounter=True beats=10`，目检 [v13_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_01_cutscene_recap.png)、[v13_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_02_cutscene_trickster.png)、[v13_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_03_cutscene_hegang_gate.png)）。
- [x] ~~**7. 新建独立「何岗村小区大门外」外景地图（`x = -28..0`）**~~ — 彻底脱离村内老街，新建 `bg_hegang_gate_outside.png`（小区铁艺围墙、行道树、减速带、蓝玻璃「保安室」、石柱门楼「何岗村」招牌）与可动道具（不锈钢电动伸缩门 `prop_retractable_gate.png` + 黄黑道闸起落杆 `prop_barrier_arm.png`）；制服保安后电动门缩回（`gateSx=0.14`）、道闸杆抬起（`-82°`），放通走进何岗村内街（`13 PASS, 0 FAIL`，目检 [v13_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_04_outside_gate_map.png)、[v13_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_06_gate_retracted_open.png)）。
- [x] ~~**8. 新建 60 岁社区「保安大爷」独立角色（`EnemyId.GuardGrandpa`）**~~ — 移除年轻防暴盾警设定，重绘 8 帧白发花白胡子、微驼腰腹、淡蓝短袖制服、黑布鞋、橡胶棍保安大爷及圆形头像 `portrait_guard.png`（无防暴盾 `shield=False`，仅教学走位/基础拳脚/闪避，目检 [v13_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV13/v13_05_grandpa_tutorial_fight.png)）。
- [ ] **后续待精绘清单（仅剩 2 项）** — `#1` 村内三段长街差异化全景背景（`1-1` / `1-2` / `1-3`）与 `#10` 主角 6 套武器一体化动作表。

---

## 五、V14 标题/姓名极净化、黑屏切图与 AI Studio 全手绘升级（2026-12-21）

- [x] ~~**1. 删除标题副标题与多余括号后缀**~~ — 标题页仅保留主标题与 `开始新游戏`（目检 [v14_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_01_title_clean.png)），并固定标题镜头在村内老街消除拼缝。
- [x] ~~**2. 修正开场第一句穿越时间差表述**~~ — 按原意明确“三人都穿越了，但罗想与夏威松落地时已是何尚聖穿越后的三年后”。
- [x] ~~**3. 全员去掉名字后缀，只留原名**~~ — `罗想`、`夏威松`、`吴书睿`、`保安大爷`、`恶作剧之神`（`names=罗想/夏威松/吴书睿`）。
- [x] ~~**4. 门外 ↔ 村内改为黑屏淡入淡出过场**~~ — 彻底消除外景与内街同屏竖缝；击败大爷后电动伸缩门缩回（`gateSx=0.10`）、道闸杆抬起，走入门洞黑屏淡入至 `1-1` 暮色街口（`15 PASS, 0 FAIL`，目检 [v14_07](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_07_gate_open_outside.png)、[v14_08](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_08_inside_village_after_fade.png)）。
- [x] ~~**5. 实装用户 AI Studio 精绘的 6 张核心美术**~~ — `bg_hegang_gate_outside.png`（套印清晰「何岗村 / 保安室」牌匾）、`GuardGrandpa` 8 帧精切统一比例 + 配套 `portrait_guard.png`、`cg_03..06`（目检 [v14_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_02_cutscene_genshin.png)、[v14_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_03_cutscene_glitch.png)、[v14_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_05_outside_gate_ai.png)、[v14_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV14/v14_06_grandpa_fight_ai.png)）。

---

## 六、V15 极简重构：清零附加机制/武器拾取、删除顶部关卡名、重做何岗村大门四步教学（2026-12-21）

- [x] ~~**1. 删除顶部关卡文字 `第 1-1 关 · 暮色街口`**~~ — 永久隐藏 `subStageText` 并移除进门/切区时的 `stage_1_1/1_2/1_3` 横幅提示（`noStage=True stageHidden=True`，目检 [v15_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_01_xia_vs_grandpa.png)、[v15_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_06_inside_clean_no_stage_banner.png)）。
- [x] ~~**2. 取消全部旧战斗附加机制（后续逐个安排）**~~ — 停用金闪弹反、弹反慢动作、合击/连携/支援格、长按蓄力、红温/锻炉条、大招、极限闪避子弹时间、空中下砸、保龄撞飞/撞墙反弹与钉子引爆；仅保留基础 XY 走位、跳跃、普攻 `[J]`、削弱短闪 `[K]`、喝药 `[Q]` 与纯换人 `[Tab]`（`noExtra=True`）。
- [x] ~~**3. 取消武器拾取与切换系统，固定双人初始定位**~~ — 移除场景内全部 `WeaponPickup2D` 地面武器，隐藏右上角 `SingleWeaponSlot`、`[R]` 角标、弹药栏与触屏 `WPN` 按键；固定为 **夏威松＝赤手空拳**、**罗想＝八角重锤**（`noWpn=True noPick=True`）。
- [x] ~~**4. 重做何岗村大门四步教学 + 盾条血量 + 40% 回血药 + 短闪削弱**~~：
  - **开局只操控夏威松（赤手空拳）**；短闪改为单格、持续 `0.13s`、速度 `9.2`、无惯性滑行（实测位移 `dist=1.29`）。
  - 接近保安大爷后，**罗想**台词引导：“你忘了怎么战斗了吗？按 `[J]` 出拳，看他抬手就按 `[K]` 短闪躲开！”（目检 [v15_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_01_xia_vs_grandpa.png)）。
  - 击败大爷后门内冲出 **持盾保安（独立 100 点青色盾条）**，大门保持上锁；夏威松赤手空拳打出 `格挡!` 且盾条保持 `100/100`（目检 [v15_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_02_xia_vs_shield_guard.png)）。
  - 夏威松血量降至 `<= 60%`（实测 `96/180`，教学期锁底 `>= 30%` 防暴毙）→ 解锁右上角与触屏 **`喝药 [Q]`（绿瓶图标 `icon_potion.png`）**，罗想提醒喝药（目检 [v15_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_03_teach_potion.png)）。
  - 喝药回复 `+40%` 最大生命（实测 `96 -> 168/180`，`+72`）→ 解锁 **纯换人 `[Tab]`（无合击技）**；罗想持锤上阵，普攻三锤击碎 100 盾条（实测 `100 -> 65 -> 0`，`-35 盾`，目检 [v15_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_04_teach_swap.png)、[v15_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV15/v15_05_luo_hammer_break_shield.png)）。
  - 击败持盾保安后大门开启并黑屏淡入村内（`11 PASS, 0 FAIL`，`BuildWindowsRelease` `errors=0`）。

---

## 七、V16 消除街区色差拼缝、收紧可行走 Y 轴、闪避重调/取消眩晕、强制暂停教学（2026-12-21）

- [x] ~~**1. 消除街区中间硬切色差竖缝**~~ — 关闭 `SkyFar_Layer` / `StreetMain_Layer` 的分段 `zoneTint`（`allWhite=True`，目检 [v16_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV16/v16_05_tile_boundary_no_seam.png)）；保留全景无镜像替换图待甲方 AI Studio 生成。
- [x] ~~**2. 收紧可行走街面 Y 轴范围（禁止踩上店铺墙面/窗台）**~~ — 按实测人行道与马路像素边界将 `StreetBounds` 从 `[-4.25, -2.25]` 改为 **`[-4.75, -2.92]`**（`DefaultLaneY = -3.75`），同步更新 `CharacterAnimator2D` 深度排序与关卡 props/波次刷新 Y（`yMax=-2.91 yMin=-4.76`，目检 [v16_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV16/v16_06_walkable_bounds_clamped.png)）。
- [x] ~~**3. 形态立绘管线就绪（`LuoHammer` 一体化动作表自动切换）**~~ — `Chapter1ProjectBuilder.cs` 与 `HeroPartyDirector.cs` 已支持检测并直接加载 `Assets/_Game/Art/Characters/LuoHammer/luohammer_{idle,run0..3,attack,attack2,hurt}.png`（自动停用拼接手臂）；待甲方用 AI Studio 提示词生成回传。
- [x] ~~**4. 闪避重调为实用手感 + 取消敌人眩晕与黄圈**~~ — 短闪调至 `dashSpeed=13.8`、`dashDuration=0.21s`（实测 `dist=3.31`）、`0.36s` 无敌帧、`0.70s` 冷却并加蓝白闪光/气浪环/平滑充能条（目检 [v16_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV16/v16_02_dodge_flash_and_bar.png)）；彻底移除敌人 `DazeHalo`、眩晕逻辑与 Boss 韧性条（`isDazed=False noHalo=True`）。
- [x] ~~**5. 教程改为强制暂停观看（锁死移动和攻击）**~~ — 新增 `DialogueBannerView.IsMandatoryDialogueActive` + `GameFeelDirector.SetTutorialPause(true)`（`Time.timeScale = 0`）+ `ControlsEnabled = false`，取消自动消失，必须按 `[空格 / 回车 / J]` 或点击屏幕确认后才能恢复（`frozen=True locked=True resumed=True`，目检 [v16_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV16/v16_01_mandatory_tutorial_frozen.png)、[v16_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV16/v16_03_potion_tutorial_frozen.png)）。

---

## 八、V17 实装罗想·八角锤 8 帧一体立绘、新无镜像村内街景、删除 `HITS` 连击、预接保安破盾形态（2026-12-21）

- [x] ~~**1. 实装「罗想·八角锤形态」8 帧一体化手绘动作表**~~ — 使用 2D 连通域提取全部 8 帧（无白边、无裁切、统一缩放、脚底对齐 `y=496`），自动停用拼接手臂（`luoInt=True`，目检 [v17_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_01_luo_hammer_integrated_swing.png)、[v17_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_02_shield_broken_no_hits.png)、[v17_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_03_new_street_no_mirror_junction.png)）。
- [x] ~~**2. 更换为无镜像村内长街背景（12 × 19.2u）**~~ — 替换 `bg_street_main.png` 并对齐可行走上限 `StreetBounds.LaneMaxY = -3.12f`（`DefaultLaneY = -3.85f`），无左右对称镜像与色差滤镜（目检 [v17_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_03_new_street_no_mirror_junction.png)、[v17_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_04_new_street_bounds_clamped.png)）。注：单张街景首尾建筑高度略有差异，后续如需彻底消除拼接缝可再生成宽幅首尾衔接图。
- [x] ~~**3. 删除右上角 `5 HITS` 连击计数**~~ — 永久隐藏 `HudView.comboText`（`noHits=True`，目检 [v17_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV17/v17_02_shield_broken_no_hits.png)）。
- [x] ~~**4. 预接「持盾保安·破盾后（无盾）」切换管线**~~ — 破盾瞬间调用 `anim.SetAlternateForm(true)`（`altForm=True`），`Chapter1ProjectBuilder.cs` 已支持自动加载 `Assets/_Game/Art/Characters/GuardBroken/guardbroken_{idle,run0..3,attack,attack2,hurt}.png`（保持 1.0× 体型不放大）；已于 V18 实装。

---

## 九、V18 实装持盾保安·破盾后（无盾）8 帧一体立绘（2026-12-21）

- [x] ~~**1. 实装 `GuardBroken` 8 帧无盾动作表**~~ — 通过 2D 连通域提取全部 8 帧（无白边、无裁切、统一缩放对齐原 `guard_idle.png` `412px` 身高、脚底 `y=496`）；破盾瞬间真实切换为无盾形态 `guardbroken_idle`（`8 PASS, 0 FAIL`，目检 [v18_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV18/v18_01_guard_shield_broken_form.png)）。

---

## 十、V19 攻击预警重构：移除旋转星芒与红脸染光，改为头顶漫画 `!` + 蓄力后撤 + 盾冲地面导引（2026-12-21）

- [x] ~~**1. 删除碍眼旋转星芒 `TelegraphFlash` 与持续红脸染光**~~ — 完全移除身体正中的巨大旋转红/金四角星与连续红脸闪烁（`noStar=True noRed=True col=RGBA(1,1,1,1)`）。
- [x] ~~**2. 重做更自然易读的攻击前摇表现**~~ — 新增头顶粗黑描边漫画 `!` 弹跳图标（`vfx_attack_alert.png`，普攻琥珀金 / 重击或盾冲猩红橙，不遮挡人物）、物理后撤弯腰蓄力及尾段轻颤（`CharacterAnimator2D.PlayAnticipationPose`），以及仅在持盾保安发起直线盾冲时贴地显示的淡红方向带（`9 PASS, 0 FAIL`，目检 [v19_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV19/v19_01_clean_enemy_windup_telegraph.png)）。

---

## 十一、V20 教学前锁定攻击/闪避 + 启用左上角动态教程任务栏（2026-12-21）

- [x] ~~**1. 罗想战斗教学出现前禁止攻击与闪避**~~ — 新增 `HeroPartyDirector.AttackAndDodgeUnlocked`；开局仅开放移动与跳跃，左上角闪避条及触屏 `ATK/DASH` 同步隐藏，直到保安大爷惊醒并弹出罗想强制教学对话时才正式解锁（`locked=True noAtkDash=True unlocked=True`）；同时将大爷惊醒首击冷却延至 `1.25s` 防止教学前偷袭。
- [x] ~~**2. 新增左上角动态教程任务栏 (`TutorialObjectiveCard`)**~~ — 实时显示门口教学各阶段目标（询问门卫 → 制服保安大爷 → 应对持盾保安 → 喝药回血 → 切换罗想 → 击碎防暴盾 → 击败保安 → 进入何岗村），进村后自动隐藏（`10 PASS, 0 FAIL`，目检 [v20_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV20/v20_01_before_combat_locked_and_quest_card.png)、[v20_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV20/v20_02_grandpa_quest_card_and_unlocked.png)、[v20_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV20/v20_03_potion_quest_card.png)）。

---

## 十二、V21 修复最大化窗口左侧露底、默认中文、主界面/暂停页替换为「设置」与「3 槽存档」（2026-12-21）

- [x] ~~**1. 修复窗口最大化并在冻结教学对话时左侧露出天空边**~~ — `ParallaxCameraRig2D` 在 `LateUpdate` 每帧强制执行 `ClampCameraX`（即使 `Time.timeScale == 0`），并在 `UpdateAspectOrthoSize` 按当前窗口宽高比自动限制视野不越界（`1920x980` 实测 `leftEdge=-23.00`，目检 [v21_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV21/v21_03_maximized_no_left_gap.png)）。
- [x] ~~**2. 默认简体中文并移除标题/暂停页的 `EN / 中文` 与 `触屏按键` 按钮**~~ — `SaveData` 升级至 v2 默认 `"zh"`，删除首页与暂停页旧按钮（`defaultZh=True buttons=True`，目检 [v21_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV21/v21_01_title_settings_and_save.png)）。
- [x] ~~**3. 新增「游戏设置」与「3 槽存档管理」面板**~~ — `SettingsOverlay` 支持调节背景音乐/游戏音效音量、窗口/全屏切换及触屏开关（目检 [v21_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV21/v21_02_settings_panel.png)）；`SaveSlotsOverlay` 支持 3 槽持久化保存/读取/删除并完整恢复位置/角色/血量/药水/解锁进度（`restoredX=19.20`，`13 PASS, 0 FAIL`，目检 [v21_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV21/v21_04_save_slots_panel.png)）。

---

## 十三、V22 全面推翻重做 UI 与布局：仿《原神》×《崩坏：星穹铁道》星穹玻璃体系（2026-12-21）

- [x] ~~**1. 彻底废弃旧版深紫铜铆钉漫画 UI 与斜体 `SmileySans`**~~ — 切换端正现代无衬线中文 **`Dengb.ttf`**，移除粗黑 `Outline` 改用柔和投影，并全新生成 18 张 4× 超采样抗锯齿 UI 套件（`Assets/_Game/Art/UI/Hoyo/`：星穹磨砂玻璃面板、暖象牙白胶囊按钮、星穹深板岩描边按钮、圆形头像遮罩与金环、极细香槟金分割线与锐利四角星钻、无边框三向渐变遮罩与极简按键图标），新增独立 `HoyoUiBuilder.cs` 彻底清除 `Chapter1ProjectBuilder.cs` 中的旧版 UI 构建代码。
- [x] ~~**2. 重构全部界面空间布局与视觉层次**~~：
  - **主标题页**：暮色街景全景通透展示，顶部星钻分割线白金主标题，下方象牙白「开始新游戏」主胶囊，右下角竖排「设置 / 存档 / 退出游戏」磨砂胶囊（目检 [v22_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_01_title_hoyo.png)）。
  - **游戏设置 & 3 槽存档弹窗**：星穹磨砂玻璃窗、右上圆形 `×`、左侧四角星标题、香槟金音量进度条与象牙白数值胶囊；存档卡带 `01/02/03` 金环徽章，空存档禁用按钮文字自动置灰（目检 [v22_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_02_settings_hoyo.png)、[v22_07](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_07_save_slots_hoyo.png)）。
  - **开场剧情 & 门前对话**：全宽底部渐隐无边框字幕幕布、圆形金环说话人头像、香槟金细分割线、呼吸闪烁四角星继续提示；对话期间自动隐藏底部血条避免视觉遮挡（目检 [v22_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_03_cutscene_hoyo.png)、[v22_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_04_dialogue_and_quest_hoyo.png)）。
  - **战斗主 HUD**：左上圆形菜单按钮 + `[ESC]` + 渐隐区域条 + 金线无边框任务追踪栏；底部居中当前角色翠绿血条与星穹青闪避条；右侧原神式竖排双人队伍栏（圆形头像遮罩、当前星钻高亮、`[Tab]` 角标、独立血条）；右下桌面圆形技能徽章坞 `[Q][K][J]`（目检 [v22_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_05_hud_combat_full_hoyo.png)）。
  - **暂停抽屉**：原神/星铁标志性左侧停靠磨砂玻璃抽屉，带金色右边框、当前角色圆形头像与地点副标，打开时隐藏战斗 HUD 零文字透底（目检 [v22_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_06_pause_drawer_hoyo.png)）。
  - **触屏按键**：极简星穹半透明玻璃圆环与左侧同心浮摇杆，启用时自动隐藏桌面端 `[Q][K][J]` 徽章坞且全部通过 `EventSystem` 射线检测（`15 PASS, 0 FAIL`，目检 [v22_08](file:///D:/luoxiang2-remake/Logs/VerifyShotsV22/v22_08_touch_hoyo.png)）。

---

## 十四、V23 全界面游戏化字体设计、定制书法标题 Logo 与默认无边框全屏（2026-12-21）

- [x] ~~**1. 替换板正 `Dengb.ttf` 为零缺字游戏字体组合 + 三套材质渐变预设**~~ — 拉取并全量校验 `Loc.cs` 518 个非 ASCII 字符（含 `·` 与 `聖`），确认 **`LXGWWenKai-Medium.ttf`**（`HoyoDisplayFont.ttf`）与 **`LXGWWenKai-Regular.ttf`**（`HoyoUiFont.ttf`）均为 **46,926 字形、0 缺字**；新增零 GC 顶点渐变组件 `HoyoTextStyle.cs`，全界面统一应用三套设计预设（标题/角色名/弹窗名：白金金属渐变 + 细描边微阴影；正文/对话/列表：象牙珠光渐变 + 柔影；暖象牙胶囊按钮：深古铜炭黑压凹高光；浮动伤害字同样接入渐变）（`logo=True font=HoyoDisplayFont grad=True`）。
- [x] ~~**2. 设计主标题定制艺术 Logo (`hoyo_title_logo.png`)**~~ — 融合 `MaShanZheng` 毛笔书法「罗想与夏威松」、微倾熔金「2」与星钻高光、香槟金锥形羽翼分割线及 `ZCOOLXiaoWei` 幻想衬线宽字距「勇闯何岗村」，背景仅保留淡星盘光环且零方框遮挡（目检 [v23_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV23/v23_01_title_hoyo.png)）。
- [x] ~~**3. 游戏默认无边框全屏启动并持久化**~~ — `PlayerSettings` 设为 `FullScreenWindow` + `defaultIsNativeResolution = true`；`SaveData` 升级至 v3 默认 `fullscreen = true`（自动迁移旧存档），`GameFlowUiController` 启动即应用并在设置页提供实时窗口/全屏切换与持久化（`saveFull=True mode=FullScreenWindow res=1920x1080`，`16 PASS, 0 FAIL`，全套目检 [v23_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV23/v23_01_title_hoyo.png)～[v23_08](file:///D:/luoxiang2-remake/Logs/VerifyShotsV23/v23_08_touch_hoyo.png)）。
- [x] ~~**4. 移除左上角区域条 (`ZoneRibbon` / `✦ 何岗村大门外` / `✦ 何岗村内街`)**~~ — 已从 `HoyoUiBuilder.cs`、`HudView.cs` 与场景中彻底移除，左上角仅保留极简圆形菜单按钮与 `[ESC]` 角标（`noRibbon=True`，目检 [v23_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV23/v23_04_dialogue_and_quest_hoyo.png)、[v23_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV23/v23_05_hud_combat_full_hoyo.png)）。

---

## 十五、V24 进村后提夫林（吴书睿）对峙剧情与「追上吴书睿」任务追踪（2026-12-21）

- [x] ~~**1. 首次跨过何岗村大门后自动触发双人同框对峙演出**~~ — 淡入村内后，夏威松与罗想双人同时现身左侧面朝右侧，提夫林（`EnemyActor2D.SetCutscenePuppet(true)`，无 AI/无血条/无碰撞）从右侧步行入场拦路对峙（目检 [v24_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV24/v24_01_wu_confrontation_line1.png)）。
- [x] ~~**2. 5 句强制推进剧情对话（提夫林 → 认出吴书睿 → 逼问何尚聖 → 约战跑路）**~~ — 新增 `GameplayUiEvents.OnDialogueDismissed` 与 `IsStorySequenceActive` 剧情锁，逐句等待玩家确认，并在第 1 句匹配 `提夫林` 头像、第 2 句揭露其为昔日在学校跟着何尚聖霸凌二人的小弟吴书睿、末句放话“打败我就告诉你们”后转身向右疾跑离场（目检 [v24_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV24/v24_02_wu_reveal_dialogue.png)）。
- [x] ~~**3. 村内常驻任务提示与存档防重播**~~ — 剧情结束解锁操作后，左上角任务追踪栏显示 **`当前目标 · 追上吴书睿`**（Boss 战切换为 **`当前目标 · 击败吴书睿`**，通关后隐藏），`SaveSlotEntry` 新增 `postGateWuIntroPlayed` 防止读档重复触发（`17 PASS, 0 FAIL`，目检 [v24_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV24/v24_03_chase_wu_objective.png)）。

---

## 十六、V25 进村剧情全面升级为开场同款全屏动漫分镜 CG（2026-12-21）

- [x] ~~**1. 新绘 3 张 16:9 怒之铁拳 4 手绘厚涂动漫分镜 CG**~~ — `cg_07_wu_taunt.png`（提夫林拦路挑衅）、`cg_08_wu_confront.png`（认出吴书睿、罗想怒指对峙、推眼镜红杖发光）、`cg_09_wu_flee_taunt.png`（转身回头约战挑衅），统一导入为 `1920×1080` PNG 且零文字/零水印。
- [x] ~~**2. 复用并泛化 `OpeningCutsceneView` 动漫剧场播放器**~~ — 新增 `GameplayUiEvents.OnPlayStoryCutscene` 事件桥、扩展 `CutsceneSpeaker`（`Tiefling` / `WuShurui` 配吴书睿头像）与 `PostGateWuBeats`（5 拍镜头推拉、震屏、打字机、`[跳过剧情 >>]`），进场自动清空门前残留旧台词与横幅，播完无缝恢复操作与 HUD 并弹出 **`当前目标 · 追上吴书睿`**（`17 PASS, 0 FAIL`，目检 [v25_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV25/v25_01_anime_cg_wu_taunt.png)～[v25_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV25/v25_04_after_cg_chase_objective.png)）。


### V26（2026-12-21）：空村街地图、CG前吴书睿入场演出、10敌围攻技能教程、罗想[E]裂地重锤群伤与3击眩晕
- [x] ~~**1. 清空何岗村内部所有预置敌人与波次**~~ — `Chapter1ProjectBuilder.cs` 设为 `stage.waveZones = new WaveZoneSpec[0]`、`stage.allowAutoBossSpawn = false`，进门后街道保持完全干净空旷（`waveZones=0 autoBoss=False`）。
- [x] ~~**2. CG 剧场前加入吴书睿实机走入演出并清空门前旧对白**~~ — `RunPreCgWuWalkInRoutine()` 先用 `GameplayUiEvents.EmitClearDialogue()` 清除门前残留对白，展示夏威松与罗想双人站位，再驱动吴书睿木偶从右侧（`x=15.8 -> 10.6`）步入对峙，随后无缝切入全屏动漫 CG 剧场 `cg_07..09`（目检 [v26_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV26/v26_01_pre_cg_wu_walkin.png)、[v26_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV26/v26_02_wu_cg_cutscene.png)）。
- [x] ~~**3. CG 结束后生成 6 个保安大爷 + 4 个持盾保安并触发强制技能教程**~~ — `StartPostGateAmbushRoutine()` 自动切换罗想为当前角色，同屏生成 6 名 `GuardGrandpa`（围攻版 `MaxHp=135`，大门教学大爷仍维持 `70`）与 4 名 `Guard`，播放 2 句强制对白（罗想困惑 → 解锁技能 → 夏威松引导按 `[E]` 群伤与 3 击眩晕），击退后解锁街道并恢复 **`当前目标 · 追上吴书睿`**（目检 [v26_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV26/v26_03_ambush_10_enemies_skill_tut.png)）。
- [x] ~~**4. 定制绘制罗想 `[E]` 群伤技能【裂地重锤】与米哈游风 HUD/触屏按钮**~~ — 生成并精修透明通道去白洞动作帧 `luohammer_skill.png`、地裂冲击波 `vfx_luo_skill_quake.png`、技能图标 `hoyo_icon_skill_luo.png`；接入 5.5s CD、`4.9u` 半径 `68` 伤害 + `60` 破盾伤害、桌面端右下角 `[E]` 徽章（Dock 扩宽至 `404×114`）及触屏 `Pad_Skill`（目检 [v26_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV26/v26_04_luo_skill_quake_aoe.png)）。
- [x] ~~**5. 锤击 3 下眩晕机制（不可叠加刷新 + 精英/Boss 免疫）**~~ — 罗想重锤普攻与 `[E]` 技能均累计眩晕层数，满 3 下触发 `2.6s` 眩晕与头顶星星 `vfx_stun_stars.png`；眩晕期间不叠加不刷新，`EnemyActor2D.Awake()` 预加载 `_spec` 确保精英/Boss/免疫怪（如吴书睿）同帧亦 100% 免疫，并顺带修复 `HeroController2D.ClampBounds()` 贴边清零速度消除 0.08u 插值越界（实测 `22 PASS, 0 FAIL`，目检 [v26_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV26/v26_05_3hit_stun_stars.png)）。


### V27（2026-12-21）：战后武器/魔晶对白、10魔晶+5%药水掉落、`[F]`拾取、`[Alt]`鼠标、左上角商城与【夏威松 · 风】
- [x] ~~**1. 围攻结束 4 句强制对白（锤子来历 + 魔晶与魔法引导）**~~ — `StartPostAmbushLootTutorialRoutine()` 改用 `0.95s` 正常时间等待 10 名敌人彻底退场消散与魔晶落地，随后播放 4 句强制对白（夏威松问锤子来历 → 罗想说路上捡的 → 夏威松问自己用什么 → 罗想指向地面魔晶引导魔法），并同步修复 `CombatCallout` 在 CG 剧场后文本节点保持隐藏导致横幅变空框的缺陷及加宽顶部横幅（目检 [v27_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV27/v27_01_post_ambush_dialogue_and_drops.png)）。
- [x] ~~**2. 第一章敌人稳定掉落 10 魔晶 + 5% 概率掉落药水与 `[F]` 拾取**~~ — 新增 `LootDrop2D.cs` 弹跳发光掉落物与定制水晶精灵 [prop_magic_crystal.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Props/prop_magic_crystal.png)，按 `[F]` 或触屏 `Pad_Pickup` 范围拾取并弹出原神风 **`[F] 拾取 魔晶 / 拾取 药水`** 提示牌与汇总飘字，药水上限升至 `9`（开局仍为 `3`）（目检 [v27_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV27/v27_02_f_pickup_prompt_and_crystals.png)）。
- [x] ~~**3. `[Alt]` 切换显示鼠标与左上角米哈游风商城按钮 + 魔晶计数**~~ — `InputIntentSource.cs` 与 `GameFlowUiController.LateUpdate()` 统一管理鼠标显隐（战斗默认隐藏，按 `[Alt]` 或弹窗/CG/强引导/触屏时显示）；集满 100 魔晶后自动解锁左上角 `BtnShop`（配呼吸金环与 [hoyo_icon_shop.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/UI/Hoyo/hoyo_icon_shop.png)）及 `CrystalCounterPill` 并弹出 **`魔晶已满 100 · 按 [Alt] 露出鼠标点击左上角商城`**（目检 [v27_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV27/v27_03_alt_cursor_and_shop_btn.png)）。
- [x] ~~**4. 磨砂玻璃商城弹窗与 100 魔晶购买【夏威松 · 风】**~~ — `HoyoUiBuilder.cs` 构建与设置/存档同风格的 `ShopOverlay`，支持花费 `100` 魔晶购买【夏威松 · 风】并自动存档字段（`magicCrystals`、`shopUnlocked`、`xiaWindUnlocked`、`postAmbushTutorialDone`），购买后恢复 **`当前目标 · 追上吴书睿`**（目检 [v27_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV27/v27_04_shop_modal_xia_wind.png)）。
- [x] ~~**5. 解锁夏威松风元素魔法 `[E]`【疾风旋涡】与风压普攻**~~ — 生成 [hoyo_icon_skill_xia_wind.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/UI/Hoyo/hoyo_icon_skill_xia_wind.png) 与 [vfx_xia_wind_vortex.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/VFX/vfx_xia_wind_vortex.png)，实现 `4.5s` 冷却、`4.2u` 聚怪牵引 `48` 伤害 + `18` 破盾伤害、青翠风压普攻（`+0.35u` 攻击距离）及双角色共用 `[E]` / `Pad_Skill` 动态图标；同时在 `Chapter1StageDirector.HandleEnemyDefeated()` 清理失效敌人引用防止波次卡死（实测 **`25 PASS, 0 FAIL`**，目检 [v27_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV27/v27_05_xia_wind_skill_cast.png)）。


### V28（2026-12-21）：独立测试版（作弊与跳关）、卓佳滨入队剧情、3槽配队与同名唯一限制、全4形态新立绘与风/忍实机技能
- [x] ~~**1. 独立测试版与干净正式版分离打包**~~ — 新增受 `#if LUO2_TEST_BUILD || UNITY_EDITOR` 控制的 `TestCheatPanelView.cs`（`[F1]` 开关右上角抽屉：`跳至进入大门后`、`跳至商城魔晶`、`跳至卓佳滨配队`、`+500 魔晶`、`一键清场`、`满血/无敌`、`刷新冷却`）；`BuildWindowsTest()` 输出 [LuoXiang2Test.exe](file:///D:/luoxiang2-remake/Build/WindowsTest/LuoXiang2Test.exe)（`Luo2.UI.dll` `66,048B`），正式版 [LuoXiang2.exe](file:///D:/luoxiang2-remake/Build/Windows/LuoXiang2.exe) 保持干净（`Luo2.UI.dll` `64,000B`）。
- [x] ~~**2. 购买【夏威松 · 风】后触发卓佳滨入队剧情**~~ — 关闭商城后，卓佳滨（男黄发肌肉精灵忍者）步入街道并提出协助对抗何尚聖，4 句强制对白结束后解锁左上角 **`配队`** 按钮（[hoyo_icon_team.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/UI/Hoyo/hoyo_icon_team.png)）与角色卓佳滨（目检 [v28_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV28/v28_01_zhuo_join_story.png)）。
- [x] ~~**3. 3 槽配队界面（严格同名唯一）与全部 4 形态重绘立绘**~~ — 接入用户新生成的 4 张全身立绘（`罗想 · 经典`、`夏威松 · 经典`、`夏威松 · 风`、`卓佳滨 · 忍者`），并同时应用到商城与 `TeamOverlay` 3 槽配队界面；修复底部角色卡 3 行描述与状态文字重叠问题（加高 `TeamBox` 与角色卡、拉开间距），实测拦截同名角色重复上阵并支持 `[1]/[2]/[3]` 与 `[Tab]` 切换，完成后恢复 **`当前目标 · 追上吴书睿`**（目检 [v28_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV28/v28_02_team_modal_same_name_err.png)、[v28_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV28/v28_03_team_modal_3slots_configured.png)）。
- [x] ~~**4. 实装【夏威松 · 风】远程风魔法 / 聚怪旋涡 / 全队 +25% 增伤**~~ — 切入 `XiaWind` 动作帧与风刃投射物（第 3 段三连风刃），`[E]` 三段脉冲聚怪旋涡牵引敌人（`4.10u → 1.66u`），所有风系伤害附加 `6s` 全队 `+25%` 风蚀增伤与头顶标识（目检 [v28_04](file:///D:/luoxiang2-remake/Logs/VerifyShotsV28/v28_04_xia_wind_ranged_pull_amp.png)）。
- [x] ~~**5. 实装【卓佳滨 · 忍者】3段甩苦无 / 二段飞镖瞬移 / 不可叠加流血**~~ — 第 1–2 段近战斩击、第 3 段甩出扇形苦无，`[E]` 投掷巨型飞镖并二段瞬移至落点造成沿途+范围伤害，所有伤害附加 `4s` 不可叠加流血；将二段冷却锁改为 `Time.unscaledDeltaTime`（`0.14s`）避免顿帧吞按键，实测瞬移 `7.00 → 12.96` 且流血不叠加刷新（`3.80 → 3.80`），全套校验 **`28 PASS, 0 FAIL`**（目检 [v28_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV28/v28_05_zhuo_ninja_shuriken_blink_bleed.png)）。


### V29（2026-12-22）：全 8 个第一章角色 154 帧独立动作重构（走路/跳跃/闪避/普攻3段/E技能/二段瞬移/受击零混用）
- [x] ~~**1. 待机原图精修与 4 张通用双色姿态模板**~~ — 清理 [luohammer_idle.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/LuoHammer/luohammer_idle.png) 下巴白点；重绘 [zhuoninja_idle.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/ZhuoNinja/zhuoninja_idle.png) 为空手背刀并清理尾环孔与胸臂缝隙；在 `Assets/_Game/Art/PoseTemplates/` 产出跑步/跳跃/闪避/受击 4 张双色人偶姿态模板彻底解决侧面跑步左右脚复读。
- [x] ~~**2. 批量切帧、躯干面积等比归一化与脚底对齐（35 张图 → 154 独立动作帧）**~~ — 由 `Downloads/1.1.png`～`8.3.png` 切出全部 8 个第一章角色/形态的独立动作帧（34 张保留原生透明、`1.2.png` 洪水填充抠图去白边），按躯干像素面积统一跨表比例、去掉卓佳滨 `skill1` 重复飞镖、脚底对齐 `y=496`（`pivot=256/512, 16/512`）。
- [x] ~~**3. 升级 `CharacterAnimator2D` 与 `PoseState` 支持多帧零混用播放**~~ — `PoseState` 扩充至 `Idle/Run/Jump/Dodge/AttackA/AttackB/AttackC/Skill/SkillRecast/Hurt`，新增动态 6 帧跑步、4 帧跳跃阶段映射、3 帧闪避阶段映射、3 段普攻各 2 帧（起手+挥击）、E 技能与二段瞬移斩独立序列器、3 帧受击反应，全线更新 `HeroController2D`、`HeroPartyDirector`、`ZhuoShuriken2D`、`EnemyActor2D` 与 `Chapter1ProjectBuilder`（`v29.0.0`）。
- [x] ~~**4. 零混用全量校验、双端打包与目检**~~ — 实测 **`31 PASS, 0 FAIL`**（`154/154` 帧零重叠审计通过；吴书睿按要求无技能帧），目检 [v29_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v29_01_luo_skill_anim.png)～[v29_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v29_05_luo_jump_anim.png) 无白边无穿模；已打包干净正式版 [LuoXiang2.exe](file:///D:/luoxiang2-remake/Build/Windows/LuoXiang2.exe)（`Luo2.UI.dll` `64,000B`）与独立测试版 [LuoXiang2Test.exe](file:///D:/luoxiang2-remake/Build/WindowsTest/LuoXiang2Test.exe)（`Luo2.UI.dll` `66,048B`）。


### V29.1（2026-12-22）：统一三名保安站定立绘、卓佳滨二段斩改单刀、清理未生成旧敌与历史旧版工程
- [x] ~~**1. 三名保安站定图统一匹配 V29 动作帧**~~ — 重修并对齐 [guardgrandpa_idle.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/GuardGrandpa/guardgrandpa_idle.png)、[guard_idle.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/Guard/guard_idle.png)、[guardbroken_idle.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/GuardBroken/guardbroken_idle.png)（恢复正常严肃眼神、去除胸前铜铃与发光眼，制服/半透盾牌/身高及脚底 `y=496` 基线与跑步帧无缝一致）。
- [x] ~~**2. 卓佳滨二段瞬移斩全部改为严格单刀 + 单背鞘**~~ — 替换 [zhuoninja_skill_recast0.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/ZhuoNinja/zhuoninja_skill_recast0.png)、[zhuoninja_skill_recast1.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/ZhuoNinja/zhuoninja_skill_recast1.png)、[zhuoninja_skill_recast2.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/Characters/ZhuoNinja/zhuoninja_skill_recast2.png)（保留红烟与绯红刀光平滑透明通道，零白边、零双刀双鞘）。
- [x] ~~**3. 删除未生成的 3 个旧敌与对应旧版代码/特效**~~ — 彻底移除 `Captain`（`Boss_PatrolCaptain.prefab`）、`Dancer`（`Enemy_Dancer.prefab`、`vfx_rhythm_aura.png`）、`Delivery`（`Enemy_Delivery.prefab`、`proj_mealbox.png`、`vfx_oil_puddle.png`），同步精简 `EnemyId` 枚举（`Guard=0, WuShuruiTieflingBoss=1, GuardGrandpa=2`）及相关 C# 与预制体构建代码；并按指令永久删除另一 AI 的旧工程目录 `D:\luoxiang2-unity3d` 与 `D:\luoxiang2-backup`。
- [x] ~~**4. 冒烟验证、目检与双端重新打包**~~ — 实测 **`31 PASS, 0 FAIL`**（`154/154` 零重叠帧审计通过）；目检 [v20_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v20_01_before_combat_locked_and_quest_card.png)、[v20_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v20_03_potion_quest_card.png)、[v18_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v18_01_guard_shield_broken_form.png)、[v26_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v26_03_ambush_10_enemies_skill_tut.png)、[v29_03](file:///D:/luoxiang2-remake/Logs/VerifyShotsV29/v29_03_zhuo_blink_recast_anim.png)；已重新打包正式版 [LuoXiang2.exe](file:///D:/luoxiang2-remake/Build/Windows/LuoXiang2.exe)（`Luo2.UI.dll` `64,000B`）与测试版 [LuoXiang2Test.exe](file:///D:/luoxiang2-remake/Build/WindowsTest/LuoXiang2Test.exe)（`Luo2.UI.dll` `66,048B`）。


### v0.01（V30，2026-12-22）：删除钟架、新增更新公告与热更新系统、安装安卓环境并打包 EXE & APK
- [x] ~~**1. 彻底删除钟架资源与代码**~~ — 移除 `CheckpointBell2D.cs`、`prop_bell_shrine.png`、`icon_bell_intact.png`、`vfx_bell_shatter.png` 及场景/预制体/构建器中的全部引用（`noBell1=True noBell2=True noBellSpr=True`）。
- [x] ~~**2. 新增米哈游风格「更新公告与热更新」系统（版本号 `0.01`）**~~ — 新增 `HotUpdateService.cs`、`Assets/StreamingAssets/hotupdate_config.json` 与 `LiveUpdate/hotupdate.{json,zip}`（支持 SHA-256 校验、防 Zip-Slip 安全解压、国内镜像兜底与 `Loc` 实时热更覆盖）；主界面新增 `公告 / 更新`（带未读金点）与左下角 `v0.01 · r1` 角标，暂停抽屉同步新增入口；目检 [v30_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV30/v30_01_title_with_notice_btn.png)、[v30_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV30/v30_02_update_notice_modal.png) 五条公告排版整齐无遮挡。
- [x] ~~**3. 安装 Unity 6000.7.1f1 Android 环境并完成双端全量打包**~~ — 安装 Android Build Support、OpenJDK 17、NDK r27c、SDK 34/36/37、CMake 3.22.1；冒烟校验 **`34 PASS, 0 FAIL`**；成功导出 `v0.01` 正式版 [LuoXiang2.exe](file:///D:/luoxiang2-remake/Build/Windows/LuoXiang2.exe)（`Luo2.UI.dll` `67,072B`）、测试版 [LuoXiang2Test.exe](file:///D:/luoxiang2-remake/Build/WindowsTest/LuoXiang2Test.exe)（`Luo2.UI.dll` `69,120B`）与安卓横屏 [LuoXiang2.apk](file:///D:/luoxiang2-remake/Build/Android/LuoXiang2.apk)（`152.42 MB`，`ARM64 IL2CPP`，`errors=0`）。
- [x] ~~**4. 整理发行包待上传至新 GitHub 仓库**~~ — 生成 [ReleasePack_v0.01](file:///D:/luoxiang2-remake/Build/ReleasePack_v0.01)（含 Windows 正式版/测试版便携 ZIP、安卓 APK、`hotupdate.zip` 与 `hotupdate.json`）；已接入新仓库 `miao-piap/luoxiang2-remake` 与 3 条直连实测可用的国内镜像（`gh-proxy.org`、`ghproxy.net`、`gh-proxy.com`）。


### v0.02（V31，2026-12-22）：动漫级自适应配乐、46 条中文多角色配音、多层次 2D 特效重做与国内镜像精简
- [x] ~~**1. 5 首自适应动漫/JRPG 配乐与双轨等功率淡入淡出**~~ — 引入 PeriTune 管弦摇滚/剧情曲目（`bgm_title_story`、`bgm_explore_dusk`、`bgm_combat_rock`、`bgm_boss_wushurui`）与 OpenGameArt CC0 胜利号角（`bgm_victory_fanfare`），统一母带至 `-18 LUFS / -1.5 dBTP`，在 `AudioDirector.cs` 实现双 Deck 等功率淡入淡出、平方感知音量曲线、8 声道随机防重复 SFX 音效池、轻微立体声声像与剧情配音自动闪避（`1.00 -> 0.36 -> 1.00`）。
- [x] ~~**2. 全剧情与战斗 46 条中文多角色配音 + 设置「角色配音」音量条**~~ — 使用 `edge-tts` + `ffmpeg` 角色专属 EQ/混响母带合成 7 位差异化音色（旁白、罗想、夏威松、恶作剧之神、保安大爷、吴书睿、卓佳滨），覆盖全部 15 拍 CG 剧情、关卡对话、Boss 嘲讽及技能喊招；`SaveData.version = 4` 新增 `voiceVolume`，设置面板扩高至 `620px` 并新增「角色配音」音量条（目检 [v31_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV31/v31_01_settings_with_voice.png)）。
- [x] ~~**3. 2D 战斗特效全面重做（着色器 + 双 5 帧打击翻页 + 粒子池 + 残影）**~~ — 新增 `Luo2VfxEnergyScroll.shader` 与 `Luo2Afterimage.shader`、6 张超采样定制贴图、2 套 OpenGameArt 5 帧打击序列帧（金/绯红）、3 个新粒子池（碎石、防暴盾碎片、疾风旋涡）与闪避/瞬移残影，彻底移除卓佳滨二段瞬移旧版 6 连新月贴图；修复 `RentFxRenderer` 池复用未重置旋转角缺陷（目检 [v31_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV31/v31_02_luo_quake_vfx.png)～[v31_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV31/v31_05_shield_break_vfx.png)）。
- [x] ~~**4. 修复热更新旧缓存覆盖与掉帧闪避越界，完成 37 项全绿校验**~~ — `HotUpdateService.cs` 改为仅覆盖不低于内置版本的缓存公告；`HeroController2D.cs` 为闪避增加最大距离封顶（掉帧亦精准 `2.90u`）；实测 **`37 PASS, 0 FAIL`**，瞬移残影/特效零泄露（`activeFxAfterDecay=0 pooled=64`）。
- [x] ~~**5. 国内镜像精简为实测高速双镜像**~~ — 优先使用无代理实测 `HTTP 200` 的 `gh-proxy.org` 与 `gh-proxy.com`。


### v0.03（V32，2026-12-22）：「缥缈游戏」开屏、安卓全面适配、全特效/实录战斗音效重做、移除 AI 配音与 UI/接缝精修
- [x] ~~**1. 新增「缥缈游戏 / PIAOMIAO GAMES」开屏动画**~~ — 生成 [logo_piaomiao_splash.png](file:///D:/luoxiang2-remake/Assets/_Game/Art/UI/Hoyo/logo_piaomiao_splash.png) 与 `PiaomiaoSplashView.cs`，等待 Unity 启动屏结束后再播放完整渐入/驻留/渐出，点击或按空格可跳过并提亮底部跳过提示（目检 [v32_01](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v32_01_piaomiao_splash.png)）。
- [x] ~~**2. 安卓全面适配（字体放大、CG 超宽屏铺满、原生触屏提示、对话隐退摇杆）**~~ — 新增 `MobileUiAdapter.cs`（移动端 `1500×844` `match=1.0` + 放大对话/任务/HUD 字号并上移队伍栏避让触屏按键），CG 采用 `AspectRatioFitter (EnvelopeParent)` + `RectMask2D` + 独立安全区 HUD 消除 `20:9` 黑边，全部提示改为触屏按钮文案并隐藏电脑键帽（`ESC` / `F` / `1-2-3` / 桌面坞），对话期自动隐退触屏摇杆（目检 [v32_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v32_02_android_cg_fullbleed.png)～[v32_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v32_05_android_settings_mobile.png)）。
- [x] ~~**3. 全角色与投射物特效全面重做（14 张高清特效与能量拖尾）**~~ — 重绘三档能量刀光、夏威松经典拳风冲击锥与 360° 旋风、卓佳滨曲面巨型飞镖 + 反向旋转查克拉光环 + 绯红渐细拖尾、苦无、翡翠风刃、喝药翡翠光柱、换人残影闪环、地狱火球拖尾与法阵爆发（目检 [v32_06](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v32_06_xia_classic_fist_vfx.png)～[v32_08](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v32_08_xia_wind_blade_and_heal_vfx.png)，`activeFxAfterDecay=0 pooled=64`）。
- [x] ~~**4. 彻底移除旧版 46 条 TTS 配音，重制 41 条实录 CC0 战斗音效**~~ — 删除 `Assets/_Game/Audio/Voice/` 及设置面板「角色配音」滑条（保留 5 首 PeriTune 自适应配乐）；从 OpenGameArt CC0 实录音效包母带导出 41 条战斗 `.ogg` 至 `Assets/_Game/Audio/CombatV32/`（拳击、刀剑、风魔法、重锤叠加、护盾格挡/破盾、喝药气泡 chime、受击、KO、闪避、换人、落地），修复 `AudioDirector.Play` 的 `pitchOffset` 缺陷并消除起手重复挥击声（`newSfx=True noVoiceRow=True fourRows=True`）。
- [x] ~~**5. 修复任务栏星标排版、角标位置、队伍栏对比度与街道接缝**~~ — `QuestStar` 固定左上角、`TutTitle`/`TutBody` 横向拉伸（`starClear=True`）；「商城/配队」角标下移防压圈；柔化 `bg_street_main.png` 天空与路面色差并改用 `2px` 建筑自然暗线（零重影）；全量冒烟验证 **`41 PASS, 0 FAIL`**（目检 [v23_05](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v23_05_hud_combat_full_hoyo.png)、[v30_02](file:///D:/luoxiang2-remake/Logs/VerifyShotsV32/v30_02_update_notice_modal.png)）。
