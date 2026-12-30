using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class PhysicsAllocationTests
    {
        private TestWorld world;
        private IUnit player;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            player = world.Spawn(world.CreateTemplate("Player", faction: world.Players));
            var enemy = world.CreateTemplate("Enemy", faction: world.Enemies);
            for (int i = 0; i < 20; i++) world.Spawn(enemy, new Vector3(i % 5 - 2f, 0f, i / 5 + 2f));
            world.SyncPhysics();
        }

        [TearDown] public void TearDown() => world.Dispose();

        /// <summary>Overlap, resolve colliders to units, sort, filter by relation, run actions.</summary>
        [Test]
        public void SphereDelivery_Deliver()
        {
            var delivery = TestRecipes.Hit(TestRecipes.Sphere(6f, OriginPoint.Source),
                new IAction[] { new CountingAction() }, TestRecipes.Relation());
            var ctx = DeliveryContext.FromUnit(player, null);
            delivery.Deliver(in ctx);
            Assert.That(() => delivery.Deliver(in ctx), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ProjectileFlight_Step()
        {
            var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), speed: 5f, new CountingDelivery());
            TestAssets.Set(gun, "spreadDegrees", 45f);
            ProjectilePool.Prewarm(TestRecipes.PrefabOf(gun), 50);
            TestRecipes.Repeat(50, gun).Deliver(DeliveryContext.FromUnit(player, null));
            world.Ticks.Step(1f / 60f);
            Assert.That(() => world.Ticks.Step(1f / 60f), Is.Not.AllocatingGCMemory());
        }
    }
}
