using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Unit (target, self, owner)")]
    [BlockInfo("Targets exactly one unit: the target already in the context, the source, or the source's owner.", Example = "Target on a projectile's On Hit Unit; Source for a self heal"), MovedFrom(false, sourceClassName: "UnitQuery")]
    public sealed class UnitTargeting : ITargeting
    {
        [SerializeField] private Subject subject = Subject.Target;
        [SerializeField, Tooltip("Skip dead units. Turn off for revive spells")] private bool ignoreDead = true;

        public void FindTargets(in DeliveryContext ctx, HitCollector results)
        {
            var unit = ctx.Action.GetUnit(subject);
            if(unit == null || (ignoreDead && !unit.IsAlive)) return;
            var hit = subject == Subject.Target ? ctx.Action.Hit : new HitData(unit.Transform.position, Vector3.up, ctx.Direction);
            results.Add(unit, hit, 0f);
        }
    }
}
