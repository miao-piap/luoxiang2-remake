# 《罗想与夏威松2：勇闯何岗村》工程交接文档（`v0.03`）

> 本文档面向接手开发的人类开发者或 AI 智能体，基于仓库 **`D:\luoxiang2-remake`** 当前真实代码、构建脚本与发行包状态编写。

---

## 1. 当前版本与 `v0.03` 更新总览

| 项目 | 当前值 |
| :--- | :--- |
| **工程目录** | `D:\luoxiang2-remake` |
| **GitHub 仓库** | `https://github.com/miao-piap/luoxiang2-remake`（主分支 `master`） |
| **当前客户端版本号** | **`0.03`**（主界面左下角标 `v0.03 · r3`） |
| **Unity 版本号配置** | `PlayerSettings.bundleVersion = "0.03"`，`AndroidBundleVersionCode = 3` |
| **内置热更新内容版本** | `builtInContentVersion = 3` |
| **`v0.03` 发行提交与 Tag** | **`44d84b6`**（Tag `v0.03`；历史节点：`v0.01` = `ebe7414`，`v0.02` = `2119dc4`） |
| **GitHub Release 页面** | https://github.com/miao-piap/luoxiang2-remake/releases/tag/v0.03 |

> 注：`HANDOFF.md` 本身作为纯文档提交追加在 `44d84b6` 之上，`v0.03` 发行 Tag 与二进制包仍对应 `44d84b6`。

### `v0.03`（V32）完整改动清单

1. **「缥缈游戏 / PIAOMIAO GAMES」开屏画面**：
   - 新增 `Assets/_Game/Art/UI/Hoyo/logo_piaomiao_splash.png`（`1600×720` RGBA）与 `Assets/_Game/Scripts/UI/PiaomiaoSplashView.cs`。
   - 先等待 `UnityEngine.Rendering.SplashScreen.isFinished` 完成再播放渐入/驻留/渐出动画，`0.55s` 后支持点击或按空格跳过，并提亮底部跳过提示（`0.66 + 0.22 * sin`）。
2. **安卓横屏全面适配**：
   - 新增 `Assets/_Game/Scripts/UI/MobileUiAdapter.cs`：移动端自动将 `CanvasScaler` 切换为 `1500×844`（`matchWidthOrHeight = 1.0`，全局约 `1.28×` 放大）并放大对话、剧情、任务栏、血条与触屏按钮字号及容器尺寸；桌面端保持 `1920×1080`（`match = 0.5`），支持可逆切换。
   - **剧情 CG 全屏铺满**：`OpeningCutsceneOverlay` 增加 `RectMask2D`，`CgImage` 使用 `AspectRatioFitter (EnvelopeParent)`，右上角跳过按钮等移入带 `SafeAreaFitter` 的 `CutsceneSafeHud`，消除 `20:9` 超宽屏手机左右黑边。
   - **原生触屏提示与键帽隐藏**：`Loc.cs` 新增 25 条 `TouchTable` 触屏文案映射，移动端自动将 `[J]/[K]/[E]/[Q]/[Tab]/[F]/[Alt]/[空格]` 等提示替换为触屏按键文案，自动隐藏 `ESC`、`F`、`1/2/3` 电脑键帽与右下桌面技能坞；拾取提示条本身支持点击拾取。
   - **对话期防误触**：`TouchControlsView.cs` 通过 `CanvasGroup` 在对话弹出时隐藏触屏摇杆与按钮（`alpha = 0, blocksRaycasts = false`），支持点击屏幕任意位置推进对话。
3. **全角色与投射物遗留特效重做（14 张高清特效贴图 + 着色器/拖尾）**：
   - 重绘三档能量刀光（`vfx_comic_slash_light/heavy/spin.png`）、夏威松经典拳风冲击锥（`vfx_fist_shock_cone.png`）与 360° 旋风（`vfx_fist_whirlwind.png`）、卓佳滨曲面巨型飞镖（`proj_shuriken.png`）+ 反向旋转查克拉光环（`vfx_shuriken_aura.png`）+ `TrailRenderer` 绯红拖尾、苦无（`proj_kunai.png`）、翡翠风刃（`proj_wind_blade.png` + `Luo2VfxEnergyScroll` 流光材质 + 拖尾）、喝药翡翠光柱（`vfx_heal_aura.png`）、换人残影闪环、冲击波/尘环（`vfx_shock_wave.png`、`vfx_comic_dust_ring.png`）、吴书睿地狱火球拖尾（`proj_hellfire_orb.png`）与地面法阵爆发碎片（`vfx_boss_rune_circle.png`）。
   - 接入脚本：`GameFeelDirector.cs`、`ZhuoShuriken2D.cs`、`HeroMagicProjectile2D.cs`、`EnemyProjectile2D.cs`、`StreetGroundHazard2D.cs`、`HeroPartyDirector.cs`、`Chapter1ProjectBuilder.cs`。
4. **彻底删除旧版 TTS 配音 & 全面重制 41 条实录战斗音效**：
   - 按甲方要求永久删除 `Assets/_Game/Audio/Voice/` 全部 46 条 `edge-tts` 配音及设置面板「角色配音」音量条（设置恢复为 4 行：背景音乐、游戏音效、显示模式、触屏按键），保留 `Assets/_Game/Audio/MusicV31/` 下 5 首 PeriTune 自适应配乐与双轨等功率淡入淡出。
   - 从 OpenGameArt CC0 实录音效包筛选并经 `ffmpeg` 母带处理导出 41 条 `.ogg` 至 `Assets/_Game/Audio/CombatV32/`；在 `SfxId` 新增 `BladeSlash`、`WindCast`、`FistPunch`、`PotionDrink`，为夏威松（拳击/风魔法）、罗想（重锤金属叠加砸击）、卓佳滨（刀剑斩击）、护盾格挡/破盾、喝药、闪避、换人、跳跃落地建立独立音效配置。
   - 修复两个音频代码缺陷：修正 `AudioDirector.Play` 第 2 参数误作随机抖动幅度的问题（现为精准 `pitchOffset` + `±0.045` 自然微抖动）；移除 `HeroPartyDirector.BeginAttackStateMachine` 起手阶段与命中判定重复触发的挥击音效。
5. **自查 UI 与街道接缝精修**：
   - `HoyoUiBuilder.cs` 将任务栏 `QuestStar` 锚点固定在左上角（消除移动端拉宽卡片后星标与正文重叠），`TutTitle`/`TutBody` 改为左右自适应拉伸。
   - 左上「商城 / 配队」角标下移至 `y = -13`，避免压住圆环边。
   - 提高右侧队伍栏暗底对比度，并在移动端上移至 `y = 168` 避让触屏「技能 / 换人」按钮。
   - 柔化 `bg_street_main.png` 天空与路面首尾色差，并在建筑交界处绘制 `2px` 漫画暗线（消除拼缝重影）。

---

## 2. 怎么构建（Unity 版本、四类包打法与必踩的坑）

### 环境信息

- **Unity 版本**：**`6000.7.1f1`**
- **编辑器路径**：`C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe`
- **已装模块**：Windows Standalone Support、Android Build Support（含 OpenJDK 17、NDK r27c、Android SDK 34/36/37、CMake 3.22.1）。

### 四类构建入口（`Assets/_Game/Editor/Chapter1ProjectBuilder.cs`）

也可在 Unity 编辑器顶部菜单 `LuoXiang2/` 下直接点击：

| 包类型 | ExecuteMethod | 宏/选项 | 输出路径 |
| :--- | :--- | :--- | :--- |
| **Windows 开发验证版** | `Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsDev` | `BuildOptions.Development`（激活 `AutoSmokeVerifier`） | `Build/WindowsDev/LuoXiang2Dev.exe` |
| **Windows 正式发行版** | `Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsRelease` | `BuildOptions.None`（纯净无作弊/无校验器） | `Build/Windows/LuoXiang2.exe` |
| **Windows 独立测试版** | `Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsTest` | `extraScriptingDefines = ["LUO2_TEST_BUILD"]`（游戏内按 `F1` 开作弊与跳关面板） | `Build/WindowsTest/LuoXiang2Test.exe` |
| **Android 横屏 APK** | `Luo2.Editor.Chapter1ProjectBuilder.BuildAndroidApk` | `com.luoxiang.hegang2` / `ARM64` / `IL2CPP` / `ASTC` / `minSdkVersion=26` / 强制横屏 | `Build/Android/LuoXiang2.apk` |

### PowerShell 5.1 标准批处理命令

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
$logs  = "D:\luoxiang2-remake\Logs"
New-Item -ItemType Directory -Force -Path $logs | Out-Null

# 1. Windows 开发验证版
$p = Start-Process -FilePath $unity -ArgumentList @("-quit","-batchmode","-nographics","-projectPath","D:\luoxiang2-remake","-executeMethod","Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsDev","-logFile","$logs\build_dev.log") -Wait -PassThru -NoNewWindow
Write-Host "DEV_EXIT=$($p.ExitCode)"

# 2. Windows 正式发行版
$p = Start-Process -FilePath $unity -ArgumentList @("-quit","-batchmode","-nographics","-projectPath","D:\luoxiang2-remake","-executeMethod","Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsRelease","-logFile","$logs\build_release.log") -Wait -PassThru -NoNewWindow
Write-Host "REL_EXIT=$($p.ExitCode)"

# 3. Windows 独立测试版（F1 作弊面板）
$p = Start-Process -FilePath $unity -ArgumentList @("-quit","-batchmode","-nographics","-projectPath","D:\luoxiang2-remake","-executeMethod","Luo2.Editor.Chapter1ProjectBuilder.BuildWindowsTest","-logFile","$logs\build_test.log") -Wait -PassThru -NoNewWindow
Write-Host "TEST_EXIT=$($p.ExitCode)"

# 4. Android 横屏 APK
$p = Start-Process -FilePath $unity -ArgumentList @("-quit","-batchmode","-nographics","-projectPath","D:\luoxiang2-remake","-executeMethod","Luo2.Editor.Chapter1ProjectBuilder.BuildAndroidApk","-logFile","$logs\build_android.log") -Wait -PassThru -NoNewWindow
Write-Host "APK_EXIT=$($p.ExitCode)"
```

### 6 个必知的构建大坑

1. **PowerShell 5.1 异步秒退坑**：直接写 `& $unity -batchmode ...` 会立刻返回拿不到真实退出码，**必须**用 `Start-Process ... -Wait -PassThru -NoNewWindow`，并检查 `$p.ExitCode -eq 0` 以及日志末尾包含 `Succeeded (errors=0)`。
2. **严禁并发启动多个 Unity 进程**：同一工程有文件锁，多包必须串行顺序构建。
3. **场景、Prefab 与全套 UI 均由代码全量重建（手改 Inspector 会被覆盖！）**：四个构建入口都会先调用 `BuildSceneAndPrefabs()`，重设所有图片/音频导入设置、重建角色/敌人 Prefab、新建 `Assets/_Game/Scenes/Chapter1_DuskStreet.unity`，再由 `HoyoUiBuilder.BuildAdaptiveCanvasUi(...)` 从零生成整套 UI。**改动任何界面布局、参数或引用，必须改 `HoyoUiBuilder.cs` / `Chapter1ProjectBuilder.cs` 源码！**
4. **打包发行 ZIP 必须剔除调试目录**：压缩 `Build/Windows` 与 `Build/WindowsTest` 时，必须排除 `*BurstDebugInformation*` 与 `*BackUpThisFolder*`，否则包体体积会暴涨数百 MB。
5. **正式版与测试版隔离核验**：每次打包后检查 `Managed/Luo2.UI.dll` 字节大小——测试版因编入 `TestCheatPanelView` 会比正式版大 ~`1.5 KB`（`v0.03` 实测：正式版 `75,264 B` vs 测试版 `76,800 B`），确保正式包不含作弊按钮。
6. **Shell 语法与 Git stderr 坑**：本机默认 Windows PowerShell 5.1，不支持 `&&` / `||` 链式符；`git push` 会把进度输出到 stderr，推送前**不要**设置 `$ErrorActionPreference = "Stop"`，否则正常推送会被误判报错中断。

---

## 3. 怎么验证（`AutoSmokeVerifier`、通过项数与截图目检）

### 运行前提与命令

`AutoSmokeVerifier.cs` 包裹在 `#if UNITY_EDITOR || DEBUG` 中，只有 **`BuildWindowsDev`** 产物会编入。先打好开发版再跑：

```powershell
$out = "D:\luoxiang2-remake\Logs\VerifyShotsV32"
Remove-Item -Path $out -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $out | Out-Null
$p = Start-Process -FilePath "D:\luoxiang2-remake\Build\WindowsDev\LuoXiang2Dev.exe" -ArgumentList @("-luo2-verify", $out) -Wait -PassThru
Write-Host "VERIFY_EXIT=$($p.ExitCode)"
Get-Content "$out\verify_report.txt" -Encoding UTF8
```

- **耗时与退出码**：全程自动运行约 `55` 秒；全部通过退出码为 `0`，有任意失败项退出码为 `2`。
- **当前通过项数**：**`41 PASS, 0 FAIL`**（`v0.03` 报告路径：`D:\luoxiang2-remake\Logs\VerifyShotsV32\verify_report.txt`）。

### 校验覆盖范围（41 项）

- 启动与框架：默认无边框全屏、`缥缈游戏` 开屏及过渡、文楷字体/渐变/标题 Logo/无 `ZoneRibbon`、设置 4 行弹窗、公告弹窗与 `v0.03 · r3` 角标、热更新 SHA-256 防篡改与 `loc_overrides.json` 实时热补丁。
- 门口与主线剧情：开场 CG、`1920×980` 宽窗左侧无黑边、对话隐藏血条、强制教程锁死移动与攻击、教学前禁攻禁闪、大爷教学解锁、闪避距离精准封顶 `2.90u`（`0.70s` CD）、无旧眩晕黄圈、漫画 `!` 预警无红脸染光、盾牌碎裂切 `GuardBroken` 形态、空村地图、`吴书睿` 入场动画接全屏 CG、10 敌围攻与罗想 `[E]` 技能、3 击眩晕不叠加与 Boss 免疫。
- 经济、配队与新角色：100 魔晶 + 5% 药水掉落、`[F]` 拾取与 `[Alt]` 鼠标切换、商城买下 `夏威松 · 风`、卓佳滨入队剧情、3 槽配队同名互斥限制、夏威松·风远程风刃 + 聚怪旋涡 + `+25%` 增伤、卓佳滨二段飞镖瞬移与不叠加流血。
- 资产与底线审计：8 个第一章形态 **`154/154` 唯一独立帧零混用审计**、罗想闪避/跳跃/技能独立帧、非镜像街景与 Y 轴边界 `[-4.75, -3.12]`、完整 HUD 与触屏射线检测、3 槽存档读档往返、钟架彻底移除。
- 音画与安卓模拟：5 首 PeriTune 配乐状态切换 + 4 个新英雄 SFX 库就绪 + 无 `RowVoice`、V32 拳风/飞镖查克拉拖尾/风刃拖尾/喝药光柱、V31+V32 特效池零泄漏（`activeFxAfterDecay=0 pooled=64`）、`1920×864`（20:9）模拟安卓下 CG 全铺满/零电脑键帽/对话隐藏触屏摇杆/字号放大/`QuestStar` 无重叠。

### 截图存放与强制目检规则

最新全套截图存放在 `D:\luoxiang2-remake\Logs\VerifyShotsV32\`，核心必检图包括：

- **开屏与公告**：`v32_01_piaomiao_splash.png`、`v30_01_title_with_notice_btn.png`、`v30_02_update_notice_modal.png`
- **安卓 20:9 模拟适配**：`v32_02_android_cg_fullbleed.png`、`v32_03_android_dialogue_mobile_prompts.png`、`v32_04_android_hud_mobile_fonts.png`、`v32_05_android_settings_mobile.png`
- **V32 特效展示**：`v32_06_xia_classic_fist_vfx.png`、`v32_07_zhuo_shuriken_aura_vfx.png`、`v32_08_xia_wind_blade_and_heal_vfx.png`
- **V31 特效与主界面**：`v31_02_luo_quake_vfx.png`～`v31_05_shield_break_vfx.png`、`v23_01_title_hoyo.png`～`v23_08_touch_hoyo.png`
- **主线与动作帧**：`v18_01_guard_shield_broken_form.png`、`v26_01`～`v26_05`、`v27_01`～`v27_04`、`v28_01`～`v28_05`、`v29_01`～`v29_05`

> **铁律**：即使脚本返回 `0 FAIL`，每次发包前也必须**逐张肉眼目检截图**——文字溢出、星标重叠、抠图白边、特效旋转错乱都靠目检拦截。

---

## 4. 已知问题和没做完的

### A. 真没做的（按甲方「机制后面一个个安排」暂缓推进）

1. **「追上吴书睿」之后的村内关卡波次与第一章关底吴书睿 Boss 战尚未正式接入主线**：V26 按甲方要求清空了村内预置敌人（`stage.waveZones = new WaveZoneSpec[0]`，`stage.allowAutoBossSpawn = false`）。目前玩家完成卓佳滨入队与 3 人配队、左上角恢复「当前目标 · 追上吴书睿」后，向右走 `x = 15..220` 仍是空街，不会刷怪也不会自动触发 Boss 战。（注：`Boss_WuShurui.prefab` 及 P1 三路火球/闪现、P2 召唤保安+业火法阵 AI 已在 `EnemyActor2D.cs` 中保留，但吴书睿技能帧与关底编排甲方明确表示「还没想好」，需等拍板后接入。）
2. **进阶角色机制处于刻意关闭状态**：V15 起关闭了罗想「红温爆衣形态」（`LuoRage` 仍是早期 7 帧旧图，未按 V29 标准重绘 23 帧）、夏威松「矮人锻炉肩炮」、大招 `[U]`、金闪弹反、长按蓄力与合击技，后续需按甲方节奏逐章解锁。
3. **村内分段差异化街景未画**：`x = 0..220` 目前由单张 `bg_street_main.png` 连续平铺 12 段（`12 × 19.2u`），尚未绘制中段夜市、末段何岗广场等差异化背景（见 `ISSUE_CHECKLIST.md` 第 1 项）。
4. **配音目前留空**：`v0.02` 的 `edge-tts` 语音因朗读感生硬出戏已在 `v0.03` 删除；后续如需配音，必须改用真人录制或高表现力情感语音模型，**切勿回退至 `edge-tts`**。
5. **中后段新敌人未补**：V29.1 已按甲方指令删除未重绘的旧杂兵（广场舞大妈、外卖小哥、巡逻队长），当前仅保留 `保安大爷`、`持盾保安（含破盾形态）`、`吴书睿` 3 种敌人。

### B. 凑合过渡的（工程折中方案）

1. **村内背景接缝处理**：`bg_street_main.png` 原图左端为灰色水泥杂货铺、右端为红砖居民楼，建筑轮廓本身不首尾相连；`v0.03` 对齐了天空与路面色温，并在建筑交界处画了 `2px` 漫画暗线模拟相邻两栋楼的夹缝，观感干净但并非真正首尾无缝循环长卷。
2. **热更新能力边界**：`HotUpdateService` 下载 `hotupdate.zip` 当前仅支持热更新 **`loc_overrides.json` 多语言文案与公告**（轻量免重装改字）；只要涉及 C# 代码、Prefab、图片或音频更新，仍需发布新客户端包（客户端检测到更高 `clientVersion` 会优先走国内镜像打开新包下载链接）。
3. **部分系统/环境音效仍为早期 WAV**：41 条核心战斗音效已全部换成 OpenGameArt CC0 实录 `.ogg`，但 UI 点击音（`sfx_ui_confirm/cancel`）、起跳音（`sfx_jump`）、铁门开关（`Door/*`）、木箱破碎等仍沿用早期 WAV。
4. **安卓验证为 PC 模拟**：当前通过 PC 端 `1920×864`（20:9）+ `MobileUiAdapter.ForceMobileLayoutForTest` + `Loc.ForceTouchPromptsForTest` 自动检验移动端排版、全屏 CG 与触屏射线，尚未接入安卓真机 ADB 自动化实测。

### C. 自己仍不满意的细节

1. **`XiaWindBlade` 风刃近端拖尾偏亮**：浅色路面上 `TrailRenderer` 头部 `0.42` 宽度叠加青白高光显得略粗直，后续改成「前窄中宽后尖」的梭形宽度曲线会更精致。
2. **少数短促战斗音效瞬态峰值略满**：`sfx_swing_light_01..03.ogg` 与 `sfx_fist_punch_01..03.ogg` 经 Vorbis 有损编码后峰值约 `1.08~1.16`（其余都在 `0.70~0.98`），虽无明显破音，再压 `-1.5 dB` 余量会更规整。
3. **核心脚本偏臃肿且残留休眠分支**：`HeroPartyDirector.cs`（约 1800 行）与 `Chapter1StageDirector.cs`（`1388` 行）里仍保留早期射钉枪、肩炮、弹反、红温等休眠代码，开第二章前建议做一次纯结构拆分。

---

## 5. 不能乱动的红线（改了会出什么事）

### 5.1 存档结构与枚举值（`SaveService.cs` & `GameTypes.cs`）

- 存档路径：`Application.persistentDataPath/luoxiang2_remake_save.json`（`SaveData.version = 4`）。
- **严禁重命名或删除现有字段**（包括 `SaveData` 中的 `voiceVolume`、`unlockedWeaponIds` 以及 `SaveSlotEntry` 的全部字段）。
- **严禁修改现有枚举整数值**：
  - `HeroId`：`Luo = 0, Xia = 1, Zhuo = 2`
  - `CharacterFormId`：`None = 0, LuoClassic = 1, XiaClassic = 2, XiaWind = 3, ZhuoNinja = 4`
  - `EnemyId`：`Guard = 0, WuShuruiTieflingBoss = 1, GuardGrandpa = 2`
- **后果**：`JsonUtility` 直接按字段名和枚举整数反序列化，改名或插队改枚举值会导致老玩家 3 槽存档角色错位、已购形态丢失或读档异常；另必须维持默认简体中文（`language = "zh"`）与默认无边框全屏（`fullscreen = true`）。

### 5.2 热更新与国内镜像配置

- 涉及文件：`Assets/StreamingAssets/hotupdate_config.json`、`Assets/_Game/Scripts/Core/HotUpdateService.cs`、`LiveUpdate/hotupdate.json`、`LiveUpdate/hotupdate.zip`。
- `repoSlug` 保持 `miao-piap/luoxiang2-remake`；`mirrorPrefixes` 保持免梯子实测 `HTTP 200` 的 **`https://gh-proxy.org/`** 与 **`https://gh-proxy.com/`**（**不要**加回已超时的 `ghproxy.net`）；`ExpandWithMirrors` 必须保持**国内镜像在前、GitHub 原链垫底**。
- **`HotUpdateConfig` C# 默认字段值必须与 `Assets/StreamingAssets/hotupdate_config.json` 完全同步**：安卓 APK 内 `Application.streamingAssetsPath` 是 `jar:file://` 路径，`File.Exists` 返回 `false`，安卓端离线显示全靠 C# 默认值兜底！
- `LiveUpdate/hotupdate.json` 的 `contentSha256` 必须与同次发布的 `hotupdate.zip` 小写 SHA-256 严格匹配；客户端升级时 `builtInContentVersion` 不得低于旧版 `contentVersion`。
- **后果**：SHA 不一致触发 `sha_mismatch` 拒绝热更；C# 默认值漏改导致安卓公告滞后；镜像顺序改反会让国内玩家检查更新卡死超时。

### 5.3 角色设定、命名与剧情口径（甲方高压线）

- **纯原名红线**：对白、Boss 血条、头像栏一律**只写原名、严禁带后缀**：**`罗想`**、**`夏威松`**、**`卓佳滨`**、**`吴书睿`**、**`保安大爷`**、**`恶作剧之神`**、**`何尚聖`**（注意是繁体 **`聖`**，不可写简体「圣」，也不可简称「何」）。仅商城/配队形态卡允许写 `罗想 · 经典`、`夏威松 · 经典`、`夏威松 · 风`、`卓佳滨 · 忍者`。
- **配队唯一性**：共 3 个上阵位，同名角色只能上阵 1 个（`夏威松 · 经典` 与 `夏威松 · 风` 不可同时上阵）。
- **形象与动作铁律**：
  - **罗想**：西幻硬派绿皮肌肉兽人（黑发髻+红发带、深蓝夹克红内搭工装裤球鞋、双手八角铁锤，3 击震晕普通怪；**严禁偏 gay 画风**）。
  - **夏威松**：西幻敦实肌肉矮人（戴眼镜、红棕编辫大胡子、皮甲铁肩；**是矮人不是胖子，严禁大肚腩！** 经典形态空手搏击；风形态远程风刃 + `[E]` 聚怪旋涡 + 全队 `+25%` 增伤）。
  - **卓佳滨**：男黄发肌肉精灵忍者（红围巾、深蓝无袖忍装；**待机必须是空手背一把单刀，二段瞬移斩也必须是单刀 + 单背鞘，严禁两把刀或待机持苦无！** 普攻第 3 段甩苦无，`[E]` 一段扔飞镖、二段瞬移沿途+落点范围伤，全伤害挂不可叠加流血）。
  - **吴书睿**：戴眼镜的斯文败类 D&D 提夫林（暗红皮肤、弯角、细尾、西装魔杖，何尚聖走狗，学生时代曾跟着何霸凌主角；Boss 免疫眩晕）。
  - **保安大爷**：60 岁白发微驼中国小区保安大爷（淡蓝短袖制服、黑布鞋、橡胶棍、无盾），不可画成年轻特警；持盾保安破盾后必须立即切换无盾 `GuardBroken` 形态。
- **世界观、文风与教程铁律**：
  - 第 1 部（卡牌游戏）前情：公交被何尚聖霸凌 → 三人穿越，但罗/夏落地已是**何尚聖穿越后的三年后**（何已成哥布林总督）→ 打败何后被神秘存在杀死回档 → 无限轮回查出是恶作剧之神找乐子 → 玩腻放回现实。本作开场：两人在家玩《原神》，突然又变回兽人和矮人，恶作剧之神虚影出现叫他们去何岗村找祂。
  - **文风**：直白自然口语，**严禁**出现游戏黑话/烂梗（如「第一部 / 第二季 / 保底 / 重开 / 电子斗蛐蛐」）、谜语人比喻或括号动作心理描写。
  - **教程与机制**：所有教程对白必须强制暂停锁操作（`Time.timeScale = 0`），战斗教学弹出前禁止攻击与闪避；**严禁擅自开启甲方未安排的战斗机制**。

---

## 6. 素材生产规范

### 6.1 角色动作帧切帧与对齐规则（V29 154 帧零混用规范）

- **画布与朝向**：单帧 **`512 × 512` RGBA PNG**，所有角色统一**面朝右（facing RIGHT）**。
- **脚底锚点**：水平中心 **`x = 256`**，脚底踩地基线 **`y = 496`**（底部留 `16px`）。Unity 导入器（`Chapter1ProjectBuilder.ImportAllArtSprites`）强制设为 **`PPU = 175`**、**`pivot = (256/512, 16/512)`**、`Uncompressed`，确保切换动作时脚底钉死不漂移。
- **跨表等比归一化**：以该角色 `*_idle.png` 的**躯干非透明像素面积**为基准统一缩放比（不要按单帧外接框高度硬拉，避免举锤/跳起时人物缩水或膨胀）。
- **白底抠图规则**：使用从图像四边出发的 BFS 洪水填充（`lum >= 234 && sat <= 20`）+ 闭合白洞清理 + 边缘 `1~2px` 消白边压暗，**禁止**全局亮度抠图以免抠穿眼白、牙齿和金属高光。
- **帧命名与数量**（`AutoSmokeVerifier` 强制审计 8 形态 `154/154` 帧零重复复用）：
  - 主角：`idle` (1)、`run0..5` (6)、`jump0..3` (4)、`dodge0..2` (3)、`atk1_0..1` / `atk2_0..1` / `atk3_0..1` (6)、`skill0..3` (4；卓佳滨为 `skill0..2` + `skill_recast0..2`)、`hurt0..2` (3)。
  - 敌人：`idle` (1)、`run0..5` (6)、`atk1_0..1` / `atk2_0..1` (4)、`hurt0..2` (3)。

### 6.2 AI Studio 生图提示词与双图姿态模板

- **4 张通用双色人偶姿态模板**（仓库 `Assets/_Game/Art/PoseTemplates/`）：
  - `template_run_6f.png`（`2×3` 贴地标准跑步循环）
  - `template_jump_4f.png`（`1×4` 起跳→上升→滞空→落地）
  - `template_dodge_3f.png`（`1×3` 蓄势→低姿突进→急停）
  - `template_hurt_3f.png`（`1×3` 后仰→击退→单膝撑地）
- **核心防复读原理**：**深炭色 = 近侧手脚，蓝灰色 = 远侧手脚**，两排颜色互换，杜绝 AI 把侧面跑步画成同边顺拐或复制粘贴。
- **输入方式**：
  - 跑步 / 跳跃 / 闪避 / 受击：**双图输入**（图 1 传角色 `*_idle.png`，图 2 传对应 `template_*.png`，`16:9`），搭配简洁英文指令（`Replace all N mannequins in Image 2 with the exact character from Image 1, matching every limb pose and ground baseline. Pure solid #FFFFFF background, remove red lines, no text, shadows, or VFX.`）。
  - 普攻 / 技能：**单图输入**（仅传 `*_idle.png`，`16:9` 宽间距 `2×3` 或 `1×4` 网格，直接写明每格起手与挥击姿态，忌冗长废话）。
- 完整逐角色提示词手册曾产出在对话 artifact `all_characters_sprite_prompts.md`，批量切帧参考脚本为 `process_v29_all_frames.py`（位于上一会话 scratch 目录）。

### 6.3 字体、特效与 UI

- **字体**：`Assets/_Game/Fonts/HoyoDisplayFont.ttf`（`LXGWWenKai-Medium`）与 `HoyoUiFont.ttf`（`LXGWWenKai-Regular`），均含 `46,926` 字形（覆盖 `聖`、`·` 等字符，零缺字），配合 `HoyoTextStyle.cs` 顶点渐变。
- **特效与 Logo**：使用 Python `numpy` + `Pillow` 2×~4× 超采样生成透明 RGBA PNG（注意幂运算前 `np.maximum(0.0, ...)` 防 NaN），搭配 `Assets/_Game/Shaders/Luo2VfxEnergyScroll.shader` 与 `Luo2Afterimage.shader`。

### 6.4 配乐、战斗音效与历史配音合成记录

- **配乐（`Assets/_Game/Audio/MusicV31/`）**：4 首 PeriTune（`The_City_Breathes_Your_Name`、`CyberPunk_City`、`Rapid5`、`EpicBattle_Deity`）+ 1 首 OpenGameArt `fanfare1_0`，`ffmpeg` 统一母带 `-18 LUFS / -1.5 dBTP`。
- **战斗音效（`Assets/_Game/Audio/CombatV32/`）**：OpenGameArt CC0 实录包（`rpg_sound_pack`、`StarNinjas sword & sword_clash`、`37 hits/punches`、`battle_sound_effects`），经 Python 调用 `imageio_ffmpeg` 执行 `silenceremove` 去首部静音（出招零延迟）+ 分层 `amix`/EQ + `loudnorm (-14 LUFS)` + `alimiter=limit=0.80:level=false` 导出 `44.1 kHz` 单声道 `.ogg`。
- **历史配音合成记录（`v0.02` 曾用，现已从仓库删除，仅供避坑）**：曾使用 `edge-tts` + `ffmpeg` EQ/回声为 7 角色合成 46 条中文 `.ogg`（旁白 `zh-CN-YunyangNeural` `-4%/-4Hz`、罗想 `zh-CN-YunjianNeural` `-14Hz`、夏威松 `zh-CN-YunyangNeural` `-18Hz`、恶作剧之神 `zh-CN-YunxiaNeural` `+10Hz+aecho`、保安大爷 `zh-CN-YunjianNeural` `-28Hz+lowpass`、吴书睿 `zh-TW-YunJheNeural` `-6Hz`、卓佳滨 `zh-CN-YunxiNeural` `-6Hz`）。因甲方反馈 TTS 腔调出戏，已在 `v0.03` 全量删除。

---

## 7. 安卓签名与热更新发布流程

### 7.1 APK 签名现状与换机警告

- `ProjectSettings/ProjectSettings.asset` 当前为 `androidUseCustomKeystore: 0`。
- `v0.01`～`v0.03` 的 APK 全部使用本机默认调试证书签名：
  - **路径**：`C:\Users\Administrator\.android\debug.keystore`（`2,618 B`）
  - **Alias / 密码**：`androiddebugkey` / `android`
- **换机警告**：若将来更换打包电脑，**务必**将本机的 `debug.keystore` 一并迁移；否则安卓系统会报 `INSTALL_FAILED_UPDATE_INCOMPATIBLE` 拒绝覆盖安装，迫使玩家卸载重装并**清空手机本地存档**。若要切换正式自有 `.keystore`，需提前告知玩家备份/知悉无法直接覆盖升级。
- 每次发新 APK **必须**递增 `Chapter1ProjectBuilder.cs` 中的 `PlayerSettings.Android.bundleVersionCode`（`v0.03` 为 `3`）。

### 7.2 发布 SOP

#### 场景 A：仅热更文字或更新公告（免重装 EXE / APK）

1. 修改 `loc_overrides.json`（递增 `contentVersion`，例如 `4`）并打包为 `LiveUpdate/hotupdate.zip`。
2. 计算小写 SHA-256：
   ```powershell
   (Get-FileHash "D:\luoxiang2-remake\LiveUpdate\hotupdate.zip" -Algorithm SHA256).Hash.ToLowerInvariant()
   ```
3. 同步更新 `LiveUpdate/hotupdate.json` 的 `contentVersion`、`contentSha256` 与公告字段。
4. 覆盖最新 Release 附件（客户端默认拉取 `/releases/latest/download/hotupdate.json`）：
   ```powershell
   $env:HTTP_PROXY="http://127.0.0.1:7897"; $env:HTTPS_PROXY="http://127.0.0.1:7897"
   & "C:\Program Files\GitHub CLI\gh.exe" release upload v0.03 "D:\luoxiang2-remake\LiveUpdate\hotupdate.zip" "D:\luoxiang2-remake\LiveUpdate\hotupdate.json" --clobber
   ```

#### 场景 B：发布新客户端版本（例如 `v0.04`）

1. 同步更新 **6 处**版本号/公告：`Chapter1ProjectBuilder.cs`（`bundleVersion`、`bundleVersionCode`）、`HoyoUiBuilder.cs`（`titleVersionText`）、`Assets/StreamingAssets/hotupdate_config.json`、`HotUpdateService.cs`（**C# 默认值必须同步**）、`LiveUpdate/hotupdate.json`（含 `hotupdate.zip` 最新 SHA-256）、`README.md`。
2. 打 `BuildWindowsDev` → 跑 `-luo2-verify` 确认 **`0 FAIL`** 并目检全部关键截图。
3. 串行打 `BuildWindowsRelease`、`BuildWindowsTest`、`BuildAndroidApk`，按剔除 `*BurstDebugInformation*` / `*BackUpThisFolder*` 的规则整理 5 个文件到 `Build/ReleasePack_v0.04/`：
   - `LuoXiang2_v0.04_Windows.zip`
   - `LuoXiang2_v0.04_WindowsTest.zip`
   - `LuoXiang2_v0.04_Android.apk`
   - `hotupdate.zip`
   - `hotupdate.json`
4. 推送源码与发布 Release（本地代理 `http://127.0.0.1:7897`，**必须带 `--latest`**）：
   ```powershell
   $env:HTTP_PROXY="http://127.0.0.1:7897"; $env:HTTPS_PROXY="http://127.0.0.1:7897"
   git add -A; git commit -m "v0.04: ..."; git push origin master
   & "C:\Program Files\GitHub CLI\gh.exe" release create v0.04 <5个文件路径> --title "v0.04 · ..." --notes-file notes.md --latest
   ```
5. **无代理国内镜像实测验收**（确认返回 `HTTP/1.1 200 OK` 且版本号正确）：
   ```powershell
   curl.exe --noproxy "*" -sL "https://gh-proxy.org/https://github.com/miao-piap/luoxiang2-remake/releases/download/v0.04/hotupdate.json"
   curl.exe --noproxy "*" -sI -L "https://gh-proxy.org/https://github.com/miao-piap/luoxiang2-remake/releases/download/v0.04/LuoXiang2_v0.04_Windows.zip"
   curl.exe --noproxy "*" -sI -L "https://gh-proxy.org/https://github.com/miao-piap/luoxiang2-remake/releases/download/v0.04/LuoXiang2_v0.04_Android.apk"
   ```

---

## 8. 下一步原本打算做什么

1. **接通「追上吴书睿」之后的村内主线波次与第一章关底吴书睿 Boss 战**：等甲方拍板吴书睿正式技能方案后补齐其技能帧，编排村内 `x = 20..204` 关卡节奏、Boss 登场演出与第一章通关结算。
2. **补齐村内差异化街区背景**：绘制中段夜市/商业街与末段何岗广场背景，替换单一 `bg_street_main.png` 的 12 连铺。
3. **按甲方节奏逐章解锁新敌人与角色进阶机制**：补充新杂兵/精英怪，视规划重新启用大招或重绘 V29 标准的罗想「红温爆衣形态」等。
4. **打磨遗留细节与结构瘦身**：把 `XiaWindBlade` 拖尾改为梭形宽度曲线、将剩余早期 UI/门锁 WAV 替换为实录音效、再微压短促拳击/轻挥音峰值，并在开启第二章前拆分精简 `HeroPartyDirector.cs` 与 `Chapter1StageDirector.cs`。
