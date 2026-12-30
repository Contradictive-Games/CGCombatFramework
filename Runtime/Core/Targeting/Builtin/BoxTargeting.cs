using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Box (line with width)")]
    [BlockInfo("Finds units inside a box that starts at the origin and reaches Length forward, Width wide and Height tall.", Example = "A wide sword slash or a charge path"), MovedFrom(false, sourceClassName: "BoxQuery")]
    public sealed class BoxTargeting : ITargeting
    {
        [SerializeField, Min(0f), Tooltip("Forward from origin")] private float length = 6f;
        [SerializeField, Min(0f)] private float width = 2f;
        [SerializeField, Min(0f)] private float height = 2f;
        [SerializeField, Tooltip("Keep box level ignoring vertical aim")] private bool flatten = true;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private QueryTriggerInteraction triggers = QueryTriggerInteraction.Collide;
        [SerializeField, Tooltip("Skip dead units. Turn off for revive spells")] private bool ignoreDead = true;


        public void FindTargets(in DeliveryContext ctx, HitCollector results)
        {
            Vector3 forward = ctx.Direction;
            if(flatten) forward.y = 0f;
            if(forward.sqrMagnitude < 0.0001f) return;
            forward.Normalize();

            Vector3 center = ctx.Origin + forward * (length * 0.5f);
            var halfExtents = new Vector3(width * 0.5f, height * 0.5f, length * 0.5f);
            var source = ctx.Action.SourceUnit;
            var buffer = PhysicsBuffers.Colliders;
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, buffer, Quaternion.LookRotation(forward), mask, triggers);

            for(int i = 0; i < count; i++)
            {
                if(!HitResolver.TryResolve(buffer[i], out var unit, out _) || ReferenceEquals(unit, source)) continue;
                if(ignoreDead && !unit.IsAlive) continue;
                Vector3 point = HitResolver.ClosestPoint(buffer[i], ctx.Origin);
                float along = Mathf.Max(0f, Vector3.Dot(point - ctx.Origin, forward));
                results.Add(unit, new HitData(point, -forward, forward), along);
            }
        }
    }
}
