using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Health/Deal Damage")]
    [BlockInfo("Sends damage to the subject, which runs through their damage pipeline. On Hit runs only when the hit lands, On Avoided only when it is evaded or misses, not immune.",
    Example = "12 Physical damage to the target"), MovedFrom(false, sourceClassName: "DamagePayload")]
    public sealed class DamageAction : IAction
    {
        [Header("Damage Settings")]
        [SerializeField, Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;
        [SerializeField] private ScalableValue amount = new(10f);
        [SerializeField] private DamageType type;
        [SerializeField] private DamageFlags flags;
        [Header("After the Hit")]
        [SerializeReference, SelectType, Tooltip("Runs only when the hit lands. Fully shielded hit still lands")]
        private IAction[] onHit = System.Array.Empty<IAction>();
        [SerializeReference, SelectType, Tooltip("Runs only when the hit is evaded or missed. Immune runs neither")]
        private IAction[] onAvoided = System.Array.Empty<IAction>();

        public void Apply(in ActionContext ctx)
        {
            var target = ctx.GetUnit(subject);
            if(target == null || !target.TryGet<IHealth>(out var health)) return;
            float value = amount.Evaluate(in ctx);

            if(value <= 0f) return;

            var empower = ReferenceEquals(target, ctx.SourceUnit) ? null : ctx.Empower;
            var request = empower != null
                ? new DamageRequest(value, type, in ctx, flags | empower.Flags)
                : new DamageRequest(value, type, ctx.WithoutEmpower(), flags);
            var result = health.ApplyDamage(in request);
            if (result.Landed)
            {
                Actions.ApplyAll(onHit, in ctx);
                empower?.ApplyOnHit(in ctx);
            }
            else if(result.Avoided) Actions.ApplyAll(onAvoided, in ctx);
        }
    }
}
