using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Healed")]
    [BlockInfo("Runs action when host is healed. Other = healer. Amount = health restored.", Example = "Overflowing, Being healed also restores 5 mana")]
    public sealed class OnHealedTrigger : TriggerBehavior<HealReceivedEvent>
    {
        [SerializeField, Min(0f), Tooltip("The minimum heal amount required to pass")]
        private float minimumHeal;

        protected override bool Read(in HealReceivedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            var result = evt.Result;
            var ctx = result.Context;
            read = new TriggerRead(evt.Source, in ctx.Hit, result.Healed, ctx.ProcDepth);
            return result.Healed > 0f && result.Healed >= minimumHeal;
        }
    }
}
