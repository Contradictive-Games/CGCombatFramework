using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace CG.CombatFramework
{
    [DisallowMultipleComponent]
    [AddComponentMenu(Globals.k_PACKAGE_NAME + "/Projectile")]
    public sealed class Projectile : MonoBehaviour, ITickable
    {
        private const float k_RetargetInterval = 0.25f;
        private const float k_OverlapRadius = 0.01f;

        private readonly HashSet<IUnit> alreadyHit = new(ReferenceComparer<IUnit>.Instance);
        private readonly List<HitCandidate> impacts = new();
        private ObjectPool<Projectile> pool;
        private Transform cachedTransform;
        private DeliveryContext shot;
        private ProjectileFlight flight;
        private Vector3 velocity;
        private Quaternion facing;
        private UnitHandle homingTarget;
        private float age;
        private float travelled;
        private float retargetTimer;
        private int unitsLeft;
        private int bouncesLeft;

        private Transform Body => cachedTransform is null ? cachedTransform = transform : cachedTransform;

        public bool IsInAir { get; private set; }
        public DeliveryContext Shot => shot;
        public Vector3 Velocity => velocity;

        internal void SetPool(ObjectPool<Projectile> owner) => pool = owner;

        internal void Launch(in DeliveryContext ctx, in ProjectileFlight settings)
        {
            shot = ctx;
            flight = settings;
            age = 0f;
            travelled = 0f;
            retargetTimer = 0f;
            unitsLeft = settings.Pierce + 1;
            bouncesLeft = settings.Bounces;
            alreadyHit.Clear();

            homingTarget = new UnitHandle(ctx.Action.TargetUnit);

            velocity = settings.ArcToAimPoint && settings.Gravity > 0f
                ? ArcVelocity(ctx.Origin, ctx.AimPoint, ctx.Direction, settings.Speed, settings.Gravity)
                : ctx.Direction.normalized * settings.Speed;

            facing = Facing(velocity, ctx.Direction);
            Body.SetPositionAndRotation(ctx.Origin, facing);
            gameObject.SetActive(true);
            IsInAir = true;
            CombatServices.TickSource.Register(this);

            var source = ctx.Action.SourceUnit;
            GameEvents.Raise(source, new ProjectileLaunchedEvent(source, this, ctx.Origin, velocity, ctx.Action.Cause));
        }

        public void Tick(float deltaTime)
        {
            using var sample = CombatProfiler.Projectiles.Auto();
            if (!IsInAir) return;

            age += deltaTime;
            Steer(deltaTime);
            if (flight.Gravity > 0f) velocity += Vector3.down * (flight.Gravity * deltaTime);

            Vector3 from = Body.position;
            Vector3 move = velocity * deltaTime;
            float step = move.magnitude;

            Vector3 dir = step > 0.00001f ? move / step : shot.Direction;

            var source = shot.Action.SourceUnit;
            bool thin = flight.Radius <= 0f;
            bool nearUnit = false;
            bool nearAnything = !thin || Sweep(from, from + move, source, out nearUnit);

            var buffer = PhysicsBuffers.Hits;
            int count = step <= 0.00001f || !nearAnything ? 0 : !thin
                ? Physics.SphereCastNonAlloc(from, flight.Radius, dir, buffer, step, flight.Mask, flight.Triggers)
                : Physics.RaycastNonAlloc(from, dir, buffer, step, flight.Mask, flight.Triggers);
            PhysicsSort.ByDistance(buffer, count);

            impacts.Clear();
            bool hitWorld = false;
            Vector3 stopPoint = default;
            Vector3 stopNormal = default;

            if(nearUnit) AddOverlaps(from, dir, source);

            for (int i = 0; i < count; i++)
            {
                var hit = buffer[i];
                Vector3 point = hit.distance > 0f ? hit.point : from;
                if (!HitResolver.TryResolve(hit.collider, out var unit, out var hitbox))
                {
                    hitWorld = true;
                    stopPoint = point;
                    stopNormal = hit.normal;
                    break;
                }
                if (impacts.Count >= unitsLeft) continue;
                AddImpact(unit, source, new HitData(point, hit.normal, dir, hitbox, travelled + hit.distance), hit.distance);
            }

            for (int i = 0; i < impacts.Count && IsInAir; i++)
            {
                HitUnit(impacts[i]);
            }

            if (!IsInAir) return;

            if (hitWorld)
            {
                if (bouncesLeft > 0) Bounce(stopPoint, stopNormal);
                else Stop(stopPoint, stopNormal, ProjectileStopReason.HitWorld);
                return;
            }

            if (flight.Gravity > 0f || flight.HomingTurnRate > 0f) facing = Facing(velocity, dir);
            Body.SetPositionAndRotation(from + move, facing);
            travelled += step;
            if (age >= flight.Lifetime) Stop(Body.position, -dir, ProjectileStopReason.Expired);
        }

        private bool Sweep(Vector3 from, Vector3 to, IUnit source, out bool nearUnit)
        {
            nearUnit = false;
            var buffer = PhysicsBuffers.Colliders;
            int count = Physics.OverlapCapsuleNonAlloc(from, to, k_OverlapRadius, buffer, flight.Mask, flight.Triggers);
            bool nearWorld = false;
            for(int i = 0; i < count && !nearUnit; i++)
            {
                if(!HitResolver.TryResolve(buffer[i], out var unit, out _)) nearWorld = true;
                else if(!ReferenceEquals(unit, source)) nearUnit = true;
            }
            if(count == buffer.Length) nearUnit = true;
            return nearUnit || nearWorld;
        }

        private void AddOverlaps(Vector3 from, Vector3 dir, IUnit source)
        {
            var buffer = PhysicsBuffers.Colliders;
            int count = Physics.OverlapSphereNonAlloc(from, k_OverlapRadius, buffer, flight.Mask, flight.Triggers);
            for(int i =0; i < count && impacts.Count < unitsLeft; i++)
            {
                if(!HitResolver.TryResolve(buffer[i], out var unit, out var hitbox)) continue;
                AddImpact(unit, source, new HitData(from, -dir, dir, hitbox, travelled), 0f);
            }
        }

        private void AddImpact(IUnit unit, IUnit source, in HitData hit, float distance)
        {
            if(ReferenceEquals(unit, source) || !unit.IsAlive || alreadyHit.Contains(unit)) return;
            if(flight.CanHit != null && flight.CanHit.Length > 0)
            {
                var check = shot.Action.Retarget(unit, in hit);
                if(!flight.CanHit.All(in check)) return;
            }
            alreadyHit.Add(unit);
            impacts.Add(new HitCandidate(unit, in hit, distance));
        }

        private void Steer(float deltaTime)
        {
            if (flight.HomingTurnRate <= 0f) return;
            var target = homingTarget.Get();
            if (target == null || !target.IsAlive)
            {
                retargetTimer -= deltaTime;
                if (retargetTimer > 0f) return;
                retargetTimer = k_RetargetInterval;
                target = FindTarget();
                homingTarget = new UnitHandle(target);
                if (target == null) return;
            }

            Vector3 to = target.Transform.position + Vector3.up * flight.HomingHeight - Body.position;
            if (to.sqrMagnitude < 0.0001f) return;
            float speed = velocity.magnitude;
            velocity = Vector3.RotateTowards(velocity, to.normalized * speed, flight.HomingTurnRate * Mathf.Deg2Rad * deltaTime, 0f);
        }

        private IUnit FindTarget()
        {
            var source = shot.Action.SourceUnit;
            if (source == null) return null;

            Vector3 position = Body.position;
            Vector3 forward = velocity;

            IUnit best = null;
            float bestSqr = flight.HomingRadius * flight.HomingRadius;
            var all = CombatServices.Units.All;
            for(int i = 0; i < all.Count; i++)
            {
                var unit = all[i];
                Vector3 to = unit.Transform.position - position;
                float sqr = to.sqrMagnitude;
                if(sqr > bestSqr || Vector3.Dot(to, forward) < 0f) continue;
                if(!unit.IsAlive || alreadyHit.Contains(unit) || source.RelationTo(unit) != FactionRelation.Hostile) continue;
                bestSqr = sqr;
                best = unit;
            }
            return best;
        }


        private void Bounce(Vector3 point, Vector3 normal)
        {
            bouncesLeft--;
            travelled += Vector3.Distance(Body.position, point);
            velocity = Vector3.Reflect(velocity, normal) * flight.BounceSpeedKept;
            facing = Facing(velocity, normal);
            Body.SetPositionAndRotation(point + normal * 0.01f, facing);
            alreadyHit.Clear();

            var source = shot.Action.SourceUnit;
            GameEvents.Raise(source, new ProjectileBouncedEvent(source, this, point, normal));
        }


        private void HitUnit(in HitCandidate impact)
        {
            unitsLeft--;
            Body.position = impact.Hit.Point;

            if(flight.OnHitUnit != null)
            {
                var context = shot.Action.Retarget(impact.Unit, impact.Hit);
                flight.OnHitUnit.DeliverAll(new DeliveryContext(in context, impact.Hit.Point, impact.Hit.Direction, impact.Hit.Point));
            }

            if(unitsLeft > 0) return;
            if(flight.StopAfterLastUnit) Stop(impact.Hit.Point, impact.Hit.Normal, ProjectileStopReason.LastUnit);
        }

        private void Stop(Vector3 point, Vector3 normal, ProjectileStopReason reason)
        {
            if(flight.OnStop != null)
            {
                Vector3 dir = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : shot.Direction;
                var context = shot.Action.Retarget(null, new HitData(point, normal, dir, null, travelled));
                flight.OnStop.DeliverAll(new DeliveryContext(in context, point, dir, point));
            }
            if(IsInAir) Finish(point, normal, reason);
        }

        public void Release()
        {
            if(IsInAir) Finish(Body.position, Vector3.zero, ProjectileStopReason.Released);
        }

        private void Finish(Vector3 point, Vector3 normal, ProjectileStopReason reason)
        {
            IsInAir = false;
            CombatServices.TickSource.Unregister(this);
            ProjectilePool.MarkReleased(this);
            var source = shot.Action.SourceUnit;
            GameEvents.Raise(source, new ProjectileStoppedEvent(source, this, point, normal, reason));
            if(pool != null) pool.Release(this);
            else Destroy(gameObject);
        }

        private static Vector3 ArcVelocity(Vector3 from, Vector3 to, Vector3 fallback, float speed, float gravity)
        {
            Vector3 flat = to - from;
            float height = flat.y;
            flat.y = 0f;
            float distance = flat.magnitude;
            if(distance < 0.01f || speed <= 0f) return fallback.normalized * speed;
            float time = distance / speed;
            float vertical = height / time + 0.5f * gravity * time;
            return flat / distance * speed + Vector3.up * vertical;
        }

        private static Quaternion Facing(Vector3 velocity, Vector3 fallback)
        {
            Vector3 forward = velocity.sqrMagnitude > 0.0001f ? velocity : fallback;
            return forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : Quaternion.identity;
        }
    }
}
