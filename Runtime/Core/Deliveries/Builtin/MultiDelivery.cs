using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Multi Delivery")]
    [BlockInfo("Runs every delivery in the list from the same origin and aim.", Example = "Fire a projectile and a muzzle burst at the same time"), MovedFrom(false, sourceClassName: "MultiEmission")]
    public sealed class MultiDelivery : IDelivery
    {
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType] private IDelivery[] deliveries = new IDelivery[0];

        public void Deliver(in DeliveryContext ctx)
        {
            if(deliveries == null) return;
            for(int i =0;i<deliveries.Length; i++)
            {
                deliveries[i]?.Deliver(in ctx);
            }
        }
    }
}