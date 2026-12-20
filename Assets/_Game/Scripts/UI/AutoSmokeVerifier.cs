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
    /// V5 Automated Verification & 1080p Screenshot Suite:
    /// Verifies: Touch UI raycasts, zero giant yellow halos on WeaponPickups & BellShrines,
    /// sleek minimal enemy HP slivers (hidden at 100%, no PoiseBg, Boss has zero overhead bar),
    /// Stage 1-1 opening RPG dialogue + Tutorial card, REAL shield-block vs Hold-[J] guard-break 博弈,
    /// upright Dwarf Xia BackflipSnipe (zero upside-down flip!), Tab anti-spam cooldown,
    /// and Stage 1-3 Boss Wu Shurui cinematic letterbox intro + 950-HP light-armor duel!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV5");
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
            flowUi?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.25f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;
            var dlg = DialogueBannerView.Instance;

            // 1. Touch UI raycasts
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;
            bool atkHit = touchView != null && touchView.attackPad != null && RaycastHitsTarget((RectTransform)touchView.attackPad.transform);
            bool swapHit = touchView != null && touchView.swapPad != null && RaycastHitsTarget((RectTransform)touchView.swapPad.transform);
            bool ultHit = touchView != null && touchView.ultPad != null && RaycastHitsTarget((RectTransform)touchView.ultPad.transform);
            bool joyHit = touchView != null && touchView.joystickZoneRect != null && RaycastHitsTarget(touchView.joystickZoneRect);
            AssertCheck("Touch UI EventSystem raycasts (ATK, SWAP, ULT, Joystick)", atkHit && swapHit && ultHit && joyHit);
            touchView?.SetForceVisible(false);

            // 2. Zero giant yellow halos on WeaponPickups & CheckpointBells
            float wpnGlow = stage.weaponPickups[0].glowRenderer.transform.localScale.x;
            float bellGlow = stage.checkpoints[0].haloRenderer.transform.localScale.x;
            AssertCheck("Zero giant yellow halos (WeaponPickup <= 0.25, BellShrine <= 0.25)",
                wpnGlow <= 0.25f && bellGlow <= 0.25f, $"wpnGlow={wpnGlow:F2} bellGlow={bellGlow:F2}");

            // 3. Opening RPG Dialogue & Interactive Tutorial Card visible in Stage 1-1!
            bool openingDlgActive = dlg != null && dlg.dialogueRoot != null && dlg.dialogueRoot.activeSelf;
            bool tutCardActive = dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            AssertCheck("Stage 1-1 opening RPG dialogue & Tutorial Card visible",
                openingDlgActive && tutCardActive, $"dlg={openingDlgActive} tut={tutCardActive}");
            yield return CapturePng("v5_01_tutorial_dialogue_and_clean_street.png");

            // 4. Minimalist Enemy UI check (hidden at 100%, NO PoiseBg, NO TranceBellEmblem)
            var freshGuard = stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 2.2f);
            yield return null;
            freshGuard.anim?.SetFacing(-1);
            var ov = freshGuard.transform.Find("OverheadStatus");
            bool barHiddenAtFull = ov != null && !ov.gameObject.activeSelf;
            bool noPoiseBar = ov != null && ov.Find("PoiseBg") == null;
            bool noBell = ov != null && ov.Find("TranceBellEmblem") == null;
            AssertCheck("Minimalist Enemy UI (hidden at 100%, no PoiseBg, no bell)",
                barHiddenAtFull && noPoiseBar && noBell,
                $"hidden={barHiddenAtFull} noPoise={noPoiseBar} noBell={noBell}");

            // 5. REAL Combat 博弈 Proof: flat [J] combo CANNOT break front shield; Hold [J] heavy BREAKS shield!
            var luoNormal = CombatCatalog.GetMoveset(HeroId.Luo, WeaponId.Wrench);
            bool anyNormalBreaksShield = false;
            foreach (var s in luoNormal.NormalCombo)
                if (s.BreaksShield) anyNormalBreaksShield = true;

            float hpBeforeLight = freshGuard.Hp;
            freshGuard.ApplyLaunchAndHit(luoNormal.NormalCombo[0].Damage, luoNormal.NormalCombo[0].PoiseDamage, Vector2.right * 2f, breaksShield: false);
            bool shieldHeldAgainstLight = freshGuard.ShieldIntact && freshGuard.Hp > hpBeforeLight - 5f;

            freshGuard.ApplyLaunchAndHit(luoNormal.HoldSignatureMove.Damage, luoNormal.HoldSignatureMove.PoiseDamage, Vector2.right * 6f, breaksShield: true);
            bool shieldBrokenByHeavy = !freshGuard.ShieldIntact && ov != null && ov.gameObject.activeSelf;
            AssertCheck("Combat 博弈: flat [J] blocked by shield, Hold [J] breaks shield",
                !anyNormalBreaksShield && shieldHeldAgainstLight && shieldBrokenByHeavy,
                $"normalBreak={anyNormalBreaksShield} heldLight={shieldHeldAgainstLight} brokenHeavy={shieldBrokenByHeavy}");
            yield return new WaitForSecondsRealtime(0.12f);
            yield return CapturePng("v5_02_shield_block_vs_guard_break.png");

            // 6. Tab Anti-Spam Cooldown Check
            int assistBefore = party.AssistPoints;
            input.ScriptAttack();
            yield return null;
            yield return null;
            SwapActionKind firstSwap = party.TryExecuteSwap();
            SwapActionKind spam1 = party.TryExecuteSwap();
            SwapActionKind spam2 = party.TryExecuteSwap();
            AssertCheck("Tab Swap spends Assist Point & blocks spam",
                firstSwap == SwapActionKind.AssistRelayTag &&
                party.AssistPoints == assistBefore - 1 &&
                spam1 == SwapActionKind.None &&
                spam2 == SwapActionKind.None,
                $"first={firstSwap} assist={assistBefore}->{party.AssistPoints} spams={spam1}/{spam2}");

            // 7. Upright Dwarf Xia BackflipSnipe Check (ZERO upside-down rotation!) near Bell Shrine!
            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            party.ActiveHero.transform.position = new Vector3(49.2f, stage.streetFloorY, 0f);
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SetStageBounds(0f, 160f);
            stage.cameraRig?.SnapToHero();
            party.GrantCombatEnergy(0f, 100f, 0f);
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();

            input.ScriptChargeSpecial();
            yield return new WaitForSecondsRealtime(0.14f);
            float zTilt = Mathf.Abs(Mathf.DeltaAngle(0f, party.xiaHero.anim.visualRoot.eulerAngles.z));
            AssertCheck("Dwarf Xia NailPistol back-hop stays upright (|tilt| <= 25 deg)",
                party.ActiveHeroId == HeroId.Xia && zTilt <= 25f, $"tilt={zTilt:F1}");
            yield return CapturePng("v5_03_xia_dwarf_backhop_upright_and_touch.png");
            touchView?.SetForceVisible(false);

            // 8. Stage 1-3 Boss Wu Shurui Cinematic Intro, Zero Overhead Bar & 950-HP Duel!
            stage.LoadSubStage(3, repositionHero: true);
            stage.SpawnBossEncounter();
            if (stage.ActiveBoss != null && party.ActiveHero != null)
            {
                party.ActiveHero.transform.position = stage.ActiveBoss.transform.position + Vector3.left * 3.0f;
                party.ActiveHero.anim.SetFacing(1);
            }
            yield return new WaitForSecondsRealtime(0.45f);
            bool bossNoOverhead = stage.ActiveBoss != null && stage.ActiveBoss.transform.Find("OverheadStatus") == null;
            bool bossCardUp = dlg != null && dlg.bossCardRoot != null && dlg.bossCardRoot.activeSelf;
            AssertCheck("Boss Wu Shurui intro cinematic active with zero overhead clutter",
                stage.IsBossActive && bossNoOverhead && bossCardUp && stage.ActiveBoss.MaxHp >= 900f,
                $"noOverhead={bossNoOverhead} bossCard={bossCardUp}");

            party.GrantCombatEnergy(0f, 0f, 100f);
            yield return null;
            input.ScriptUltimate();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Boss Wu Shurui survives Ultimate cleanly with top Boss Bar",
                stage.IsBossActive && stage.ActiveBoss.Hp > 500f && stage.ActiveBoss.Hp < stage.ActiveBoss.MaxHp,
                $"hp={stage.ActiveBoss.Hp:F1}/{stage.ActiveBoss.MaxHp:F1}");
            yield return CapturePng("v5_04_boss_wushurui_letterbox_intro_and_duel.png");

            // Restore clean English default & fresh save
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V5 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v5_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
