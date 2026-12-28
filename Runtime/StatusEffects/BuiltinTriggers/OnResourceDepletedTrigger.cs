using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Resource Depleted")]
    [BlockInfo("Runs payload when one of host's resources hits 0. Other = whoever emptied it. Amount = how much was left before.", Example = "Shield Break, Knock back everyone nearby when Shield depleted")]
    public sealed class OnResourceDepletedTrigger : TriggerBehavior<ResourceDepletedEvent>
    {
        [SerializeField, Tooltip("Empty = any resource")] private ResourceType resource;

        protected override bool Read(in ResourceDepletedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            var ctx = evt.Source;
            read = new TriggerRead(evt.Change.Source, in ctx.Hit, evt.Change.Old, ctx.ProcDepth);
            return resource == null || evt.Change.Resource.Type == resource;
        }
    }
}
