using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Reload")]
    [BlockInfo("Runs actions when the host finishes a reload. Can be limited to one ability. Other = host.", Example = "Fresh Magazine, gain 20% damage for 3s after reload")]
    public sealed class OnReloadedTrigger : TriggerBehavior<ReloadCompletedEvent>
    {
        [FormerlySerializedAs("firable"), SerializeField, Tooltip("Empty = any ability")] private AbilityDefinition ability;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in ReloadCompletedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = new TriggerRead(effect.Host, default, 0f, 0);
            return ability == null || (evt.Ability != null && evt.Ability.Definition == ability);
        }
    }
}
