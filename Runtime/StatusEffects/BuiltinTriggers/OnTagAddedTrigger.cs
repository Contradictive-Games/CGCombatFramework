using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Tag Added")]
    [BlockInfo("Runs payload when host gains a tag or one of its child tags. Other = host.", Example = "Unstoppable, when Stunned, dispel 1 debuff")]
    public sealed class OnTagAddedTrigger : TriggerBehavior<TagAddedEvent>
    {
        [SerializeField, Tooltip("Empty = any tag")] private CombatTag tag;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in TagAddedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = new TriggerRead(effect.Host, default, 0f, 0);
            return tag == null || evt.Tag.IsOrDescendedFrom(tag);
        }
    }
}
