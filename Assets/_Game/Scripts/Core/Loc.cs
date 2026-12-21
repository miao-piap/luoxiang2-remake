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

        public static bool IsZh => SaveService.Data.language == "zh";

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
            ["game_subtitle"] = ("CHAPTER 1: DUSK STREET BREAKTHROUGH (STAGES 1-1 ~ 1-3)", "第一章：暮色街区突围（1-1 新手关 ~ 1-3 决战吴书睿）"),
            ["btn_start"] = ("NEW GAME (1-1 TUTORIAL)", "开始新游戏（1-1 新手关）"),
            ["btn_continue"] = ("CONTINUE", "继续闯关"),
            ["btn_lang"] = ("中文 / EN", "EN / 中文"),
            ["btn_touch_on"] = ("TOUCH UI: ON", "触屏按键：开"),
            ["btn_touch_off"] = ("TOUCH UI: OFF", "触屏按键：关"),
            ["btn_resume"] = ("RESUME", "继续游戏"),
            ["btn_restart"] = ("RESTART CHAPTER 1", "重玩第一章"),
            ["btn_respawn"] = ("RETRY CURRENT STAGE", "重战当前小关"),
            ["btn_quit"] = ("QUIT", "退出游戏"),

            ["hero_luo"] = ("LUO XIANG (ORC)", "罗想 · 狂战兽人"),
            ["hero_luo_rage"] = ("LUO XIANG · RED-HOT BERSERK!", "罗想 · 红温爆衣狂暴！"),
            ["hero_xia"] = ("XIA WEISONG (DWARF)", "夏威松 · 符文矮人"),
            ["hero_xia_over"] = ("XIA WEISONG · FORGE OVERDRIVE!", "夏威松 · 锻炉肩炮过载！"),

            ["wpn_none"] = ("BARE FISTS", "赤手重拳"),
            ["wpn_rage_fists"] = ("RED-HOT SAVAGE FISTS [LOCKED]", "红温爆衣铁拳【形态锁定】"),
            ["wpn_hammer"] = ("OCTAGON SLEDGE", "八角重锤"),
            ["wpn_wrench"] = ("PIPE WRENCH", "重型管钳"),
            ["wpn_pistol"] = ("NAIL PISTOL", "改装射钉枪"),

            ["stage_1_1"] = ("STAGE 1-1 · DUSK ALLEY", "第 1-1 关 · 暮色街口"),
            ["stage_1_2"] = ("STAGE 1-2 · NEON NIGHT MARKET", "第 1-2 关 · 霓虹夜市"),
            ["stage_1_3"] = ("STAGE 1-3 · HEGANG PLAZA BOSS", "第 1-3 关 · 何岗广场"),

            ["boss_wushurui"] = ("WU SHURUI · TIEFLING LACKEY OF HE", "吴书睿 · 斯文败类提夫林（何氏走狗）"),
            ["boss_taunt_1"] = ("\"Pushing up glasses... Brute beasts belong under Master He's bell.\"", "“（推眼镜）粗鄙的兽人和矮子，也敢坏何大人的好事？”"),
            ["boss_taunt_2"] = ("\"Tch—my suit! Taste Tiefling Hellfire!\"", "“啧，弄脏我的西装了……尝尝提夫林的魔铃业火！”"),
            ["call_boss_summon"] = ("WU SHURUI: \"Guards! Deal with these pests!\"", "吴书睿：“保安！给我拦住这两个野蛮人！”"),
            ["call_go_next"] = ("AREA CLEAR · GO >>", "本波肃清 · 继续前进 >>"),
            ["dlg_open_luo"] = ("Hegang Village's patrols are out of control... Grab the Pipe Wrench ahead and clear the street!", "何岗村巡逻队全失控了……先去捡前面那把【重型管钳】，上下走位打通这条街！"),
            ["dlg_shield_warn"] = ("Riot shields bounce light hits! HOLD [J] to shatter it, or walk Up/Down [W/S] to flank behind!", "防暴盾会弹开平 A！【长按 J 蓄力】破盾，或者按 [W/S] 上下走位绕后打背！"),
            ["dlg_zone2_xia"] = ("Xia Weisong arriving! Press [Tab] to swap partners or PARRY incoming GOLD weapon glints!", "夏威松赶到汇合！已解锁【换人 Tab】与【金闪弹反】，小心夜市外卖的滚烫辣油！"),
            ["dlg_zone3_trait"] = ("We've reached Hegang Plaza! Combat now charges your Unique Form Gauge—stay sharp!", "抵达何岗广场！战斗开始积累专属【红温 / 锻炉】能量条，准备迎战吴书睿！"),
            ["dlg_parry_freeze_title"] = ("PERFECT PARRY WINDOW!", "金闪弹反教学！"),
            ["dlg_parry_freeze_body"] = ("Enemy attack glinted! Press [Tab / SWAP] now to PARRY & shatter poise, or [K] to dodge!", "敌人武器闪金光了！趁现在立刻按 [Tab/换人] 触发【弹反】，或按 [K] 闪避！"),
            ["dlg_skip"] = ("[Space] OK", "[空格] 继续"),
            ["pop_blocked"] = ("BLOCKED! HOLD [J]", "格挡！长按[J]破盾"),
            ["pop_shield_break"] = ("BREAK!", "破盾!"),
            ["pop_parry"] = ("PARRY!", "弹反!"),
            ["tut_card_0_t"] = ("LESSON 1 · MOVE & ARM UP", "新手课 1 · 移动与拾取"),
            ["tut_card_0_b"] = ("Move [A/D] or Joystick to pick up the Pipe Wrench ahead.", "按 [A/D] 或摇杆走过去拾取发光的【重型管钳】。"),
            ["tut_card_1_t"] = ("LESSON 2 · COMBO & RHYTHM", "新手课 2 · 基础连击"),
            ["tut_card_1_b"] = ("Defeat the Square-Dance Auntie with [J] attacks. Watch her attacks!", "用 [J] 击倒广场舞阿姨。注意观察她起手，别瞎按！"),
            ["tut_card_2_t"] = ("LESSON 3 · BREAK THE SHIELD", "新手课 3 · 蓄力破盾博弈"),
            ["tut_card_2_b"] = ("Flat [J] bounces off shields! HOLD [J] (0.3s) to shatter the Guard's riot shield!", "平 A 会被防暴盾弹刀反击！必须【长按 J】蓄力重击破盾！"),
            ["tut_card_3_t"] = ("LESSON 4 · PARRY & DODGE", "新手课 4 · 金闪弹反"),
            ["tut_card_3_b"] = ("When an enemy weapon glints GOLD, press [Tab] to Parry or [K] to Dodge!", "看到武器金光预警时，按 [Tab] 弹反或按 [K] 闪避！"),
            ["boss_intro_title"] = ("CHAPTER 1 BOSS · WU SHURUI", "第一章头目 · 吴书睿"),
            ["boss_intro_sub"] = ("TIEFLING LACKEY OF HE · LIGHT-ARMOR SUPER ENFORCER", "斯文败类提夫林 · 常驻轻击霸体"),

            ["tut_1_move_pickup"] = ("TUTORIAL 1/3: Move [A/D] or Joystick, Double-Jump [Space], and pick up the glowing Pipe Wrench!",
                                     "【新手引导 1/3】用 [A/D] 或摇杆移动，[空格] 二段跳，走过去拾取发光的【重型管钳】！"),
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

            // V12 Opening Cutscene & Hegang Village Gate Entrance
            ["btn_replay_intro"] = ("REPLAY INTRO", "重看开场剧情"),
            ["cut_skip"] = ("SKIP >>", "跳过剧情 >>"),
            ["cut_next"] = ("[Space / Click] NEXT", "[空格 / 点击] 继续"),
            ["cut_act_recap"] = ("RECAP · PART 1", "前情提要 · 第一部"),
            ["cut_act_opening"] = ("PROLOGUE · HOME", "开场 · 居家开黑"),
            ["cut_act_ch1"] = ("CHAPTER 1 · HEGANG GATE", "第一章 · 何岗村口"),
            ["spk_narrator"] = ("NARRATOR", "旁白"),
            ["spk_trickster"] = ("TRICKSTER GOD", "恶作剧之神（虚影）"),
            ["spk_guard"] = ("SECURITY GUARD", "保安大爷"),

            ["cut_line_0"] = ("Back in Part 1, Luo Xiang and Xia Weisong were bullied by He on a city bus—until a rift dragged them three years after He'd arrived.",
                              "前情提要：第一部里，罗想和夏威松在公交车上惨遭“何”霸凌；一阵异界裂隙突然将两人卷入——"),
            ["cut_line_1"] = ("They landed in He's tyrannical world as an Orc and a Dwarf, fighting past the evil Goblin Viceroy He... only to die the instant they won.",
                              "等他们落地，已是何穿越的三年后。何成了邪恶的哥布林总督，两人变成了兽人与矮人；拼死击败何，却瞬间被未知力量抹杀！"),
            ["cut_line_2"] = ("Again and again the world rewound like torn cards. Through countless deaths, they finally exposed the culprit behind the loop.",
                              "世界像被撕碎的卡牌一次次强行倒带。历经无数次死亡轮回，两人终于揪出了幕后黑手——"),
            ["cut_line_3"] = ("It was the Trickster God—trapping them in endless loops purely for laughs!",
                              "竟是把他们当成电子斗蛐蛐、纯粹为了找乐子的【恶作剧之神】！"),
            ["cut_line_4"] = ("After the N-th victory and N-th death, the Trickster God finally got bored... and flicked them straight back home.",
                              "第 N 次打爆何、又第 N 次重开之后，恶作剧之神终于玩腻了，打了个响指把他们放回了现实世界。"),

            ["cut_line_5"] = ("Peace at last! Back in their cozy apartment, Luo and Xia celebrate the ultimate reward: grinding Genshin Impact together.",
                              "总算熬出头了！回到现实世界的两人瘫在家里打《原神》，金光一闪——“稳了！这把十连绝对出金！”"),
            ["cut_line_6"] = ("Wait a second—why is the screen freezing?! And why did my hands just turn bright green—?!",
                              "“等等，怎么卡出雪花屏了？！我这双打手柄的手怎么又变绿了——？！”"),
            ["cut_line_7"] = ("\"Missed me, boys? Season 2 just booted up! Hope you saved some primogems for the rerun!\"",
                              "“嘿嘿，想我没呀？第二季开机啦！顺便提醒一句，这回可没有保底哦~”"),
            ["cut_line_8"] = ("\"You glitching floating bastard! Send us back—my controller! My noodle soup!\"",
                              "“你这只闪烁弹窗的贱鬼火！快把我们变回去——我刚捏爆的手柄！我的泡面啊！”"),
            ["cut_line_9"] = ("\"Boring world, boring lives! Come find me at Hegang Village if you want to return to normal. See ya!\"",
                              "“想变回人类？行啊，来【何岗村】找本神玩吧~ 村里大家可是热情得很呢，拜拜！”"),

            ["cut_line_10"] = ("Before the static cleared, dusk fell around them. Towering ahead stood Hegang Village—its iron entrance gate chained shut.",
                               "刺眼的雪花闪过，暮色骤然降临。一座被铁链死死锁住的【何岗村】大门，矗立在两人眼前。"),
            ["cut_line_11"] = ("Look—a Security Guard Grandpa is right by the booth. Let's go ask him to unlock the gate... wait, why are his eyes glowing?!",
                               "“门口站着位保安大爷，先去问问他能不能开门吧……不对，他眼睛怎么在发光？！”"),

            ["dlg_gate_arrive"] = ("The Hegang Village gate is locked tight! Walk up [D] and ask the Security Guard Grandpa to open it.",
                                   "何岗村大门紧闭！按 [D] 走过去，找保安大爷问问能不能开门。"),
            ["dlg_gate_guard_snap"] = ("\"INTRUDERS! STAY BACK—...Heg-gang... MUST OBEY...!!\"",
                                       "“何岗村……闲人免入！！（双目金光暴涨，举起防暴盾直接砸来！）”"),
            ["dlg_gate_guard_tut"] = ("His eyes are glazed over—the whole village is mind-controlled! Light hits bounce off shields: HOLD [J] to break it, or use [W/S] to flank behind!",
                                      "不好！他眼神不对劲，全村人都被控制了！正面盾牌会弹开平 A——【长按 J 蓄力】破盾，或按 [W/S] 上下绕后！"),
            ["dlg_gate_opened"] = ("\"Wh-what happened to me? The whole village lost its mind... Run! Grab the Pipe Wrench inside!\"",
                                   "“哎哟……我刚才怎么了？全村人都发疯了！大门给你们打开了，里面有把【重型管钳】，你们千万小心！”"),
            ["call_gate_open"] = ("HEGANG GATE OPENED · ADVANCE >>", "何岗村大门已开启 · 继续前进 >>"),
            ["call_gate_locked"] = ("GATE LOCKED · DEFEAT THE GUARD!", "大门紧闭 · 先制服失控保安！")
        };

        public static string Get(string key)
        {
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
            return Get(traitActive ? "hero_xia_over" : "hero_xia");
        }
    }
}
