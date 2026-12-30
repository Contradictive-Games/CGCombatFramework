using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Health/Kill")]
    [BlockInfo("Kills the subject outright.", Example = "Execute targets below 10% health"), MovedFrom(false, sourceClassName: "KillPayload")]
    public sealed class KillAction : IAction
    {
        [FormerlySerializedAs("who")]
        [UnityEngine.SerializeField, UnityEngine.Tooltip("Who will receive this")]
        private Subject subject = Subject.Target;

        public void Apply(in ActionContext ctx)
        {
            var unit = ctx.GetUnit(subject);
            if(unit != null && unit.TryGet<IHealth>(out var health)) health.Kill(in ctx);
        }
    }
}
