using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Everyone (no physics)")]
    [BlockInfo("Every registered unit, without physics. Optionally only those within Max Distance of the origin.", Example = "A map-wide boss shout"), MovedFrom(false, sourceClassName: "EveryoneQuery")]
    public sealed class EveryoneTargeting : ITargeting
    {
        [SerializeField, Min(0f), Tooltip("0 = the whole map")] 
        private float maxDistance;
        [SerializeField] private bool includeSource;
        [SerializeField, FormerlySerializedAs("aliveOnly"), Tooltip("Skip dead units. Turn off for revive spells")] private bool ignoreDead = true;

        public void FindTargets(in DeliveryContext ctx, HitCollector results)
        {
            var source = ctx.Action.SourceUnit;
            float maxSqr = maxDistance > 0f ? maxDistance * maxDistance : float.MaxValue;
            var all = CombatServices.Units.All;
            for(int i = 0; i < all.Count; i++)
            {
                var unit = all[i];
                if(!includeSource && ReferenceEquals(unit, source)) continue;
                if(ignoreDead && !unit.IsAlive) continue;
                Vector3 to = unit.Transform.position - ctx.Origin;
                float sqr = to.sqrMagnitude;
                if(sqr > maxSqr) continue;
                float distance = Mathf.Sqrt(sqr);
                Vector3 dir = distance > 0.0001f ? to / distance : ctx.Direction;
                results.Add(unit, new HitData(unit.Transform.position, -dir, dir), distance);
            }
        }
    }
}