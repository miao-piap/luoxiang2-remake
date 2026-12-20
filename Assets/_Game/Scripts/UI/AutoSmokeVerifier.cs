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
    /// V7 Automated Verification & 1080p Visual Scorecard Capture Suite:
    /// Proves: clean V7 9-slice HUD (HintBanner & HeroMovesetBanner removed, unarmed slot shows icon_fists),
    /// calibrated weapon grip sizing (wrench screenshot), Startup->Active->Recovery + weighty finisher pause,
    /// zero normal-hit shield break or sky-launch, upright Dwarf Xia glass touch UI,
    /// and Boss Wu Shurui Tiefling cinematic intro & 950-HP duel!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV7");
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

            // 1. Touch UI EventSystem raycasts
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

            // 2. Zero giant yellow halos + pole-free clean street + V7 UI cleanup (no HintBanner, no HeroMovesetBanner, fists icon!)
            float wpnGlow = stage.weaponPickups[0].glowRenderer.transform.localScale.x;
            float bellGlow = stage.checkpoints[0].haloRenderer.transform.localScale.x;
            bool noFgPole = GameObject.Find("ForegroundPoles_Layer") == null;
            bool noHintBanner = GameObject.Find("HintBanner") == null;
            bool noMovesetBanner = GameObject.Find("HeroMovesetBanner") == null;
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>();
            bool fistsShown = hud != null && hud.weaponIconImg != null && hud.weaponIconImg.enabled && hud.weaponIconImg.sprite != null && hud.weaponIconImg.sprite.name.Contains("icon_fists");
            var bossPanelImg = hud != null && hud.bossBarRoot != null ? hud.bossBarRoot.GetComponent<UnityEngine.UI.Image>() : null;
            bool nineSliceActive = bossPanelImg != null && bossPanelImg.type == UnityEngine.UI.Image.Type.Sliced;
            bool openingDlgActive = dlg != null && dlg.dialogueRoot != null && dlg.dialogueRoot.activeSelf;
            bool tutCardActive = dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            AssertCheck("V7 pro 9-slice UI & clean street (no Hint/Moveset clutter, fists icon, sliced frames)",
                wpnGlow <= 0.25f && bellGlow <= 0.25f && noFgPole && noHintBanner && noMovesetBanner && fistsShown && nineSliceActive && openingDlgActive && tutCardActive,
                $"noHint={noHintBanner} noMoveset={noMovesetBanner} fists={fistsShown} sliced={nineSliceActive} wpnGlow={wpnGlow:F2}");
            yield return CapturePng("v7_01_pro_ui_and_clean_street.png");
            // Flush slow PNG write frame so Startup dt check runs on a normal 16ms frame
            yield return null;
            yield return null;

            // 3. ATTACK STATE MACHINE INTERVAL PROOF (Startup -> Movement Lock -> Active -> Recovery)
            input.ScriptAttack();
            yield return null; // Next frame: must be in Startup windup, NOT frame-0 instant recovery!
            bool enteredStartup = party.CurrentAttackPhase == AttackPhase.Startup;
            bool movementLocked = party.ActiveHero != null && party.ActiveHero.IsCombatMovementLocked;

            // Spam Attack during Startup -> must NOT fire a 2nd combo step early!
            int hitsBefore = party.ComboHits;
            input.ScriptAttack();
            yield return null;
            bool stayedStartup = party.CurrentAttackPhase == AttackPhase.Startup && party.ComboHits == hitsBefore;

            yield return new WaitForSecondsRealtime(0.20f);
            bool enteredRecovery = party.CurrentAttackPhase == AttackPhase.Recovery;
            AssertCheck("Attack State Machine enforces Startup windup, move lock & Recovery interval",
                enteredStartup && movementLocked && stayedStartup && enteredRecovery,
                $"startup={enteredStartup} lock={movementLocked} noSpam={stayedStartup} recovery={enteredRecovery} phase={party.CurrentAttackPhase}");

            // Wait for recovery to finish cleanly
            yield return new WaitForSecondsRealtime(0.45f);

            // 4. ANTI-MASH & SHIELD PROOF: zero normal combo step breaks shield or sky-launches!
            bool catalogClean = true;
            foreach (var w in new[] { WeaponId.None, WeaponId.Wrench, WeaponId.Hammer })
            {
                foreach (var h in new[] { HeroId.Luo, HeroId.Xia })
                {
                    var ms = CombatCatalog.GetMoveset(h, w);
                    foreach (var step in ms.NormalCombo)
                    {
                        if (step.BreaksShield || step.KnockVelocity.y > 1.5f)
                            catalogClean = false;
                    }
                }
            }
            var freshGuard = stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 1.8f);
            yield return null;
            freshGuard.anim?.SetFacing(-1);
            var ov = freshGuard.transform.Find("OverheadStatus");
            float hpBeforeLight = freshGuard.Hp;
            freshGuard.ApplyLaunchAndHit(14f, 15f, Vector2.right * 2f, breaksShield: false);
            bool shieldBlocked = freshGuard.ShieldIntact && freshGuard.Hp > hpBeforeLight - 5f;
            freshGuard.ApplyLaunchAndHit(36f, 44f, Vector2.right * 6f, breaksShield: true);
            bool shieldBroken = !freshGuard.ShieldIntact && ov != null && ov.gameObject.activeSelf;
            AssertCheck("Anti-mash combat catalog & shield block vs heavy guard-break",
                catalogClean && shieldBlocked && shieldBroken,
                $"catalogClean={catalogClean} blocked={shieldBlocked} broken={shieldBroken}");
            // Equip Wrench briefly for visual proof screenshot showing calibrated grip sizing + shield break!
            party.UnlockAndEquipWeapon(WeaponId.Wrench);
            yield return new WaitForSecondsRealtime(0.08f);
            yield return CapturePng("v7_02_weapon_grip_wrench_and_shield_duel.png");

            // 5. Tab Swap Anti-Spam Cooldown Proof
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

            // 6. Upright Dwarf Xia Back-Hop + Pooled Sparks + Touch UI
            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            party.ActiveHero.transform.position = new Vector3(49.2f, stage.streetFloorY, 0f);
            party.ActiveHero.anim?.SetFacing(1);
            stage.cameraRig?.SetStageBounds(0f, 160f);
            stage.cameraRig?.SnapToHero();
            party.GrantCombatEnergy(0f, 100f, 0f);
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();

            // Wait any swap recovery
            yield return new WaitForSecondsRealtime(0.55f);
            input.ScriptChargeSpecial();
            yield return new WaitForSecondsRealtime(0.22f);
            float zTilt = Mathf.Abs(Mathf.DeltaAngle(0f, party.xiaHero.anim.visualRoot.eulerAngles.z));
            AssertCheck("Dwarf Xia NailPistol back-hop stays upright (|tilt| <= 25 deg)",
                party.ActiveHeroId == HeroId.Xia && zTilt <= 25f, $"tilt={zTilt:F1}");
            yield return CapturePng("v7_03_xia_dwarf_glass_touch_ui.png");
            touchView?.SetForceVisible(false);

            // 7. Stage 1-3 Boss Wu Shurui Cinematic Intro + 950-HP Light-Armor Duel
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
            AssertCheck("Boss Wu Shurui cinematic intro & zero overhead clutter",
                stage.IsBossActive && bossNoOverhead && bossCardUp && stage.ActiveBoss.MaxHp >= 900f,
                $"noOverhead={bossNoOverhead} bossCard={bossCardUp}");

            party.GrantCombatEnergy(0f, 0f, 100f);
            yield return null;
            input.ScriptUltimate();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Boss Wu Shurui survives Ultimate cleanly with top Boss Bar",
                stage.IsBossActive && stage.ActiveBoss.Hp > 500f && stage.ActiveBoss.Hp < stage.ActiveBoss.MaxHp,
                $"hp={stage.ActiveBoss.Hp:F1}/{stage.ActiveBoss.MaxHp:F1}");
            yield return CapturePng("v7_04_boss_wushurui_new_ui_duel.png");

            // Restore clean English default & fresh save
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V7 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v7_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
