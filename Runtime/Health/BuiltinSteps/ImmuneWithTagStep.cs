using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Shared/Immune With Tag")]
    [BlockInfo("Cancels the hit or heal as Immune while the target has the tag. Damage is also cancelled by the immunity tag of its damage type. Skipped by Cannot Block.", Example = "Damage: State.Invulnerable during a dodge roll. Heals: State.HealBlock from a curse")]
    public sealed class ImmuneWithTagStep : IPipelineStep
    {
        [SerializeField, Tooltip("What tag must be present to cancel the hit or heal")] private CombatTag tag;

        public void Process(ref HealthCalculation calc)
        {
            if(calc.CannotBlock) return;
            var tags = calc.TargetUnit.Tags;
            var type = calc.DamageType;
            if(tags.Has(tag) || (type != null && tags.Has(type.ImmunityTag))) calc.Cancel(HitResult.Immune);
        }
    }
}
