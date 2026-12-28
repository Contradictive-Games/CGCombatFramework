using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Effect Applied")]
    [BlockInfo("Runs payload when another status effect lands on host. Other = unit that applied it. Amount = its stacks.", Example = "Ice Armor, Whoever slows host is slowed as well")]
    public sealed class OnEffectAppliedTrigger : TriggerBehavior<StatusEffectAppliedEvent>
    {
        [SerializeField, Tooltip("Empty = any effect")] private StatusEffectDefinition effectType;
        [SerializeField, Tooltip("Ignore refreshes and added stacks")] private bool newOnly = true;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in StatusEffectAppliedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = default;
            if(ReferenceEquals(evt.Effect, effect) || (newOnly && evt.PreviousStacks > 0)) return false;
            if(effectType != null && evt.Effect.Definition != effectType) return false;
            read = new TriggerRead(evt.Effect.SourceUnit, default, evt.Effect.Stacks, 0);
            return true;
        }
    }
}
