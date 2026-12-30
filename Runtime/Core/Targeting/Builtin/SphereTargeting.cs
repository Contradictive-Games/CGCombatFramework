using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Sphere (area)")]
    [BlockInfo("Finds units within Radius of the origin, aim point, source or target.", Example = "Grenade explosion centered on where it landed"), MovedFrom(false, sourceClassName: "SphereQuery")]
    public sealed class SphereTargeting : ITargeting
    {
        [SerializeField, Tooltip("Origin: where delivery starts (muzzle, or the target for Deliver At Target) \nAimPoint: where the owner aims (grenade)\nSource: caster (shockwave) \nTarget: unit in context (missile hitting target)")]
        private OriginPoint center = OriginPoint.Origin;
        [SerializeField, Min(0f)] private float radius = 4f;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private QueryTriggerInteraction triggers = QueryTriggerInteraction.Collide;
        [SerializeField, Tooltip("Include source (caster) unit in the targets that receive actions")]
        private bool includeSource;
        [SerializeField, Tooltip("Skip dead units. Turn off for revive spells")] private bool ignoreDead = true;

        public void FindTargets(in DeliveryContext ctx, HitCollector results)
        {
            Vector3 c = ctx.PointAt(center);
            var source = ctx.Action.SourceUnit;
            var buffer = PhysicsBuffers.Colliders;
            int count = Physics.OverlapSphereNonAlloc(c, radius, buffer, mask, triggers);

            for(int i = 0; i < count; i++)
            {
                if(!HitResolver.TryResolve(buffer[i], out var unit, out _)) continue;
                if(!includeSource && ReferenceEquals(unit, source)) continue;
                if(ignoreDead && !unit.IsAlive) continue;

                Vector3 point = HitResolver.ClosestPoint(buffer[i], c);
                Vector3 offset = point - c;
                float distance = offset.magnitude;
                Vector3 dir = distance > 0.0001f ? offset / distance : ctx.Direction;
                results.Add(unit, new HitData(point, -dir, dir), distance);
            }
        }

    }
}
