using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Health/Heal")]
    [BlockInfo("Heals the subject. Does nothing to dead units.", Example = "Lifesteal: Subject Source, amount 0.2 with a Triggered Amount scaler"), MovedFrom(false, sourceClassName: "HealPayload")]
    public sealed class HealAction : IAction
    {
        [UnityEngine.Header("Heal Settings")]
        [UnityEngine.SerializeField, UnityEngine.Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;
        [UnityEngine.SerializeField] private ScalableValue amount = new(10f);

        public void Apply(in ActionContext ctx)
        {
            var target = ctx.GetUnit(subject);
            if(target == null || !target.TryGet<IHealth>(out var health)) return;

            float value = amount.Evaluate(in ctx);
            if(value > 0f) health.ApplyHeal(value, in ctx);
        }
    }
}
