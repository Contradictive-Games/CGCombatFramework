using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Abilities/Reduce Cooldown")]
    [BlockInfo("Shortens (or finishes) cooldowns on the subject's abilities and can refund charges. No slot = every equipped ability.", Example = "Crits reduce all cooldowns by 1s"), MovedFrom(false, sourceClassName: "ReduceCooldownPayload")]
    public sealed class ReduceCooldownAction : IAction
    {
        [FormerlySerializedAs("who")]
        [SerializeField, Tooltip("Who will receive this")] private Subject subject = Subject.Source;
        [SerializeField, Tooltip("Empty = every equipped ability")]
        private AbilitySlot slot;
        [SerializeField] private ScalableValue seconds = new(1f);
        [SerializeField, Tooltip("Finishes cooldowns outright")] private bool finish;
        [SerializeField, Min(0), Tooltip("Charges given back")] private int refundCharges;

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if(unit == null || !unit.TryGet<AbilityLoadout>(out var loadout)) return;
            float amount = finish ? 0f : seconds.Evaluate(in ctx);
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
