using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Repeat")]
    [BlockInfo("Runs its deliveries Count times in a row. Random spread inside is rolled again each time.", Example = "Shotgun: Repeat x8 of Hit (Raycast with 8 degree spread)"), MovedFrom(false, sourceClassName: "RepeatEmission")]
    public sealed class RepeatDelivery : IDelivery
    {
        [SerializeField, Min(1)] private int count = 2;
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType] private IDelivery[] deliveries = System.Array.Empty<IDelivery>();

        public void Deliver(in DeliveryContext ctx)
        {
            if (deliveries == null) return;
            for(int i = 0; i < count; i++)
            {
                deliveries.DeliverAll(in ctx);
            }
        }
    }
}
