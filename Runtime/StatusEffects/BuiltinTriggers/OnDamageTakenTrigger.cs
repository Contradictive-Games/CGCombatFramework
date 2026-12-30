using UnityEngine;

namespace CG.CombatFramework
{
    public enum TakenWhen { Landed, Avoided, Either }

    [System.Serializable, TypeMenu("Triggers/On Damage Taken")]
    [BlockInfo("Runs actions when damage aimed at the host lands, is evaded or misses, or either. Can be limited to damage types, crits or a Minimum Damage, and can skip periodic damage. Other is the attacker.",
    Example = "Thorns: deal 5 damage back to the attacker")]
    public sealed class OnDamageTakenTrigger : TriggerBehavior<DamageReceivedEvent>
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


        protected override bool Read(in DamageReceivedEvent evt, StatusEffectInstance effect, out TriggerRead read)
        {
            read = default;
            var result = evt.Result;
            if (!DamageFilter.Passes(in result, when, types, critsOnly, ignorePeriodic, minimumDamage)) return false;
            if (ReferenceEquals(evt.Source, effect.Host)) return false;
            var ctx = result.Request.Context;
            read = new TriggerRead(evt.Source, in ctx.Hit, result.Total, ctx.ProcDepth);
            return true;
        }
    }
}
