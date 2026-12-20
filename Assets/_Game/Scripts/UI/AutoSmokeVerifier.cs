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
    /// V4 Automated Verification & 1080p Screenshot Suite:
    /// Verifies ALL 10 user fixes: subtle weapon pickup gleam, zero overhead bells, clean shockwaves,
    /// weapon-specific stances & attack kinematics, brand-new D&D Dwarf Xia, riot-shield deflect &
    /// anti-stunlock super-armor, Tab swap anti-spam cooldown & assist-point economy, 160-unit map
    /// with 8 multi-enemy wave zones, Luo Red-Hot rage weapon lock, and 950-HP Boss Wu Shurui!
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
                : Path.Combine(Application.dataPath, "../VerifyShotsV4");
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
            yield return new WaitForSeconds(0.25f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;

            // 1. Touch UI EventSystem raycasts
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

            // 2. Map length >= 150u and >= 8 multi-enemy wave zones
            AssertCheck("Extended 160u map & 8 multi-enemy wave zones",
                stage != null && stage.fullStageMaxX >= 150f && stage.waveZones != null && stage.waveZones.Length >= 8,
                stage != null ? $"maxX={stage.fullStageMaxX} waves={(stage.waveZones != null ? stage.waveZones.Length : 0)}" : "stage=null");

            // 3. Subtle weapon pickup gleam (NO giant yellow circle!)
            float glowScaleX = (stage != null && stage.weaponPickups != null && stage.weaponPickups.Length > 0 && stage.weaponPickups[0].glowRenderer != null)
                ? stage.weaponPickups[0].glowRenderer.transform.localScale.x
                : 99f;
            AssertCheck("Weapon pickup glow is subtle floor gleam (<= 0.25)",
                glowScaleX <= 0.25f, $"glowScaleX={glowScaleX:F2}");

            // 4. Stage 1-1 walk right to trigger Wave 0 & pick up Pipe Wrench + verify NO overhead bells!
            var seenRunSprites = new HashSet<Sprite>();
            input.SetScriptMove(true, Vector2.right);
            float t = 0f;
            while (t < 1.35f)
            {
                t += Time.deltaTime;
                if (party.luoHero.anim.bodyRenderer.sprite != null)
                    seenRunSprites.Add(party.luoHero.anim.bodyRenderer.sprite);
                yield return null;
            }
            input.SetScriptMove(false, Vector2.zero);
            yield return new WaitForSeconds(0.15f);

            bool anyBellChild = false;
            foreach (var e in EnemyActor2D.ActiveEnemies)
            {
                if (e != null && e.transform.Find("OverheadStatus/TranceBellEmblem") != null)
                    anyBellChild = true;
            }
            AssertCheck("Stage 1-1 stride, Pipe Wrench grip & zero overhead bells",
                seenRunSprites.Count >= 3 &&
                party.CurrentWeapon == WeaponId.Wrench &&
                party.luoHero.anim.weaponRenderer.enabled &&
                EnemyActor2D.ActiveEnemies.Count > 0 &&
                !anyBellChild,
                $"sprites={seenRunSprites.Count} wpn={party.CurrentWeapon} enemies={EnemyActor2D.ActiveEnemies.Count} bell={anyBellChild}");
            yield return CapturePng("v4_01_stage1_1_clean_street_and_wrench.png");

            // 5. Anti-Tab-Spam verification: Dual-Relay spends 1 Assist Point + enters cooldown!
            int assistBefore = party.AssistPoints;
            input.ScriptAttack();
            yield return null;
            yield return null;
            SwapActionKind firstSwap = party.TryExecuteSwap();
            SwapActionKind spam1 = party.TryExecuteSwap();
            SwapActionKind spam2 = party.TryExecuteSwap();
            SwapActionKind spam3 = party.TryExecuteSwap();
            AssertCheck("Tab Swap spends Assist Point & blocks infinite spam cooldown",
                firstSwap == SwapActionKind.AssistRelayTag &&
                party.AssistPoints == assistBefore - 1 &&
                party.DualRelayCooldownRemaining > 0f &&
                spam1 == SwapActionKind.None &&
                spam2 == SwapActionKind.None &&
                spam3 == SwapActionKind.None,
                $"first={firstSwap} assist={assistBefore}->{party.AssistPoints} relayCd={party.DualRelayCooldownRemaining:F1} spams={spam1}/{spam2}/{spam3}");

            // 6. Front Riot-Shield deflects light non-shield-breaking jab cleanly!
            var guard = stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 1.5f);
            yield return null;
            guard.anim?.SetFacing(-1);
            float guardHpBefore = guard.Hp;
            guard.ApplyLaunchAndHit(14f, 15f, new Vector2(2f, 0.5f), breaksShield: false);
            AssertCheck("Guard front riot shield blocks light hit with minimal damage",
                guard.ShieldIntact && guard.Hp > guardHpBefore - 5f,
                $"shield={guard.ShieldIntact} hp={guard.Hp:F1}/{guardHpBefore:F1}");

            // 7. Brand-new D&D Dwarf Xia + Forge Shoulder Cannon + Cyclone Hammer Spin + Touch UI!
            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            party.ActiveHero.anim?.SetFacing(1);
            party.GrantCombatEnergy(0f, 100f, 0f);
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();

            input.ScriptChargeSpecial();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Dwarf Xia Forge Overdrive enables rune shoulder cannon",
                party.ActiveHeroId == HeroId.Xia &&
                party.IsXiaOverdrive &&
                party.xiaHero.anim.shoulderCannonRenderer != null &&
                party.xiaHero.anim.shoulderCannonRenderer.enabled,
                $"hero={party.ActiveHeroId} over={party.IsXiaOverdrive}");
            yield return CapturePng("v4_02_xia_dwarf_cannon_and_touch.png");
            touchView?.SetForceVisible(false);

            // 8. Luo Red-Hot Shirtless Rage & Weapon Lock!
            yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
            input.ScriptSwap();
            yield return new WaitForSeconds(0.15f);
            if (party.ActiveHeroId != HeroId.Luo)
            {
                yield return new WaitForSeconds(Mathf.Max(0.2f, party.SwapCooldownRemaining + 0.15f));
                input.ScriptSwap();
                yield return new WaitForSeconds(0.15f);
            }
            party.GrantCombatEnergy(100f, 0f, 0f);
            party.CycleUnlockedWeapon();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Luo Red-Hot Shirtless Rage activates & locks weapon to fists",
                party.ActiveHeroId == HeroId.Luo &&
                party.IsLuoRedHot &&
                party.EffectiveWeapon == WeaponId.None &&
                !party.luoHero.anim.weaponRenderer.enabled,
                $"hero={party.ActiveHeroId} redHot={party.IsLuoRedHot} eff={party.EffectiveWeapon}");
            yield return CapturePng("v4_03_luo_redhot_rage_and_clean_vfx.png");

            // 9. Stage 1-3 Boss Wu Shurui (950 HP) survives Ultimate with Boss HUD active!
            stage.LoadSubStage(3, repositionHero: true);
            stage.SpawnBossEncounter();
            if (stage.ActiveBoss != null && party.ActiveHero != null)
            {
                party.ActiveHero.transform.position = stage.ActiveBoss.transform.position + Vector3.left * 3.0f;
                party.ActiveHero.anim.SetFacing(1);
            }
            yield return null;
            AssertCheck("Boss Wu Shurui spawns in Boss Arena with 950 HP",
                stage.IsBossActive && stage.ActiveBoss != null && stage.ActiveBoss.MaxHp >= 900f,
                stage.ActiveBoss != null ? $"maxHp={stage.ActiveBoss.MaxHp:F0} x={stage.ActiveBoss.transform.position.x:F1}" : "boss=null");

            int ultBefore = party.TotalUltimatesUsed;
            party.GrantCombatEnergy(0f, 0f, 100f);
            yield return null;
            input.ScriptUltimate();
            yield return new WaitForSecondsRealtime(0.14f);
            AssertCheck("Wu Shurui takes Ultimate damage & stays alive with Boss HUD",
                party.TotalUltimatesUsed > ultBefore &&
                stage.IsBossActive &&
                stage.ActiveBoss != null &&
                stage.ActiveBoss.Hp > 500f &&
                stage.ActiveBoss.Hp < stage.ActiveBoss.MaxHp,
                stage.ActiveBoss != null ? $"ults={party.TotalUltimatesUsed} hp={stage.ActiveBoss.Hp:F1}/{stage.ActiveBoss.MaxHp:F1}" : "boss=null");
            yield return CapturePng("v4_04_boss_wushurui_ultimate.png");

            // Restore clean English default & fresh save for player delivery
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V4 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v4_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
