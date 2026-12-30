using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    public interface IKnockbackReceiver
    {
        public void ApplyKnockback(Vector3 impulse, in ActionContext ctx);
    }

    public enum KnockbackDirection { AwayFromSource, AlongHit, SourceForward }

    [System.Serializable, TypeMenu("Movement/Knockback")]
    [BlockInfo("Pushes the subject through its knockback receiver (such as Rigidbody Knockback), reduced by an optional resistance stat.", Example = "Shotgun blast: 6 force away from the source"), MovedFrom(false, sourceClassName: "KnockbackPayload")]
    public sealed class KnockbackAction : IAction
    {
        [SerializeField, Tooltip("Who will receive this")] private Subject subject = Subject.Target;
        [SerializeField] private ScalableValue force = new(8f);
        [SerializeField] private KnockbackDirection direction = KnockbackDirection.AwayFromSource;
        [SerializeField, Min(0f), Tooltip("Upward force added to push")] private float lift;
        [SerializeField, Tooltip("Optional target stat, 0 -> 1. 0.5 = halves the push")] private StatType resistance;


        public void Apply(in ActionContext ctx)
        {
            var target = ctx.GetUnit(subject);
            if(target == null || !target.TryGet<IKnockbackReceiver>(out var receiver)) return;

            float amount = force.Evaluate(in ctx) * (1f - Mathf.Clamp01(target.GetStat(resistance)));
            if(Mathf.Abs(amount) < 0.0001f) return;

            var impulse = Direction(in ctx, target, direction, lift) * amount;
            receiver.ApplyKnockback(impulse, in ctx);
            GameEvents.Raise(target, new KnockbackEvent(target, ctx.SourceUnit, impulse));
        }

        private static Vector3 Direction(in ActionContext ctx, IUnit target, KnockbackDirection dir, float lift = 0f)
        {
            var source = ctx.SourceUnit;
            Vector3 d = dir switch
            {
                KnockbackDirection.AlongHit => ctx.Hit.Direction,
                KnockbackDirection.SourceForward when source != null => source.Transform.forward,
                _ when source != null => target.Transform.position - source.Transform.position,
                _ => ctx.Hit.Direction
            };

            d.y = 0f;
            if(d.sqrMagnitude < 0.0001f) d = -target.Transform.forward;
            return (d.normalized + Vector3.up * lift).normalized;
        }
    }
}
