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
    /// Honest runtime smoke & visual verification suite (compiled only in Editor/Dev builds,
    /// runs only when `-luo2-verify <outDir>` is passed on the command line).
    /// Verifies touch button EventSystem raycasts, unarmed start, weapon pickup unlock,
    /// ZZZ swap + Xia projectile clear on chain, Luo air Down+Attack Meteor Slam, and captures screenshots!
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
                : Path.Combine(Application.dataPath, "../VerifyShots");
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

        private IEnumerator RunVerificationRoutine()
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(0.45f);

            // 1. Title screen bilingual check -> toggle to Chinese so user sees Chinese title screenshot
            AssertCheck("Default language is English", !Loc.IsZh, $"lang={SaveService.Data.language}");
            Loc.SetLanguage("zh");
            flowUi?.RefreshAllLabels();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return CapturePng("01_title_screen_zh.png");

            // 2. Start New Game -> verify single hero on field & unarmed start (zero weapons unlocked)
            flowUi?.OnClickNewGame();
            yield return new WaitForSeconds(0.35f);

            var party = HeroPartyDirector.Instance;
            AssertCheck("Single hero on field (Luo active, Xia inactive)",
                party != null && party.luoHero.gameObject.activeInHierarchy && !party.xiaHero.gameObject.activeInHierarchy);
            AssertCheck("Starts unarmed with 0 unlocked weapons",
                party != null && party.CurrentWeapon == WeaponId.None && party.UnlockedWeapons.Count == 0);
            yield return CapturePng("02_street_start_unarmed.png");

            // 3. Enable Touch UI & test REAL EventSystem.RaycastAll on Attack Button & Floating Joystick Zone!
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;

            bool attackRayHit = false;
            bool joyZoneRayHit = false;
            string hitDetail = "";
            if (EventSystem.current != null && touchView != null && touchView.attackPad != null)
            {
                var atkRt = (RectTransform)touchView.attackPad.transform;
                var atkImg = touchView.attackPad.backgroundImg;
                var cnv = touchView.GetComponentInParent<Canvas>();
                Vector3[] corners = new Vector3[4];
                atkRt.GetWorldCorners(corners);
                Vector2 atkScreenCenter = new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[2].y) * 0.5f);

                var ped = new PointerEventData(EventSystem.current) { position = atkScreenCenter };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(ped, hits);
                foreach (var h in hits)
                {
                    if (h.gameObject == touchView.attackPad.gameObject || h.gameObject.transform.IsChildOf(touchView.attackPad.transform))
                        attackRayHit = true;
                }
                hitDetail = $"atkHits={hits.Count} center={atkScreenCenter} depth={(atkImg != null ? atkImg.depth : -99)} cull={(atkImg != null && atkImg.canvasRenderer.cull)} rectIn={RectTransformUtility.RectangleContainsScreenPoint(atkRt, atkScreenCenter, null)} screen={Screen.width}x{Screen.height} fs={Screen.fullScreen} disp={Display.main.renderingWidth}x{Display.main.renderingHeight}/{Display.main.systemWidth}x{Display.main.systemHeight} cnvDisp={(cnv != null ? cnv.targetDisplay : -1)}";

                var joyPed = new PointerEventData(EventSystem.current)
                {
                    position = new Vector2(Screen.width * 0.18f, Screen.height * 0.30f)
                };
                var joyHits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(joyPed, joyHits);
                foreach (var h in joyHits)
                {
                    if (touchView.joystickZoneRect != null && h.gameObject == touchView.joystickZoneRect.gameObject)
                        joyZoneRayHit = true;
                }
            }
            AssertCheck("Touch Attack button receives real EventSystem raycast", attackRayHit, hitDetail);
            AssertCheck("Floating Joystick zone receives real EventSystem raycast", joyZoneRayHit);

            // 4. Walk right via InputIntentSource to pick up Pipe Wrench & engage Zone 1 enemies!
            var input = InputIntentSource.Instance;
            input.SetScriptMove(true, Vector2.right);
            float walkT = 0f;
            while (walkT < 1.8f && party.UnlockedWeapons.Count == 0)
            {
                walkT += Time.deltaTime;
                yield return null;
            }
            input.SetScriptMove(false, Vector2.zero);
            AssertCheck("Pipe Wrench unlocked by walking over world pickup",
                party.CurrentWeapon == WeaponId.Wrench && party.UnlockedWeapons.Contains(WeaponId.Wrench));

            // Walk into Zone 1 combat and swing combo
            input.SetScriptMove(true, Vector2.right);
            yield return new WaitForSeconds(0.95f);
            input.SetScriptMove(false, Vector2.zero);
            input.ScriptAttack();
            yield return new WaitForSeconds(0.12f);
            yield return CapturePng("03_luo_wrench_combat_touch_ui.png");

            // 5. Test Luo Air Down + Attack Meteor Slam Dive!
            int slamsBefore = party.luoHero.SlamCount;
            input.ScriptJump();
            yield return new WaitForSeconds(0.24f);
            input.SetScriptMove(true, new Vector2(0f, -1f)); // Hold Down
            yield return null;
            input.ScriptAttack();
            float slamWait = 0f;
            while (slamWait < 1.0f && party.luoHero.SlamCount == slamsBefore)
            {
                slamWait += Time.deltaTime;
                yield return null;
            }
            input.SetScriptMove(false, Vector2.zero);
            AssertCheck("Luo Air Down+Attack triggers Meteor Slam impact",
                party.luoHero.SlamCount > slamsBefore, $"slams={party.luoHero.SlamCount}");

            // 6. Test Xia Weisong Chain Finisher clearing airborne enemy meal-box projectile!
            var boxGo = new GameObject("TestEnemyMealBox");
            boxGo.transform.position = party.ActiveHero.transform.position + new Vector3(1.1f, 1.1f, 0f);
            var proj = boxGo.AddComponent<EnemyProjectile2D>();
            proj.velocity = new Vector2(-2f, 1.5f);
            proj.floorY = -2.3f;

            // Find an active enemy and arm chain window to verify Chain Swap clears projectiles too!
            EnemyActor2D targetEnemy = EnemyActor2D.ActiveEnemies.Count > 0 ? EnemyActor2D.ActiveEnemies[0] : null;
            int clearedBefore = party.TotalProjectilesCleared;
            if (targetEnemy != null)
                party.ArmChainWindow(targetEnemy);
            yield return null;
            var swapKind = party.TryExecuteSwap();
            yield return new WaitForSeconds(0.12f);

            AssertCheck("Swap transitions cleanly to Xia Weisong (only Xia active)",
                party.ActiveHeroId == HeroId.Xia && party.xiaHero.gameObject.activeInHierarchy && !party.luoHero.gameObject.activeInHierarchy,
                $"swapKind={swapKind}");
            AssertCheck("Xia Chain/Tag-In swap clears airborne enemy projectiles",
                party.TotalProjectilesCleared > clearedBefore, $"cleared={party.TotalProjectilesCleared}");

            yield return CapturePng("04_xia_chain_swap_action.png");

            // Hide touch pad on desktop for a clean desktop HUD screenshot near the Bell Shrine & Awning
            touchView?.SetForceVisible(false);
            party.ActiveHero.transform.position = new Vector3(25.8f, -0.15f, 0f);
            yield return new WaitForSeconds(0.45f);
            yield return CapturePng("05_bell_shrine_and_awning_desktop.png");

            // Restore default English language setting for clean shipped defaults
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
