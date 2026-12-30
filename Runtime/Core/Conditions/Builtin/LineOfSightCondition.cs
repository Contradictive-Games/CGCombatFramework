using UnityEngine;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Line of Sight")]
    [BlockInfo("Passes when no wall stands between the unit and the attacker or the targeting origin", Example = "Grenade: a Hit filter measured from Targeting Origin, so walls give cover")]
    public sealed class LineOfSightCondition : ICondition
    {
        private const float k_Skin = 0.05f;

        [SerializeField, Tooltip("Attacker: from source unit \nTargeting Origin: from where targeting started")]
        private FallOffFrom from = FallOffFrom.TargetingOrigin;
        [SerializeField, Tooltip("Layers that block sight")]
        private LayerMask blockedBy = ~0;
        [SerializeField, Min(0f), Tooltip("Raises both ends of line, prevents floor and low steps blocking it")]
        private float height = 0.5f;

        public bool Evaluate(in ActionContext ctx)
        {
            var target = ctx.TargetUnit;
            if(target == null) return false;

            Vector3 start;
            if(from == FallOffFrom.TargetingOrigin)
            {
                if(ctx.Hit.Distance <= 0f) return true;
                start = ctx.Hit.Point - ctx.Hit.Direction * ctx.Hit.Distance;
            }
            else
            {
                var source = ctx.SourceUnit;
                if(source == null) return false;
                start = source.Transform.position;
            }

            Vector3 lift = Vector3.up * height;
            Vector3 eye = target.Transform.position + lift;
            Vector3 toStart = start + lift - eye;
            float distance = toStart.magnitude - k_Skin;
            if(distance <= 0f) return true;

            var buffer = PhysicsBuffers.Sight;
            int count = Physics.RaycastNonAlloc(eye, toStart.normalized, buffer, distance, blockedBy, QueryTriggerInteraction.Ignore);
            for(int i = 0; i < count; i++)
            {
                if(!HitResolver.TryResolve(buffer[i].collider, out _, out _)) return false;
            }
            return true;
        }
    }
}
