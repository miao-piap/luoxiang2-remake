using System;
using System.Collections.Generic;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Formation data and rules, split out of HeroPartyDirector.
    /// Slots hold selectable deployed forms only; XiaClassic is the
    /// temporary opening battle form and never occupies a slot.
    /// This class owns no scene objects: the director performs the
    /// actual hero activation when a toggle asks for a switch.
    /// </summary>
    internal sealed class PartyFormationState
    {
        public readonly CharacterFormId[] Slots = new CharacterFormId[3]
        {
            CharacterFormId.None,
            CharacterFormId.LuoClassic,
            CharacterFormId.None
        };

        public CharacterFormId ActiveFormId { get; set; } = CharacterFormId.XiaClassic;

        public int ActiveSlotIndex => FindSlotOfForm(ActiveFormId);
        public bool IsXiaWindDeployed => Contains(CharacterFormId.XiaWind);
        public bool IsZhuoDeployed => Contains(CharacterFormId.ZhuoNinja);

        public bool Contains(CharacterFormId form)
        {
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] == form) return true;
            return false;
        }

        public int FindSlotOfForm(CharacterFormId form)
        {
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] == form) return i;
            return -1;
        }

        public void ResetToDefault()
        {
            Slots[0] = CharacterFormId.None;
            Slots[1] = CharacterFormId.LuoClassic;
            Slots[2] = CharacterFormId.None;
            ActiveFormId = CharacterFormId.XiaClassic;
        }

        // Battle roster: deployed forms, plus opening XiaClassic while
        // he is still battle-available. Classic is never in Slots, so
        // team UI / HUD lists never show him.
        public List<CharacterFormId> BattleForms(bool xiaClassicBattleAvailable)
        {
            var forms = new List<CharacterFormId>();
            if (xiaClassicBattleAvailable) forms.Add(CharacterFormId.XiaClassic);
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] != CharacterFormId.None) forms.Add(Slots[i]);
            return forms;
        }

        public CharacterFormId FirstOccupiedForm()
        {
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] != CharacterFormId.None) return Slots[i];
            return CharacterFormId.LuoClassic;
        }

        // Formation normalization (save restore / migration): a slot may
        // only hold a selectable form, each hero once. Anything else
        // becomes empty; empty formation falls back to Luo deployed.
        // Active form is reconciled last.
        public void Normalize(Func<CharacterFormId, bool> isFormUnlocked, bool xiaClassicBattleAvailable)
        {
            var seenHeroes = new HashSet<HeroId>();
            for (int i = 0; i < Slots.Length; i++)
            {
                CharacterFormId f = Slots[i];
                if (f == CharacterFormId.None) continue;
                if (!isFormUnlocked(f) || !seenHeroes.Add(CharacterFormMeta.GetBaseHero(f)))
                    Slots[i] = CharacterFormId.None;
            }
            if (Slots[0] == CharacterFormId.None
                && Slots[1] == CharacterFormId.None
                && Slots[2] == CharacterFormId.None)
                Slots[1] = CharacterFormId.LuoClassic;

            if (ActiveFormId == CharacterFormId.XiaClassic)
            {
                if (!xiaClassicBattleAvailable)
                    ActiveFormId = FirstOccupiedForm();
            }
            else if (FindSlotOfForm(ActiveFormId) < 0)
            {
                ActiveFormId = FirstOccupiedForm();
            }
        }

        internal readonly struct ToggleResult
        {
            public readonly bool Success;
            public readonly string ErrorKey;
            public readonly bool Deployed;
            // Form the director must switch control to, or None.
            public readonly CharacterFormId SwitchTo;

            public ToggleResult(bool success, string errorKey, bool deployed, CharacterFormId switchTo)
            {
                Success = success;
                ErrorKey = errorKey;
                Deployed = deployed;
                SwitchTo = switchTo;
            }
        }

        /// <summary>
        /// THE formation interaction: clicking a form card toggles it.
        /// Not deployed -> fills the first empty slot (same-hero other
        /// form replaces its slot; full party prompts to remove someone
        /// first). Deployed -> removed, freeing its slot.
        /// </summary>
        public ToggleResult Toggle(CharacterFormId form, Func<CharacterFormId, bool> isFormUnlocked)
        {
            if (!isFormUnlocked(form))
                return new ToggleResult(false, "team_locked", false, CharacterFormId.None);

            int deployedAt = FindSlotOfForm(form);
            if (deployedAt >= 0)
            {
                int otherOccupied = -1;
                for (int i = 0; i < Slots.Length; i++)
                    if (i != deployedAt && Slots[i] != CharacterFormId.None) { otherOccupied = i; break; }
                if (otherOccupied < 0)
                    return new ToggleResult(false, "team_err_last_hero", false, CharacterFormId.None);
                Slots[deployedAt] = CharacterFormId.None;
                CharacterFormId switchTo = ActiveFormId == form
                    ? Slots[otherOccupied] : CharacterFormId.None;
                return new ToggleResult(true, "", false, switchTo);
            }

            HeroId targetHero = CharacterFormMeta.GetBaseHero(form);
            int slotIdx = -1;
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] != CharacterFormId.None
                    && CharacterFormMeta.GetBaseHero(Slots[i]) == targetHero)
                { slotIdx = i; break; } // same hero: replace that form in place
            }
            if (slotIdx < 0)
                for (int i = 0; i < Slots.Length; i++)
                    if (Slots[i] == CharacterFormId.None) { slotIdx = i; break; }
            if (slotIdx < 0)
                // Party full: prompt to remove someone first, never auto-kick.
                return new ToggleResult(false, "team_err_same_name", false, CharacterFormId.None);

            CharacterFormId prevForm = Slots[slotIdx];
            Slots[slotIdx] = form;
            // Replacing the active form's slot, or manually deploying wind
            // while opening-classic Xia is fighting, moves control to the
            // newly deployed form. Deploying anyone else changes nothing.
            CharacterFormId deploySwitch =
                ActiveFormId == prevForm
                || (ActiveFormId == CharacterFormId.XiaClassic && form == CharacterFormId.XiaWind)
                    ? form : CharacterFormId.None;
            return new ToggleResult(true, "", true, deploySwitch);
        }
    }
}
