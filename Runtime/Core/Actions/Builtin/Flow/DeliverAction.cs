using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    public enum DeliverFrom
    {
        Target, SourceAim, HitPoint
    }

    [System.Serializable, TypeMenu("Flow/Deliver At")]
    [BlockInfo("Starts deliveries from the target's position, the source's aim, or the hit point. Hits made this way count as one trigger level deeper.", Example = "Exploding corpse: On Kill, Deliver At Target with Hit (Sphere 3m) and Deal Damage"), MovedFrom(false, sourceClassName: "EmitAtPayload")]
    public sealed class DeliverAction : IAction
    {
        [FormerlySerializedAs("emitFrom"), SerializeField] private DeliverFrom deliverFrom = DeliverFrom.SourceAim;
        [FormerlySerializedAs("emissions"), SerializeReference, SelectType]
        private IDelivery[] deliveries = System.Array.Empty<IDelivery>();

        public void Apply(in ActionContext ctx)
        {
            if(!TryGetOrigin(in ctx, out var origin, out var direction, out var aimPoint)) return;
            var context = ctx.Nested(null);
            deliveries.DeliverAll(new DeliveryContext(in context, origin, direction, aimPoint));
        }

        private bool TryGetOrigin(in ActionContext ctx, out Vector3 origin, out Vector3 direction, out Vector3 aimPoint)
        {
            switch (deliverFrom)
            {
                case DeliverFrom.Target:
                    var target = ctx.TargetUnit;
                    if(target == null) break;
                    origin = aimPoint = target.Transform.position;
                    direction = target.Transform.forward;
                    return true;
                case DeliverFrom.SourceAim:
                    var source = ctx.SourceUnit;
                    if(source == null) break;
                    var aim = DeliveryContext.FromUnit(source, ctx.Cause);
                    origin = aim.Origin;
                    direction = aim.Direction;
                    aimPoint = aim.AimPoint;
                    return true;
                case DeliverFrom.HitPoint:
                    origin = aimPoint = ctx.Hit.Point;
                    direction = ctx.Hit.Direction.sqrMagnitude > 0.0001f ? ctx.Hit.Direction : Vector3.forward;
                    return true;
            }
            origin = direction = aimPoint = default;
            return false;
        }
    }
}
