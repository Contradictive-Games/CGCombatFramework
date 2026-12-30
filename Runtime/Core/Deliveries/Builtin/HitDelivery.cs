using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Hit")]
    [BlockInfo("Finds targets with its Targeting, sorts them nearest first, keeps those that pass every Filter (up to Max Targets), then runs its Actions on each one.", Example = "Raycast + Relation Hostile filter + Deal Damage 12 = a hitscan bullet"), MovedFrom(false, sourceClassName: "Delivery")]
    public sealed class HitDelivery : IDelivery
    {
        [FormerlySerializedAs("query"), SerializeReference, SelectType] private ITargeting targeting;
        [SerializeReference, SelectType] private ICondition[] filters = System.Array.Empty<ICondition>();
        [SerializeField, Min(1)] private int maxTargets = 32;
        [FormerlySerializedAs("payloads"), SerializeReference, SelectType] private IAction[] actions = System.Array.Empty<IAction>();

        public void Deliver(in DeliveryContext ctx)
        {
            using var sample = CombatProfiler.HitDelivery.Auto();
            
            if(targeting == null) return;

            var hits = HitCollector.Rent();
            try
            {
                targeting.FindTargets(in ctx, hits);
                hits.SortByDistance();

                var context = ctx.Action;
                int applied = 0;
                for(int i = 0; i < hits.Hits.Count && applied < maxTargets; i++)
                {
                    var hit = hits.Hits[i];
                    var perHit = context.Retarget(hit.Unit, hit.Hit);
                    if(!filters.All(in perHit)) continue;

                    Actions.ApplyAll(actions, in perHit);
                    applied++;
                }
            }
            finally
            {
                HitCollector.Return(hits);
            }
        }
    }
}