using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Normal-attack combo / phase state, split out of
    /// HeroPartyDirector. Holds timers and the pending move step;
    /// the director executes hitboxes and presentation.
    /// </summary>
    internal sealed class HeroAttackState
    {
        public AttackPhase Phase { get; set; } = AttackPhase.None;
        public int ComboStep { get; set; }
        public float ComboResetTimer { get; set; }
        public float ComboCommitLock { get; set; }
        public float AttackCooldown { get; set; }
        public float PhaseTimer { get; set; }
        public float RecoveryTotalDuration { get; set; }
        public float BufferedAttackTimer { get; set; }

        public MoveStepSpec PendingStep { get; set; }
        public Color PendingSlashColor { get; set; }
        public bool PendingIsFinisher { get; set; }
        public int PendingComboIdx { get; set; }
        public HeroId PendingHeroId { get; set; }

        public void Cancel()
        {
            Phase = AttackPhase.None;
            PhaseTimer = 0f;
            BufferedAttackTimer = 0f;
            ComboCommitLock = 0f;
            AttackCooldown = 0f;
        }

        public void TickTimers(float dt)
        {
            if (AttackCooldown > 0f) AttackCooldown -= dt;
            if (ComboCommitLock > 0f) ComboCommitLock -= dt;
            if (ComboResetTimer > 0f)
            {
                ComboResetTimer -= dt;
                if (ComboResetTimer <= 0f) ComboStep = 0;
            }
        }
    }
}
