using UnityEngine;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Fired")]
    [BlockInfo("Runs actions each time the host fires. Can be limited to one ability. Other = host. Amount = shot's power.", Example = "Every 5th shot also fires a rocket")]
    public sealed class OnFiredTrigger : TriggerBehavior<FiredEvent>
    {
        [FormerlySerializedAs("firable"), SerializeField, Tooltip("Empty = any ability")] private AbilityDefinition ability;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in FiredEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = new TriggerRead(effect.Host, default, evt.Power, 0);
            return ability == null || evt.Ability.Definition == ability;
        }
    }
}
