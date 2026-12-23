# 《罗想与夏威松2：勇闯何岗村》交接文档

更新：2026-12-23。这一份是唯一现行交接文档，旧的 HANDOFF-AILISI.md、
ASSET_TODO.md、ISSUE_CHECKLIST.md、特效计划和特效暂存素材已删除，
不要再按旧文档做事（旧文档里「特效已重做」等说法全部作废）。

## 现在是什么状态

- 仓库只剩一个分支 `master`。2026-12-23 按主人要求，艾莉丝版
  （内部 v52，`d0ce898`）替换了原来的 master，`ailisi`、`test`
  分支已删。以后直接在 master 上改，不要再开平行版本分支。
- 对外版本号仍是 **0.03 / versionCode 3**，主人没说不许改。
- 内部版本号：每次改完自命名 v 几并提交，主人不满意可按提交回退。
  v52 之后是 v53（`edbfd90`，本文档与垃圾清理）、v54（`c9cd55c`–`0ca3a8e`，
  代码复审修复与 Windows 测试验证；远端另合并 `82b3376` 结构批 1 删死残余）、
  v55（`a2b1197`，清理未引用废弃音频/旧贴图/空目录 meta）、
  远端 `777f1d1`（拆分 `HeroPartyDirector` 为 6 个状态/执行类）和
  v57（事件解绑/`Find*` 清理、23 对重复角色帧去重、脚底基线/裁边/质心对齐）。
- **全部装饰特效已按主人命令删除（v46）**，包括卓佳滨曾经定版的那套。
  现在没有刀光弧、爆点、火花、拖尾、残影、粒子。保留的只是功能件：
  人物动画、伤害/治疗数字、血条、投射物本体（手里剑/苦无/风刃/火球
  照常飞）、攻击预警、状态徽章、Boss 地面危害圈、金色招架闪光与
  受击闪白（文案里提到了金闪）、顿帧/慢放/震屏、换人连携的人物本体。
  主人不重新开口，不要把特效加回来。
- 主线仍停在「追上吴书睿」之后：村内波次和第一章 Boss 战没接，
  往右走是空街。敌人只有 3 种：保安大爷、持盾保安、吴书睿。
- 红温形态、肩炮、大招、弹反、长按蓄力、合击等进阶机制是刻意
  关闭的休眠状态，主人没安排不许擅自开启。跳跃已删除。

## 编队与夏威松规则（主人定死，别改）

- 开局夏威松没魔晶，用「夏威松经典」拳头临时顶替，只能在开局战斗
  出现，**不许出现在商城/编队/队伍等任何可选列表里**。
- 商城买「夏威松·风」（100 魔晶）只是解锁可选卡，**不自动上阵**，
  玩家在编队教学里自己选。默认编队 [空, 罗想·锤, 空]。
- 可选角色：罗想·锤、夏威松·风、卓佳滨·忍者。点角色自动填第一个
  空位，点已上阵的移除（至少留 1 个），满员提示先移除。
  可选判定只有一个入口 `HeroPartyDirector.IsFormUnlocked`。
- 持盾保安教学：换罗想破盾后锁定换人，直到过门、埋伏、商城、
  卓佳滨入队、编队完成才恢复。这是剧情设计，不是 bug。

## 2026-12-23 代码审计四批（52 项，已全部修完并互验通过）

1. **保命批（v47–v48）**：签名密钥移出仓库并轮换（见下）；热更新
   清单必须带 RSA 签名才认，下载地址白名单，压缩包大小/文件数上限，
   SHA 必填，坏包自动回滚；存档原子写入 + `.bak` 备份，坏档自动恢复；
   作弊/冒烟/跳关等入口在正式包里整类编译剔除。
2. **防软锁批（v49）**：刷怪失败重试、对话/剧情/CG 等待超时兜底、
   转场看门狗、机关在新游戏/读档/继续时统一重置、暂停五层状态栈、
   触控滑出/抬起/失焦必释放（手指滑出按钮即释放，技能按住滑出会断）。
3. **包体内存批（v50）**：贴图全改 ASTC 6x6（构建器里改的，光改
   meta 会被重建覆盖），常驻估算 403MB→约 45MB；两个字体子集化
   （常用字+假名+代码实际用字，各 25.9MB→1.98MB，生成脚本
   `Tools/subset-fonts.py`，加生僻字文案后重跑）；71 条配音改压缩
   常驻；删旧音乐茎轨、跳跃帧等无引用资源。Assets 282MB→161MB。
   村内/Boss 未接线音频（VillageInner、BossVillage）是主人拍板保留的，
   不是垃圾，别删。
4. **结构批（v51–v52）**：投射物/飘字/地面危害走对象池；
   `HeroProjectileSpawner` 从 HeroPartyDirector 拆出；HUD 只在数值
   变化时刷新；UI/道具图集（角色帧故意不打图集，一帧一图打了只涨
   常驻）；EditMode 测试 47 个 + PlayMode 冒烟 3 个（已在 Windows 6000.7.1f1 全部跑通）。
5. **v54 复审补修（`c9cd55c` 及后续提交）**：修复恢复游戏 / 关商店 / 关配队 /
   跳关后误把 BGM 切回标题音乐（`GameFlowUiController.cs`）；修复罗想蓄力技能
   在切人 / 取消攻击 / 阵亡 / 重开 / 读档时状态残留（`HeroPartyDirector.cs`）；
   为 `StoryBacklogView` 补入 `PauseOwner.StoryBacklog` 独立暂停层、ESC 优先
   关闭、打开期间冻结背后对话倒计时与按键跳过（`DialogueBannerView.cs`）、
   切语言刷新、开新局 / 直接重开 / 读档清空记录；修复 `Tools/subset-fonts.py`
   兼容 Windows 临时目录并补扫 `hotupdate*.json`；新增 2 条 EditMode 单测。
6. **v55 仓库垃圾清理（`a2b1197`）**：删除 3 个空目录 `.meta`（`Data`/`Resources`/`Shaders`）、
   5 个完全未引用废弃音频目录（`BigBell`、`BreakablesBenefits`、`Checkpoint`、
   `Firecracker`、`UiFlow`）、总计 201 个未引用音频与 13 张废弃旧贴图/旧 UI 图标
   （含 `.meta` 共 436 个条目，释放 10.69 MB）；`VillageInner`（31 个）、
   `BossVillage`（15 个）与全部角色帧原样保留。
7. **远端结构批（`82b3376`、`777f1d1`）**：删除未达休眠残余（武器切换/红温/
   肩炮/大招/弹反/街头陷阱等，C# 减 2,313 行），并将 `HeroPartyDirector` 从 1,481 行
   拆分为 6 个模块（`PartyFormationState`/`HeroVitalsState`/`HeroAttackState`/
   `HeroSkillCaster`/`HeroNormalComboExecutor`/`HeroHitResolver`）。
8. **v57 代码结构与角色帧批修（基于 `777f1d1` 变基）**：`GameFlowUiController`、
   `Chapter1StageDirector` 补全事件解绑（`OnDefeated`、`OnBothHeroesDown`、
   `OnChapterVictory`）防止残留订阅；`StreetGroundHazard2D` 增加 `ActiveZones`
   静态列表与 `ClearAllActive()`，`Chapter1StageDirector` 移除运行时
   `FindObjectsByType` 调用改走静态注册表，`StoryBacklogView` 字体回退收窄为
   查找 `HudView`；去重 23 对字节完全相同的角色 PNG（释放 3.23 MB，同步改写
   6 个预制体 GUID 与 `Chapter1ProjectBuilder.cs` 引用，含 `Xia` 经典形态的
   `_atk1_1`/`_atk2_1`/`_hurt0`）；对齐 12 帧漂移的脚底基线至 `bot_gap=16px`
   （`y1=495`），拉回 3 张贴边裁切帧（保留 8px 边距）并微调 3 张质心偏移帧。
   Windows Unity 6000.7.1f1 跑通 EditMode 47/47、PlayMode 3/3。

没真验到的：真机手感/帧率/实际包体（v46 之后没打过包）、超时兜底
没真等满、池化投射物真机表现。冒烟验证在无头环境有 1 项全屏检查
失败（窗口尺寸问题，与游戏无关）。

## 签名与热更新（最容易出事，先看这段）

- APK 签名密钥在仓库外 `~/.local/share/luoxiang2-signing/`
  （权限 600），密码只走环境变量 `LUOXIANG2_KEYSTORE_PASS`、
  路径 `LUOXIANG2_KEYSTORE_PATH`。**密钥和密码永远不许进仓库**，
  `.gitignore` 已拦 keystore/jks/p12/pfx。历史里的旧密钥已清理并
  强推，旧签名已轮换作废。
- 轮换后果：新包不能覆盖安装旧包（2026-12-23 早上的旧 APK），
  第一次装新包要先卸载旧的，之后同签名可覆盖。
- 热更新：清单必须用 `Tools/sign-hotupdate.py` 签名（私钥在仓库外
  同目录），没签名/签名不对新版直接拒绝。现在线上旧清单没签名，
  下次发热更新必须先签名。`LiveUpdate/` 里是旧版清单和包，
  只能当格式参考，不能原样再发。
- 热更新只能改文案和公告（`loc_overrides.json`），代码/图片/音频
  变更必须发新客户端包。镜像只用 gh-proxy.org / gh-proxy.com，
  镜像在前、GitHub 原链垫底。`HotUpdateService.cs` 里的 C# 默认值
  必须和 `Assets/StreamingAssets/hotupdate_config.json` 同步，
  安卓端读不到 StreamingAssets 文件，全靠默认值兜底。

## 构建

- Unity **6000.7.1f1**（Android + windows-mono 模块，Linux 编辑器
  能打 Windows 包）。场景/预制体/UI 每次构建由代码重建
  （`Chapter1ProjectBuilder.cs`、`HoyoUiBuilder.cs`），改构建器，
  不要在 Inspector 里改，改了会被覆盖。同一工程不要并发跑 Unity。
- 本机坑：每次跑 Unity 前先
  `mount -t tmpfs -o size=2048M tmpfs /dev/shm`（/dev/shm 太小
  Unity 会 abort）；虚拟机重启后 Personal 许可证会掉，
  `unity license activate --personal --accept-eula` 重新激活。
- Android 打包走 `Tools/build-apk-ailisi.sh`，全文在
  `Docs/AILISI-APK-BUILD.md`（Gradle 网络修法都在里面，别重踩）。
- **主人说打包才能打包**，没说只给预览（截图/动图）。验收材料
  直接发对话，不要只给本地路径。发截图前自己先看一眼。

## 红线（改了会出事）

- **文案一字不改**：剧情、引导、台词（`Loc.cs`）主人没开口不许动，
  机制需要文案配合先停下来问。
- 存档字段不许改名/删除，枚举整数值不许改：
  `HeroId` Luo=0, Xia=1, Zhuo=2；
  `CharacterFormId` None=0, LuoClassic=1, XiaClassic=2, XiaWind=3,
  ZhuoNinja=4；`EnemyId` Guard=0, WuShuruiTieflingBoss=1,
  GuardGrandpa=2。默认简体中文、默认全屏。
- 名字只写原名：罗想、夏威松、卓佳滨、吴书睿、保安大爷、
  恶作剧之神、何尚聖（繁体「聖」）。形态后缀（罗想·锤、夏威松·风、
  卓佳滨·忍者）只许出现在商城/编队卡上。
- 形象：罗想是胖兽人（黑发髻红发带、双手八角锤）；夏威松是戴眼镜
  的矮人（红棕大胡子，不是胖子，风形态用魔法书施法不是手推）；
  卓佳滨黄发忍者，待机空手背一把单刀，不许两把刀。
- 代码不要补丁叠补丁：修旧逻辑删改不要叠覆盖，错误不许静默吞，
  存档走统一入口。给已有角色生新帧必须拿该角色自己的原画当例图。
  特效/美术不许用代码画（主人原话：那样永远画不好）。
- 配音音效主人自己在 ElevenLabs 生成后发包回来装；他没生成的就是
  故意不要，别追问、别自己补。敌人不要挨打叫声。生成 CG 视频
  不要角色配音。edge-tts 配音已弃用，不要回退。

## 还剩的已知问题

- `HeroPartyDirector.cs` 仍约 2000 行，StageDirector/EnemyActor
  没拆；场景坐标写死在构建器里；背景是单张街道图平铺 12 段，
  接缝只是柔化不是无缝。
- 正式包的脚本类型登记表里仍有作弊面板/冒烟验证两个名字
  （Unity 自动生成的登记，没有代码和组件），删登记只能删脚本文件，
  会毁开发/测试功能，所以留着。
- 村内差异化街景没画，中后段新敌人没补，吴书睿 Boss 编排等主人
  拍板。这些都是等主人安排，不是忘了。
