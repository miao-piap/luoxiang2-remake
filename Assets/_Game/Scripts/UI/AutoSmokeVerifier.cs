using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V15 Automated Verification & Visual Proof Capture Suite:
    /// Verifies all 4 client directives end-to-end:
    /// 1) subStageText (第 1-1 关 · 暮色街口) permanently removed.
    /// 2) Extra combat mechanics & shared weapon pickups/slot disabled.
    /// 3) Nerfed short single-charge dodge (1 charge, ~0.13s, ~9.2 speed).
    /// 4) Exact Hegang Gate tutorial: Xia bare-handed -> Grandpa -> Shield Guard (100 Shield HP)
    ///    -> <=60% HP unlocks Potion (+40% HP) -> drink unlocks pure Swap -> Luo Hammer breaks shield -> Gate opens!
    /// </summary>
    public sealed class AutoSmokeVerifier : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        public GameFlowUiController flowUi;
        public TouchControlsView touchView;

        private readonly List<string> _results = new List<string>();
        private int _passCount;
        private int _failCount;
        private string _outDir;

        private void Start()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, "-luo2-verify");
            if (idx < 0) return;

            _outDir = (idx + 1 < args.Length && !args[idx + 1].StartsWith("-"))
                ? args[idx + 1]
                : Path.Combine(Application.dataPath, "../VerifyShotsV15");
            Directory.CreateDirectory(_outDir);

            StartCoroutine(RunVerificationRoutine());
        }

        private void AssertCheck(string name, bool condition, string detail = "")
        {
            if (condition) _passCount++;
            else _failCount++;
            string line = $"[{(condition ? "PASS" : "FAIL")}] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" ({detail})");
            _results.Add(line);
            Debug.Log(line);
        }

        private IEnumerator CapturePng(string filename)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                File.WriteAllBytes(Path.Combine(_outDir, filename), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        private static bool RaycastHitsTarget(RectTransform rt)
        {
            if (EventSystem.current == null || rt == null) return false;
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 center = new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[2].y) * 0.5f);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
            foreach (var h in hits)
                if (h.gameObject == rt.gameObject || h.gameObject.transform.IsChildOf(rt.transform))
                    return true;
            return false;
        }

        private IEnumerator RunVerificationRoutine()
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.4f);

            Loc.SetLanguage("zh");
            flowUi?.RefreshAllLabels();
            yield return new WaitForSecondsRealtime(0.20f);

            flowUi?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.35f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var cut = flowUi != null ? flowUi.openingCutscene : null;

            // Skip opening cutscene to reach Hegang Village Gate immediately
            if (cut != null && cut.IsPlaying)
                cut.SkipCutscene();
            yield return new WaitForSecondsRealtime(0.40f);

            // 1. Clean HUD & Zero Stage Banner / Weapon Slot / Pickups / Extra Bars
            bool noSubStage = hud == null || hud.subStageText == null || !hud.subStageText.gameObject.activeSelf;
            bool noWeaponSlot = hud == null || hud.weaponSlotRoot == null || !hud.weaponSlotRoot.activeSelf;
            bool noPickups = UnityEngine.Object.FindObjectsByType<WeaponPickup2D>(FindObjectsSortMode.None).Length == 0;
            bool noExtraBars = (hud.traitBarRoot == null || !hud.traitBarRoot.activeSelf)
                               && (hud.ultBarRoot == null || !hud.ultBarRoot.activeSelf)
                               && (hud.standbyPartnerRoot == null || !hud.standbyPartnerRoot.activeSelf)
                               && (hud.potionSlotRoot == null || !hud.potionSlotRoot.activeSelf);
            AssertCheck("V15 Stage Banner, Weapon Slot, Pickups & Extra Bars Removed",
                noSubStage && noWeaponSlot && noPickups && noExtraBars,
                $"noStage={noSubStage} noWpn={noWeaponSlot} noPick={noPickups} noExtra={noExtraBars}");

            // 2. Start outside gate as bare-handed Xia Weisong only (Swap & Potion locked!)
            bool startXiaClean = party != null && party.ActiveHeroId == HeroId.Xia
                                 && party.EffectiveWeapon == WeaponId.None
                                 && !party.PartnerSwapUnlocked && !party.PotionUnlocked
                                 && stage != null && stage.InExteriorGateZone
                                 && stage.TutorialPhase == GateTutorialPhase.ApproachGrandpa
                                 && stage.GateTutorialGuard != null && stage.GateTutorialGuard.IsPacifiedNpc;
            AssertCheck("V15 Starts Outside Gate as Bare-Handed Xia Only", startXiaClean,
                $"hero={party?.ActiveHeroId} wpn={party?.EffectiveWeapon} swap={party?.PartnerSwapUnlocked} pot={party?.PotionUnlocked} phase={stage?.TutorialPhase}");

            // 3. Nerfed Short Dodge Verification (1 charge, brief ~0.13s burst, ~9.2 speed)
            var active = party.ActiveHero;
            active.TeleportTo(new Vector3(-15.0f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            float dashStartX = active.transform.position.x;
            bool oneCharge = active.MaxDashCharges == 1 && active.DashCharges == 1
                             && active.dashDuration <= 0.14f && active.dashSpeed <= 9.5f;
            input.ScriptDash();
            yield return new WaitForSecondsRealtime(0.05f);
            int midDashCharges = active.DashCharges;
            yield return new WaitForSecondsRealtime(0.28f);
            float dashDist = Mathf.Abs(active.transform.position.x - dashStartX);
            AssertCheck("V15 Nerfed Short Dodge (1 charge, brief hop)",
                oneCharge && midDashCharges == 0 && dashDist >= 0.6f && dashDist <= 1.8f,
                $"max={active.MaxDashCharges} mid={midDashCharges} dur={active.dashDuration:F2} spd={active.dashSpeed:F1} dist={dashDist:F2}");

            // 4. Approach & wake GuardGrandpa -> Luo teaches [J] & [K] -> Capture v15_01
            active.TeleportTo(new Vector3(-9.4f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(2.0f); // let delayed Luo tutorial line display
            bool grandpaFightOk = stage.GateGuardTriggered && stage.TutorialPhase == GateTutorialPhase.FightGrandpa
                                  && stage.GateTutorialGuard != null && !stage.GateTutorialGuard.IsPacifiedNpc;
            AssertCheck("V15 Grandpa Encounter Triggers Fight & Tutorial Dialogue", grandpaFightOk,
                $"phase={stage.TutorialPhase} trig={stage.GateGuardTriggered}");
            yield return CapturePng("v15_01_xia_vs_grandpa.png");

            // 5. Defeat Grandpa -> Riot-Shield Guard spawns with 100 Shield HP (gate STILL locked!)
            if (stage.GateTutorialGuard != null)
                stage.GateTutorialGuard.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.45f);
            var sg = stage.TutorialShieldGuard;
            bool shieldSpawnOk = sg != null && sg.enemyId == EnemyId.Guard
                                 && Mathf.Approximately(sg.MaxShieldHp, 100f)
                                 && Mathf.Approximately(sg.ShieldHp, 100f)
                                 && !stage.IsEntranceGateOpen
                                 && stage.TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp;
            // Walk Xia right in front of Shield Guard & throw bare-handed punch -> verify 0 shield damage!
            active.TeleportTo(new Vector3(sg.transform.position.x - 1.35f, sg.transform.position.y, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.32f);
            bool xiaBlocked = sg != null && Mathf.Approximately(sg.ShieldHp, 100f);
            AssertCheck("V15 Shield Guard Spawns (100 Shield HP) & Blocks Bare-Handed Xia",
                shieldSpawnOk && xiaBlocked,
                $"spawn={shieldSpawnOk} shieldHp={(sg != null ? sg.ShieldHp : -1f):F0}/{(sg != null ? sg.MaxShieldHp : -1f):F0} open={stage.IsEntranceGateOpen}");
            yield return CapturePng("v15_02_xia_vs_shield_guard.png");

            // 6. Drop Xia to <= 60% HP -> Potion unlocks & Luo teaches [Q] Potion!
            // Simulate realistic incoming guard hits respecting hero invuln timer (4 hits of 24 = 96 -> XiaHp 84/180 = 46.7%)
            for (int i = 0; i < 4 && party.XiaHp > party.XiaMaxHp * 0.60f; i++)
            {
                party.ApplyHeroDamage(24f, -1, unblockable: false);
                yield return new WaitForSecondsRealtime(0.62f);
            }
            yield return new WaitForSecondsRealtime(0.25f);
            bool potionLessonOk = party.PotionUnlocked && !party.PartnerSwapUnlocked
                                  && party.XiaHp <= party.XiaMaxHp * 0.60f + 0.01f
                                  && party.XiaHp >= party.XiaMaxHp * 0.30f - 0.01f
                                  && stage.TutorialPhase == GateTutorialPhase.TeachPotion
                                  && hud.potionSlotRoot != null && hud.potionSlotRoot.activeSelf;
            AssertCheck("V15 Xia <=60% HP Unlocks Potion Tutorial & HUD Slot", potionLessonOk,
                $"hp={party.XiaHp:F0}/{party.XiaMaxHp:F0} potUnlocked={party.PotionUnlocked} swap={party.PartnerSwapUnlocked} phase={stage.TutorialPhase}");
            yield return CapturePng("v15_03_teach_potion.png");

            // 7. Drink Potion ([Q]) -> heals +40% Max HP (+72), decrements count, unlocks pure Swap!
            float hpBeforePot = party.XiaHp;
            input.ScriptHealPotion();
            yield return new WaitForSecondsRealtime(0.30f);
            float expectedHeal = Mathf.Min(party.XiaMaxHp, hpBeforePot + Mathf.RoundToInt(party.XiaMaxHp * 0.40f));
            bool potDrunkOk = Mathf.Abs(party.XiaHp - expectedHeal) <= 1.0f
                              && party.PotionCount == 2
                              && party.PartnerSwapUnlocked
                              && stage.TutorialPhase == GateTutorialPhase.TeachSwapAndBreakShield;
            AssertCheck("V15 Potion Heals +40% Max HP & Unlocks Pure Swap", potDrunkOk,
                $"hp={hpBeforePot:F0}->{party.XiaHp:F0} (exp {expectedHeal:F0}) count={party.PotionCount} swap={party.PartnerSwapUnlocked} phase={stage.TutorialPhase}");
            yield return CapturePng("v15_04_teach_swap.png");

            // 8. Pure Swap ([Tab]) -> Luo enters holding Hammer (NO assist attack) & breaks Shield HP!
            float shieldBeforeSwap = sg.ShieldHp;
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            bool swappedToLuoHammer = party.ActiveHeroId == HeroId.Luo
                                      && party.EffectiveWeapon == WeaponId.Hammer
                                      && Mathf.Approximately(sg.ShieldHp, shieldBeforeSwap);
            // Position Luo facing Guard and swing 3 normal hammer hits (35 + 35 + 45 >= 100!)
            party.ActiveHero.TeleportTo(new Vector3(sg.transform.position.x - 1.55f, sg.transform.position.y, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.08f);
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CapturePng("v15_05_luo_hammer_break_shield.png");
            yield return new WaitForSecondsRealtime(0.55f);
            float shieldAfter1 = sg.ShieldHp;
            bool hit1Drained = shieldAfter1 < 100f && shieldAfter1 > 0f;
            for (int k = 0; k < 3 && sg != null && sg.ShieldHp > 0f; k++)
            {
                party.ActiveHero.TeleportTo(new Vector3(sg.transform.position.x - 1.55f, sg.transform.position.y, 0f));
                party.ActiveHero.anim?.SetFacing(1);
                input.ScriptAttack();
                yield return new WaitForSecondsRealtime(0.75f);
            }
            bool shieldBrokenByHammer = sg != null && sg.ShieldHp <= 0f;
            AssertCheck("V15 Pure Swap to Luo Hammer Breaks Shield HP (NO Assist Attack)",
                swappedToLuoHammer && hit1Drained && shieldBrokenByHammer,
                $"luo={party.ActiveHeroId} wpn={party.EffectiveWeapon} sBefore={shieldBeforeSwap:F0} sAfter1={shieldAfter1:F0} sEnd={(sg != null ? sg.ShieldHp : -1f):F0}");

            // 9. Defeat Shield Guard -> Gate opens -> Fade into Interior Village with ZERO stage banner!
            if (sg != null && !sg.IsDead)
                sg.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.85f);
            bool gateOpened = stage.IsEntranceGateOpen && !stage.IsGateTutorialActive && stage.InExteriorGateZone;
            party.ActiveHero.TeleportTo(new Vector3(-3.3f, StreetBounds.DefaultLaneY, 0f));
            yield return new WaitForSecondsRealtime(1.10f);
            bool insideNoBanner = !stage.InExteriorGateZone && stage.CurrentSubStage == 1
                                  && (hud.subStageText == null || !hud.subStageText.gameObject.activeSelf)
                                  && (hud.weaponSlotRoot == null || !hud.weaponSlotRoot.activeSelf);
            AssertCheck("V15 Gate Opens & Fade Into Interior With ZERO Stage Banner",
                gateOpened && insideNoBanner,
                $"gateOpen={gateOpened} inExt={stage.InExteriorGateZone} sub={stage.CurrentSubStage} stageHidden={!hud.subStageText.gameObject.activeSelf}");
            yield return CapturePng("v15_06_inside_clean_no_stage_banner.png");

            // 10. Touch UI Raycasts (ATK, JUMP, DASH, SWAP, POTION, Joystick)
            party.UnlockAllForTest();
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;
            bool atkHit = touchView != null && touchView.attackPad != null && RaycastHitsTarget((RectTransform)touchView.attackPad.transform);
            bool jumpHit = touchView != null && touchView.jumpPad != null && RaycastHitsTarget((RectTransform)touchView.jumpPad.transform);
            bool dashHit = touchView != null && touchView.dashPad != null && RaycastHitsTarget((RectTransform)touchView.dashPad.transform);
            bool swapHit = touchView != null && touchView.swapPad != null && RaycastHitsTarget((RectTransform)touchView.swapPad.transform);
            bool potHit = touchView != null && touchView.potionPad != null && RaycastHitsTarget((RectTransform)touchView.potionPad.transform);
            bool joyHit = touchView != null && touchView.joystickZoneRect != null && RaycastHitsTarget(touchView.joystickZoneRect);
            AssertCheck("V15 Touch UI EventSystem Raycasts (ATK/JUMP/DASH/SWAP/POTION/JOY)",
                atkHit && jumpHit && dashHit && swapHit && potHit && joyHit,
                $"atk={atkHit} jmp={jumpHit} dsh={dashHit} swp={swapHit} pot={potHit} joy={joyHit}");
            touchView?.SetForceVisible(false);

            // 11. True 2.5D XY Movement & Y-Depth Sorting Check
            party.ResetForNewRun(new Vector3(3.5f, StreetBounds.DefaultLaneY, 0f));
            yield return null;
            float y0 = party.ActiveHero.transform.position.y;
            input.SetScriptMove(true, new Vector2(0.3f, 1f));
            yield return new WaitForSecondsRealtime(0.32f);
            float yUp = party.ActiveHero.transform.position.y;
            int sortUp = party.ActiveHero.anim.bodyRenderer.sortingOrder;
            input.SetScriptMove(true, new Vector2(0f, -1f));
            yield return new WaitForSecondsRealtime(0.45f);
            float yDown = party.ActiveHero.transform.position.y;
            int sortDown = party.ActiveHero.anim.bodyRenderer.sortingOrder;
            input.SetScriptMove(false, Vector2.zero);
            AssertCheck("V15 2.5D XY Movement & Y-Depth Sorting",
                (yUp - y0) >= 0.30f && (yUp - yDown) >= 0.55f && sortDown > sortUp,
                $"y={y0:F2}->{yUp:F2}->{yDown:F2} sort={sortUp}->{sortDown}");

            // Restore English default & fresh save
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V15 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v15_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
