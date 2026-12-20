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
            ["game_subtitle"] = ("CHAPTER 1: DUSK STREET BREAKTHROUGH", "第一章：暮色街区突围"),
            ["btn_start"] = ("NEW GAME", "开始新游戏"),
            ["btn_continue"] = ("CONTINUE", "继续闯关"),
            ["btn_lang"] = ("中文 / EN", "EN / 中文"),
            ["btn_touch_on"] = ("TOUCH PAD: ON", "触屏按键：开"),
            ["btn_touch_off"] = ("TOUCH PAD: OFF", "触屏按键：关"),
            ["btn_resume"] = ("RESUME", "继续游戏"),
            ["btn_restart"] = ("RESTART CHAPTER", "重新开始本章"),
            ["btn_respawn"] = ("RESPAWN AT BELL", "在铜铃架复活"),
            ["btn_quit"] = ("QUIT", "退出游戏"),

            ["hero_luo"] = ("LUO XIANG", "罗想"),
            ["hero_xia"] = ("XIA WEISONG", "夏威松"),

            ["wpn_none"] = ("BARE FISTS", "赤手空拳"),
            ["wpn_hammer"] = ("OCTAGON SLEDGE", "八角重锤"),
            ["wpn_wrench"] = ("PIPE WRENCH", "重型管钳"),
            ["wpn_pistol"] = ("NAIL PISTOL", "改装射钉枪"),

            ["boss_captain"] = ("CAPTAIN ZHAO · BELL ENFORCER", "受控巡防队长 · 铜铃镇守"),

            ["unlock_prefix"] = ("WEAPON UNLOCKED: ", "拾取解锁武器："),
            ["checkpoint_lit"] = ("BELL SHRINE ACTIVATED · PROGRESS SAVED", "铜铃架已共鸣 · 进度已保存"),

            ["call_parry"] = ("GOLD PARRY ASSIST!", "金闪招架支援！"),
            ["call_dodge"] = ("EXTREME DODGE · BULLET TIME!", "极限闪避 · 子弹时间！"),
            ["call_chain"] = ("CHAIN FINISHER!", "失衡连携追击！"),
            ["call_relay"] = ("DUAL RELAY ASSIST!", "双人合轴接力！"),
            ["call_slam"] = ("METEOR SLAM!", "重坠震地！"),
            ["call_shield_break"] = ("GUARD SHATTERED!", "防暴盾击碎！"),
            ["call_nail_blast"] = ("NAIL DETONATION · ARMOR SHATTER!", "爆钉穿甲 · 失衡引爆！"),
            ["call_bowling"] = ("BOWLING CRASH!", "保龄球连环撞击！"),
            ["call_wall_bounce"] = ("WALL BOUNCE!", "撞边反弹追击！"),
            ["call_hydrant"] = ("HYDRANT GEYSER LAUNCH!", "消防栓爆裂冲飞！"),
            ["call_powerbox"] = ("HIGH-VOLTAGE SHOCK!", "配电箱高压感电！"),
            ["call_scooter"] = ("SCOOTER RAM!", "电瓶车冲撞！"),
            ["call_boss_enter"] = ("ALERT: TRANCED PATROL CAPTAIN!", "警告：受控巡防队长拦路！"),
            ["call_trance_broken"] = ("BRONZE BELL SHATTERED · CITIZEN AWAKENED!", "铜铃破碎 · 居民恢复清醒！"),
            ["call_chain_prompt"] = ("TAB / SWAP: CHAIN!", "按 Tab / 换人：发动连携！"),

            ["hint_opening"] = ("Tap [J] Combo | Hold [J] Signature Skill | Attack + [Tab] Dual Relay Swap!",
                                "点按 [J] 连击 | 长按 [J] 武器招牌特技 | 出招中按 [Tab] 双人合轴接力！"),
            ["hint_pickup"] = ("Weapons start locked! Pick up glowing weapons; Luo & Xia wield every weapon differently!",
                               "开局无武器！拾取发光武器解锁，罗想与夏威松拿同一把武器招式截然不同！"),
            ["hint_parry"] = ("GOLD FLASH + [Tab] Parry!  Pin foes with Nail Pistol -> Smash with Melee for NAIL BLAST!",
                              "金光按 [Tab] 招架！先用射钉枪挂钉，再切近战/换人重击触发【爆钉穿甲】大爆炸！"),
            ["hint_hazards"] = ("Smash Fire Hydrants to launch foes, shock Power Boxes, or kick Scooters into crowds!",
                                "打爆消防栓冲飞敌人、击打配电箱范围感电，或一脚踹飞街边电瓶车撞翻一片！"),

            ["pause_title"] = ("PAUSED", "游戏暂停"),
            ["defeat_title"] = ("BOTH HEROES DOWN", "双人倒地"),
            ["victory_title"] = ("CHAPTER 1 CLEARED!", "第一章：暮色街区 突围成功！"),
            ["victory_desc"] = ("The Patrol Captain's bronze bell shattered! Citizens awaken as the path opens to the alley rooftops...",
                                "巡防队长胸前的铜铃已被击碎！街头居民恢复清醒，通往巷道天台与何岗村的道路已经打开……")
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
                return IsZh ? pair.zh : pair.en;
            return key;
        }

        public static string WeaponName(WeaponId id) => id switch
        {
            WeaponId.Hammer => Get("wpn_hammer"),
            WeaponId.Wrench => Get("wpn_wrench"),
            WeaponId.NailPistol => Get("wpn_pistol"),
            _ => Get("wpn_none")
        };

        public static string HeroName(HeroId id) =>
            id == HeroId.Luo ? Get("hero_luo") : Get("hero_xia");
    }
}
