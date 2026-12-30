using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    public enum DeliveryDirection { Keep, Down, TowardAimPoint, TowardTarget }

    [Serializable, TypeMenu("Flow/Move Origin")]
    [BlockInfo("Moves the origin to the aim point, source, target or current origin (plus Offset), optionally re-aims, then runs its deliveries from there.", Example = "Meteor: Move Origin to Aim Point with offset (0, 15, 0), direction Down, then a Projectile"), MovedFrom(false, sourceClassName: "EmitFromEmission")]
    public sealed class MoveOriginDelivery : IDelivery
    {
        [SerializeField] private OriginPoint from = OriginPoint.AimPoint;
        [SerializeField] private Vector3 offset;
        [SerializeField] private DeliveryDirection direction = DeliveryDirection.Keep;
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType] private IDelivery[] deliveries = Array.Empty<IDelivery>();

        public void Deliver(in DeliveryContext ctx)
        {
            Vector3 point = ctx.PointAt(from) + offset;
            Vector3 dir = Direction(in ctx, point, direction);
            var moved = new DeliveryContext(in ctx.Action, point, dir, ctx.AimPoint);
            deliveries.DeliverAll(in moved);
        }


        private static Vector3 Direction(in DeliveryContext ctx, Vector3 point, DeliveryDirection deliveryDirection)
        {
            Vector3 toward;
            switch (deliveryDirection)
            {
                case DeliveryDirection.Down: return Vector3.down;
                case DeliveryDirection.TowardAimPoint:
                    toward = ctx.AimPoint - point;
                    break;
                case DeliveryDirection.TowardTarget:
                    var target = ctx.Action.TargetUnit;
                    toward = target != null ? target.Transform.position - point : ctx.Direction;
                    break;
                default: return ctx.Direction;
            }
            return toward.sqrMagnitude > 0.0001f ? toward.normalized : ctx.Direction;
        }
    }
}
