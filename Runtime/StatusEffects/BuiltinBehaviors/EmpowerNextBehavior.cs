using System;
using UnityEngine;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Empower Next Attack")]
    [BlockInfo("The host's next attack is empowered, then one stack is used. A whole burst/channel counts as one stack and every unit that is hit gets the bonus. The multiplier needs a Status Modifier step in the pipeline.",
    Example = "Ambush: next attack within 5s deals double damage and always crits")]
    public sealed class EmpowerNextBehavior : IStatusEffectBehavior
    {
        [SerializeField, Tooltip("Abilities that get the bonus. Empty = any ability")]
        private AbilityDefinition[] abilities = Array.Empty<AbilityDefinition>();
        [SerializeField, Min(0f), Tooltip("1.5 = +50% damage")]
        private float multiplier = 1f;
        [SerializeField, Tooltip("Always crits. CannotCrit and NoCrit Tag still win")]
        private bool forceCrit;
        [SerializeField, Tooltip("Added to the damage of the attack")]
        private DamageFlags flags;
        [SerializeReference, SelectType, Tooltip("Runs after each hit of the attack that lands. Damage dealt here doesn't get bonus")]
        private IAction[] onHit = Array.Empty<IAction>();

        public float Multiplier => multiplier;
        public bool ForceCrit => forceCrit;
        public DamageFlags Flags => flags;

        internal void ApplyOnHit(in ActionContext ctx)
        {
            if(onHit == null || onHit.Length == 0) return;
            Actions.ApplyAll(onHit, ctx.WithoutEmpower());
        }

        internal static EmpowerNextBehavior Take(IUnit unit, AbilityDefinition ability)
        {
            if(!unit.Find<IStatusEffects>(out var effects)) return null;
            var active = effects is StatusEffectsComponent component ? component.Empowers : effects.Active;
            for(int i = 0; i < active.Count; i++)
            {
                var behaviors = active[i].Definition.Behaviors.OrEmpty();
                for(int j = 0; j < behaviors.Length; j++)
                {
                    if(!(behaviors[j] is EmpowerNextBehavior empower) || !empower.Matches(ability)) continue;
                    effects.RemoveStacks(new StatusEffectHandle(active[i]), 1, EffectRemoveReason.Expired);
                    return empower;
                }
            }
            return null;
        }

        private bool Matches(AbilityDefinition ability)
        {
            if(abilities == null || abilities.Length == 0) return true;
            for(int i = 0; i < abilities.Length; i++)
            {
                if(ReferenceEquals(abilities[i], ability)) return true;
            }

            return false;
        }
    }
}
