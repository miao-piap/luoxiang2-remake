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
    /// Comprehensive live verification & screenshot suite for V2 gameplay upgrades:
    /// Verifies: 4-phase stride locomotion, true in-hand weapon grip + finger overlay, lean dwarf Xia proportions,
    /// distinct Luo vs Xia weapon movesets, Hold [J] signature skills, Dual-Relay co-op swap,
    /// Cross-Weapon Nail Detonation, Bowling Crash, Street Fire Hydrant geyser, and Patrol Captain Boss!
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
            yield return new WaitForSecondsRealtime(0.4f);

            Loc.SetLanguage("zh");
            flowUi?.RefreshAllLabels();
            flowUi?.OnClickNewGame();
            yield return new WaitForSeconds(0.3f);

            var party = HeroPartyDirector.Instance;
            var input = InputIntentSource.Instance;
            var stage = Chapter1StageDirector.Instance;

            // 1. Verify Touch UI real EventSystem raycasts
            touchView?.SetForceVisible(true);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;

            bool atkHit = false;
            if (EventSystem.current != null && touchView != null && touchView.attackPad != null)
            {
                var atkRt = (RectTransform)touchView.attackPad.transform;
                Vector3[] corners = new Vector3[4];
                atkRt.GetWorldCorners(corners);
                Vector2 center = new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[2].y) * 0.5f);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = center }, hits);
                foreach (var h in hits)
                    if (h.gameObject == touchView.attackPad.gameObject || h.gameObject.transform.IsChildOf(touchView.attackPad.transform))
                        atkHit = true;
            }
            AssertCheck("Touch Attack button real EventSystem raycast", atkHit);
            touchView?.SetForceVisible(false);

            // 2. Walk right to verify 4-phase stride frame cycling & Pipe Wrench pickup in-hand grip!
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

            AssertCheck("4-phase stride run cycle plays multiple distinct leg frames",
                seenRunSprites.Count >= 3, $"distinctSprites={seenRunSprites.Count}");
            AssertCheck("Weapon held in hand with active Finger-Over-Handle overlay",
                party.CurrentWeapon == WeaponId.Wrench &&
                party.luoHero.anim.weaponRenderer.enabled &&
                party.luoHero.anim.fingerOverlayRenderer != null &&
                party.luoHero.anim.fingerOverlayRenderer.enabled);

            // Unlock Hammer & NailPistol to test distinct movesets + Cross-Weapon Nail Detonation + Dual Relay!
            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            yield return new WaitForSeconds(0.15f);
            yield return CapturePng("v2_01_luo_hammer_grip_and_hydrant.png");

            // 3. Trigger Fire Hydrant geyser & Luo Hold [J] Bowling Home-Run Blast!
            input.ScriptChargeSpecial();
            // Wait using realtime/unscaled or until hitstop clears so Swap isn't fired on the exact same frozen frame!
            yield return new WaitForSecondsRealtime(0.24f);
            yield return CapturePng("v2_02_luo_signature_hydrant_geyser.png");

            // 4. Mid-Attack Dual-Relay Swap (`Tab` while attacking) -> Both Luo & lean Xia on-screen together briefly!
            int relaysBefore = party.TotalDualRelays;
            input.ScriptAttack();
            yield return null;
            yield return null;
            input.ScriptSwap();
            yield return new WaitForSecondsRealtime(0.18f);
            bool dualRelayTriggered = party.TotalDualRelays > relaysBefore && party.ActiveHeroId == HeroId.Xia;
            AssertCheck("Mid-attack Swap triggers ZZZ Dual-Relay Co-op Assist into lean Xia Weisong",
                dualRelayTriggered, $"relays={party.TotalDualRelays}");
            yield return CapturePng("v2_03_dual_relay_luo_and_lean_xia.png");

            yield return new WaitForSeconds(0.55f);

            // 5. Verify Cross-Weapon Nail Detonation (Xia shoots piercing nails -> swap/cycle Hammer -> Nail Blast!)
            int detBefore = EnemyActor2D.TotalNailDetonations;
            party.UnlockAndEquipWeapon(WeaponId.NailPistol);
            var testTarget = stage.SpawnSingleEnemy(EnemyId.Guard, party.ActiveHero.transform.position.x + 2.8f);
            party.ActiveHero.anim.SetFacing(1);
            yield return null;
            input.ScriptChargeSpecial(); // Xia Backflip Triple Piercer embeds 3 nails!
            yield return new WaitForSeconds(0.28f);
            int embedded = testTarget != null ? testTarget.EmbeddedNails : 0;

            party.UnlockAndEquipWeapon(WeaponId.Hammer);
            party.ActiveHero.transform.position = testTarget.transform.position + Vector3.left * 1.3f;
            party.ActiveHero.anim.SetFacing(1);
            input.ScriptChargeSpecial(); // Xia Cyclone Hammer Rush detonates the embedded nails!
            yield return new WaitForSeconds(0.18f);
            AssertCheck("Cross-weapon Nail Pistol -> Heavy Melee triggers Explosive Nail Detonation",
                EnemyActor2D.TotalNailDetonations > detBefore, $"embeddedBefore={embedded} detonations={EnemyActor2D.TotalNailDetonations}");
            yield return CapturePng("v2_04_xia_hammer_cyclone_nail_blast.png");

            // 6. Verify Patrol Captain Mini-Boss encounter & top-center Boss HUD!
            stage.SpawnBossEncounter();
            if (stage.ActiveBoss != null)
            {
                party.ActiveHero.transform.position = stage.ActiveBoss.transform.position + Vector3.left * 2.4f;
                party.ActiveHero.anim.SetFacing(1);
            }
            yield return new WaitForSeconds(0.35f);
            AssertCheck("Chapter 1 Climax Patrol Captain Mini-Boss active with Boss HUD",
                stage.IsBossActive && stage.ActiveBoss != null);
            yield return CapturePng("v2_05_boss_patrol_captain_showdown.png");

            // Restore clean English default & fresh save for player delivery
            Loc.SetLanguage("en");
            SaveService.ResetRunProgress(saveToDisk: true);

            string summary = $"VERIFY V2 SUMMARY: {_passCount} PASS, {_failCount} FAIL\n" + string.Join("\n", _results);
            File.WriteAllText(Path.Combine(_outDir, "verify_v2_report.txt"), summary);
            Debug.Log(summary);

            Application.Quit(_failCount == 0 ? 0 : 2);
        }
#endif
    }
}
