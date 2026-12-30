using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Actions At Point")]
    [BlockInfo("Runs actions once at the delivery origin, with no target. Use it for actions that work on the hit point.", Example = "Blink: Move Origin to Aim Point, then Actions At Point with Teleport (Source, Hit Point)"), MovedFrom(false, sourceClassName: "PayloadsEmission")]
    public sealed class AtPointDelivery : IDelivery
    {
        [FormerlySerializedAs("payloads"), SerializeReference, SelectType] private IAction[] actions = System.Array.Empty<IAction>();

        public void Deliver(in DeliveryContext ctx)
        {
            var context = ctx.Action;
            var normal = context.Hit.Normal != Vector3.zero ? context.Hit.Normal : Vector3.up;
            var here = context.Retarget(null, new HitData(ctx.Origin, normal, ctx.Direction));
            Actions.ApplyAll(actions, in here);
        }
    }
}
