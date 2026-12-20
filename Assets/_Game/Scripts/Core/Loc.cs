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

            ["stage_1_1"] = ("STAGE 1-1 · STREET AWAKENING (BASIC TUTORIAL)", "第 1-1 关 · 街口苏醒（基础操作引导）"),
            ["stage_1_2"] = ("STAGE 1-2 · OLD BLOCK BRAWL (PARRY & HAZARDS)", "第 1-2 关 · 老街铺面（金闪招架与机关引导）"),
            ["stage_1_3"] = ("STAGE 1-3 · CROSSROADS BOSS: WU SHURUI", "第 1-3 关 · 十字街心（爆衣大招与小Boss吴书睿）"),

            ["boss_wushurui"] = ("WU SHURUI · TIEFLING LACKEY OF HE", "吴书睿 · 斯文败类提夫林（何氏走狗）"),
            ["boss_taunt_1"] = ("\"Pushing up glasses... Brute beasts belong under Master He's bell.\"", "“（推眼镜）粗鄙的兽人和矮子，也敢坏何大人的好事？”"),
            ["boss_taunt_2"] = ("\"Tch—my suit! Taste Tiefling Hellfire!\"", "“啧，弄脏我的西装了……尝尝提夫林的魔铃业火！”"),
            ["call_boss_summon"] = ("WU SHURUI: \"Guards! Deal with these pests!\"", "吴书睿：“保安！给我拦住这两个野蛮人！”"),
            ["call_go_next"] = ("AREA CLEAR · GO >>", "本波肃清 · 继续前进 >>"),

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
                                "提夫林走狗吴书睿眼镜碎裂、狼狈逃向巷道天台！下一章将解锁全新章节机制，继续杀向何岗村！")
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
