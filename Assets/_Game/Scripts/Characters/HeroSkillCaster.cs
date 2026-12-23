using System.Collections;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Form skill casting, split out of HeroPartyDirector: Luo charged
    /// earthshatter, Xia classic fist shockwave, Xia wind tornado and
    /// the wind mini-tornado. Coroutines run on the director (the
    /// MonoBehaviour host); damage/timing values are unchanged.
    /// Zhuo shuriken casting lives in HeroProjectileSpawner.
    /// </summary>
    internal sealed class HeroSkillCaster
    {
        private readonly HeroPartyDirector _party;
        private Coroutine _skillCastRoutine;
        public HeroSkillCaster(HeroPartyDirector party) => _party = party;
        public bool IsCasting => _skillCastRoutine != null;
        public void StopCasting()
        {
            if (_skillCastRoutine != null) { _party.StopCoroutine(_skillCastRoutine); _skillCastRoutine = null; }
        }

        public bool CastLuoAoeSkill(bool charged)
        {
            if (!_party.LuoSkillUnlocked || _party.ActiveHeroId != HeroId.Luo || _party.ActiveHero == null) return false;
            if (_party.LuoSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;
            _party.CancelActiveAttackInternal();
            _party.LuoSkillCooldownRemaining = HeroPartyDirector.LuoSkillCooldownDuration;
            if (charged) AudioDirector.Instance?.PlayBattleVoice("voice_luo_skill_full");
            else AudioDirector.Instance?.PlayBattleVoice("voice_luo_skill", 2);
            _party.RaiseLuoSkillCast();
            _skillCastRoutine = _party.StartCoroutine(RunLuoAoeSkillRoutine(charged));
            return true;
        }

        private IEnumerator RunLuoAoeSkillRoutine(bool charged = false)
        {
            var actor = _party.luoHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }

            actor.SetCombatMovementLock(true);
            _party.GrantInvulnerability(0.50f);
            actor.anim?.PlaySkillClip(0.66f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy, -0.10f, actor.transform.position.x);

            // Brief heroic leap-coil before earthshatter slam
            float t = 0f;
            const float windupDur = 0.15f;
            while (t < windupDur && actor != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windupDur);
                actor.anim?.SetAltitude(Mathf.Sin(u * Mathf.PI) * 0.42f);
                yield return null;
            }
            if (actor != null)
            {
                actor.anim?.SetAltitude(0f);
                actor.anim?.TriggerLandingSquash(0.12f);
                Vector3 impactPos = actor.transform.position;
                GameFeelDirector.Instance?.TriggerShake(charged ? 0.52f : 0.34f, charged ? 0.32f : 0.24f);
                if (charged) GameFeelDirector.Instance?.TriggerHitstop(0.09f);
                AudioDirector.Instance?.Play(charged ? SfxId.HammerFullRelease : SfxId.HammerHit, charged ? 0f : -0.06f, impactPos.x);
                // Ailisi: fully charged = 118 dmg (was 68) + instant 2.6s stun on normal foes
                _party.DealRadial360AreaInternal(impactPos + Vector3.up * 0.6f, charged ? 5.6f : 4.9f,
                    charged ? 118f : 68f, charged ? 80f : 55f,
                    charged ? new Vector2(6.0f, 2.2f) : new Vector2(4.4f, 1.6f),
                    breaksShield: false,
                    shieldDamage: charged ? 90f : 60f, addsStunStack: !charged,
                    instantStunSeconds: charged ? 2.6f : 0f);
            }

            yield return new WaitForSeconds(0.28f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }


        // Xia CLASSIC skill = heavy fist shockwave. No magic crystal = no wind magic.
        public bool TryCastXiaFistSkill()
        {
            if (!_party.LuoSkillUnlocked || _party.ActiveFormId != CharacterFormId.XiaClassic || _party.xiaHero == null) return false;
            if (_party.XiaSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;
            _party.CancelActiveAttackInternal();
            _party.XiaSkillCooldownRemaining = HeroPartyDirector.XiaSkillCooldownDuration;
            AudioDirector.Instance?.PlayBattleVoice("voice_xia_skill", 3);
            _party.RaiseXiaSkillCast();
            _skillCastRoutine = _party.StartCoroutine(RunXiaFistSkillRoutine());
            return true;
        }

        private IEnumerator RunXiaFistSkillRoutine()
        {
            var actor = _party.xiaHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }
            int dir = actor.Facing;
            actor.SetCombatMovementLock(true);
            _party.GrantInvulnerability(0.40f);
            actor.anim?.PlaySkillClip(0.52f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.SwingHeavy, 0f, actor.transform.position.x);
            yield return new WaitForSeconds(0.14f);
            if (actor != null)
            {
                Vector3 fistPos = actor.transform.position + new Vector3(dir * 1.05f, 0.95f, 0f);
                GameFeelDirector.Instance?.TriggerShake(0.24f, 0.20f);
                AudioDirector.Instance?.Play(SfxId.HitFleshHeavy, 0f, actor.transform.position.x);
                _party.DealMeleeAreaInternal(actor.transform.position + new Vector3(dir * 1.9f, 0.95f, 0f), 2.3f,
                    28f, 30f, new Vector2(dir * 6.5f, 1.6f),
                    breaksShield: false, shieldDamage: 24f,
                    addsStunStack: false, applyWindAmp: false, applyBleed: false);
            }
            yield return new WaitForSeconds(0.22f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        public bool TryCastXiaWindSkill()
        {
            if (!_party.XiaWindUnlocked || _party.ActiveFormId != CharacterFormId.XiaWind || _party.ActiveHero == null) return false;
            if (_party.XiaSkillCooldownRemaining > 0f || _skillCastRoutine != null) return false;

            _party.CancelActiveAttackInternal();
            _party.XiaSkillCooldownRemaining = HeroPartyDirector.XiaSkillCooldownDuration;
            AudioDirector.Instance?.PlayBattleVoice("voice_xia_skill", 3);
            _party.RaiseXiaSkillCast();
            _skillCastRoutine = _party.StartCoroutine(RunXiaWindSkillRoutine());
            return true;
        }

        private IEnumerator RunXiaWindSkillRoutine()
        {
            var actor = _party.xiaHero;
            if (actor == null) { _skillCastRoutine = null; yield break; }

            int dir = actor.Facing;
            actor.SetCombatMovementLock(true);
            _party.GrantInvulnerability(0.45f);
            actor.anim?.PlaySkillClip(0.76f, isRecast: false);
            AudioDirector.Instance?.Play(SfxId.WindCast, 0f, actor.transform.position.x);

            float t = 0f;
            const float windupDur = 0.12f;
            while (t < windupDur && actor != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windupDur);
                actor.anim?.SetAltitude(Mathf.Sin(u * Mathf.PI) * 0.22f);
                yield return null;
            }
            if (actor != null)
            {
                actor.anim?.SetAltitude(0f);
                Vector3 vortexPos = actor.transform.position + new Vector3(dir * 3.1f, 0f, 0f);
                vortexPos.x = Mathf.Clamp(vortexPos.x, 1.2f, StreetBounds.WorldLength - 1.2f);
                // Ailisi: big tornado gathers foes for 2.4s, low tick damage (support/control).
                // Tornado ticks run independently so Xia is not locked casting for its whole life.
                GameFeelDirector.Instance?.TriggerShake(0.18f, 0.18f);
                AudioDirector.Instance?.Play(SfxId.WindCast, 0.12f, vortexPos.x);
                _party.StartCoroutine(RunXiaTornadoTicksRoutine(vortexPos));
            }

            yield return new WaitForSeconds(0.16f);
            actor?.SetCombatMovementLock(false);
            _skillCastRoutine = null;
        }

        private IEnumerator RunXiaTornadoTicksRoutine(Vector3 vortexPos)
        {
            for (int pulse = 0; pulse < 5; pulse++)
            {
                BreakableProp2D.HitPropsNear(vortexPos, 4.8f);
                int hits = 0;
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                    float dx = Mathf.Abs(enemy.transform.position.x - vortexPos.x);
                    float dy = Mathf.Abs(enemy.transform.position.y - vortexPos.y);
                    if (dx <= 5.2f && dy <= StreetBounds.LaneWideHitTolerance + 0.55f)
                    {
                        enemy.PullToward(vortexPos, 0.55f);
                        enemy.ApplyLaunchAndHit(6f, 8f, Vector2.zero,
                            breaksShield: false,
                            shieldDamage: 4f, addsStunStack: false, applyWindAmp: true, applyBleed: false);
                        hits++;
                    }
                }
                _party.RegisterLandedHitsInternal2(hits, heavyFeel: false);
                yield return new WaitForSeconds(0.48f);
            }
        }

        public IEnumerator RunXiaMiniTornadoRoutine(Vector3 torPos, float damage)
        {
            for (int pulse = 0; pulse < 2; pulse++)
            {
                BreakableProp2D.HitPropsNear(torPos, 3.2f);
                int hits = 0;
                for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    var enemy = EnemyActor2D.ActiveEnemies[i];
                    if (enemy == null || enemy.IsDead || enemy.IsCutscenePuppet) continue;
                    float dx = Mathf.Abs(enemy.transform.position.x - torPos.x);
                    float dy = Mathf.Abs(enemy.transform.position.y - torPos.y);
                    if (dx <= 3.4f && dy <= StreetBounds.LaneWideHitTolerance + 0.4f)
                    {
                        enemy.PullToward(torPos, 0.45f);
                        enemy.ApplyLaunchAndHit(pulse == 0 ? damage : damage * 0.4f, 8f,
                            new Vector2(0f, 0.8f), breaksShield: false, shieldDamage: 4f, addsStunStack: false,
                            applyWindAmp: true, applyBleed: false);
                        hits++;
                    }
                }
                _party.RegisterLandedHitsInternal2(hits, heavyFeel: pulse == 0, normalAttack: true);
                yield return new WaitForSeconds(0.45f);
            }
        }

    }
}
