using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Triggers/On Damage Dealt")]
    [BlockInfo("Runs actions when the host's damage lands, is evaded or misses, or either. Can be limited to damage types, crits or a Minimum Damage, and can skip periodic damage. Other is the unit that was attacked.",
    Example = "Lifesteal, or a 10% chance to chain lightning on hit")]
    public sealed class OnDamageDealtTrigger : TriggerBehavior<DamageDealtEvent>
    {
        [SerializeField, Tooltip("Landed: hit connects \nAvoided: evaded or misses \nEither: both")]
        private TakenWhen when = TakenWhen.Landed;
        [SerializeField, Tooltip("Empty = any damage type \nOtherwise, only run if it is one of the listed types")]
        private DamageType[] types = System.Array.Empty<DamageType>();
        [SerializeField, Tooltip("Only landed hits that crit. Avoided hits ignore this")]
        private bool critsOnly = false;
        [SerializeField]
        private bool ignorePeriodic = true;
        [SerializeField, Min(0f), Tooltip("Only landed hits of at least this much. Avoided hits ignore this")]
        private float minimumDamage;

        protected override bool Read(in DamageDealtEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = default;
            var result = evt.Result;
            if (!DamageFilter.Passes(in result, when, types, critsOnly, ignorePeriodic, minimumDamage)) return false;
            if (ReferenceEquals(evt.Target, effect.Host)) return false;
            var ctx = result.Request.Context;
            read = new TriggerRead(evt.Target, in ctx.Hit, result.Total, ctx.ProcDepth);
            return true;
        }
    }
}
