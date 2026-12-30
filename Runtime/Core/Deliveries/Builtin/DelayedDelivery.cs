using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Flow/Delayed Delivery")]
    [BlockInfo("Waits Delay seconds of combat time, then runs its deliveries. Origin and aim are locked in when it starts.", Example = "Telegraphed strike: Delayed 1s, then Hit (Sphere 3m) with Deal Damage"), MovedFrom(false, sourceClassName: "DelayedEmission")]
    public sealed class DelayedDelivery : IDelivery
    {
        [SerializeField, Min(0f), Tooltip("Seconds of combat time, origin & aim are fixed when it was aimed - not afte delay")]
        private float delay = 1f;
        [SerializeField, Tooltip("Cancelled if the source dies/despawns")]
        private bool cancelIfSourceDies;
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType] private IDelivery[] deliveries;

        public void Deliver(in DeliveryContext ctx) => CombatScheduler.Schedule(delay, deliveries, in ctx, cancelIfSourceDies);
    }
}
