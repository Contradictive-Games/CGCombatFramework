using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Health/Heal")]
    [BlockInfo("Heals the subject, and runs through their heal pipeline if one is present. Does nothing to dead units.",
    Example = "Lifesteal: Subject Source, amount 0.2 with a Triggered Amount scaler"), MovedFrom(false, sourceClassName: "HealPayload")]
    public sealed class HealAction : IAction
    {
        [Header("Heal Settings")]
        [SerializeField, Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;
        [SerializeField] private ScalableValue amount = new(10f);
        [SerializeField] private HealFlags flags;

        public void Apply(in ActionContext ctx)
        {
            var target = ctx.GetUnit(subject);
            if(target == null || !target.TryGet<IHealth>(out var health)) return;

            float value = amount.Evaluate(in ctx);
            if(value > 0f) health.ApplyHeal(new HealRequest(value, in ctx, flags));
        }
    }
}
