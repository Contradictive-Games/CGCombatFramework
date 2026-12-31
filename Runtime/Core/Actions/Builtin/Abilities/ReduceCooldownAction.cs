using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    public enum CooldownPick { All, RandomCooling }

    [Serializable, TypeMenu("Abilities/Reduce Cooldown")]
    [BlockInfo("Shortens (or finishes) cooldowns on the subject's abilities and can refund charges. No slot = every equipped ability. Random Cooling picks one ability that is on cooldown.", Example = "Crits reduce all cooldowns by 1s, or a kill resets one random ability"), MovedFrom(false, sourceClassName: "ReduceCooldownPayload")]
    public sealed class ReduceCooldownAction : IAction
    {
        [FormerlySerializedAs("who")]
        [SerializeField, Tooltip("Who will receive this")] private Subject subject = Subject.Source;
        [SerializeField, Tooltip("All: every ability, or only the one in Slot \nRandom Cooling: one random ability that is on cooldown, or missing charges when Refund Charges is set")]
        private CooldownPick pick = CooldownPick.All;
        [SerializeField, Tooltip("Used by All. Empty = every equipped ability")]
        private AbilitySlot slot;
        [SerializeField, Tooltip("Used by Random Cooling. Slots it can pick from, empty = any slot")]
        private AbilitySlot[] pool = Array.Empty<AbilitySlot>();
        [SerializeField] private ScalableValue seconds = new(1f);
        [SerializeField, Tooltip("Finishes cooldowns outright")] private bool finish;
        [SerializeField, Min(0), Tooltip("Charges given back")] private int refundCharges;

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if(unit == null || !unit.TryGet<AbilityLoadout>(out var loadout)) return;
            float amount = finish ? 0f : seconds.Evaluate(in ctx);
            if(pick == CooldownPick.RandomCooling)
            {
                var picked = PickCooling(loadout, ctx.Random);
                if(picked != null) Affect(picked, amount);
                return;
            }
            if(slot != null)
            {
                if(loadout.TryGet(slot, out var ability)) Affect(ability, amount);
                return;
            }
            foreach(var ability in loadout.Abilities)
            {
                Affect(ability, amount);
            }
        }

        private Ability PickCooling(AbilityLoadout loadout, IGameRandom random)
        {
            int count = 0;
            foreach(var ability in loadout.Abilities)
            {
                if(InPool(loadout, ability) && IsCooling(ability)) count++;
            }
            if(count == 0) return null;

            int index = count == 1 ? 0 : Mathf.Min((int)(random.Value() * count), count - 1);
            foreach(var ability in loadout.Abilities)
            {
                if(InPool(loadout, ability) && IsCooling(ability) && index-- == 0) return ability;
            }
            return null;
        }

        private bool InPool(AbilityLoadout loadout, Ability ability)
        {
            if(pool == null || pool.Length == 0) return true;
            for(int i = 0; i < pool.Length; i++)
            {
                if(loadout.TryGet(pool[i], out var found) && ReferenceEquals(found, ability)) return true;
            }
            return false;
        }

        private bool IsCooling(Ability ability)
        {
            var gates = ability.Gates;
            for(int i = 0; i < gates.Count; i++)
            {
                if(gates[i] is ICooldown cooldown && cooldown.Remaining > 0f) return true;
                if(refundCharges > 0 && gates[i] is IChargeCounter charges && charges.Charges < charges.MaxCharges) return true;
            }
            return false;
        }

        private void Affect(Ability ability, float amount)
        {
            var gates = ability.Gates;
            for(int i = 0; i < gates.Count; i++)
            {
                if(gates[i] is ICooldown cooldown) cooldown.Reduce(finish ? cooldown.Remaining : amount);
                if(refundCharges > 0 && gates[i] is IChargeCounter charges) charges.AddCharges(refundCharges);
            }
        }
    }
}
