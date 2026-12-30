using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Flow/If ... Else")]
    [BlockInfo("Runs Then when every condition passes, otherwise runs Otherwise.", Example = "If Hit Zone Head then Deal Damage 30, otherwise Deal Damage 10"), MovedFrom(false, sourceClassName: "ConditionalPayload")]
    public sealed class ConditionalAction : IAction
    {
        [SerializeReference, SelectType, Tooltip("All conditions that must be met")]
        private ICondition[] conditions = System.Array.Empty<ICondition>();
        [Header("Actions")]
        [SerializeReference, SelectType, Tooltip("All actions that will be executed if conditions are met")]
        private IAction[] then = System.Array.Empty<IAction>();
        [SerializeReference, SelectType, Tooltip("All actions that will be executed if conditions are not me")]
        private IAction[] otherwise = System.Array.Empty<IAction>();


        public void Apply(in ActionContext ctx)
        {
            Actions.ApplyAll(conditions.All(in ctx) ? then : otherwise, in ctx);
        }
    }
}
