using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// Engine-truth VFX acceptance capture (debug/editor only).
    /// Runs the real battle: Luo (hammer) attacks a real riot-shield
    /// Guard, dumps frames every 10ms of game time + a CSV (hero /
    /// guard x, phase, sprite, shield hp) so acceptance judges the
    /// shipped timing, not a collage.
    ///
    /// v44: true slow motion (GameFeelDirector.TimeScaleBase, hitstop
    /// scales with it instead of snapping back to 1x), each combo
    /// step isolated (earlier steps whiff with no guard, the guard
    /// is spawned during the previous recovery, outside the trimmed
    /// GIF), guard placed at hammer-contact distance per step
    /// (atk1 1.68u / atk2 1.85u / atk3 2.02u from Luo), plus whiff
    /// sequences for steps 2 and 3. GIF assembly samples the dumped
    /// frames; the CSV is the timing truth.
    /// Usage: player -luo2-vfxcap &lt;outdir&gt;
    /// </summary>
    public sealed class LuoVfxEngineCapture : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private string _outDir;
        private StreamWriter _csv;

        private void Start()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, "-luo2-vfxcap");
            if (idx < 0) return;
            _outDir = (idx + 1 < args.Length && !args[idx + 1].StartsWith("-"))
                ? args[idx + 1]
                : Path.Combine(Application.dataPath, "../VfxCap");
            Directory.CreateDirectory(_outDir);
            StartCoroutine(Run());
        }

        private IEnumerator CaptureFrame(string seq, int frame, float gameT,
            HeroPartyDirector party, EnemyActor2D guard)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                File.WriteAllBytes(Path.Combine(_outDir, $"{seq}_{frame:000}.png"),
                    tex.EncodeToPNG());
                Destroy(tex);
            }
            var hero = party != null ? party.ActiveHero : null;
            string spr = hero != null && hero.anim != null && hero.anim.bodyRenderer != null
                && hero.anim.bodyRenderer.sprite != null
                ? hero.anim.bodyRenderer.sprite.name : "";
            _csv.WriteLine(string.Join(",",
                seq, frame, gameT.ToString("F3"),
                hero != null ? hero.transform.position.x.ToString("F3") : "",
                hero != null ? hero.transform.position.y.ToString("F3") : "",
                guard != null ? guard.transform.position.x.ToString("F3") : "",
                guard != null ? guard.ShieldHp.ToString("F1") : "",
                party != null ? party.CurrentAttackPhase.ToString() : "",
                spr));
            _csv.Flush();
        }

        private IEnumerator Run()
        {
            Screen.SetResolution(960, 540, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1.2f);

            var flow = GameFlowUiController.Instance;
            if (flow != null && flow.piaomiaoSplash != null && flow.piaomiaoSplash.IsPlaying)
                flow.piaomiaoSplash.SkipInstantForTest();
            yield return new WaitForSecondsRealtime(0.4f);
            flow?.OnClickNewGame();
            yield return new WaitForSecondsRealtime(0.6f);
            if (flow != null && flow.openingCutscene != null && flow.openingCutscene.IsPlaying)
                flow.openingCutscene.SkipCutscene();
            yield return new WaitForSecondsRealtime(0.6f);

            var party = HeroPartyDirector.Instance;
            var stage = Chapter1StageDirector.Instance;
            var input = InputIntentSource.Instance;
            var dlg = DialogueBannerView.Instance;
            if (party == null || stage == null || input == null)
            {
                Debug.LogError("[VfxCap] directors missing");
                Application.Quit(2);
                yield break;
            }

            for (int i = 0; i < 6 && dlg != null && dlg.IsMandatoryDialogueActive; i++)
            {
                dlg.DismissDialogue();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            party.UnlockAllForTest();
            party.ResetAllCooldowns();
            if (party.ActiveHeroId != HeroId.Luo)
                party.TrySwitchToSlot(1);
            yield return new WaitForSecondsRealtime(0.5f);
            if (flow != null && flow.hudRoot != null) flow.hudRoot.SetActive(false);
            if (dlg != null) dlg.gameObject.SetActive(false);
            input.ControlsEnabled = true;

            _csv = new StreamWriter(Path.Combine(_outDir, "frames.csv"));
            _csv.WriteLine("seq,frame,gameT,heroX,heroY,guardX,shieldHp,phase,sprite");

            // step = combo step under test; guardDx < 0 = whiff.
            yield return RunSequence(party, stage, input, "atk1_hit", 1, 1.68f);
            yield return RunSequence(party, stage, input, "atk2_hit", 2, 1.85f);
            yield return RunSequence(party, stage, input, "atk3_hit", 3, 2.02f);
            yield return RunSequence(party, stage, input, "atk2_whiff", 2, -1f);
            yield return RunSequence(party, stage, input, "atk3_whiff", 3, -1f);

            _csv.Close();
            GameFeelDirector.TimeScaleBase = 1f;
            Time.timeScale = 1f;
            Debug.Log("[VfxCap] done -> " + _outDir);
            Application.Quit(0);
        }

        private IEnumerator RunSequence(HeroPartyDirector party,
            Chapter1StageDirector stage, InputIntentSource input,
            string seq, int step, float guardDx)
        {
            foreach (var e in FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None))
                if (e != null) Destroy(e.gameObject);
            yield return null;
            yield return null;

            float laneY = StreetBounds.DefaultLaneY;
            float heroX = -16.0f;
            party.ActiveHero.TeleportTo(new Vector3(heroX, laneY, 0f));
            party.ActiveHero.anim?.SetFacing(1);
            party.ResetAllCooldowns();

            var rig = FindAnyObjectByType<ParallaxCameraRig2D>();
            if (rig != null) rig.enabled = false;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographicSize = 2.35f;
                cam.transform.position = new Vector3(heroX + 0.85f, laneY + 1.05f,
                    cam.transform.position.z);
            }
            Debug.developerConsoleVisible = false;
            party.GrantInvulnerability(60f);
            // Let the combo step reset so press 1 is always step 1.
            GameFeelDirector.TimeScaleBase = 1f;
            Time.timeScale = 1f;
            yield return new WaitForSeconds(1.2f);

            // True slow motion: hitstop/slow-mo scale with the base.
            GameFeelDirector.TimeScaleBase = 0.12f;
            Time.timeScale = 0.12f;
            yield return new WaitForSecondsRealtime(0.3f);

            EnemyActor2D guard = null;
            float gameT = 0f;
            int frame = 0;
            int pressesLeft = step;
            float nextPressAt = 0.30f;
            float spawnGuardAt = guardDx > 0f
                ? 0.30f + (step - 1) * 0.85f - 0.45f : -1f;
            if (step == 1 && guardDx > 0f) spawnGuardAt = 0.02f;
            float nextCaptureAt = 0f;
            float total = 0.30f + step * 0.85f + 0.55f;
            while (gameT < total)
            {
                if (guard == null && spawnGuardAt >= 0f && gameT >= spawnGuardAt)
                {
                    float gx = party.ActiveHero.transform.position.x + guardDx;
                    guard = stage.SpawnSingleEnemy(EnemyId.Guard, gx, laneY);
                    if (guard != null)
                    {
                        guard.anim?.SetFacing(-1);
                        guard.ConfigureAsTutorialShieldGuard(100000f);
                        guard.SetCaptureDummy();
                    }
                }
                if (pressesLeft > 0 && gameT >= nextPressAt
                    && party.CurrentAttackPhase == AttackPhase.None)
                {
                    // Re-pin the guard at contact distance for the
                    // tested step only; earlier steps whiffed.
                    if (guard != null && pressesLeft == 1)
                    {
                        float gx = party.ActiveHero.transform.position.x + guardDx;
                        guard.transform.position = new Vector3(gx, laneY, 0f);
                        var rb = guard.GetComponent<Rigidbody2D>();
                        if (rb != null) { rb.position = new Vector2(gx, laneY); rb.linearVelocity = Vector2.zero; }
                        guard.anim?.SetFacing(-1);
                        guard.SetCaptureDummy();
                    }
                    _csv.WriteLine($"# press seq={seq} step={step - pressesLeft + 1} gameT={gameT:F3}");
                    _csv.Flush();
                    input.ScriptAttack();
                    pressesLeft--;
                    nextPressAt = gameT + 0.85f;
                }
                if (gameT >= nextCaptureAt)
                {
                    yield return CaptureFrame(seq, frame++, gameT, party, guard);
                    nextCaptureAt = gameT + 0.01f;
                }
                yield return null;
                gameT += Time.deltaTime;
            }
            GameFeelDirector.TimeScaleBase = 1f;
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log($"[VfxCap] {seq} frames={frame} shieldHp={(guard != null ? guard.ShieldHp : -1f)}");
        }
#endif
    }
}
