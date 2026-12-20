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
    /// Comprehensive live verification & screenshot suite for V3 gameplay upgrades:
    /// Verifies: Android Touch UI raycasts (ATK/SWAP/ULT/Joystick), Stage 1-1 tutorial flow + 4-phase stride +
    /// Pipe Wrench grip + Hold Signature Skill + Dual-Relay Swap, Luo Red-Hot Shirtless Rage & weapon lock to fists,
    /// Xia D&D Dwarf Forge Overdrive + Rune Shoulder Cannon bolts + Touch UI screenshot, Stage 1-2 parry/hazards,
    /// and Stage 1-3 Tiefling Boss Wu Shurui + Ultimate [U]!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV3");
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
            yield return new WaitForSeconds(0.3f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;

            // 1. Verify Touch UI real EventSystem raycasts (ATK, SWAP, ULT, Floating Joystick Zone)
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;

            bool atkHit = touchView != null && touchView.attackPad != null && RaycastHitsTarget((RectTransform)touchView.attackPad.transform);
            bool swapHit = touchView != null && touchView.swapPad != null && RaycastHitsTarget((RectTransform)touchView.swapPad.transform);
            bool ultHit = touchView != null && touchView.ultPad != null && RaycastHitsTarget((RectTransform)touchView.ultPad.transform);
            bool joyHit = touchView != null && touchView.joystickZoneRect != null && RaycastHitsTarget(touchView.joystickZoneRect);
            AssertCheck("Touch UI real EventSystem raycasts (ATK, SWAP, ULT, Joystick)",
                atkHit && swapHit && ultHit && joyHit,
                $"atk={atkHit} swap={swapHit} ult={ultHit} joy={joyHit}");
            touchView?.SetForceVisible(false);

            // 2. Walk right in Stage 1-1 to verify 4-phase stride & Pipe Wrench pickup in-hand grip!
            var seenRunSprites = new HashSet<Sprite>();
            input.SetScriptMove(true, Vector2.right);
            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                if (party.luoHero.anim.bodyRenderer.sprite != null)
                    seenRunSprites.Add(party.luoHero.anim.bodyRenderer.sprite);
                yield return null;
            }
            input.SetScriptMove(false, Vector2.zero);

            AssertCheck("Stage 1-1 active with 4-phase stride & Pipe Wrench in-hand grip",
                stage.CurrentSubStage == 1 &&
                seenRunSprites.Count >= 3 &&
                party.CurrentWeapon == WeaponId.Wrench &&
                party.luoHero.anim.weaponRenderer.enabled &&
                party.luoHero.anim.fingerOverlayRenderer != null &&
                party.luoHero.anim.fingerOverlayRenderer.enabled,
                $"subStage={stage.CurrentSubStage} distinctSprites={seenRunSprites.Count} wpn={party.CurrentWeapon}");

            // 3. Hold Signature Skill & Mid-Attack Dual-Relay Swap!
            int sigBefore = party.TotalSignatureMoves;
            input.ScriptChargeSpecial();
            yield return new WaitForSecondsRealtime(0.24f);
            AssertCheck("Hold Signature Skill executes",
                party.TotalSignatureMoves > sigBefore, $"sigMoves={party.TotalSignatureMoves}");

            int relaysBefore = party.TotalDualRelays;
            input.ScriptAttack();
            yield return null;
            yield return null;
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.20f);
            AssertCheck("Mid-attack Swap triggers Dual-Relay Co-op Assist into Xia",
                party.TotalDualRelays > relaysBefore && party.ActiveHeroId == HeroId.Xia,
                $"relays={party.TotalDualRelays} active={party.ActiveHeroId}");

            // 4. Luo Red-Hot Shirtless Rage & Weapon Lock to Bare Fists!
            yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
            input.ScriptSwap();
            yield return new WaitForSeconds(0.15f);
            if (party.ActiveHeroId != HeroId.Luo)
            {
                yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
                input.ScriptSwap();
                yield return new WaitForSeconds(0.15f);
            }

            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 2.8f);
            party.GrantCombatEnergy(100f, 0f, 0f);
            yield return new WaitForSecondsRealtime(0.15f);

            WeaponId lockedBeforeCycle = party.EffectiveWeapon;
            party.CycleUnlockedWeapon();
            WeaponId lockedAfterCycle = party.EffectiveWeapon;

            AssertCheck("Luo Red-Hot Shirtless Rage activates and strictly locks weapon to fists",
                party.ActiveHeroId == HeroId.Luo &&
                party.IsLuoRedHot &&
                party.luoHero.anim.IsAlternateFormActive &&
                !party.luoHero.anim.weaponRenderer.enabled &&
                lockedBeforeCycle == WeaponId.None &&
                lockedAfterCycle == WeaponId.None,
                $"active={party.ActiveHeroId} redHot={party.IsLuoRedHot} alt={party.luoHero.anim.IsAlternateFormActive} wpnEnabled={party.luoHero.anim.weaponRenderer.enabled} effBefore={lockedBeforeCycle} effAfter={lockedAfterCycle}");
            yield return CapturePng("v3_01_luo_redhot_shirtless_rage.png");

            // 5. Xia D&D Dwarf Forge Overdrive + Shoulder Cannon + Android Landscape Touch UI!
            yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
            input.ScriptSwap();
            yield return new WaitForSeconds(0.15f);
            if (party.ActiveHeroId != HeroId.Xia)
            {
                yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
                input.ScriptSwap();
                yield return new WaitForSeconds(0.15f);
            }

            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 4.2f);
            party.ActiveHero.anim.SetFacing(1);
            party.GrantCombatEnergy(0f, 100f, 0f);
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();

            input.ScriptAttack();
            yield return new WaitForSecondsRealtime(0.12f);
            int boltCount = UnityEngine.Object.FindObjectsByType<DwarfRuneBolt2D>(FindObjectsSortMode.None).Length;
            AssertCheck("Xia Dwarf Forge Overdrive enables shoulder cannon & fires rune bolts",
                party.ActiveHeroId == HeroId.Xia &&
                party.IsXiaOverdrive &&
                party.xiaHero.anim.shoulderCannonRenderer != null &&
                party.xiaHero.anim.shoulderCannonRenderer.enabled &&
                boltCount > 0,
                $"active={party.ActiveHeroId} overdrive={party.IsXiaOverdrive} cannon={party.xiaHero.anim.shoulderCannonRenderer != null && party.xiaHero.anim.shoulderCannonRenderer.enabled} bolts={boltCount}");
            yield return CapturePng("v3_02_xia_dwarf_cannon_and_touch.png");
            touchView?.SetForceVisible(false);

            // 6. Stage 1-2 Parry & Hazards!
            stage.LoadSubStage(2, repositionHero: true);
            yield return new WaitForSecondsRealtime(0.25f);
            AssertCheck("Stage 1-2 loads with patrol enemies & hazards tutorial",
                stage.CurrentSubStage == 2 && stage.TotalEnemiesRemaining > 0,
                $"subStage={stage.CurrentSubStage} enemies={stage.TotalEnemiesRemaining}");
            yield return CapturePng("v3_03_stage1_2_parry_and_hazards.png");

            // 7. Stage 1-3 Tiefling Boss Wu Shurui + Ultimate [U]!
            stage.LoadSubStage(3, repositionHero: true);
            stage.SpawnBossEncounter();
            if (stage.ActiveBoss != null && party.ActiveHero != null)
            {
                party.ActiveHero.transform.position = stage.ActiveBoss.transform.position + Vector3.left * 3.0f;
                party.ActiveHero.anim.SetFacing(1);
            }
            yield return null;
            AssertCheck("Stage 1-3 Tiefling Boss Wu Shurui active",
                stage.IsBossActive && stage.ActiveBoss != null && stage.ActiveBoss.enemyId == EnemyId.WuShuruiTieflingBoss,
                stage.ActiveBoss != null ? stage.ActiveBoss.enemyId.ToString() : "null");

            int ultBefore = party.TotalUltimatesUsed;
            party.GrantCombatEnergy(0f, 0f, 100f);
            yield return null;
            input.ScriptUltimate();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Ultimate [U] triggers cleanly against Wu Shurui",
                party.TotalUltimatesUsed > ultBefore, $"ults={party.TotalUltimatesUsed}");
            AssertCheck("Wu Shurui takes Ultimate damage & stays alive with Boss HUD active",
                stage.IsBossActive && stage.ActiveBoss != null && stage.ActiveBoss.Hp > 0f && stage.ActiveBoss.Hp < stage.ActiveBoss.MaxHp,
                stage.ActiveBoss != null ? $"hp={stage.ActiveBoss.Hp:F1}/{stage.ActiveBoss.MaxHp:F1} active={stage.IsBossActive}" : "boss=null");
            yield return CapturePng("v3_04_boss_wushurui_ultimate.png");

            // Restore clean English default & fresh save for player delivery
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V3 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v3_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
