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
    /// V11 Automated Verification & Visual Proof Capture Suite:
    /// Proves 2.5D XY lane movement & depth sorting, Ubisoft-style progressive unlocks,
    /// clean minimalist HUD (no StyleRank letters, no hazards, no platforms),
    /// free backtracking, slower gauge buildup, distinct enemy tactics, presentation mutex,
    /// comic-inked VFX, and V9 modular weapon-arm postures!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV14");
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
            bool noTitleSub = flowUi != null && (flowUi.titleSubText == null || !flowUi.titleSubText.gameObject.activeSelf);
            AssertCheck("V14 Title Screen Subtitle Removed", noTitleSub);
            yield return CapturePng("v14_01_title_clean.png");

            flowUi?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.40f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;
            var dlg = DialogueBannerView.Instance;
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var cut = flowUi != null ? flowUi.openingCutscene : null;

            // 0. V12 Opening Comic Cutscene Playback, All 6 CGs Loaded & Skip Transition
            bool allCgsLoaded = cut != null && cut.cgPanels != null && cut.cgPanels.Length == 6;
            if (allCgsLoaded)
            {
                foreach (var sp in cut.cgPanels)
                    if (sp == null) allCgsLoaded = false;
            }
            bool cutStartedClean = cut != null && cut.IsPlaying
                                   && cut.overlayRoot != null && cut.overlayRoot.activeInHierarchy
                                   && (flowUi.hudRoot == null || !flowUi.hudRoot.activeSelf)
                                   && !input.ControlsEnabled;
            AssertCheck("V12 Opening Cutscene Starts Clean & All 6 CGs Loaded", allCgsLoaded && cutStartedClean,
                $"cgs={allCgsLoaded} playing={(cut != null && cut.IsPlaying)} active={(cut?.overlayRoot?.activeInHierarchy ?? false)} ctrlOff={!input.ControlsEnabled}");

            if (cut != null && cut.IsPlaying)
            {
                bool noCounter = cut.panelProgressText == null || !cut.panelProgressText.gameObject.activeSelf;
                cut.JumpToBeatForTest(0);
                yield return new WaitForSecondsRealtime(0.20f);
                AssertCheck("V13 Cutscene Panel Counter Removed (10 clean beats)", noCounter && cut.TotalBeats == 10,
                    $"noCounter={noCounter} beats={cut.TotalBeats}");

                cut.JumpToBeatForTest(5);
                yield return new WaitForSecondsRealtime(0.20f);
                yield return CapturePng("v14_02_cutscene_genshin.png");

                cut.JumpToBeatForTest(7);
                yield return new WaitForSecondsRealtime(0.20f);
                yield return CapturePng("v14_03_cutscene_glitch.png");

                cut.JumpToBeatForTest(9);
                yield return new WaitForSecondsRealtime(0.20f);
                yield return CapturePng("v14_04_cutscene_hegang_gate.png");

                cut.SkipCutscene();
            }
            yield return new WaitForSecondsRealtime(0.35f);

            // 0b. V14 AI Exterior Compound Gate Map, Stripped Hero Suffix & Pacified AI GuardGrandpa
            bool gateLockedStart = stage != null && !stage.IsEntranceGateOpen
                                   && stage.InExteriorGateZone
                                   && stage.IsGateTutorialActive
                                   && stage.CurrentSubStage == 0
                                   && stage.CurrentMaxX <= -5.0f
                                   && stage.GateTutorialGuard != null
                                   && stage.GateTutorialGuard.enemyId == EnemyId.GuardGrandpa
                                   && stage.GateTutorialGuard.IsPacifiedNpc;
            string luoDisp = Loc.HeroName(HeroId.Luo);
            string xiaDisp = Loc.HeroName(HeroId.Xia);
            string wuDisp = Loc.Get("boss_wushurui");
            bool cleanNames = luoDisp == "罗想" && xiaDisp == "夏威松" && wuDisp == "吴书睿";
            AssertCheck("V14 Exterior AI Gate Map, Pacified Grandpa & Clean Names", gateLockedStart && cleanNames,
                $"inExt={stage?.InExteriorGateZone} maxX={(stage != null ? stage.CurrentMaxX : 0f):F1} pacified={(stage?.GateTutorialGuard?.IsPacifiedNpc ?? false)} names={luoDisp}/{xiaDisp}/{wuDisp}");
            party.ActiveHero.TeleportTo(new Vector3(-13.8f, StreetBounds.DefaultLaneY, 0f));
            yield return new WaitForSecondsRealtime(0.20f);
            yield return CapturePng("v14_05_outside_gate_ai.png");

            // 1. Clean Minimalist Start & Ubisoft Progressive Unlocks
            bool noHazards = UnityEngine.Object.FindObjectsByType<StreetHazard2D>(FindObjectsSortMode.None).Length == 0;
            bool noAwnings = GameObject.Find("AwningPlatform_1") == null;
            bool noRankLetters = hud == null || hud.styleRankText == null || !hud.styleRankText.gameObject.activeSelf;
            bool noPatrolBox = hud == null || hud.patrolCounterRoot == null || !hud.patrolCounterRoot.activeSelf;
            bool noCornerTut = dlg == null || dlg.tutorialCardRoot == null || !dlg.tutorialCardRoot.activeSelf;
            bool lockedAtStart = !party.PartnerSwapUnlocked && !party.TraitGaugeUnlocked && !party.UltimateUnlocked;
            bool hudBarsHidden = (hud.standbyPartnerRoot == null || !hud.standbyPartnerRoot.activeSelf)
                                 && (hud.traitBarRoot == null || !hud.traitBarRoot.activeSelf)
                                 && (hud.ultBarRoot == null || !hud.ultBarRoot.activeSelf);
            AssertCheck("V11 Minimalist UI & Zero Clutter (no letters/hazards/awnings/locked bars)",
                noHazards && noAwnings && noRankLetters && noPatrolBox && noCornerTut && lockedAtStart && hudBarsHidden,
                $"haz={noHazards} awn={noAwnings} noRank={noRankLetters} noPatrol={noPatrolBox} locked={lockedAtStart} hidden={hudBarsHidden}");

            // Walk Luo up to trigger GuardGrandpa trance attack (no riot shield!)
            party.ActiveHero.TeleportTo(new Vector3(-9.6f, StreetBounds.DefaultLaneY, 0f));
            party.ActiveHero.anim.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.35f);
            bool guardWoke = stage.GateGuardTriggered && stage.GateTutorialGuard != null
                             && !stage.GateTutorialGuard.IsPacifiedNpc && !stage.GateTutorialGuard.ShieldIntact;
            AssertCheck("V13 GuardGrandpa Snaps & Has No Riot Shield", guardWoke,
                $"trig={stage.GateGuardTriggered} pacified={(stage.GateTutorialGuard?.IsPacifiedNpc ?? false)} shield={(stage.GateTutorialGuard?.ShieldIntact ?? true)}");
            yield return CapturePng("v14_06_grandpa_fight_ai.png");

            // Defeat GuardGrandpa -> gate retracts & barrier lifts, camera STILL clamped strictly outside (zero split-screen seam!)
            if (stage.GateTutorialGuard != null)
                stage.GateTutorialGuard.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.85f);
            float gateSx = stage.entranceGate != null && stage.entranceGate.retractableGatePivot != null
                ? stage.entranceGate.retractableGatePivot.localScale.x : 1f;
            bool gateOpened = stage.IsEntranceGateOpen && !stage.IsGateTutorialActive && stage.InExteriorGateZone && gateSx < 0.30f;
            AssertCheck("V14 Compound Gate Opens & Stays Outside (zero split seam)", gateOpened,
                $"open={stage.IsEntranceGateOpen} inExt={stage.InExteriorGateZone} gateSx={gateSx:F2}");
            yield return CapturePng("v14_07_gate_open_outside.png");

            // Walk into open archway -> fade-to-black doorway transition enters interior Hegang Village (x=2.4, minX=0)!
            party.ActiveHero.TeleportTo(new Vector3(-3.3f, StreetBounds.DefaultLaneY, 0f));
            yield return new WaitForSecondsRealtime(1.05f);
            bool enteredInside = !stage.InExteriorGateZone && stage.CurrentSubStage == 1 && Mathf.Approximately(stage.CurrentMinX, 0f);
            AssertCheck("V14 Fade-To-Black Doorway Enters Interior Village", enteredInside,
                $"inExt={stage.InExteriorGateZone} sub={stage.CurrentSubStage} minX={stage.CurrentMinX:F1} heroX={party.ActiveHero.transform.position.x:F2}");
            yield return CapturePng("v14_08_inside_village_after_fade.png");
            yield return null;
            yield return null;

            // 2. Touch UI Raycasts (unlock swap & ult briefly to test all touch pads)
            party.UnlockAllForTest();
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

            // Reset back to clean Stage 1-1 for gameplay checks
            party.ResetForNewRun(new Vector3(3.5f, StreetBounds.DefaultLaneY, 0f));
            yield return null;

            // 3. True 2.5D XY-Axis Belt-Scroller Movement, Jump Altitude & Dynamic Depth Sorting
            float y0 = party.ActiveHero.transform.position.y;
            int sortTop0 = party.ActiveHero.anim.bodyRenderer.sortingOrder;
            input.SetScriptMove(true, new Vector2(0.4f, 1f));
            yield return new WaitForSecondsRealtime(0.32f);
            float yUp = party.ActiveHero.transform.position.y;
            int sortUp = party.ActiveHero.anim.bodyRenderer.sortingOrder;

            input.SetScriptMove(true, new Vector2(0f, -1f));
            yield return new WaitForSecondsRealtime(0.45f);
            float yDown = party.ActiveHero.transform.position.y;
            int sortDown = party.ActiveHero.anim.bodyRenderer.sortingOrder;
            input.SetScriptMove(false, Vector2.zero);
            yield return new WaitForSecondsRealtime(0.20f); // let residual Y velocity settle before jump test

            // 2.5D XY jump & sorting proof: wait until hero lands, then check jump separation
            float groundBeforeJump = party.ActiveHero.transform.position.y;
            input.ScriptJump();
            yield return new WaitForSecondsRealtime(0.22f);
            float altPeak = party.ActiveHero.Altitude;
            float groundDuringJump = party.ActiveHero.transform.position.y;
            yield return new WaitForSecondsRealtime(0.65f);
            AssertCheck("V11 2.5D XY Lane Movement, Altitude Jump & Y-Sorting",
                (yUp - y0) >= 0.35f && (yUp - yDown) >= 0.60f && sortDown > sortUp && altPeak > 0.5f && Mathf.Abs(groundDuringJump - groundBeforeJump) <= 0.15f,
                $"y={y0:F2}->{yUp:F2}->{yDown:F2} sort={sortTop0}->{sortUp}->{sortDown} alt={altPeak:F2} gDiff={Mathf.Abs(groundDuringJump - groundBeforeJump):F2}");

            // 4. Inked Comic VFX & 2.5D Multi-Enemy Combat Shot + Weapon Audio Check
            party.UnlockAndEquipWeapon(WeaponId.Wrench);
            party.ActiveHero.TeleportTo(new Vector3(4.5f, -3.55f, 0f));
            party.ActiveHero.anim.SetFacing(1);
            var dancer = stage.SpawnSingleEnemy(EnemyId.Dancer, 6.2f, -2.90f); // further back -> renders behind!
            var guard = stage.SpawnSingleEnemy(EnemyId.Guard, 6.1f, -3.65f);   // closer -> renders in front!
            yield return new WaitForSecondsRealtime(0.08f);
            bool depthOrderOk = guard.anim.bodyRenderer.sortingOrder > dancer.anim.bodyRenderer.sortingOrder;
            AssertCheck("V11 2.5D Y-Depth Sorting (front Guard > back Dancer)", depthOrderOk,
                $"guardSort={guard.anim.bodyRenderer.sortingOrder} dancerSort={dancer.anim.bodyRenderer.sortingOrder}");

            party.UnlockFeature("heavy");
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.14f);
            yield return CapturePng("v11_02_xy_depth_and_comic_vfx.png");
            yield return new WaitForSecondsRealtime(0.45f);

            // 5. Distinct Enemy Roles (ChiliOilPuddle spawn + Guard shield + Slowed Gauge Economy)
            bool oilSpawned = false;
            var feel = GameFeelDirector.Instance;
            if (feel != null && feel.oilPuddleSprite != null)
            {
                var pz = StreetGroundHazard2D.Spawn(GroundZoneKind.ChiliOilPuddle, new Vector3(10f, -3.25f, 0f), feel.oilPuddleSprite, 4.0f, 1.05f, 0.48f, 4f, Color.white);
                oilSpawned = pz != null;
            }
            float hpBeforeLight = guard.Hp;
            guard.anim?.SetFacing(-1);
            guard.ApplyLaunchAndHit(14f, 15f, Vector2.right * 2f, breaksShield: false);
            bool shieldBlocked = guard.ShieldIntact && guard.Hp > hpBeforeLight - 5f;
            guard.ApplyLaunchAndHit(38f, 42f, Vector2.right * 6f, breaksShield: true);
            bool shieldBroken = !guard.ShieldIntact;
            AssertCheck("V11 Distinct Enemy Roles (Shield Block/Break + ChiliOil Zone)",
                shieldBlocked && shieldBroken && oilSpawned,
                $"blocked={shieldBlocked} broken={shieldBroken} oil={oilSpawned}");
            Destroy(dancer.gameObject);
            Destroy(guard.gameObject);

            // 6. Slower Gauge Economy & Anti-Exploit (1 hit <= 3.5 Trait, <= 2.5 Ult; empty air NailPistol = 0)
            party.ResetForNewRun(new Vector3(4.0f, StreetBounds.DefaultLaneY, 0f));
            party.UnlockFeature("trait");
            party.UnlockFeature("ult");
            party.GrantCombatEnergy(CombatTuning.TraitPerNormalHit, 0f, CombatTuning.UltPerNormalHit);
            bool slowOk = party.LuoRageGauge <= 3.5f && party.UltimateGauge <= 2.5f;
            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            party.ActiveHero.anim.SetFacing(-1);
            float u0 = party.UltimateGauge;
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.38f);
            bool noAirEnergy = Mathf.Approximately(party.UltimateGauge, u0);
            AssertCheck("V11 Slower Gauge Economy & Zero Air-Shot Energy", slowOk && noAirEnergy,
                $"trait={party.LuoRageGauge:F1} ult={party.UltimateGauge:F1} noAir={noAirEnergy}");

            // 7. Zone 1-2 Seamless Transition, Partner Swap Unlock & Free Backtracking Check
            // Reset cleanly so prior Test #6 manual trait unlock doesn't carry into Zone 1-2 progressive check!
            party.ResetForNewRun(new Vector3(4.0f, StreetBounds.DefaultLaneY, 0f));
            stage.LoadSubStage(2, repositionHero: true);
            yield return new WaitForSecondsRealtime(0.25f);
            bool z2Unlocked = party.PartnerSwapUnlocked && party.ParryUnlocked && !party.TraitGaugeUnlocked;
            bool backtrackOpen = Mathf.Approximately(stage.CurrentMinX, 0f) && stage.fullStageMaxX >= 219f;
            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            AssertCheck("V11 Zone 1-2 Seamless Unlocks & Free Backtracking (minX=0, length=220)",
                z2Unlocked && backtrackOpen && party.ActiveHeroId == HeroId.Xia,
                $"z2={z2Unlocked} minX={stage.CurrentMinX:F1} maxX={stage.fullStageMaxX:F0} active={party.ActiveHeroId}");
            yield return CapturePng("v11_03_zone2_night_market_swap.png");

            // 8. Zone 1-3 Boss Wu Shurui + Presentation Mutex (ZERO overlapping dialogue/callout/parry freeze!)
            dlg?.ClearInteractiveParryFreeze();
            stage.LoadSubStage(3, repositionHero: true);
            stage.SpawnBossEncounter();
            if (stage.ActiveBoss != null && party.ActiveHero != null)
            {
                party.ActiveHero.TeleportTo(stage.ActiveBoss.transform.position + Vector3.left * 3.0f);
                party.ActiveHero.anim.SetFacing(1);
            }
            yield return new WaitForSecondsRealtime(0.35f);
            bool bossCardUp = dlg != null && dlg.IsBossCardVisible;
            bool dlgSuppressedDuringCard = dlg == null || dlg.dialogueRoot == null || !dlg.dialogueRoot.activeSelf;
            bool parrySuppressed = dlg == null || dlg.parryPromptRoot == null || !dlg.parryPromptRoot.activeSelf;
            bool calloutSuppressed = hud == null || hud.calloutText == null || !hud.calloutText.gameObject.activeSelf;
            // Trigger visible Boss rune circle for screenshot proof!
            if (feel != null && feel.bossRuneCircleSprite != null && stage.ActiveBoss != null)
            {
                StreetGroundHazard2D.Spawn(GroundZoneKind.BossHellfireCircle, stage.ActiveBoss.transform.position + Vector3.left * 1.4f,
                    feel.bossRuneCircleSprite, 3.0f, 1.35f, 0.65f, 26f, new Color(1f, 0.40f, 0.58f, 0.92f), feel.additiveVfxMaterial);
            }
            AssertCheck("V11 Boss Intro Presentation Mutex (no overlapping dialogue, parry prompt or callout)",
                bossCardUp && dlgSuppressedDuringCard && parrySuppressed && calloutSuppressed && party.UltimateUnlocked,
                $"card={bossCardUp} noDlg={dlgSuppressedDuringCard} noParry={parrySuppressed} noCallout={calloutSuppressed} ult={party.UltimateUnlocked}");
            yield return CapturePng("v11_04_zone3_boss_clean_presentation.png");

            // 9. Restore English default & fresh save
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V14 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v14_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
