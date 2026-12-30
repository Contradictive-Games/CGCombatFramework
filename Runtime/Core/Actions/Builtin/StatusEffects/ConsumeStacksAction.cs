using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [Serializable, TypeMenu("Status Effects/Consume Stacks")]
    [BlockInfo("Removes every stack of the effect from the subject, then runs its actions with the number of stacks removed.", Example = "Detonate: consume Poison and deal 10 per stack with a Stacks scaler"), MovedFrom(false, sourceClassName: "ConsumeStacksPayload")]
    public sealed class ConsumeStacksAction : IAction
    {
        [SerializeField] private StatusEffectDefinition effect;
        [FormerlySerializedAs("from")]
        [SerializeField, Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;
        [SerializeField, Min(1), Tooltip("Do nothing below this many stacks")]
        private int minimumStacks = 1;
        [FormerlySerializedAs("payloads"), SerializeReference, SelectType]
        private IAction[] actions = Array.Empty<IAction>();

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if (unit == null || !unit.TryGet<IStatusEffects>(out var effects)) return;
            int stacks = effects.GetStacks(effect);
            if (stacks < minimumStacks) return;
            effects.RemoveAll(effect);
            var consumed = ctx.ForStacks(stacks);
            Actions.ApplyAll(actions, in consumed);
        }
    }
}
