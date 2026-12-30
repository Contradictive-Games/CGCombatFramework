using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Status Effects/Remove Effect")]
    [BlockInfo("Removes every stack of the effect from the subject.", Example = "Water puts out Burn"), MovedFrom(false, sourceClassName: "RemoveEffectPayload")]
    public sealed class RemoveEffectAction : IAction
    {
        [SerializeField] private StatusEffectDefinition effect;
        [FormerlySerializedAs("from")]
        [SerializeField, Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if (unit != null && unit.TryGet<IStatusEffects>(out var effects)) effects.RemoveAll(effect);
        }
    }
}
