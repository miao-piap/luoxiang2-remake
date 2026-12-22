using System;
using System.Collections.Generic;

namespace Luo2.Core
{
    /// <summary>
    /// Bilingual EN/ZH text table. Default language is English ("en"), switchable anytime in-game.
    /// </summary>
    public static class Loc
    {
        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, string> _hotZhOverrides = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _hotEnOverrides = new Dictionary<string, string>();

        public static bool IsZh => SaveService.Data.language == "zh";
        public static bool ForceTouchPromptsForTest;
        public static bool IsTouchPromptMode =>
            UnityEngine.Application.isMobilePlatform || SaveService.Data.showTouchOnDesktop || ForceTouchPromptsForTest;

        public static void ApplyHotOverrides(Dictionary<string, string> zh, Dictionary<string, string> en)
        {
            _hotZhOverrides.Clear();
            _hotEnOverrides.Clear();
            if (zh != null)
            {
                foreach (var kv in zh)
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        _hotZhOverrides[kv.Key] = kv.Value;
            }
            if (en != null)
            {
                foreach (var kv in en)
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        _hotEnOverrides[kv.Key] = kv.Value;
            }
            OnLanguageChanged?.Invoke();
        }

        public static void ClearHotOverrides()
        {
            _hotZhOverrides.Clear();
            _hotEnOverrides.Clear();
            OnLanguageChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            string next = IsZh ? "en" : "zh";
            SaveService.SetLanguage(next);
            OnLanguageChanged?.Invoke();
        }

        public static void SetLanguage(string lang)
        {
            SaveService.SetLanguage(lang);
            OnLanguageChanged?.Invoke();
        }

        private static readonly Dictionary<string, (string en, string zh)> Table =
            new Dictionary<string, (string en, string zh)>
        {
            ["game_title"] = ("LUO XIANG & XIA WEISONG 2", "罗想与夏威松2：勇闯何岗村"),
            ["game_subtitle"] = ("", ""),
            ["btn_start"] = ("NEW GAME", "开始新游戏"),
            ["btn_continue"] = ("CONTINUE", "继续闯关"),
            ["btn_lang"] = ("中文 / EN", "EN / 中文"),
            ["btn_touch_on"] = ("TOUCH UI: ON", "触屏按键：开"),
            ["btn_touch_off"] = ("TOUCH UI: OFF", "触屏按键：关"),
            ["btn_resume"] = ("RESUME", "继续游戏"),
            ["btn_restart"] = ("RESTART CHAPTER 1", "重玩第一章"),
            ["btn_respawn"] = ("RETRY CURRENT STAGE", "重战当前小关"),
            ["btn_quit"] = ("QUIT", "退出游戏"),
            ["btn_settings"] = ("SETTINGS", "设置"),
            ["btn_saves"] = ("SAVE / LOAD", "存档"),
            ["btn_back"] = ("BACK", "返回"),
            ["btn_slot_save"] = ("SAVE", "保存"),
            ["btn_slot_load"] = ("LOAD", "读取"),
            ["btn_slot_del"] = ("DEL", "删除"),
            ["settings_title"] = ("SETTINGS", "游戏设置"),
            ["saves_title"] = ("SAVE SLOTS", "存档管理"),
            ["set_bgm"] = ("MUSIC", "背景音乐"),
            ["set_sfx"] = ("SFX", "游戏音效"),
            ["set_voice"] = ("VOICE", "角色语音"),
            ["set_display_win"] = ("DISPLAY: WINDOWED", "显示模式：窗口"),
            ["set_display_full"] = ("DISPLAY: FULLSCREEN", "显示模式：全屏"),
            ["slot_empty"] = ("EMPTY SLOT", "空存档"),
            ["loc_gate_out"] = ("Hegang Village Gate", "何岗村大门外"),
            ["loc_village_in"] = ("Hegang Village Street", "何岗村内街"),
            ["msg_saved"] = ("GAME SAVED", "已保存存档"),

            ["hero_luo"] = ("LUO XIANG", "罗想"),
            ["hero_luo_rage"] = ("LUO XIANG", "罗想"),
            ["hero_xia"] = ("XIA WEISONG", "夏威松"),
            ["hero_xia_over"] = ("XIA WEISONG", "夏威松"),

            ["wpn_none"] = ("BARE FISTS", "赤手重拳"),
            ["wpn_rage_fists"] = ("RED-HOT SAVAGE FISTS [LOCKED]", "红温爆衣铁拳【形态锁定】"),
            ["wpn_hammer"] = ("OCTAGON SLEDGE", "八角重锤"),
            ["wpn_wrench"] = ("PIPE WRENCH", "重型管钳"),
            ["wpn_pistol"] = ("NAIL PISTOL", "改装射钉枪"),

            ["stage_1_0"] = ("CHAPTER 1 · OUTSIDE HEGANG GATE", "第一章 · 何岗村大门外"),
            ["stage_1_1"] = ("STAGE 1-1 · DUSK ALLEY", "第 1-1 关 · 暮色街口"),
            ["stage_1_2"] = ("STAGE 1-2 · NEON NIGHT MARKET", "第 1-2 关 · 霓虹夜市"),
            ["stage_1_3"] = ("STAGE 1-3 · HEGANG PLAZA BOSS", "第 1-3 关 · 何岗广场"),

            ["boss_wushurui"] = ("WU SHURUI", "吴书睿"),
            ["boss_taunt_1"] = ("\"You two think you can ruin He Shangsheng's plans?\"", "“就凭你们两个，也敢坏何尚聖的好事？”"),
            ["boss_taunt_2"] = ("\"Tch—my suit! Taste Tiefling Hellfire!\"", "“啧，弄脏我的西装了……尝尝提夫林的魔铃业火！”"),
            ["call_boss_summon"] = ("WU SHURUI: \"Guards! Deal with these pests!\"", "吴书睿：“保安！给我拦住这两个野蛮人！”"),
            ["call_go_next"] = ("AREA CLEAR · GO >>", "本波肃清 · 继续前进 >>"),
            ["dlg_open_luo"] = ("Hegang Village's patrols are out of control... Grab the Pipe Wrench ahead and clear the street!", "何岗村里面的人全失控了……先去捡前面那把【重型管钳】，打通这条街！"),
            ["dlg_shield_warn"] = ("Riot shields bounce light hits! HOLD [J] to shatter it, or walk Up/Down [W/S] to flank behind!", "防暴盾会弹开平 A！【长按 J 蓄力】破盾，或者按 [W/S] 上下绕后打背！"),
            ["dlg_zone2_xia"] = ("Xia Weisong arriving! Press [Tab] to swap partners or PARRY incoming GOLD weapon glints!", "夏威松赶到汇合！已解锁【换人 Tab】与【金闪弹反】，小心夜市外卖的滚烫辣油！"),
            ["dlg_zone3_trait"] = ("We've reached Hegang Plaza! Combat now charges your Unique Form Gauge—stay sharp!", "抵达何岗广场！战斗开始积累专属【红温 / 锻炉】能量条，准备迎战吴书睿！"),
            ["dlg_parry_freeze_title"] = ("PERFECT PARRY WINDOW!", "金闪弹反教学！"),
            ["dlg_parry_freeze_body"] = ("Enemy attack glinted! Press [Tab / SWAP] now to PARRY & shatter poise, or [K] to dodge!", "敌人武器闪金光了！趁现在立刻按 [Tab/换人] 触发【弹反】，或按 [K] 闪避！"),
            ["dlg_skip"] = ("[Space] OK", "[空格] 继续"),
            ["backlog_title"] = ("STORY LOG", "剧情回顾"),
            ["backlog_hint"] = ("Tap a line with ♪ to replay its voice", "点带 ♪ 的台词可重听语音"),
            ["backlog_close"] = ("CLOSE", "关闭"),
            ["backlog_empty"] = ("No story lines yet", "还没有播过的剧情台词"),
            ["backlog_btn"] = ("LOG", "回顾"),
            ["dlg_tut_confirm"] = ("[Space / Click] CONTINUE", "[空格 / 点击] 确认继续"),
            ["pop_blocked"] = ("BLOCKED!", "格挡!"),
            ["pop_shield_break"] = ("BREAK!", "破盾!"),
            ["pop_shield_dmg"] = ("SHIELD", "盾"),
            ["pop_parry"] = ("PARRY!", "弹反!"),
            ["hud_potion"] = ("HEAL", "喝药"),
            ["tut_obj_approach_t"] = ("OBJECTIVE · ASK THE GUARD", "当前目标 · 询问门卫"),
            ["tut_obj_approach_b"] = ("Move [A/D/W/S] to the booth on the right and ask the old guard to open the gate.", "按 [A/D/W/S] 走到右侧保安亭，找保安大爷问问能不能开门。"),
            ["tut_obj_grandpa_t"] = ("OBJECTIVE · SUBDUE THE GUARD", "当前目标 · 制服保安大爷"),
            ["tut_obj_grandpa_b"] = ("Press [J] to punch. Press [K] to dodge when [!] appears overhead.", "按 [J] 出拳攻击，看到头顶 [!] 时按 [K] 闪避躲开。"),
            ["tut_obj_shield_wait_t"] = ("OBJECTIVE · FACE THE SHIELD GUARD", "当前目标 · 应对持盾保安"),
            ["tut_obj_shield_wait_b"] = ("The riot shield blocks bare fists. Test his guard and stay on your toes.", "防暴盾会格挡赤手攻击，先周旋试探他的防线。"),
            ["tut_obj_potion_t"] = ("OBJECTIVE · DRINK POTION", "当前目标 · 喝药回血"),
            ["tut_obj_potion_b"] = ("Press [Q] or tap the top-right flask to restore 40% HP.", "按 [Q] 或点击右上角药瓶，回复 40% 生命值。"),
            ["tut_obj_swap_t"] = ("OBJECTIVE · SWITCH TO LUO", "当前目标 · 切换罗想"),
            ["tut_obj_swap_b"] = ("Press [Tab] to tag in Luo Xiang and smash the shield with his hammer!", "按 [Tab] 切换罗想上场，用八角重锤砸碎防暴盾！"),
            ["tut_obj_break_t"] = ("OBJECTIVE · SHATTER THE SHIELD", "当前目标 · 击碎防暴盾"),
            ["tut_obj_break_b"] = ("Press [J] to swing the hammer and drain the blue shield bar!", "按 [J] 挥动八角重锤，打空持盾保安的蓝色盾条！"),
            ["tut_obj_finish_guard_t"] = ("OBJECTIVE · DEFEAT THE GUARD", "当前目标 · 击败保安"),
            ["tut_obj_finish_guard_b"] = ("Shield shattered! Keep pressing [J] to defeat him and open the gate.", "防暴盾已碎！继续按 [J] 击败保安打开大门。"),
            ["tut_obj_enter_t"] = ("OBJECTIVE · ENTER HEGANG VILLAGE", "当前目标 · 进入何岗村"),
            ["tut_obj_enter_b"] = ("The gate is open. Walk right through the archway into Hegang Village.", "大门已开启，向右走过门洞进入何岗村。"),
            ["tut_card_0_t"] = ("LESSON 1 · MOVE & ARM UP", "新手课 1 · 移动与拾取"),
            ["tut_card_0_b"] = ("Move [A/D] or Joystick to pick up the Pipe Wrench ahead.", "按 [A/D] 或摇杆走过去拾取发光的【重型管钳】。"),
            ["tut_card_1_t"] = ("LESSON 2 · COMBO & RHYTHM", "新手课 2 · 基础连击"),
            ["tut_card_1_b"] = ("Defeat the Square-Dance Auntie with [J] attacks. Watch her attacks!", "用 [J] 击倒广场舞阿姨。注意观察她起手，别瞎按！"),
            ["tut_card_2_t"] = ("LESSON 3 · BREAK THE SHIELD", "新手课 3 · 蓄力破盾博弈"),
            ["tut_card_2_b"] = ("Flat [J] bounces off shields! HOLD [J] (0.3s) to shatter the Guard's riot shield!", "平 A 会被防暴盾弹刀反击！必须【长按 J】蓄力重击破盾！"),
            ["tut_card_3_t"] = ("LESSON 4 · PARRY & DODGE", "新手课 4 · 金闪弹反"),
            ["tut_card_3_b"] = ("When an enemy weapon glints GOLD, press [Tab] to Parry or [K] to Dodge!", "看到武器金光预警时，按 [Tab] 弹反或按 [K] 闪避！"),
            ["boss_intro_title"] = ("WU SHURUI", "吴书睿"),
            ["boss_intro_sub"] = ("", ""),

            ["tut_1_move_pickup"] = ("TUTORIAL 1/3: Move [A/D] or Joystick, and pick up the glowing Pipe Wrench!",
                                     "【新手引导 1/3】用 [A/D] 或摇杆移动，走过去拾取发光的【重型管钳】！"),
            ["tut_1_hold_skill"] = ("TUTORIAL 2/3: Tap [J / ATK] for combo, then HOLD [J / ATK] (0.3s) to unleash Weapon Signature Skill!",
                                    "【新手引导 2/3】点按 [J/攻击] 打连段；再试试【长按 J/攻击】蓄满金圈释放武器招牌特技！"),
            ["tut_1_swap_relay"] = ("TUTORIAL 3/3: Spend 1 Assist Pip during an attack with [Tab / SWAP] for a Dual-Relay Strike! (Land 8 hits to refill)",
                                    "【新手引导 3/3】出招时按 [Tab/换人] 消耗 1 点支援格发动【合轴接力】（连击每命中 8 下回复 1 点）！"),

            ["tut_2_parry"] = ("STAGE 1-2 GUIDE: When an enemy flashes GOLD, press [Tab / SWAP] to GOLD PARRY & shatter shields!",
                               "【1-2 进阶引导】敌人亮起【金圈预警】时按 [Tab/换人]，触发【金闪招架】一击震碎保安防暴盾！"),
            ["tut_2_hazard"] = ("STAGE 1-2 GUIDE: Smash red Fire Hydrants, shock Power Boxes, or kick Delivery Scooters into crowds!",
                                "【1-2 机关引导】攻击路边红消防栓喷水浮空、打配电箱高压感电，或踹飞电瓶车碾翻敌人！"),

            ["tut_3_trait_ult"] = ("STAGE 1-3 BOSS GUIDE: Fill Gauge for LUO RED-HOT SHIRTLESS RAGE / XIA RUNE CANNON! Press [U / ULT] for Ultimate!",
                                   "【1-3 决战引导】攒满专属条触发罗想【红温爆衣锁双拳】/ 夏威松【矮人符文肩炮】！满能量按 [U / 大招] 释放必杀技！"),

            ["gauge_luo_label"] = ("RED-HOT RAGE", "红温怒气"),
            ["gauge_luo_active"] = ("SHIRTLESS RAGE · FISTS LOCKED!", "红温爆衣中 · 锁定狂拳！"),
            ["gauge_xia_label"] = ("DWARF FORGE", "矮人锻炉"),
            ["gauge_xia_active"] = ("RUNE CANNON OVERDRIVE!", "符文肩炮齐射中！"),
            ["ult_ready"] = ("ULTIMATE READY [U]", "必杀就绪 [U]"),

            ["unlock_prefix"] = ("WEAPON UNLOCKED: ", "拾取解锁武器："),
            ["checkpoint_lit"] = ("BELL SHRINE ACTIVATED · PROGRESS SAVED", "铜铃架已共鸣 · 进度已保存"),
            ["stage_clear_next"] = ("AREA CLEARED! ADVANCING TO NEXT BLOCK...", "街区肃清！正在推进至下一路段……"),

            ["call_parry"] = ("GOLD PARRY ASSIST!", "金闪招架支援！"),
            ["call_parry_guide"] = ("NOW! PRESS [TAB / SWAP] FOR GOLD PARRY!", "就是现在！按 [Tab / 换人] 触发金闪招架！"),
            ["call_dodge"] = ("EXTREME DODGE · BULLET TIME!", "极限闪避 · 子弹时间！"),
            ["call_chain"] = ("CHAIN FINISHER!", "失衡连携追击！"),
            ["call_relay"] = ("DUAL RELAY ASSIST!", "双人合轴接力！"),
            ["call_slam"] = ("METEOR SLAM!", "重坠震地！"),
            ["call_luo_burst"] = ("RED-HOT ERUPTION · SHIRT SHATTERED!", "红温爆表 · 爆衣狂暴形态！"),
            ["call_xia_burst"] = ("DWARVEN FORGE OVERDRIVE · RUNE CANNONS!", "矮人锻炉过载 · 符文肩炮展开！"),
            ["call_luo_ult"] = ("ULTIMATE: EARTHSHATTER ORC KING SLAM!", "罗想必杀 · 裂地兽王轰！"),
            ["call_xia_ult"] = ("ULTIMATE: MASTER ARTIFICER TEN-THOUSAND NAILS!", "夏威松必杀 · 矮人万钉天罗炮！"),
            ["call_shield_break"] = ("GUARD SHATTERED!", "防暴盾击碎！"),
            ["call_nail_blast"] = ("NAIL DETONATION · ARMOR SHATTER!", "爆钉穿甲 · 失衡引爆！"),
            ["call_bowling"] = ("BOWLING CRASH!", "保龄球连环撞击！"),
            ["call_wall_bounce"] = ("WALL BOUNCE!", "撞边反弹追击！"),
            ["call_hydrant"] = ("HYDRANT GEYSER LAUNCH!", "消防栓爆裂冲飞！"),
            ["call_powerbox"] = ("HIGH-VOLTAGE SHOCK!", "配电箱高压感电！"),
            ["call_scooter"] = ("SCOOTER RAM!", "电瓶车冲撞！"),
            ["call_boss_enter"] = ("BOSS: TIEFLING WU SHURUI BLOCKS THE CROSSROADS!", "第一章头目：斯文败类提夫林【吴书睿】拦路！"),
            ["call_trance_broken"] = ("WU SHURUI DEFEATED · CHAPTER 1 CLEARED!", "击溃走狗吴书睿 · 街区铜铃控制瓦解！"),
            ["call_chain_prompt"] = ("TAB / SWAP: CHAIN!", "按 Tab / 换人：发动连携！"),

            ["pause_title"] = ("PAUSED", "游戏暂停"),
            ["defeat_title"] = ("BOTH HEROES DOWN", "双人倒地"),
            ["victory_title"] = ("CHAPTER 1 CLEARED · WU SHURUI ROUTED!", "第一章通关 · 痛扁走狗吴书睿！"),
            ["victory_desc"] = ("Wu Shurui's spectacles cracked as he fled toward the alley rooftops! Chapter 2 awaits: Cross-Weapon Grappling & Rooftop Parkour!",
                                "提夫林走狗吴书睿眼镜碎裂、狼狈逃向巷道天台！下一章将解锁全新章节机制，继续杀向何岗村！"),

            // V13 Opening Cutscene & Hegang Village Outside Compound Gate
            ["btn_replay_intro"] = ("REPLAY INTRO", "重看开场剧情"),
            ["cut_skip"] = ("SKIP >>", "跳过剧情 >>"),
            ["cut_next"] = ("[Space / Click] NEXT", "[空格 / 点击] 继续"),
            ["cut_act_recap"] = ("PREVIOUSLY", "往事回顾"),
            ["cut_act_opening"] = ("SUDDEN RETURN", "变故再起"),
            ["cut_act_ch1"] = ("CHAPTER 1 · HEGANG GATE", "第一章 · 何岗村门口"),
            ["cut_act_ch1_wu"] = ("CHAPTER 1 · INTO HEGANG VILLAGE", "第一章 · 初入何岗村"),
            ["spk_narrator"] = ("NARRATOR", "旁白"),
            ["spk_trickster"] = ("TRICKSTER GOD", "恶作剧之神"),
            ["spk_guard"] = ("SECURITY GUARD", "保安大爷"),
            ["spk_shield_guard"] = ("SECURITY GUARD", "持盾保安"),

            ["cut_line_0"] = ("Back on a city bus, Luo Xiang and Xia Weisong were bullied by He Shangsheng. Suddenly all three were pulled into another world—except Luo and Xia arrived three years after He Shangsheng did.",
                              "从前在公交车上，罗想和夏威松遭到何尚聖霸凌。突发异变，三人都穿越到了异世界——但罗想和夏威松穿越过去的时间点，已是何尚聖穿越后的三年后。"),
            ["cut_line_1"] = ("He Shangsheng had become the ruthless Goblin Viceroy, while Luo and Xia turned into an orc and a dwarf. They fought hard and defeated him.",
                              "何尚聖成了无恶不作的哥布林总督，罗想和夏威松则分别变成了兽人和矮人。两人拼尽全力，终于打败了何尚聖。"),
            ["cut_line_2"] = ("Yet each time they won, something killed them in an instant and threw them back to the day they arrived.",
                              "可每次刚赢下来，都会有某种东西突然现身将他们杀死，一切又回到刚穿越的那一天。"),
            ["cut_line_3"] = ("Through endless deaths and searching, they finally found the truth: the Trickster God was behind it all, just to amuse himself.",
                              "历经无数次死亡与摸索，两人终于查清真相——这一切都是恶作剧之神为了找乐子搞的鬼。"),
            ["cut_line_4"] = ("After defeating He Shangsheng and dying countless times, the Trickster God finally grew bored and sent them home.",
                              "直到数不清多少次打败何尚聖、又死过多少回之后，恶作剧之神终于玩腻了，放他们回了原本的世界。"),

            ["cut_line_5"] = ("Finally back home. Nothing beats playing Genshin Impact.",
                              "总算回来了。还是在家玩原神舒服。"),
            ["cut_line_6"] = ("Wait—why did I turn back into a green orc?!",
                              "怎么回事……我怎么又变回绿皮兽人了？！"),
            ["cut_line_7"] = ("I'm back. If you want to change back, come find me at Hegang Village.",
                              "我又回来了。想变回去的话，就来何岗村找我吧。"),
            ["cut_line_8"] = ("You again! Wait, don't go!",
                              "又是你搞的鬼！等一下，别走！"),
            ["cut_line_9"] = ("So this is Hegang Village's front gate, and it's shut tight. Let's ask the old guard at the booth to open it.",
                              "这里就是何岗村的大门了，关得死死的。过去找门口保安亭的大爷，请他开下门吧。"),

            ["dlg_gate_arrive"] = ("The gate's shut tight. Walk over to the security booth and ask the old guard to open it.",
                                   "大门关着呢，过去找保安亭的大爷问问能不能开门。"),
            ["dlg_gate_guard_snap"] = ("Stop right there! Nobody gets in!",
                                       "站住！不准进！"),
            ["dlg_gate_guard_tut"] = ("Wait—did you forget how to fight? Press [J] to punch, and tap [K] to quick-dodge when he swings!",
                                      "他怎么突然动手了？你忘了怎么战斗了吗？按 [J] 出拳，看他抬手就按 [K] 短闪躲开！"),
            ["dlg_shield_guard_enter"] = ("Watch out! A guard with a riot shield just rushed out from inside!",
                                          "小心！里面又冲出来个拿盾的保安！"),
            ["dlg_teach_potion"] = ("You're hurt, and bare fists can't get through that shield! Press [Q] to drink a healing potion first!",
                                    "你血量不多了，赤手空拳打不动他的盾！先按 [Q] 喝瓶药回血！"),
            ["dlg_teach_swap"] = ("Good! Now press [Tab] to switch to me—my hammer will smash his shield apart!",
                                  "好，现在按 [Tab] 换我上！我的锤子能把他的盾砸碎！"),
            ["dlg_gate_all_clear"] = ("That's the last of them. The gate's open—let's head into Hegang Village.",
                                      "总算解决了。大门已经打开了，我们进何岗村吧。"),
            ["dlg_gate_opened"] = ("Ow... why did I attack you? Everyone inside this village has gone crazy... I've opened the gate for you, be careful!",
                                   "哎哟……我刚才怎么动手打人了？这村子里的人全都不正常了……门给你们打开了，你们自己小心！"),
            ["call_gate_open"] = ("GATE OPENED · ENTER HEGANG VILLAGE >>", "小区大门已开启 · 进入何岗村 >>"),
            ["call_swap_locked_story"] = ("CANNOT SWAP YET · FINISH TEAM SETUP FIRST", "现在不能换人 · 先完成编队"),
            ["call_swap_used_shield"] = ("STAY ON LUO XIANG · BREAK THE SHIELD", "用罗想破盾 · 不能换人"),
            ["call_gate_locked"] = ("GATE LOCKED · SUBDUE THE GUARD!", "大门关着 · 先制服保安大爷！"),

            // V24 Post-Gate Wu Shurui Confrontation & Objective
            ["spk_tiefling"] = ("TIEFLING", "提夫林"),
            ["spk_wushurui"] = ("WU SHURUI", "吴书睿"),
            ["dlg_wu_intro_1"] = ("You two could barely handle the gate guards, and you still want to see Lord He?",
                                  "就凭你们两个连门口保安都打得这么费劲，也想见何大人？"),
            ["dlg_wu_intro_2"] = ("That voice... Wu Shurui?! You used to tag along with He Shangsheng bullying us at school—how did you end up like this too?",
                                  "这声音……你是吴书睿？！你以前在学校就整天跟着何尚聖欺负我们，怎么你也变成这样了？"),
            ["dlg_wu_intro_3"] = ("Heh. Lord He isn't who he used to be, and naturally I got my share of the perks.",
                                  "哼，何大人早就今非昔比了，我当然也跟着得了好处。"),
            ["dlg_wu_intro_4"] = ("Cut the crap! Where is He Shangsheng right now?",
                                  "少废话！何尚聖现在在哪？"),
            ["dlg_wu_intro_5"] = ("Want to know where he is? Fine—catch up and beat me, and I'll tell you.",
                                  "想知道他在哪？行啊——有本事就追上来打败我，赢了我就告诉你们。"),
            ["obj_chase_wu_t"] = ("OBJECTIVE · CATCH UP TO WU SHURUI", "当前目标 · 追上吴书睿"),
            ["obj_chase_wu_b"] = ("Pursue Wu Shurui down Hegang Village Street to find He Shangsheng's whereabouts.", "沿何岗村街道向右追击吴书睿，逼问何尚聖的下落。"),
            ["obj_defeat_wu_t"] = ("OBJECTIVE · DEFEAT WU SHURUI", "当前目标 · 击败吴书睿"),
            ["obj_defeat_wu_b"] = ("Defeat Wu Shurui and make him reveal where He Shangsheng is.", "击败吴书睿，逼问何尚聖的下落。"),

            // V26 Ambush Skill Tutorial, Luo AoE Skill & 3-Hit Stun
            ["dlg_ambush_luo"] = ("Six grandpas and four riot guards all rushing us at once... how are we supposed to fight this?!",
                                  "这么多大爷和保安一块冲过来……这咋打啊！"),
            ["dlg_ambush_xia"] = ("Dummy, use your skill! Press [E] for an AoE hammer slam—and landing 3 hammer attacks or skills stuns normal enemies!",
                                  "笨啊，用技能啊！按 [E] 释放群伤重锤，而且普攻和技能连砸三下还能把普通敌人震晕！"),
            ["obj_use_luo_skill_t"] = ("OBJECTIVE · USE LUO'S SKILL", "当前目标 · 释放罗想技能"),
            ["obj_use_luo_skill_b"] = ("Press [E] as Luo Xiang to cast Earthshatter Slam! 3 hammer hits stun normal enemies.",
                                       "操控罗想按 [E] 释放群伤技能【裂地重锤】！普攻或技能砸 3 下可震晕普通敌人。"),
            ["obj_clear_ambush_t"] = ("OBJECTIVE · REPEL THE AMBUSH", "当前目标 · 击退围攻"),
            ["obj_clear_ambush_b"] = ("Defeat the 6 grandpas and 4 riot-shield guards blocking the street.",
                                      "击败拦路的 6 个保安大爷和 4 个持盾保安。"),
            ["pop_stunned"] = ("STUNNED!", "眩晕!"),
            ["pop_stun_immune"] = ("IMMUNE", "免疫"),
            ["skill_luo_name"] = ("EARTHSHATTER", "裂地重锤"),

            // V27 Post-Ambush Weapon/Magic Dialogue, Drops, Shop & Xia Wind
            ["dlg_post_ambush_1"] = ("Wait—where did you get that giant hammer? We both showed up empty-handed!",
                                     "对了，你手上这把大锤子哪来的？刚才咱俩明明是空手过来的。"),
            ["dlg_post_ambush_2"] = ("Picked it up on the way here. Feels pretty good in the hands.",
                                     "来的路上顺手捡的，挺趁手。"),
            ["dlg_post_ambush_3"] = ("So you found a hammer... what am I supposed to use? Just my bare fists?",
                                     "合着你捡了把大锤，那我用什么？光靠拳头砸吗？"),
            ["dlg_post_ambush_4"] = ("Those glowing stones on the ground look like magic crystals—pick them up, you can use magic, right?",
                                     "你看地上那些发亮的石头，好像是魔晶——收起来，你不是会用魔法吗？"),
            ["obj_pickup_crystals_t"] = ("OBJECTIVE · PICK UP CRYSTALS", "当前目标 · 拾取魔晶"),
            ["obj_pickup_crystals_b"] = ("Walk up to the glowing crystals and press [F] to collect ({0} / 100).",
                                         "走到地上发光的魔晶旁按 [F] 拾取（已收集 {0} / 100 魔晶）。"),
            ["obj_open_shop_t"] = ("OBJECTIVE · OPEN SHOP", "当前目标 · 打开商城"),
            ["obj_open_shop_b"] = ("Press [Alt] to show the mouse cursor, then click [Shop] at top-left.",
                                     "按 [Alt] 露出鼠标指针，点击左上角的【商城】按钮。"),
            ["obj_buy_xia_wind_t"] = ("OBJECTIVE · BUY MAGIC", "当前目标 · 购买魔法"),
            ["obj_buy_xia_wind_b"] = ("Spend 100 Magic Crystals to buy [Xia Weisong · Wind] in the Shop.",
                                      "在商城中花费 100 魔晶购买【夏威松 · 风】。"),
            ["prompt_pickup_crystal"] = ("Pick Up Crystal", "拾取 魔晶"),
            ["prompt_pickup_potion"] = ("Pick Up Potion", "拾取 药水"),
            ["pop_crystal_gain"] = ("+{0} CRYSTALS", "+{0} 魔晶"),
            ["pop_potion_gain"] = ("+{0} POTION", "+{0} 药水"),
            ["hud_shop"] = ("SHOP", "商城"),
            ["shop_title"] = ("SHOP", "商城"),
            ["shop_crystals_lbl"] = ("CRYSTALS", "魔晶"),
            ["shop_item_xia_wind_name"] = ("Xia Weisong · Wind", "夏威松 · 风"),
            ["shop_item_xia_wind_desc"] = ("Wind Support · Unlocks Xia's [Gale Tornado] [E] gathering skill & wind-gust strikes.",
                                           "风系辅助 · 解锁夏威松【疾风龙卷】[E] 技能聚怪与风压普攻，伤害低、控制为主。"),
            ["shop_btn_buy"] = ("100 Crystals · Buy", "100 魔晶 购买"),
            ["shop_btn_owned"] = ("OWNED", "已拥有"),
            ["shop_btn_not_enough"] = ("NEED 100 CRYSTALS", "魔晶不足"),
            ["call_shop_alt_hint"] = ("100 CRYSTALS READY · PRESS [Alt] & CLICK SHOP", "魔晶已满 100 · 按 [Alt] 露出鼠标点击左上角商城"),
            ["call_xia_wind_unlocked"] = ("UNLOCKED [XIA · WIND]! PRESS [E] AS XIA", "已解锁【夏威松 · 风】！切至夏威松按 [E] 释放疾风龙卷"),
            ["skill_xia_wind_name"] = ("GALE TORNADO", "疾风龙卷"),
            ["skill_xia_fist_name"] = ("FIST SHOCKWAVE", "重拳冲击"),

            // V28 Zhuo Jiabin, 3-Slot Team Setup, Forms, Wind Amp & Bleed
            ["hero_zhuo"] = ("ZHUO JIABIN", "卓佳滨"),
            ["form_luo_classic"] = ("Luo Xiang · Hammer", "罗想 · 锤"),
            ["form_xia_classic"] = ("Xia Weisong · Classic", "夏威松 · 经典"),
            ["form_xia_wind"] = ("Xia Weisong · Wind", "夏威松 · 风"),
            ["form_zhuo_ninja"] = ("Zhuo Jiabin · Ninja", "卓佳滨 · 忍者"),
            ["form_desc_luo_classic"] = ("Heavy Octagon Hammer · [E] Earthshatter AoE; hold [E] to charge for bonus damage and instant stun.",
                                         "八角重锤 · [E] 裂地重锤群伤，长按 [E] 蓄力，蓄满伤害大增并马上震晕敌人。"),
            ["form_desc_xia_classic"] = ("Fist Support · Slow heavy punches, 3rd hit knocks foes back; [E] fist shockwave. No wind.",
                                         "拳击辅助 · 普攻慢速重拳，第 3 下击退敌人；[E] 重拳冲击波。不会放风。"),
            ["form_desc_xia_wind"] = ("Ranged Wind Support · [E] Gale Tornado gathers foes; ALL hits grant +25% team dmg amp.",
                                      "远程风系辅助 · [E] 大龙卷持续聚怪；所有风系伤害附加全队 +25% 增伤。"),
            ["form_desc_zhuo_ninja"] = ("3rd hit throws Kunai · [E] Shuriken, recast blinks with path + AoE dmg; ALL hits Bleed.",
                                        "第 3 段普攻甩苦无 · [E] 飞镖二段瞬移沿途+范围伤害；所有伤害附加流血（不可叠加）。"),
            ["dlg_zhuo_join_1"] = ("Hold on! Don't attack—I'm here to help you guys!",
                                   "等一下，别动手！我是来帮你们的！"),
            ["dlg_zhuo_join_2"] = ("Wait, you're Zhuo Jiabin—another one of He Shangsheng's lackeys?",
                                   "等等，你是卓佳滨……你不是何尚聖的手下吗？"),
            ["dlg_zhuo_join_3"] = ("He treats me like dirt every single day. I'm done with him—let me fight alongside you.",
                                   "他对我也太差了，天天拿我当出气筒。我受够了，让我跟着你们一起干掉他吧。"),
            ["dlg_zhuo_join_4"] = ("I'm still skeptical, but having an extra fighter helps. Fine—welcome aboard.",
                                   "虽然还有点疑虑，但多一个人总归是好的。行，那就先信你一次。"),
            ["hud_team"] = ("TEAM", "配队"),
            ["team_title"] = ("PARTY SETUP", "配队"),
            ["team_subtitle"] = ("3 Slots · Same Character Can Only Deploy Once", "3 个上阵位置 · 同名角色只能上阵一个"),
            ["team_slot_lbl"] = ("SLOT {0}", "位置 {0}"),
            ["team_empty"] = ("EMPTY", "空位"),
            ["team_deployed"] = ("DEPLOYED", "已上阵"),
            ["team_locked"] = ("LOCKED", "未解锁"),
            ["team_click_assign"] = ("Select a form below to deploy", "点击下方角色形态上阵"),
            ["team_remove"] = ("REMOVE", "下阵"),
            ["team_err_same_name"] = ("Same character can only deploy once! Replace the current form first.",
                                      "同名角色只能上阵一个！请先替换或下阵该角色的当前形态。"),
            ["team_err_last_hero"] = ("At least 1 character must stay deployed.",
                                      "队伍中至少需要保留 1 名上阵角色。"),
            ["obj_team_setup_t"] = ("OBJECTIVE · PARTY SETUP", "当前目标 · 调整配队"),
            ["obj_team_setup_b"] = ("Press [Alt] and click [Team] at top-left. Replace Xia Classic with [Xia · Wind] and deploy [Zhuo · Ninja].",
                                    "按 [Alt] 露出鼠标点击左上角【配队】，将夏威松经典替换为【夏威松 · 风】，并将【卓佳滨 · 忍者】上阵。"),
            ["call_zhuo_joined"] = ("ZHUO JIABIN JOINED · PRESS [Alt] & OPEN [TEAM]", "卓佳滨加入队伍 · 按 [Alt] 点击左上角【配队】"),
            ["call_team_ready"] = ("TEAM READY · [1/2/3] OR [Tab] TO SWAP", "配队完成 · 按 [1/2/3] 或 [Tab] 随时切人"),
            ["pop_wind_amp"] = ("WIND +25%", "风蚀增伤"),
            ["pop_bleed"] = ("BLEED", "流血"),
            ["skill_zhuo_name"] = ("SHURIKEN BLINK", "忍镖瞬影"),
            ["skill_zhuo_recast"] = ("BLINK!", "瞬移!"),

            // V30 Update Announcement & Hot-Update System
            ["btn_notice"] = ("NOTICE / UPDATE", "公告 / 更新"),
            ["notice_title"] = ("UPDATE NOTICE & HOT-UPDATE", "更新公告与热更新"),
            ["btn_check_update"] = ("CHECK UPDATE", "检查更新"),
            ["btn_apply_hotpatch"] = ("DOWNLOAD PATCH", "下载并应用热更"),
            ["btn_download_client"] = ("DOWNLOAD CLIENT", "下载新版安装包"),
            ["notice_checking"] = ("Connecting to update server...", "正在连接服务器检查更新..."),
            ["notice_up_to_date"] = ("Already up to date", "当前已是最新版本"),
            ["notice_repo_unconfigured"] = ("Remote repo not configured yet. Showing built-in notes.", "未配置远程仓库，当前显示内置更新公告"),
            ["notice_offline"] = ("Cannot reach update server. Showing local notes.", "暂未连上更新服务器，已加载本地公告"),
            ["notice_hotpatch_avail"] = ("Hot-update pack r{0} ready — apply without reinstall.", "发现热更新内容包 r{0}，点击即可免重装更新"),
            ["notice_client_avail"] = ("New version v{0} available (current v{1}).", "发现新版本 v{0}（当前 v{1}），请下载新版"),
            ["notice_downloading"] = ("Downloading hot-update pack... {0}%", "正在下载热更包... {0}%"),
            ["notice_verifying"] = ("Verifying SHA-256 checksum...", "正在校验 SHA-256 完整性..."),
            ["notice_applied"] = ("Hot-update pack r{0} applied!", "热更新内容包 r{0} 已生效！"),
            ["notice_sha_fail"] = ("SHA-256 mismatch — hot-update cancelled.", "热更包校验失败（SHA-256 不匹配），已取消应用")
        };

        private static readonly Dictionary<string, (string en, string zh)> TouchTable =
            new Dictionary<string, (string en, string zh)>
        {
            ["cut_next"] = ("TAP TO CONTINUE", "点击屏幕继续"),
            ["dlg_skip"] = ("TAP OK", "点击继续"),
            ["dlg_tut_confirm"] = ("TAP TO CONTINUE", "点击屏幕确认继续"),
            ["dlg_gate_guard_tut"] = ("Wait—did you forget how to fight? Tap [ATK] to punch, and tap [DODGE] when he swings!",
                                      "他怎么突然动手了？你忘了怎么战斗了吗？点右下角【攻击】出拳，看他抬手就点【闪避】躲开！"),
            ["dlg_teach_potion"] = ("You're hurt, and bare fists can't get through that shield! Tap [HEAL] to drink a potion first!",
                                    "你血量不多了，赤手空拳打不动他的盾！先点右下角【喝药】回血！"),
            ["dlg_teach_swap"] = ("Good! Now tap [SWAP] to switch to me—my hammer will smash his shield apart!",
                                  "好，现在点右下角【换人】换我上！我的锤子能把他的盾砸碎！"),
            ["dlg_ambush_xia"] = ("Dummy, use your skill! Tap [SKILL] for an AoE hammer slam—3 hammer hits stun normal enemies!",
                                  "笨啊，用技能啊！点右下角【技能】释放群伤重锤，而且普攻和技能连砸三下还能把普通敌人震晕！"),
            ["tut_obj_approach_b"] = ("Drag the left joystick to the security booth on the right and ask the old guard to open the gate.",
                                      "拖动左下角摇杆走到右侧保安亭，找保安大爷问问能不能开门。"),
            ["tut_obj_grandpa_b"] = ("Tap [ATK] to punch. Tap [DODGE] when [!] appears overhead.",
                                     "点右下角【攻击】出拳，看到头顶 [!] 时点【闪避】躲开。"),
            ["tut_obj_potion_b"] = ("Tap the [HEAL] button at bottom-right to restore 40% HP.",
                                    "点右下角【喝药】按钮，回复 40% 生命值。"),
            ["tut_obj_swap_b"] = ("Tap [SWAP] or the portrait on the right to switch to Luo Xiang and smash the shield!",
                                  "点右下角【换人】或右侧头像切换罗想上场，用八角重锤砸碎防暴盾！"),
            ["tut_obj_break_b"] = ("Tap [ATK] to swing the hammer and drain the blue shield bar!",
                                   "点右下角【攻击】挥动八角重锤，打空持盾保安的蓝色盾条！"),
            ["tut_obj_finish_guard_b"] = ("Shield shattered! Keep tapping [ATK] to defeat him and open the gate.",
                                          "防暴盾已碎！继续点【攻击】击败保安打开大门。"),
            ["obj_use_luo_skill_b"] = ("Tap [SKILL] as Luo Xiang to cast Earthshatter Slam! 3 hammer hits stun normal enemies.",
                                       "操控罗想点右下角【技能】释放群伤【裂地重锤】！普攻或技能连砸 3 下可震晕普通敌人。"),
            ["obj_pickup_crystals_b"] = ("Walk up to the glowing crystals and tap [PICK] to collect ({0} / 100).",
                                         "走到地上发光的魔晶旁，点击【拾取】按钮收集（已收集 {0} / 100 魔晶）。"),
            ["obj_open_shop_b"] = ("Tap the [Shop] icon at top-left to open the Shop.",
                                   "直接点击左上角的【商城】图标打开商城。"),
            ["call_shop_alt_hint"] = ("100 CRYSTALS READY · TAP [SHOP] AT TOP-LEFT",
                                      "魔晶已满 100 · 点击左上角【商城】图标"),
            ["call_xia_wind_unlocked"] = ("UNLOCKED [XIA · WIND]! TAP [SKILL] AS XIA",
                                          "已解锁【夏威松 · 风】！切至夏威松点【技能】释放疾风龙卷"),
            ["obj_team_setup_b"] = ("Tap [Team] at top-left. Replace Xia Classic with [Xia · Wind] and deploy [Zhuo · Ninja].",
                                    "点击左上角【配队】图标，将夏威松经典替换为【夏威松 · 风】，并将【卓佳滨 · 忍者】上阵。"),
            ["call_zhuo_joined"] = ("ZHUO JIABIN JOINED · TAP [TEAM] AT TOP-LEFT",
                                    "卓佳滨加入队伍 · 点击左上角【配队】图标"),
            ["call_team_ready"] = ("TEAM READY · TAP PORTRAITS OR [SWAP] TO SWITCH",
                                   "配队完成 · 点击右侧头像或【换人】随时切人"),
            ["shop_item_xia_wind_desc"] = ("Wind Support · Unlocks Xia's [Gale Tornado] gathering skill & wind-gust strikes.",
                                           "风系辅助 · 解锁夏威松【疾风龙卷】技能聚怪与风压普攻，伤害低、控制为主。"),
            ["form_desc_luo_classic"] = ("Heavy Octagon Hammer · Hold [SKILL] to charge; full charge hits harder and instantly stuns.",
                                         "八角重锤 · 长按【技能】蓄力，蓄满伤害大增并马上震晕敌人。"),
            ["form_desc_xia_wind"] = ("Ranged Wind Support · Gale Tornado gathers foes; low damage, control first, +25% team amp.",
                                      "远程风系辅助 · 技能「疾风龙卷」持续聚怪，伤害低、控制为主，风系伤害附加全队 +25% 增伤。"),
            ["form_desc_zhuo_ninja"] = ("3rd hit throws Kunai · Tap [SKILL] again to blink to the shuriken; ALL hits Bleed.",
                                        "第 3 段普攻甩苦无 · 技能扔出大飞镖，再点【技能】瞬移过去；所有伤害附加流血（不可叠加）。")
        };

        public static string Get(string key)
        {
            if (IsTouchPromptMode && TouchTable.TryGetValue(key, out var tp))
                return IsZh ? tp.zh : tp.en;
            var ov = IsZh ? _hotZhOverrides : _hotEnOverrides;
            if (ov.TryGetValue(key, out string patched) && patched != null)
                return patched;
            if (Table.TryGetValue(key, out var pair))
                return IsZh ? pair.zh : pair.en;
            return key;
        }

        public static string WeaponName(WeaponId id, bool luoRageLocked = false)
        {
            if (luoRageLocked) return Get("wpn_rage_fists");
            return id switch
            {
                WeaponId.Hammer => Get("wpn_hammer"),
                WeaponId.Wrench => Get("wpn_wrench"),
                WeaponId.NailPistol => Get("wpn_pistol"),
                _ => Get("wpn_none")
            };
        }

        public static string HeroName(HeroId id, bool traitActive = false)
        {
            if (id == HeroId.Luo)
                return Get(traitActive ? "hero_luo_rage" : "hero_luo");
            if (id == HeroId.Zhuo)
                return Get("hero_zhuo");
            return Get(traitActive ? "hero_xia_over" : "hero_xia");
        }
    }
}
