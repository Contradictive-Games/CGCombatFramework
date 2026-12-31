using NUnit.Framework;
using Unity.PerformanceTesting;
using UnityEngine;

namespace CG.CombatFramework.Tests
{
    public class CombatPerformanceTests
    {
        private TestWorld world;

        [TearDown]
        public void TearDown()
        {
            world?.Dispose();
            world = null;
        }

        /// <summary>One damage request through every built-in step.</summary>
        [Test, Performance]
        public void DamagePipeline_AllTenSteps()
        {
            using var assets = new TestAssets();
            using var attacker = new FakeUnit("Attacker");
            using var target = new FakeUnit("Target");
            var pipeline = TestRecipes.FullPipeline(assets, target);
            var request = new DamageRequest(40f, null, new ActionContext(attacker, null, target), DamageFlags.None);

            Measure.Method(() => pipeline.Run(in request, target))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(10_000)
                .GC()
                .Run();
        }

        [Test, Performance]
        public void StatusModifierStep([Values(0, 5, 20)] int effectsPerUnit)
        {
            using var assets = new TestAssets();
            using var attacker = new FakeUnit("Attacker");
            using var target = new FakeUnit("Target");
            var outgoing = attacker.AddUnitComponent<StatusEffectsComponent>();
            var incoming = target.AddUnitComponent<StatusEffectsComponent>();
            for (int i = 0; i < effectsPerUnit; i++)
            {
                outgoing.Apply(assets.Effect($"Out {i}", behaviors: TestRecipes.Configure(new DamageModifierBehavior(), ("side", DamageSide.Outgoing))), attacker);
                incoming.Apply(assets.Effect($"In {i}", behaviors: TestRecipes.Configure(new DamageModifierBehavior(), ("against", ModifierAgainst.Applier))), attacker);
            }
            Assert.AreEqual(effectsPerUnit, incoming.Active.Count);
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new StatusModifierStep() };
            var request = new DamageRequest(40f, null, new ActionContext(attacker, null, target), DamageFlags.None);

            Measure.Method(() => pipeline.Run(in request, target))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(10_000)
                .GC()
                .Run();
        }

        /// <summary>A nova among 200 units: overlap, resolve, sort, filter, about 20 actions.</summary>
        [Test, Performance]
        public void SphereDelivery_AmongTwoHundredUnits()
        {
            world = new TestWorld();
            var player = world.Spawn(world.CreateTemplate("Player", faction: world.Players));
            var enemy = world.CreateTemplate("Enemy", faction: world.Enemies);
            for (int i = 0; i < 200; i++) world.Spawn(enemy, new Vector3((i % 20 - 10) * 2f, 0f, (i / 20 - 5) * 2f));
            world.SyncPhysics();

            var delivery = TestRecipes.Hit(TestRecipes.Sphere(5f, OriginPoint.Source),
                new IAction[] { new CountingAction() }, TestRecipes.Relation());
            var ctx = DeliveryContext.FromUnit(player, null);

            Measure.Method(() => delivery.Deliver(in ctx))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(100)
                .GC()
                .Run();
        }

        /// <summary>A map-sized nova that hits all 200 units, where sorting the hits matters most.</summary>
        [Test, Performance]
        public void SphereDelivery_HittingTwoHundredUnits()
        {
            world = new TestWorld();
            var player = world.Spawn(world.CreateTemplate("Player", faction: world.Players));
            var enemy = world.CreateTemplate("Enemy", faction: world.Enemies);
            for (int i = 0; i < 200; i++) world.Spawn(enemy, new Vector3((i % 20 - 10) * 2f, 0f, (i / 20 - 5) * 2f));
            world.SyncPhysics();

            var delivery = TestRecipes.Hit(TestRecipes.Sphere(60f, OriginPoint.Source),
                new IAction[] { new CountingAction() }, TestRecipes.Relation());
            var ctx = DeliveryContext.FromUnit(player, null);

            Measure.Method(() => delivery.Deliver(in ctx))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(10)
                .GC()
                .Run();
        }

        /// <summary>One tick of 100 projectiles that have left the shooter, with nothing near them.</summary>
        [Test, Performance]
        public void Projectiles_HundredInOpenAir()
        {
            world = new TestWorld();
            var player = world.Spawn(world.CreateTemplate("Player"));
            world.SyncPhysics();
            var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), speed: 20f, new CountingDelivery());
            TestAssets.Set(gun, "spreadDegrees", 45f);
            TestAssets.Set(gun, "lifetime", 60f);
            var volley = TestRecipes.Repeat(100, gun);
            ProjectilePool.Prewarm(TestRecipes.PrefabOf(gun), 100);
            var ctx = DeliveryContext.FromUnit(player, null);

            Measure.Method(() => world.Ticks.Step(1f / 60f))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .SetUp(() =>
                {
                    volley.Deliver(in ctx);
                    world.Ticks.Run(0.1f);
                })
                .CleanUp(ProjectilePool.ReleaseAll)
                .WarmupCount(3)
                .MeasurementCount(20)
                .GC()
                .Run();
        }

        /// <summary>One tick of 100 projectiles just launched, still inside the shooter's collider.</summary>
        [Test, Performance]
        public void Projectiles_HundredInFlight()
        {
            world = new TestWorld();
            var player = world.Spawn(world.CreateTemplate("Player"));
            world.SyncPhysics();
            var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), speed: 20f, new CountingDelivery());
            TestAssets.Set(gun, "spreadDegrees", 45f);
            TestAssets.Set(gun, "lifetime", 60f);
            var volley = TestRecipes.Repeat(100, gun);
            ProjectilePool.Prewarm(TestRecipes.PrefabOf(gun), 100);
            var ctx = DeliveryContext.FromUnit(player, null);

            Measure.Method(() => world.Ticks.Step(1f / 60f))
                .SampleGroup(new SampleGroup("Combat Peformance", SampleUnit.Microsecond))
                .SetUp(() => volley.Deliver(in ctx))
                .CleanUp(ProjectilePool.ReleaseAll)
                .WarmupCount(3)
                .MeasurementCount(20)
                .GC()
                .Run();
        }
    }
}