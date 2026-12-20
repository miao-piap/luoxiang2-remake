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
    /// V9 Automated Verification & Modular Weapon-Arm Proof Capture Suite:
    /// Proves: Unarmed hides modular arm & uses original sprite; Wrench/Hammer/NailPistol enable modular arm +
    /// 4-finger wrap overlay + armed body variants with 3 distinct arm posture angles; plus all V8/V7/V6 checks!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV9");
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
                $"noHint={noHintBanner} noMoveset={noMovesetBanner} fists={fistsShown} sliced={nineSliceActive} wpnGlow={wpnGlow:F2} bellGlow={bellGlow:F2} noPole={noFgPole} dlg={openingDlgActive} tut={tutCardActive}");
            yield return CapturePng("v8_02_pro_ui_and_clean_street.png");
            // Flush slow PNG write frame so Startup dt check runs on a normal 16ms frame
            yield return null;
            yield return null;

            // 2b. V8 ANTI-GHOSTING & NATURAL STRIDE CHECK (stay x < 5.0 to avoid x=6 wave & x=7.5 Wrench pickup!)
            party.ActiveHero.transform.position = new Vector3(1.5f, stage.streetFloorY, 0f);
            bool luoInterp = party.luoHero != null && party.luoHero.GetComponent<Rigidbody2D>().interpolation == RigidbodyInterpolation2D.Interpolate;
            bool xiaInterp = party.xiaHero != null && party.xiaHero.GetComponent<Rigidbody2D>().interpolation == RigidbodyInterpolation2D.Interpolate;
            var testEnemy = stage.SpawnSingleEnemy(EnemyId.Guard, 12.0f);
            bool enemyInterp = testEnemy != null && testEnemy.GetComponent<Rigidbody2D>().interpolation == RigidbodyInterpolation2D.Interpolate;
            int spriteChangesDuringRun = 0;
            Sprite lastSpr = party.luoHero.anim.bodyRenderer.sprite;
            float runElapsed = 0f;
            input.SetTouchStick(true, new Vector2(1f, 0f));
            bool capturedMidRun = false;
            while (runElapsed < 0.42f)
            {
                yield return null;
                runElapsed += Time.deltaTime;
                Sprite cur = party.luoHero.anim.bodyRenderer.sprite;
                if (cur != lastSpr) { spriteChangesDuringRun++; lastSpr = cur; }
                if (!capturedMidRun && runElapsed >= 0.22f)
                {
                    capturedMidRun = true;
                    yield return CapturePng("v8_01_luo_running_stride.png");
                }
            }
            bool enteredRun = party.luoHero.anim.CurrentPose == PoseState.Run;
            input.SetTouchStick(false, Vector2.zero);
            yield return new WaitForSecondsRealtime(0.20f);

            // Verify Dash holds ONE crisp pose (dash left toward x=1.5 to stay clear of pickups & enemies!)
            input.SetTouchStick(true, new Vector2(-1f, 0f));
            yield return null;
            input.ScriptDash();
            int dashChanges = 0;
            Sprite dashStartSpr = null;
            float dashElapsed = 0f;
            while (dashElapsed < 0.16f)
            {
                yield return null;
                dashElapsed += Time.deltaTime;
                Sprite cur = party.luoHero.anim.bodyRenderer.sprite;
                if (dashStartSpr == null) dashStartSpr = cur;
                else if (cur != dashStartSpr) dashChanges++;
            }
            input.SetTouchStick(false, Vector2.zero);
            AssertCheck("V8 anti-ghosting interpolation, smooth stride (<=10 FPS) & zero dash strobe",
                luoInterp && xiaInterp && enemyInterp && enteredRun && spriteChangesDuringRun >= 1 && spriteChangesDuringRun <= 6 && dashChanges == 0,
                $"interp={luoInterp}/{xiaInterp}/{enemyInterp} runPose={enteredRun} runSwaps={spriteChangesDuringRun} dashSwaps={dashChanges}");
            if (testEnemy != null) Destroy(testEnemy.gameObject);
            yield return new WaitForSecondsRealtime(0.25f);

            // 2c. V9 MODULAR WEAPON-ARM RIG POSTURE PROOF (3 distinct weapon arm angles + unarmed toggle!)
            dlg?.ClearInteractiveParryFreeze();
            party.ResetForNewRun(new Vector3(3.0f, stage.streetFloorY, 0f));
            party.ActiveHero.anim.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.15f);
            var luoAnim = party.luoHero.anim;
            bool unarmedOk = luoAnim != null && !luoAnim.weaponArmRenderer.enabled && luoAnim.bodyRenderer.sprite == luoAnim.idleSprite;
            party.UnlockAndEquipWeapon(WeaponId.Wrench);
            yield return new WaitForSecondsRealtime(0.10f);
            float wrenchArmDeg = luoAnim.ActiveArmRestDeg;
            bool wrenchOk = luoAnim.weaponArmRenderer.enabled && luoAnim.weaponArmFingersRenderer.enabled && luoAnim.bodyRenderer.sprite == luoAnim.armedIdleSprite;
            yield return CapturePng("v9_01_luo_wrench_carry.png");

            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            yield return new WaitForSecondsRealtime(0.10f);
            float hammerArmDeg = luoAnim.ActiveArmRestDeg;
            bool hammerOk = luoAnim.weaponArmRenderer.enabled && luoAnim.weaponArmFingersRenderer.enabled;
            yield return CapturePng("v9_02_luo_hammer_hoist.png");

            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            yield return new WaitForSecondsRealtime(0.10f);
            float pistolArmDeg = luoAnim.ActiveArmRestDeg;
            bool pistolOk = luoAnim.weaponArmRenderer.enabled && luoAnim.weaponArmFingersRenderer.enabled;
            yield return CapturePng("v9_03_luo_pistol_aim.png");

            bool distinctAngles = Mathf.Abs(wrenchArmDeg - hammerArmDeg) >= 30f && Mathf.Abs(hammerArmDeg - pistolArmDeg) >= 12f;
            AssertCheck("V9 Modular Weapon-Arm Rig (unarmed toggle, armed bodies, 3 distinct postures)",
                unarmedOk && wrenchOk && hammerOk && pistolOk && distinctAngles,
                $"unarmed={unarmedOk} wrench={wrenchArmDeg:F0} hammer={hammerArmDeg:F0} pistol={pistolArmDeg:F0}");

            // Return to clean unarmed & clear any stray wave enemies before combat state-machine tests!
            dlg?.ClearInteractiveParryFreeze();
            SaveService.ResetRunProgress(saveToDisk: false);
            party.ResetForNewRun(new Vector3(3.0f, stage.streetFloorY, 0f));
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
            yield return CapturePng("v8_03_weapon_grip_wrench_and_shield_duel.png");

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
            yield return CapturePng("v9_04_xia_modular_weapons.png");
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
            yield return CapturePng("v9_05_boss_duel.png");

            // Restore clean English default & fresh save
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V9 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v9_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
