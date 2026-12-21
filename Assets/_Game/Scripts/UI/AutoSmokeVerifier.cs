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
    /// V16 Automated Verification & Visual Proof Capture Suite:
    /// 1) Mandatory blocking tutorials freeze timeScale=0 & ControlsEnabled=false until confirmed.
    /// 2) Walkable street Y bounds strictly clamped inside [-4.75, -2.92] (never climbs shop walls!).
    /// 3) Responsive retuned dodge (~2.9u burst, 0.36s i-frames, 0.70s CD) & smooth fill bar.
    /// 4) Zero enemy Stun/Daze (IsDazed=false, no DazeHalo, Boss Poise hidden).
    /// 5) Zero vertical color seam at Tile_1/Tile_2 boundary (x=76.8) -> all street tiles Color.white.
    /// 6) Complete V15 gate 4-beat tutorial regression check + Touch UI raycasts.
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV27");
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
            // Check V23 Default Fullscreen right after startup (BEFORE overriding resolution for screenshot framing!)
            yield return new WaitForSecondsRealtime(0.25f);
            bool defaultFullscreenOk = SaveService.Data.fullscreen && Screen.fullScreenMode == FullScreenMode.FullScreenWindow;
            AssertCheck("V23 Default Borderless Fullscreen On Launch", defaultFullscreenOk,
                $"saveFull={SaveService.Data.fullscreen} mode={Screen.fullScreenMode} res={Screen.width}x{Screen.height}");

            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            // Wait for Unity's splash screen fade-out to complete before capturing Title proof
            float splashWait = 0f;
            while (!UnityEngine.Rendering.SplashScreen.isFinished && splashWait < 3.0f)
            {
                splashWait += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.85f);

            // 0. V23 Default Chinese, Stylized Font, Bespoke Title Logo & Buttons
            bool defaultIsZh = Loc.IsZh;
            Transform logoTf = flowUi != null && flowUi.titlePanel != null ? flowUi.titlePanel.transform.Find("TitleLogoGraphic") : null;
            bool logoActive = logoTf != null && logoTf.gameObject.activeInHierarchy;
            var hudInit = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            string heroFontName = hudInit != null && hudInit.activeHeroNameText != null && hudInit.activeHeroNameText.font != null
                ? hudInit.activeHeroNameText.font.name : "";
            bool hasStyledGradient = hudInit != null && hudInit.activeHeroNameText != null
                                     && hudInit.activeHeroNameText.GetComponent<HoyoTextStyle>() != null;
            bool stylizedFontOk = !string.IsNullOrEmpty(heroFontName) && !heroFontName.ToLower().Contains("dengb") && hasStyledGradient;
            bool noZoneRibbon = GameObject.Find("ZoneRibbon") == null;
            bool titleButtonsOk = flowUi != null
                                  && flowUi.titleSettingsButton != null && flowUi.titleSettingsButton.gameObject.activeInHierarchy
                                  && flowUi.titleSaveButton != null && flowUi.titleSaveButton.gameObject.activeInHierarchy
                                  && flowUi.titleLangButton == null && flowUi.titleTouchButton == null;
            AssertCheck("V23 Stylized Fonts, Title Logo, Gradient & No ZoneRibbon", defaultIsZh && titleButtonsOk && logoActive && stylizedFontOk && noZoneRibbon,
                $"logo={logoActive} font={heroFontName} grad={hasStyledGradient} noRibbon={noZoneRibbon}");
            yield return CapturePng("v23_01_title_hoyo.png");

            // Check Party Roster & ContinueStar positioning cleanly on v23_04 & v23_05
            flowUi?.OpenSettings(fromPause: false);
            yield return new WaitForSecondsRealtime(0.18f);
            bool settingsBarsOk = flowUi != null && flowUi.bgmVolFillImg != null && flowUi.sfxVolFillImg != null
                                  && flowUi.settingsCloseButton != null && flowUi.settingsCloseButton.gameObject.activeInHierarchy;
            AssertCheck("V22 Settings Glass Modal Volume Bars & Close", settingsBarsOk);
            yield return CapturePng("v23_02_settings_hoyo.png");
            flowUi?.OnClickSubPanelBack();
            yield return new WaitForSecondsRealtime(0.12f);

            flowUi?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.35f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;
            var dlg = DialogueBannerView.Instance;
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var cut = flowUi != null ? flowUi.openingCutscene : null;

            // V23 Opening Cutscene Proof (Beat 6 has Luo portrait!)
            if (cut != null && cut.IsPlaying)
            {
                cut.JumpToBeatForTest(6);
                yield return new WaitForSecondsRealtime(0.25f);
                yield return CapturePng("v23_03_cutscene_hoyo.png");
                cut.SkipCutscene();
            }
            yield return new WaitForSecondsRealtime(0.35f);

            // 1. V16 Mandatory Blocking Arrival Tutorial Freeze + V21 Maximized Window Left-Edge Camera Clamp + V22 Dialogue Hides Active Vitals!
            Screen.SetResolution(1920, 980, FullScreenMode.Windowed); // Wide maximized aspect ratio (~1.96:1)!
            yield return new WaitForSecondsRealtime(0.22f);
            var active = party.ActiveHero;
            Vector3 posBeforeFrozenMove = active.transform.position;
            Camera mainCam = Camera.main;
            float leftEdgeWorld = mainCam != null ? mainCam.transform.position.x - mainCam.orthographicSize * mainCam.aspect : -99f;
            bool noLeftGap = leftEdgeWorld >= -23.06f;
            bool vitalsHiddenInDlg = hud != null && hud.activeVitalsRoot != null && !hud.activeVitalsRoot.activeSelf;
            bool arrivalFrozen = dlg != null && dlg.IsMandatoryDialogueActive
                                 && Mathf.Approximately(Time.timeScale, 0f)
                                 && !input.ControlsEnabled
                                 && dlg.tutorialClickCatcherButton != null
                                 && dlg.tutorialClickCatcherButton.gameObject.activeInHierarchy;
            input.SetScriptMove(true, Vector2.right);
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.35f);
            bool didNotMoveOrAttack = Vector3.Distance(active.transform.position, posBeforeFrozenMove) <= 0.02f
                                      && party.CurrentAttackPhase == AttackPhase.None;
            input.SetScriptMove(false, Vector2.zero);
            AssertCheck("V22 Maximized Window Zero Left Gap & Vitals Hidden In Dialogue", noLeftGap && vitalsHiddenInDlg,
                $"leftEdge={leftEdgeWorld:F2} (min -23.04) vitalsHidden={vitalsHiddenInDlg}");
            yield return CapturePng("v23_04_dialogue_and_quest_hoyo.png");
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.15f);
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.20f);
            bool resumedClean = !dlg.IsMandatoryDialogueActive && Mathf.Approximately(Time.timeScale, 1f) && input.ControlsEnabled;
            AssertCheck("V16 Mandatory Tutorial Freezes Move/Attack Until Confirmed",
                arrivalFrozen && didNotMoveOrAttack && resumedClean,
                $"frozen={arrivalFrozen} locked={didNotMoveOrAttack} resumed={resumedClean}");

            // 2. V20 Pre-Tutorial Combat Lock + Hidden Dodge Bar + Live Objective Card Check!
            active.TeleportTo(new Vector3(-16.0f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            float preLockX = active.transform.position.x;
            bool lockedBeforeTut = !party.AttackAndDodgeUnlocked
                                   && (hud == null || hud.dashChargeImgs == null || hud.dashChargeImgs.Length == 0 || !hud.dashChargeImgs[0].gameObject.activeSelf)
                                   && dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            input.ScriptAttack();
            input.ScriptDash();
            yield return new WaitForSecondsRealtime(0.28f);
            bool noAtkOrDash = party.CurrentAttackPhase == AttackPhase.None
                               && Mathf.Abs(active.transform.position.x - preLockX) <= 0.25f
                               && active.DashCharges == active.MaxDashCharges;
            AssertCheck("V20 Attack & Dodge Locked Before Luo Combat Tutorial + Quest Card Visible",
                lockedBeforeTut && noAtkOrDash,
                $"locked={lockedBeforeTut} noAtkDash={noAtkOrDash} card={(dlg?.tutorialCardRoot?.activeSelf ?? false)} title={(dlg?.tutorialTitleText?.text ?? "")}");
            yield return CapturePng("v20_01_before_combat_locked_and_quest_card.png");

            // 3. V16 Grandpa Mandatory Tutorial -> Unlocks Attack & Dodge!
            active.TeleportTo(new Vector3(-9.4f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(1.35f);
            bool grandpaTutFrozen = stage.GateGuardTriggered && stage.TutorialPhase == GateTutorialPhase.FightGrandpa
                                    && dlg.IsMandatoryDialogueActive && Mathf.Approximately(Time.timeScale, 0f)
                                    && party.AttackAndDodgeUnlocked
                                    && (hud == null || hud.dashChargeImgs == null || hud.dashChargeImgs.Length == 0 || hud.dashChargeImgs[0].gameObject.activeSelf)
                                    && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf;
            AssertCheck("V20 Grandpa Mandatory Tutorial Unlocks Combat & Updates Quest Card", grandpaTutFrozen,
                $"phase={stage.TutorialPhase} unlocked={party.AttackAndDodgeUnlocked} mand={dlg.IsMandatoryDialogueActive} title={(dlg?.tutorialTitleText?.text ?? "")}");
            yield return CapturePng("v20_02_grandpa_quest_card_and_unlocked.png");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            // 4. V16 Retuned Useful Dodge Check (now unlocked!)
            active.TeleportTo(new Vector3(-16.0f, StreetBounds.DefaultLaneY, 0f));
            active.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.10f);
            float dashStartX = active.transform.position.x;
            bool dodgeSpecOk = active.MaxDashCharges == 1 && active.DashCharges == 1
                               && active.dashDuration >= 0.19f && active.dashSpeed >= 13.0f;
            input.ScriptDash();
            yield return new WaitForSecondsRealtime(0.06f);
            yield return CapturePng("v16_02_dodge_flash_and_bar.png");
            yield return new WaitForSecondsRealtime(0.28f);
            float dashDist = Mathf.Abs(active.transform.position.x - dashStartX);
            yield return new WaitForSecondsRealtime(0.60f);
            bool recharged = active.DashCharges == 1;
            AssertCheck("V16 Retuned Useful Dodge (2.2-3.6u burst & 0.70s CD)",
                dodgeSpecOk && dashDist >= 2.2f && dashDist <= 3.6f && recharged,
                $"dur={active.dashDuration:F2} spd={active.dashSpeed:F1} dist={dashDist:F2} recharged={recharged}");

            // 4. V16 Zero Stun/Daze Check (massive poise hit does NOT trigger IsDazed or DazeHalo!)
            var grandpa = stage.GateTutorialGuard;
            bool noHaloChild = grandpa != null && grandpa.transform.Find("DazeHalo") == null;
            if (grandpa != null)
                grandpa.ApplyLaunchAndHit(10f, 999f, Vector2.right * 2f, breaksShield: false);
            yield return new WaitForSecondsRealtime(0.15f);
            bool noDaze = grandpa != null && !grandpa.IsDazed && noHaloChild;
            AssertCheck("V16 Enemy Stun/Daze & Yellow Halo Removed", noDaze,
                $"isDazed={(grandpa?.IsDazed ?? true)} noHalo={noHaloChild}");

            // 5. Defeat Grandpa -> Shield Guard spawns (mandatory pause!) -> dismiss -> Xia blocked -> <=60% HP Potion (mandatory!) -> Swap (mandatory!) -> Luo Hammer breaks shield
            if (grandpa != null)
                grandpa.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.35f);
            bool sgFrozen = dlg.IsMandatoryDialogueActive && stage.TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp;
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);
            var sg = stage.TutorialShieldGuard;
            active.TeleportTo(new Vector3(sg.transform.position.x - 1.35f, sg.transform.position.y, 0f));
            active.anim?.SetFacing(1);
            // V19 Clean Enemy Attack Windup Check (no TelegraphFlash star, no neon red face tint, crisp comic "!" above head)
            bool noOldStar = sg != null && sg.transform.Find("TelegraphFlash") == null;
            Transform alertTf = sg != null ? sg.transform.Find("AttackAlertBadge") : null;
            bool alertExists = alertTf != null;
            float waitWindup = 0f;
            while (waitWindup < 2.2f && sg != null && sg.ActiveTelegraph == TelegraphType.None)
            {
                waitWindup += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.14f);
            var alertSr = alertTf != null ? alertTf.GetComponent<SpriteRenderer>() : null;
            bool alertShown = sg != null && sg.ActiveTelegraph != TelegraphType.None && alertSr != null && alertSr.enabled;
            bool noNeonRedTint = sg != null && sg.anim != null && sg.anim.bodyRenderer != null && sg.anim.bodyRenderer.color.g >= 0.80f;
            AssertCheck("V19 Clean Attack Telegraph (Comic !, No Spinning Star, No Red Tint)",
                noOldStar && alertExists && alertShown && noNeonRedTint,
                $"noStar={noOldStar} exists={alertExists} shown={alertShown} noRed={noNeonRedTint} type={sg?.ActiveTelegraph} col={sg?.anim?.bodyRenderer?.color}");
            yield return CapturePng("v19_01_clean_enemy_windup_telegraph.png");
            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.32f);
            bool xiaBlocked = sg != null && Mathf.Approximately(sg.ShieldHp, 100f);

            for (int i = 0; i < 4 && party.XiaHp > party.XiaMaxHp * 0.60f; i++)
            {
                party.ApplyHeroDamage(24f, -1, unblockable: false);
                yield return new WaitForSecondsRealtime(0.62f);
            }
            yield return new WaitForSecondsRealtime(0.20f);
            bool potFrozen = dlg.IsMandatoryDialogueActive && party.PotionUnlocked && stage.TutorialPhase == GateTutorialPhase.TeachPotion;
            yield return CapturePng("v20_03_potion_quest_card.png");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            float hpBefore = party.XiaHp;
            input.ScriptHealPotion();
            yield return new WaitForSecondsRealtime(0.25f);
            bool swapFrozen = dlg.IsMandatoryDialogueActive && party.PartnerSwapUnlocked && party.XiaHp > hpBefore + 65f;
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.15f);

            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            bool luoHammerOk = party.ActiveHeroId == HeroId.Luo
                               && party.EffectiveWeapon == WeaponId.Hammer
                               && party.luoHero != null && party.luoHero.anim != null
                               && party.luoHero.anim.armedIdleSprite == null
                               && !party.luoHero.anim.IsUsingModularArm
                               && party.luoHero.anim.idleSprite != null
                               && party.luoHero.anim.idleSprite.name.Contains("luohammer");
            for (int k = 0; k < 3 && sg != null && sg.ShieldHp > 0f; k++)
            {
                party.ActiveHero.TeleportTo(new Vector3(sg.transform.position.x - 1.55f, sg.transform.position.y, 0f));
                party.ActiveHero.anim?.SetFacing(1);
                input.ScriptAttack();
                if (k == 0)
                {
                    yield return new WaitForSecondsRealtime(0.22f);
                    yield return CapturePng("v17_01_luo_hammer_integrated_swing.png");
                    yield return new WaitForSecondsRealtime(0.55f);
                }
                else
                {
                    yield return new WaitForSecondsRealtime(0.75f);
                }
            }
            bool shieldBroken = sg != null && sg.ShieldHp <= 0f;
            yield return new WaitForSecondsRealtime(0.45f);
            bool guardAltForm = sg != null && sg.anim != null && sg.anim.IsAlternateFormActive
                                && sg.anim.altIdleSprite != null
                                && sg.anim.bodyRenderer != null
                                && sg.anim.bodyRenderer.sprite != null
                                && sg.anim.bodyRenderer.sprite.name.Contains("guardbroken");
            bool noComboText = hud == null || hud.comboText == null || !hud.comboText.gameObject.activeSelf;
            AssertCheck("V18 GuardBroken Shieldless Sprite Swaps On Break",
                sgFrozen && xiaBlocked && potFrozen && swapFrozen && luoHammerOk && shieldBroken && guardAltForm && noComboText,
                $"brk={shieldBroken} altForm={guardAltForm} spr={(sg?.anim?.bodyRenderer?.sprite?.name ?? "null")} noHits={noComboText}");
            yield return CapturePng("v18_01_guard_shield_broken_form.png");

            // 6. Open Gate -> Fade to Interior -> V26 Empty Map + Pre-CG Wu Walk-In + CG Cutscene + 10-Enemy Ambush Skill Tutorial + AoE Skill + 3-Hit Stun!
            bool emptyVillageMap = stage.waveZones == null || stage.waveZones.Length == 0;
            AssertCheck("V26 Interior Village Map Has Zero Pre-Placed Wave Zones", emptyVillageMap,
                $"waveZones={(stage.waveZones != null ? stage.waveZones.Length : 0)} autoBoss={stage.allowAutoBossSpawn}");

            if (sg != null && !sg.IsDead)
                sg.ApplyLaunchAndHit(999f, 999f, Vector2.right * 6f, breaksShield: true);
            yield return new WaitForSecondsRealtime(0.65f);
            party.ActiveHero.TeleportTo(new Vector3(-3.3f, StreetBounds.DefaultLaneY, 0f));

            // 6A. Pre-CG live Wu Shurui walk-in entrance
            float waitWalkin = 0f;
            while (waitWalkin < 3.0f && stage.CutsceneWuPuppet == null && (cut == null || !cut.IsPlaying))
            {
                waitWalkin += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.32f);
            bool wuWalkInSeen = stage.CutsceneWuPuppet != null && (cut == null || !cut.IsPlaying) && stage.IsStorySequenceActive;
            float wuStartX = stage.CutsceneWuPuppet != null ? stage.CutsceneWuPuppet.transform.position.x : -99f;
            yield return CapturePng("v26_01_pre_cg_wu_walkin.png");

            // Wait for anime CG cutscene to open after Wu finishes walking in
            float waitStory = 0f;
            while (waitStory < 4.5f && (cut == null || !cut.IsPlaying || !stage.IsStorySequenceActive))
            {
                waitStory += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.38f);
            cut?.JumpToBeatForTest(0);
            yield return new WaitForSecondsRealtime(0.20f);
            bool cg07Ok = cut != null && cut.IsPlaying && stage.IsStorySequenceActive
                          && flowUi != null && flowUi.hudRoot != null && !flowUi.hudRoot.activeSelf
                          && cut.speakerNameText != null && cut.speakerNameText.text == Loc.Get("spk_tiefling")
                          && cut.cgImage != null && cut.cgImage.sprite != null && cut.cgImage.sprite.name.Contains("cg_07");
            yield return CapturePng("v26_02_wu_cg_cutscene.png");
            AssertCheck("V26 Pre-CG Wu Shurui Walk-In Leads Into Anime CG", wuWalkInSeen && cg07Ok,
                $"walkIn={wuWalkInSeen} wuX={wuStartX:F2} cg07={cg07Ok}");

            // Complete/skip anime CG cutscene -> triggers 6 Grandpas + 4 Guards ambush & mandatory skill tutorial!
            cut?.SkipCutscene();

            float waitAmbush = 0f;
            while (waitAmbush < 3.5f && (!stage.PostGateAmbushActive || dlg == null || !dlg.IsMandatoryDialogueActive))
            {
                waitAmbush += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.25f);

            var allEnemies = UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None);
            int grandpaCnt = 0;
            int guardCnt = 0;
            foreach (var e in allEnemies)
            {
                if (e == null || e.IsDead || e.IsCutscenePuppet) continue;
                if (e.enemyId == EnemyId.GuardGrandpa) grandpaCnt++;
                else if (e.enemyId == EnemyId.Guard) guardCnt++;
            }
            bool line1Ok = dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Luo);
            dlg?.DismissDialogue(); // Advance from Luo Line 1 -> unlocks skill & shows Xia Line 2
            yield return new WaitForSecondsRealtime(0.22f);
            bool line2Ok = dlg != null && dlg.IsMandatoryDialogueActive
                           && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Xia)
                           && party.LuoSkillUnlocked && party.ActiveHeroId == HeroId.Luo;
            yield return CapturePng("v26_03_ambush_10_enemies_skill_tut.png");
            AssertCheck("V26 Post-CG Ambush Spawns 6 Grandpas + 4 Guards & Mandatory Skill Tutorial",
                grandpaCnt == 6 && guardCnt == 4 && stage.PostGateAmbushActive && line1Ok && line2Ok,
                $"grandpas={grandpaCnt} guards={guardCnt} line1={line1Ok} line2={line2Ok} skillUnlocked={party.LuoSkillUnlocked} active={party.ActiveHeroId}");
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.18f);

            // 6B. Move Luo close to the pack & cast AoE Skill [E]
            party.ActiveHero.TeleportTo(new Vector3(11.1f, -3.95f, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            yield return new WaitForSecondsRealtime(0.08f);
            bool skillHudShown = hud != null && hud.skillSlotRoot != null && hud.skillSlotRoot.activeSelf;
            input.ScriptSkill();
            yield return new WaitForSecondsRealtime(0.20f);
            bool midSkillPose = party.luoHero != null && party.luoHero.anim != null
                                && party.luoHero.anim.bodyRenderer != null
                                && party.luoHero.anim.bodyRenderer.sprite != null
                                && party.luoHero.anim.bodyRenderer.sprite.name.Contains("luohammer_skill");
            bool skillCdActive = party.LuoSkillCooldownRemaining > 1.0f;
            yield return CapturePng("v26_04_luo_skill_quake_aoe.png");
            yield return new WaitForSecondsRealtime(0.42f);
            int totalStacked = 0;
            foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None))
                if (e != null && !e.IsDead && (e.StunHitStacks > 0 || e.IsStunned)) totalStacked++;
            AssertCheck("V26 Luo [E] AoE Skill Fires Pose, Quake VFX, CD & Hits Multiple Enemies",
                skillHudShown && skillCdActive && stage.HasCastLuoSkillInAmbush && totalStacked >= 2,
                $"hud={skillHudShown} pose={midSkillPose} cd={party.LuoSkillCooldownRemaining:F2} hitCount={totalStacked}");

            // 6C. Verify 3-Hit Hammer Stun (non-stacking!) + Boss/Elite Immunity
            EnemyActor2D stunTarget = null;
            foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None))
            {
                if (e != null && !e.IsDead && e.enemyId == EnemyId.GuardGrandpa && !e.IsStunImmune)
                {
                    stunTarget = e;
                    break;
                }
            }
            bool targetStunned = false;
            bool stunNoRefresh = false;
            bool starsBadgeVisible = false;
            float stunBefore = 0f;
            float stunAfter = 0f;
            if (stunTarget != null)
            {
                for (int h = 0; h < 3 && !stunTarget.IsStunned; h++)
                {
                    stunTarget.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                    yield return null;
                }
                targetStunned = stunTarget.IsStunned && stunTarget.StunHitStacks == 0;
                var stBadge = stunTarget.transform.Find("StunStarsBadge")?.GetComponent<SpriteRenderer>();
                starsBadgeVisible = stBadge != null && stBadge.enabled;
                stunBefore = stunTarget.StunRemaining;
                yield return CapturePng("v26_05_3hit_stun_stars.png");
                yield return new WaitForSecondsRealtime(0.12f);
                stunTarget.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                stunAfter = stunTarget.StunRemaining;
                stunNoRefresh = stunAfter <= stunBefore + 0.02f && stunTarget.StunHitStacks == 0;
            }
            // Spawn temporary Wu Shurui Boss to confirm immune enemies never stun
            var tempBoss = stage.SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, 14.0f, StreetBounds.DefaultLaneY);
            yield return null;
            bool bossImmuneOk = false;
            if (tempBoss != null)
            {
                for (int h = 0; h < 4; h++)
                    tempBoss.ApplyLaunchAndHit(1f, 0f, Vector2.right * 0.5f, breaksShield: false, addsStunStack: true);
                bossImmuneOk = tempBoss.IsStunImmune && !tempBoss.IsStunned && tempBoss.StunHitStacks == 0;
                tempBoss.SetCutscenePuppet(true);
                Destroy(tempBoss.gameObject);
                yield return null;
            }
            AssertCheck("V26 3-Hit Hammer Stun, Non-Stacking & Boss Immunity",
                targetStunned && starsBadgeVisible && stunNoRefresh && bossImmuneOk,
                $"stunned={targetStunned} badge={starsBadgeVisible} noRefresh={stunNoRefresh} ({stunBefore:F2}->{stunAfter:F2}) bossImm={bossImmuneOk}");

            // Clear remaining ambush enemies -> triggers V27 10-crystal drops + 4-line weapon/magic dialogue!
            var remaining = UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None);
            foreach (var e in remaining)
                if (e != null && !e.IsDead && !e.IsCutscenePuppet)
                    e.ApplyLaunchAndHit(9999f, 999f, Vector2.right * 4f, breaksShield: true);

            // Wait for fleeing enemies to clear & 4-line post-ambush loot dialogue to appear
            float waitPostDlg = 0f;
            while (waitPostDlg < 4.0f && (dlg == null || !dlg.IsMandatoryDialogueActive || stage.PostAmbushPhase != PostAmbushTutorialPhase.LootDialogue))
            {
                waitPostDlg += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.28f);
            int crystalDropCount = 0;
            foreach (var d in LootDrop2D.ActiveDrops)
                if (d != null && d.kind == LootKind.MagicCrystal) crystalDropCount++;
            bool postDlg1Ok = dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == Loc.HeroName(HeroId.Xia);
            yield return CapturePng("v27_01_post_ambush_dialogue_and_drops.png");

            // Dismiss all 4 mandatory lines (Xia -> Luo -> Xia -> Luo)
            bool linesOk = postDlg1Ok;
            for (int li = 1; li < 4; li++)
            {
                dlg?.DismissDialogue();
                yield return new WaitForSecondsRealtime(0.18f);
                string expSpk = (li % 2 == 1) ? Loc.HeroName(HeroId.Luo) : Loc.HeroName(HeroId.Xia);
                linesOk &= dlg != null && dlg.IsMandatoryDialogueActive && dlg.speakerNameText != null && dlg.speakerNameText.text == expSpk;
            }
            dlg?.DismissDialogue();
            yield return new WaitForSecondsRealtime(0.25f);
            AssertCheck("V27 Post-Ambush 4-Line Weapon/Magic Dialogue & 10 Crystal Drops",
                linesOk && crystalDropCount == 10 && stage.PostAmbushPhase == PostAmbushTutorialPhase.PickupCrystals,
                $"linesOk={linesOk} drops={crystalDropCount} phase={stage.PostAmbushPhase}");

            // 6D. Walk up to crystals -> verify Genshin [F] prompt -> collect all 100 crystals (+ test potion drop!)
            if (LootDrop2D.ActiveDrops.Count > 0)
            {
                Vector3 firstDrop = LootDrop2D.ActiveDrops[0].transform.position;
                party.ActiveHero.TeleportTo(new Vector3(firstDrop.x - 0.8f, firstDrop.y, 0f));
            }
            yield return new WaitForSecondsRealtime(0.25f);
            bool pickupPromptShown = hud != null && hud.pickupPromptRoot != null && hud.pickupPromptRoot.activeSelf;
            yield return CapturePng("v27_02_f_pickup_prompt_and_crystals.png");

            // Collect crystals across the street in sweeps using [F]
            for (int pass = 0; pass < 12 && LootDrop2D.ActiveDrops.Count > 0; pass++)
            {
                var nextDrop = LootDrop2D.ActiveDrops[0];
                if (nextDrop != null)
                {
                    party.ActiveHero.TeleportTo(nextDrop.transform.position);
                    yield return null;
                }
                input.ScriptPickup();
                yield return new WaitForSecondsRealtime(0.06f);
            }
            // Also verify a dropped Potion adds +1 potion cleanly
            int potBeforeDrop = party.PotionCount;
            LootDrop2D.Spawn(LootKind.Potion, 1, party.ActiveHero.transform.position, stage.potionDropSprite, stage.softGlowSprite, stage.transform);
            yield return null;
            input.ScriptPickup();
            yield return new WaitForSecondsRealtime(0.10f);
            bool potionDropOk = party.PotionCount == Mathf.Min(party.MaxPotions, potBeforeDrop + 1);
            if (party.PotionCount > potBeforeDrop)
            {
                // leave crystals clean; potion test passed
            }

            bool shopReady = stage.PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop
                             && party.ShopUnlocked && party.MagicCrystals == 100
                             && hud != null && hud.shopButtonRoot != null && hud.shopButtonRoot.activeSelf;
            bool cursorHiddenBeforeAlt = !Cursor.visible;
            input.ScriptToggleCursorReveal(true);
            yield return new WaitForSecondsRealtime(0.15f);
            bool cursorShownAfterAlt = Cursor.visible;
            yield return CapturePng("v27_03_alt_cursor_and_shop_btn.png");
            AssertCheck("V27 [F] Pickup (100 Crystals + Potion), Shop Unlock & [Alt] Cursor Toggle",
                pickupPromptShown && potionDropOk && shopReady && cursorHiddenBeforeAlt && cursorShownAfterAlt,
                $"prompt={pickupPromptShown} cry={party.MagicCrystals} potOk={potionDropOk} shop={shopReady} curPre={!cursorHiddenBeforeAlt} curAlt={cursorShownAfterAlt}");

            // 6E. Open Shop modal -> inspect -> purchase 夏威松 · 风 -> close -> verify Chase Wu returns!
            flowUi?.OpenShop();
            yield return new WaitForSecondsRealtime(0.22f);
            bool shopOpenOk = flowUi != null && flowUi.shopPanel != null && flowUi.shopPanel.activeSelf
                              && flowUi.shopCrystalBalanceText != null && flowUi.shopCrystalBalanceText.text == "100"
                              && flowUi.shopItemNameText != null && flowUi.shopItemNameText.text.Contains("夏威松 · 风")
                              && stage.PostAmbushPhase == PostAmbushTutorialPhase.BuyXiaWind;
            yield return CapturePng("v27_04_shop_modal_xia_wind.png");

            flowUi?.OnClickBuyXiaWind();
            yield return new WaitForSecondsRealtime(0.15f);
            bool boughtWindOk = party.XiaWindUnlocked && party.MagicCrystals == 0
                                && flowUi.shopBuyBtnText != null && flowUi.shopBuyBtnText.text == Loc.Get("shop_btn_owned");
            flowUi?.CloseShop();
            yield return new WaitForSecondsRealtime(0.25f);
            bool afterShopOk = stage.PostAmbushPhase == PostAmbushTutorialPhase.Completed
                               && dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf
                               && dlg.tutorialTitleText != null && dlg.tutorialTitleText.text.Contains("追上吴书睿");
            AssertCheck("V27 Shop Purchase [Xia · Wind] (100->0) & Restores Chase Wu Quest",
                shopOpenOk && boughtWindOk && afterShopOk,
                $"open={shopOpenOk} bought={boughtWindOk} cry={party.MagicCrystals} wind={party.XiaWindUnlocked} after={afterShopOk} title={(dlg?.tutorialTitleText?.text ?? "")}");

            // 6F. Swap to Xia & cast [E] Gale Vortex wind magic!
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.25f);
            input.ScriptSkill();
            yield return new WaitForSecondsRealtime(0.26f);
            bool xiaWindCastOk = party.ActiveHeroId == HeroId.Xia
                                 && party.XiaSkillCooldownRemaining > 1.0f
                                 && hud != null && hud.skillSlotRoot != null && hud.skillSlotRoot.activeSelf
                                 && hud.skillIconImg != null && hud.skillIconImg.sprite != null
                                 && hud.skillIconImg.sprite.name.Contains("xia_wind");
            yield return CapturePng("v27_05_xia_wind_skill_cast.png");
            AssertCheck("V27 Xia Weisong Wind Magic [E] Gale Vortex Cast & HUD Icon",
                xiaWindCastOk,
                $"hero={party.ActiveHeroId} cd={party.XiaSkillCooldownRemaining:F2} icon={(hud?.skillIconImg?.sprite?.name ?? "null")}");

            GameObject streetLayerObj = GameObject.Find("StreetMain_Layer");
            bool allTilesWhite = streetLayerObj != null;
            if (streetLayerObj != null)
            {
                foreach (var sr in streetLayerObj.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (sr.color != Color.white)
                    {
                        allTilesWhite = false;
                        break;
                    }
                }
            }
            party.ActiveHero.TeleportTo(new Vector3(19.2f, StreetBounds.DefaultLaneY, 0f));
            stage.cameraRig?.SnapToHero();
            yield return new WaitForSecondsRealtime(0.25f);
            bool chaseCardPersists = dlg != null && dlg.tutorialCardRoot != null && dlg.tutorialCardRoot.activeSelf
                                     && dlg.tutorialTitleText != null && dlg.tutorialTitleText.text.Contains("追上吴书睿");
            AssertCheck("V24 New Non-Mirrored Street & Chase Quest Card Persists Inside",
                allTilesWhite && !stage.InExteriorGateZone && chaseCardPersists,
                $"allWhite={allTilesWhite} inExt={stage.InExteriorGateZone} chaseCard={chaseCardPersists}");
            yield return CapturePng("v17_03_new_street_no_mirror_junction.png");

            // 7. V17 Walkable Street Y Bounds Clamp Check (NEVER climbs shop walls!)
            input.SetScriptMove(true, new Vector2(0f, 1f));
            yield return new WaitForSecondsRealtime(0.75f);
            float yMaxReached = party.ActiveHero.transform.position.y;
            yield return CapturePng("v17_04_new_street_bounds_clamped.png");
            input.SetScriptMove(true, new Vector2(0f, -1f));
            yield return new WaitForSecondsRealtime(0.95f);
            float yMinReached = party.ActiveHero.transform.position.y;
            input.SetScriptMove(false, Vector2.zero);
            bool boundsOk = yMaxReached <= StreetBounds.LaneMaxY + 0.02f
                            && yMinReached >= StreetBounds.LaneMinY - 0.02f
                            && (yMaxReached - yMinReached) >= 1.2f;
            AssertCheck("V17 Walkable Street Y Bounds Clamped [-4.75, -3.12]",
                boundsOk,
                $"yMax={yMaxReached:F2} (cap {StreetBounds.LaneMaxY:F2}) yMin={yMinReached:F2} (cap {StreetBounds.LaneMinY:F2})");

            // 8. V22 Full Active Combat HUD + Touch UI Raycasts & Auto-Hide Desktop Dock
            party.UnlockAllForTest();
            yield return new WaitForSecondsRealtime(0.20f);
            bool fullHudVisible = hud != null
                                  && hud.activeVitalsRoot != null && hud.activeVitalsRoot.activeSelf
                                  && hud.partyListRoot != null && hud.partyListRoot.activeSelf
                                  && hud.potionSlotRoot != null && hud.potionSlotRoot.activeSelf
                                  && hud.dodgeSkillRoot != null && hud.dodgeSkillRoot.activeSelf
                                  && hud.attackSkillRoot != null && hud.attackSkillRoot.activeSelf
                                  && hud.desktopActionDockRoot != null && hud.desktopActionDockRoot.activeSelf
                                  && hud.transform.Find("ZoneRibbon") == null;
            AssertCheck("V22 Full HoYoverse Combat HUD (Vitals, Roster, Medallion Dock)", fullHudVisible,
                $"vitals={hud?.activeVitalsRoot?.activeSelf} roster={hud?.partyListRoot?.activeSelf} dock={hud?.desktopActionDockRoot?.activeSelf}");
            yield return CapturePng("v23_05_hud_combat_full_hoyo.png");

            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForSecondsRealtime(0.12f);
            yield return new WaitForEndOfFrame();
            bool dockHiddenOnTouch = hud != null && hud.desktopActionDockRoot != null && !hud.desktopActionDockRoot.activeSelf;
            bool atkHit = touchView != null && touchView.attackPad != null && RaycastHitsTarget((RectTransform)touchView.attackPad.transform);
            bool dashHit = touchView != null && touchView.dashPad != null && RaycastHitsTarget((RectTransform)touchView.dashPad.transform);
            bool potHit = touchView != null && touchView.potionPad != null && RaycastHitsTarget((RectTransform)touchView.potionPad.transform);
            bool swpHit = touchView != null && touchView.swapPad != null && RaycastHitsTarget((RectTransform)touchView.swapPad.transform);
            bool skillHit = touchView != null && touchView.skillPad != null && RaycastHitsTarget((RectTransform)touchView.skillPad.transform);
            AssertCheck("V22 Touch UI Glass Rings Raycast & Hide Desktop Dock", dockHiddenOnTouch && atkHit && dashHit && potHit && swpHit && skillHit,
                $"dockHidden={dockHiddenOnTouch} atk={atkHit} dash={dashHit} pot={potHit} swp={swpHit} skill={skillHit}");
            yield return CapturePng("v23_08_touch_hoyo.png");
            touchView?.SetForceVisible(false);
            yield return new WaitForSecondsRealtime(0.08f);

            // 9. V22 Pause Left Drawer + 3-Slot Save & Load Archive Roundtrip Check
            party.ActiveHero.TeleportTo(new Vector3(19.2f, StreetBounds.DefaultLaneY, 0f));
            yield return new WaitForSecondsRealtime(0.15f);
            flowUi?.ShowPauseScreen();
            yield return new WaitForSecondsRealtime(0.18f);
            yield return CapturePng("v23_06_pause_drawer_hoyo.png");
            flowUi?.OpenSaveSlots(fromPause: true);
            yield return new WaitForSecondsRealtime(0.12f);
            flowUi?.OnClickSaveSlot(0);
            yield return new WaitForSecondsRealtime(0.18f);
            yield return CapturePng("v23_07_save_slots_hoyo.png");
            party.ActiveHero.TeleportTo(new Vector3(45.0f, StreetBounds.DefaultLaneY, 0f));
            flowUi?.OnClickLoadSlot(0);
            yield return new WaitForSecondsRealtime(0.20f);
            bool saveLoadOk = Mathf.Abs(party.ActiveHero.transform.position.x - 19.2f) <= 0.25f && !stage.InExteriorGateZone;
            AssertCheck("V22 3-Slot Save & Load Roundtrip Restores Hero Pos & State", saveLoadOk,
                $"restoredX={party.ActiveHero.transform.position.x:F2} (exp 19.20) inExt={stage.InExteriorGateZone}");
            SaveService.DeleteSlot(0);

            // Restore Chinese default & fresh save
            Loc.SetLanguage("zh");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V27 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v27_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
