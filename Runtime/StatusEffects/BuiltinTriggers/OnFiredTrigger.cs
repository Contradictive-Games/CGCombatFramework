using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Fired")]
    [BlockInfo("Runs payloads each time the host fires. Can be limited to one firable. Other = host. Amount = shot's power.", Example = "Every 5th shot also fires a rocket")]
    public sealed class OnFiredTrigger : TriggerBehavior<FiredEvent>
    {
        [SerializeField, Tooltip("Empty = any firable")] private FirableDefinition firable;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in FiredEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = new TriggerRead(effect.Host, default, evt.Power, 0);
            return firable == null || evt.Firable.Definition == firable;
        }
    }
}
