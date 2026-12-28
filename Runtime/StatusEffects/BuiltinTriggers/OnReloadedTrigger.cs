using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Reload")]
    [BlockInfo("Runs payloads when the host finishes a reload. Can be limited to one firable. Other = host.", Example = "Fresh Magazine, gain 20% damage for 3s after reload")]
    public sealed class OnReloadedTrigger : TriggerBehavior<ReloadCompletedEvent>
    {
        [SerializeField, Tooltip("Empty = any firable")] private FirableDefinition firable;

        protected override bool CanTriggerItself => false;

        protected override bool Read(in ReloadCompletedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = new TriggerRead(effect.Host, default, 0f, 0);
            return firable == null || (evt.Firable != null && evt.Firable.Definition == firable);
        }
    }
}
