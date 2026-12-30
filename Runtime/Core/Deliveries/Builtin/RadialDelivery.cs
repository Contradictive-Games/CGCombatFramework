using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Radial (ring, fan)")]
    [BlockInfo("Runs its deliveries Count times, spread evenly around a full ring (360) or a fan centered on the aim.", Example = "Nova: 12 projectiles in a 360 ring"), MovedFrom(false, sourceClassName: "RadialEmission")]
    public sealed class RadialDelivery : IDelivery
    {
        [SerializeField, Min(1), Tooltip("How many total will go off spread over the arc")]
        private int count = 8;
        [SerializeField, Range(0f, 360f), Tooltip("360 = full ring, less = fan centered on aim")]
        private float arc = 360f;
        [SerializeField, Tooltip("Degrees to add to every direction (for turning whole pattern)")]
        private float offset;
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType] private IDelivery[] deliveries = System.Array.Empty<IDelivery>();

        public void Deliver(in DeliveryContext ctx)
        {
            if (deliveries == null) return;
            bool ring = arc >= 359.9f;
            float reach = Vector3.Distance(ctx.Origin, ctx.AimPoint);
            for (int i = 0; i < count; i++)
            {
                float t = ring ? (float)i / count : count == 1 ? 0.5f : (float)i / (count - 1); //divide the count over the arc
                float angle = offset + (ring ? t * 360f : (t - 0.5f) * arc);
                Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * ctx.Direction;
                deliveries.DeliverAll(new DeliveryContext(in ctx.Action, ctx.Origin, dir, ctx.Origin + dir * reach));
            }
        }
    }
}
