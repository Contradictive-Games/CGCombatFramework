using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Effect Removed")]
    [BlockInfo("Runs payload when another status effect ends on the host by expiring, being dispelled, or dying. Other = unit that applied it. Amount = its stacks", Example = "Aftershock, when 'Frozen' ends, deal 10 damage to host")]
    public sealed class OnEffectRemovedTrigger : TriggerBehavior<StatusEffectRemovedEvent>
    {
        [SerializeField, Tooltip("Empty = any effect")] private StatusEffectDefinition effectType;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in StatusEffectRemovedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = default;
            if(evt.Reason == EffectRemoveReason.Despawned || ReferenceEquals(evt.Effect, effect)) return false;
            if(effectType != null && evt.Effect.Definition != effectType) return false;
            read = new TriggerRead(evt.Effect.SourceUnit, default, evt.Effect.Stacks, 0);
            return true;
        }
    }
}
