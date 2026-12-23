using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Normal-attack combo execution per form, split out of
    /// HeroPartyDirector: Xia classic fists / wind gusts + mini
    /// tornado, Zhuo blade + kunai fan, Luo hammer moveset hitbox.
    /// Damage/timing values are unchanged.
    /// </summary>
    internal sealed class HeroNormalComboExecutor
    {
        private readonly HeroPartyDirector _party;
        public HeroNormalComboExecutor(HeroPartyDirector party) => _party = party;

        public void PerformNormalComboStep()
        {
            // Ailisi: Xia Weisong SUPPORT. Slow deliberate combo, low damage.
            // No magic crystal (classic) = bare fists only, NO wind.
            // Wind form (after buying magic) = wind gust + mini tornado.
            if ((_party.ActiveFormId == CharacterFormId.XiaClassic || _party.ActiveFormId == CharacterFormId.XiaWind) && _party.xiaHero != null)
            {
                _party.AutoSnapMeleeFacingInternal();
                bool windForm = _party.ActiveFormId == CharacterFormId.XiaWind;
                int stepIdx = _party.AttackState.ComboStep % 3;
                _party.AttackState.ComboStep = (stepIdx + 1) % 3;
                _party.AttackState.PendingIsFinisher = stepIdx == 2;
                _party.AttackState.ComboResetTimer = 1.25f;
                int dir = _party.xiaHero.Facing;
                Color mint = new Color(0.32f, 0.96f, 0.78f);
                AudioDirector.Instance?.Play(windForm ? SfxId.WindCast : SfxId.SwingLight,
                    0.04f * stepIdx, _party.xiaHero.transform.position.x);
                if (stepIdx == 2)
                {
                    _party.AttackState.AttackCooldown = 0.60f;
                    _party.xiaHero.anim?.PlayAttackClip(2, 0.48f);
                    if (windForm)
                    {
                        Vector3 torPos = _party.xiaHero.transform.position + new Vector3(dir * 3.0f, 0f, 0f);
                        torPos.x = Mathf.Clamp(torPos.x, 1.2f, StreetBounds.WorldLength - 1.2f);
                        _party.StartCoroutine(_party.SkillsInternal.RunXiaMiniTornadoRoutine(torPos, 14f));
                    }
                    else
                    {
                        // Classic 3rd hit: heavy straight punch + knockback (no wind).
                        _party.xiaHero.ApplyCombatLunge(new Vector2(dir * 2.2f, 0f), 0.18f);
                        _party.DealMeleeAreaInternal(_party.xiaHero.transform.position + new Vector3(dir * 1.45f, 0.95f, 0f), 1.75f,
                            13f, 12f, new Vector2(dir * 4.2f, 0.8f),
                            breaksShield: false, shieldDamage: 6f,
                            addsStunStack: false, applyWindAmp: false, applyBleed: false, normalAttack: true);
                    }
                }
                else
                {
                    _party.AttackState.AttackCooldown = stepIdx == 0 ? 0.44f : 0.46f;
                    _party.xiaHero.anim?.PlayAttackClip(stepIdx, 0.36f);
                    _party.xiaHero.ApplyCombatLunge(new Vector2(dir * 1.6f, 0f), 0.16f);
                    if (windForm)
                    {
                        _party.ProjectilesInternal.SpawnHeroMagicProj(_party.xiaHero, _party.windBladeProjSprite, 15.5f, 0f,
                            stepIdx == 0 ? 9f : 10f, 4f, 9.2f, 2, Color.white, mint, true, false, 0.30f);
                    }
                    else
                    {
                        Vector3 atkCenter = _party.xiaHero.transform.position + new Vector3(dir * 1.35f, 0.95f, 0f);
                        _party.DealMeleeAreaInternal(atkCenter, 1.60f, stepIdx == 0 ? 8f : 9f, stepIdx == 0 ? 6f : 7f,
                            new Vector2(dir * (stepIdx == 0 ? 2.2f : 2.6f), 0.4f),
                            breaksShield: false, shieldDamage: 0f,
                            addsStunStack: false, applyWindAmp: false, applyBleed: false, normalAttack: true);
                    }
                }
                return;
            }

            // V28 Zhuo Jiabin · Ninja: Hit 1-2 melee blade slash, HIT 3 throws Kunai fan (all Bleed!)
            if (_party.ActiveFormId == CharacterFormId.ZhuoNinja && _party.zhuoHero != null)
            {
                _party.AutoSnapMeleeFacingInternal();
                int stepIdx = _party.AttackState.ComboStep % 3;
                _party.AttackState.ComboStep = (stepIdx + 1) % 3;
                _party.AttackState.PendingIsFinisher = stepIdx == 2;
                _party.AttackState.ComboResetTimer = 1.05f;
                int dir = _party.zhuoHero.Facing;
                Color crim = new Color(1f, 0.28f, 0.34f);

                if (stepIdx == 2)
                {
                    _party.AttackState.AttackCooldown = 0.42f;
                    _party.zhuoHero.anim?.PlayAttackClip(2, 0.40f);
                    AudioDirector.Instance?.Play(SfxId.BladeSlash, 0.08f, _party.zhuoHero.transform.position.x);
                    // v21-sample: step 3 keeps the original blue-silver kunai + trail (no extra layer).
                    _party.ProjectilesInternal.SpawnHeroMagicProj(_party.zhuoHero, _party.kunaiProjSprite, 21f, -8f, 18f, 6f, 8.8f, 1, Color.white, crim, false, true, 0.22f);
                    _party.ProjectilesInternal.SpawnHeroMagicProj(_party.zhuoHero, _party.kunaiProjSprite, 22f, 0f, 22f, 8f, 9.2f, 2, Color.white, crim, false, true, 0.26f);
                    _party.ProjectilesInternal.SpawnHeroMagicProj(_party.zhuoHero, _party.kunaiProjSprite, 21f, 8f, 18f, 6f, 8.8f, 1, Color.white, crim, false, true, 0.22f);
                }
                else
                {
                    _party.AttackState.AttackCooldown = 0.30f;
                    _party.zhuoHero.anim?.PlayAttackClip(stepIdx, 0.30f); // v29: clip = arc = cooldown 300ms
                    _party.zhuoHero.ApplyCombatLunge(new Vector2(dir * 5.4f, 0f), 0.16f);
                    AudioDirector.Instance?.Play(SfxId.BladeSlash, 0.04f * stepIdx, _party.zhuoHero.transform.position.x);
                    Vector3 atkCenter = _party.zhuoHero.transform.position + new Vector3(dir * 1.20f, 1.0f, 0f);
                    // v21-sample: wide ink-arc sequence (down on step 1, up on step 2),
                    // behind the character, peak synced to this hit frame.
                    _party.DealMeleeAreaInternal(atkCenter, 1.85f, stepIdx == 0 ? 26f : 30f, 20f,
                        new Vector2(dir * 3.0f, 0.5f), breaksShield: false, shieldDamage: 10f,
                        addsStunStack: false, applyWindAmp: false, applyBleed: true, normalAttack: true);
                }
                return;
            }

            var ms = CombatCatalog.GetLuoHammerMoveset();
            int len = ms.NormalCombo.Length;
            int curComboIdx = _party.AttackState.ComboStep % len;
            var step = ms.NormalCombo[curComboIdx];
            bool isFinisher = curComboIdx == len - 1;
            _party.AttackState.ComboResetTimer = 1.0f;
            _party.AttackState.ComboStep = (curComboIdx + 1) % len;
            _party.BeginAttackStateMachineInternal(_party.ActiveHeroId, step, ms.SlashColor, isFinisher: isFinisher, comboIdx: curComboIdx);
        }

        public void ExecuteMoveHitbox(HeroController2D actor, HeroId heroId, MoveStepSpec step, Color slashColor)
        {
            if (actor == null) return;
            int dir = actor.Facing;
            float finalDmg = step.Damage;
            float finalPoise = step.PoiseDamage;

            actor.anim?.PlayAttackStrike(_party.AttackState.PendingComboIdx, Mathf.Max(0.20f, step.Cooldown * 0.9f));

            if (Mathf.Abs(step.LungeSpeed) > 0.2f)
            {
                float vy = actor.IsGrounded ? 0f : 0.6f;
                actor.ApplyCombatLunge(new Vector2(dir * step.LungeSpeed, vy), 0.18f);
            }

            Vector3 heroPos = actor.transform.position;
            AudioDirector.Instance?.Play(heroId == HeroId.Luo || step.BreaksShield ? SfxId.SwingHeavy : SfxId.SwingLight, 0f, heroPos.x);

            // v31: Luo hammer arc VFX at the strike frame (peak synced
            // to the hitbox below, truncated at enemy contact).
            // Luo hammer arc already spawned at windup (v43), see
            // BeginAttackStateMachine.

            bool addsStun = heroId == HeroId.Luo;
            float effectiveReach = step.Reach + (heroId == HeroId.Xia && _party.ActiveFormId == CharacterFormId.XiaWind ? 0.35f : 0f);
            switch (step.Style)
            {
                case AttackMotionStyle.OverheadSmash:
                    _party.DealMeleeAreaInternal(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 0.85f, 0f), effectiveReach * 0.78f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                case AttackMotionStyle.UppercutLaunch:
                    _party.DealMeleeAreaInternal(heroPos + new Vector3(dir * (effectiveReach * 0.55f), 1.05f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.ShieldDamage, addsStun, normalAttack: true);
                    break;

                default:
                    _party.DealMeleeAreaInternal(heroPos + new Vector3(dir * (effectiveReach * 0.58f), 0.95f, 0f), effectiveReach * 0.75f, finalDmg, finalPoise,
                        new Vector2(dir * step.KnockVelocity.x, step.KnockVelocity.y), step.BreaksShield, step.ShieldDamage, addsStun, normalAttack: true);
                    break;
            }
        }

    }
}
