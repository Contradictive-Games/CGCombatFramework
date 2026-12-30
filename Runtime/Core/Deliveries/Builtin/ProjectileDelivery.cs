using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace CG.CombatFramework
{
    [System.Serializable, TypeMenu("Projectile")]
    [BlockInfo("Launches a pooled projectile that flies every tick, with optional spread, gravity arcs, homing, pierce and bounces. On Hit Unit runs for each unit it hits, On Stop runs where it ends.", Example = "Grenade: gravity 9.81, Arc To Aim Point, On Stop runs Hit (Sphere 4m) with Deal Damage"), MovedFrom(false, sourceClassName: "ProjectileEmission")]
    public sealed class ProjectileDelivery : IDelivery
    {
        [Header("Delivery Settings")]
        [SerializeField] private Projectile prefab;
        [SerializeField, Range(0f, 45f)] private float spreadDegrees = 0f;
        [SerializeField, Tooltip("Whether vertical spread can be added. False for top-down")] private bool horizontalSpreadOnly = true;

        [Header("Flight Settings")]
        [SerializeField, Min(0f)] private float speed = 25f;
        [SerializeField, Min(0.01f)] private float lifetime = 2f;
        [SerializeField, Min(0f)] private float radius = 0f;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private QueryTriggerInteraction triggers = QueryTriggerInteraction.Collide;
        [SerializeField, Min(0), Tooltip("How many extra units it can pass through after first")] private int pierce = 0;
        [SerializeReference, SelectType, Tooltip("Units that fail these are passed through \nEmpty = hits everyone \n Source = shooter \nTarget = unit in the way")]
        private ICondition[] canHit = System.Array.Empty<ICondition>();

        [Header("Arc")]
        [SerializeField, Min(0f), Tooltip("Downward pull in m/s^2. 0 = straight line")]
        private float gravity = 0f;
        [SerializeField, Tooltip("Launch at the angle that lands on the aim bound (gravity must be above 0 and long enough lifeTime)")]
        private bool arcToAimPoint = false;

        [Header("Homing")]
        [SerializeField, Tooltip("Degrees per second it turns toward target. 0 = no homing")] private float homingTurnRate = 0f;
        [SerializeField, Tooltip("How far it looks for hostile when no target")] private float homingRadius = 15f;
        [SerializeField, Tooltip("Aim this far above target's pivot")] private float homingHeight = 1f;

        [Header("Bounc")]
        [SerializeField, Min(0), Tooltip("Will ricochet off level geometry this many times")]
        private int bounces = 0;
        [SerializeField, Range(0f, 1f), Tooltip("As %")] private float bounceSpeedKept = 0.8f;

        [Header("Impact")]
        [SerializeReference, SelectType, Tooltip("Runs on each unit hit, usually a Hit with Unit targeting")]
        private IDelivery[] onHitUnit = System.Array.Empty<IDelivery>();
        [SerializeReference, SelectType, Tooltip("Runs where it stops for any reason (like a wall, or end of lifetime)")]
        private IDelivery[] onStop = System.Array.Empty<IDelivery>();
        [SerializeField, Tooltip("True = stops at last unit it can hit, runs OnStop there \nOff = flies on without hitting more units, unit a wall or end of lifetime")]
        private bool stopAfterLastUnit = true;

        public void Deliver(in DeliveryContext ctx)
        {
            if (prefab == null) return;

            var flight = new ProjectileFlight(speed, lifetime, radius, mask, triggers, pierce, onHitUnit, onStop, stopAfterLastUnit,
                gravity, arcToAimPoint, homingTurnRate, homingRadius, homingHeight, bounces, bounceSpeedKept, canHit);

            Vector3 dir = AimMath.Spread(ctx.Direction, spreadDegrees, horizontalSpreadOnly, ctx.Action.Random);
            var shot = new DeliveryContext(in ctx.Action, ctx.Origin, dir, ctx.AimPoint);
            ProjectilePool.Get(prefab).Launch(in shot, in flight);

        }
    }
}
