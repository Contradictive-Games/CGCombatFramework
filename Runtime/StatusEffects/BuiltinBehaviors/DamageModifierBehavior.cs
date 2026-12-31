using System;
using UnityEngine;

namespace CG.CombatFramework
{
    public enum DamageSide { Incoming, Outgoing }
    public enum ModifierAgainst { Anyone, Applier, OthersThanApplier }


    [Serializable, TypeMenu("Damage Modifier")]
    [BlockInfo("Multiplies the damage the host takes or deals while the effect is active. Different effects multiply each other, stacks of one effect add up. Requires status modifier step in pipeline.",
    Example = "Death Mark: host takes 30% more damage from the applier")]
    public sealed class DamageModifierBehavior : IStatusEffectBehavior
    {
        [SerializeField, Tooltip("Incoming: damage host takes \nOutgoing: damage host deals")]
        private DamageSide side = DamageSide.Incoming;
        [SerializeField, Min(0f), Tooltip("1.3 = +30%, 0.9 = -10%")]
        private float multiplier = 1f;
        [SerializeField, Min(0f), Tooltip("Count the bonus once per stack. 1.1 at 3 stacks = +30%")]
        private bool perStack;
        [SerializeField, Tooltip("Who the other unit in the hit has to be to receive the damage modifier. Applier includes its owner and summons")]
        private ModifierAgainst against = ModifierAgainst.Anyone;
        [SerializeField, Tooltip("Empty = any damage type")]
        private DamageType[] types = Array.Empty<DamageType>();

        [SerializeReference, SelectType, Tooltip("All must pass. Source = attacker \nTarget = defender")]
        private ICondition[] conditions = Array.Empty<ICondition>();

        internal float MultiplierFor(StatusEffectInstance effect, DamageSide hostSide, in DamageCalculation calc)
        {
            if(side != hostSide || !DamageFilter.Matches(types, calc.Request.Type)) return 1f;
            if(against != ModifierAgainst.Anyone)
            {
                var other = side == DamageSide.Incoming ? calc.Request.Context.SourceUnit : calc.TargetUnit;
                if(IsApplier(effect, other) != (against == ModifierAgainst.Applier)) return 1f;
            }

            if(conditions != null && conditions.Length > 0 && !Passes(in calc)) return 1f;

            return Mathf.Max(0f, perStack ? 1f + (multiplier - 1f) * effect.Stacks : multiplier);
        }


        private bool Passes(in DamageCalculation calc)
        {
            var ctx = calc.Request.Context;
            if(!ReferenceEquals(ctx.TargetUnit, calc.TargetUnit)) ctx = ctx.Retarget(calc.TargetUnit, in ctx.Hit);
            return conditions.All(in ctx);
        }

        private static bool IsApplier(StatusEffectInstance effect, IUnit other)
        {
            var applier = effect.SourceUnit;
            return applier != null && other != null && ReferenceEquals(applier.Root(), other.Root());
        }
    }
}
