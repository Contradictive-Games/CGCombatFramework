using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CG.CombatFramework.Tests
{
    public class PhysicsRegressionTests
    {
        private TestWorld world;
        private Unit enemyTemplate;
        private IUnit player;
        private CountingAction probe;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            enemyTemplate = world.CreateTemplate("Enemy", faction: world.Enemies);
            player = world.Spawn(world.CreateTemplate("Player", faction: world.Players));
            probe = new CountingAction();
        }

        [TearDown] public void TearDown() => world.Dispose();

        private IUnit Enemy(float z) => world.Spawn(enemyTemplate, new Vector3(0f, 0f, z));
        private DeliveryContext Aim() => DeliveryContext.FromUnit(player, null);

        [Test]
        public void ThinProjectile_HitsEnemiesWalkingIntoIt()
        {
            var enemy = Enemy(8f);
            var hits = new CountingDelivery();
            var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), 10f, hits);
            for (int shot = 0; shot < 60; shot++)
            {
                enemy.Transform.position = new Vector3(0f, 0f, 8f + shot * 0.0137f);
                gun.Deliver(Aim());
                for (int frame = 0; frame < 60; frame++)
                {
                    enemy.Transform.position += Vector3.back * (5f / 60f);
                    world.SyncPhysics();
                    world.Ticks.Step(1f / 60f);
                }
            }
            Assert.AreEqual(60, hits.Count);
        }

        [Test]
        public void ThinProjectile_InsideATriggerVolume_StillHitsUnits()
        {
            var zone = world.Wall(Vector3.zero, new Vector3(100f, 100f, 100f));
            zone.GetComponent<BoxCollider>().isTrigger = true;
            var enemy = Enemy(20f);
            world.SyncPhysics();
            var hits = new CountingDelivery();
            TestRecipes.Shoot(world.CreateProjectileTemplate(), 10f, hits).Deliver(Aim());
            world.Ticks.Run(0.5f);
            Assert.AreEqual(0, hits.Count);

            enemy.Transform.position = new Vector3(0f, 0f, 5f);
            world.SyncPhysics();
            world.Ticks.Step(1f / 60f);
            Assert.AreEqual(1, hits.Count);
        }

        [Test]
        public void Projectile_WithStopAfterLastUnitOff_StillStopsAtWalls()
        {
            Enemy(3f);
            var second = Enemy(4.5f);
            world.Wall(new Vector3(0f, 0f, 6f), new Vector3(4f, 4f, 0.2f));
            world.SyncPhysics();
            var hits = new RecordingDelivery();
            var stops = new RecordingDelivery();
            var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), 30f, hits);
            TestAssets.Set(gun, "stopAfterLastUnit", false);
            TestAssets.Set(gun, "onStop", new IDelivery[] { stops });

            gun.Deliver(Aim());
            world.Ticks.Run(3f);

            Assert.AreEqual(1, hits.Received.Count);
            Assert.AreNotSame(second, hits.Last.Action.TargetUnit);
            Assert.AreEqual(1, stops.Received.Count);
            Assert.AreEqual(5.9f, stops.Last.Origin.z, 0.01f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanHit_LetsShotsThroughAllies(bool projectile)
        {
            world.Spawn(world.CreateTemplate("Ally", faction: world.Players), new Vector3(0f, 0f, 2f));
            var enemy = Enemy(5f);
            world.SyncPhysics();
            var canHit = new ICondition[] { TestRecipes.Relation() };
            var damage = new IAction[] { TestRecipes.Damage(40f) };

            if (projectile)
            {
                var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), 30f, TestRecipes.Hit(new UnitTargeting(), damage));
                TestRecipes.Configure(gun, ("canHit", canHit)).Deliver(Aim());
                world.Ticks.Run(1f);
            }
            else TestRecipes.Hit(TestRecipes.Configure(TestRecipes.Raycast(20f), ("canHit", canHit)), damage).Deliver(Aim());

            Assert.AreEqual(60f, TestWorld.HealthOf(enemy), 0.01f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CanHit_WithLineOfSight_StillPiercesEveryUnit(bool projectile)
        {
            for (int i = 0; i < 2; i++)
            {
                var part = new GameObject("Part");
                part.transform.SetParent(player.Transform, false);
                part.AddComponent<SphereCollider>().radius = 0.4f;
            }
            Enemy(3f);
            Enemy(5f);
            world.SyncPhysics();
            var sight = TestRecipes.Configure(new LineOfSightCondition(), ("from", FallOffFrom.Attacker), ("height", 0f));
            var canHit = new ICondition[] { sight };
            var hits = new CountingDelivery();

            if (projectile)
            {
                var gun = TestRecipes.Shoot(world.CreateProjectileTemplate(), 360f, hits, pierce: 1);
                TestRecipes.Configure(gun, ("canHit", canHit)).Deliver(Aim());
                world.Ticks.Step(1f / 60f);
                Assert.AreEqual(2, hits.Count);
                return;
            }
            var ray = TestRecipes.Configure(TestRecipes.Raycast(20f, pierce: 1), ("canHit", canHit));
            TestRecipes.Hit(ray, new IAction[] { probe }).Deliver(Aim());
            Assert.AreEqual(2, probe.Count);
        }

        [TestCase(-2f, 2f)]
        [TestCase(2f, -2f)]
        public void AreaTargeting_UsesTheNearestCollider(float first, float second)
        {
            var template = world.CreateTemplate("Long", colliderRadius: 0f);
            foreach (float z in new[] { first, second })
            {
                var part = new GameObject("Part");
                part.transform.SetParent(template.transform);
                part.transform.localPosition = new Vector3(0f, 0f, z);
                part.AddComponent<SphereCollider>().radius = 0.25f;
            }
            world.Spawn(template, new Vector3(0f, 0f, 5f));
            world.SyncPhysics();

            TestRecipes.Hit(TestRecipes.Sphere(20f), new IAction[] { probe }).Deliver(Aim());

            Assert.AreEqual(1, probe.Count);
            Assert.AreEqual(2.75f, probe.Last.Hit.Distance, 0.01f);
        }

        [TestCase(FallOffFrom.TargetingOrigin)]
        [TestCase(FallOffFrom.Attacker)]
        public void LineOfSight_IsBlockedByWallsAndNotUnits(FallOffFrom from)
        {
            Enemy(3f);
            Enemy(5f);
            var hidden = Enemy(-5f);
            world.Wall(new Vector3(0f, 0f, -3f), new Vector3(4f, 4f, 0.2f));
            world.SyncPhysics();
            var sight = TestRecipes.Configure(new LineOfSightCondition(), ("from", from));

            TestRecipes.Hit(TestRecipes.Sphere(20f), new IAction[] { probe }, sight).Deliver(Aim());

            Assert.AreEqual(2, probe.Count);
            Assert.AreNotSame(hidden, probe.Last.TargetUnit);
        }

        [Test]
        public void LineOfSight_FromABlastOnTheWall_ReachesOnlyItsOwnSide()
        {
            var near = Enemy(4f);
            var behind = Enemy(8f);
            world.Wall(new Vector3(0f, 0f, 6f), new Vector3(4f, 4f, 0.2f));
            world.SyncPhysics();
            var blast = new DeliveryContext(new ActionContext(player, null), new Vector3(0f, 0f, 5.9f), Vector3.forward, new Vector3(0f, 0f, 5.9f));

            TestRecipes.Hit(TestRecipes.Sphere(5f), new IAction[] { TestRecipes.Damage(10f) }, new LineOfSightCondition()).Deliver(in blast);

            Assert.AreEqual(90f, TestWorld.HealthOf(near), 0.01f);
            Assert.AreEqual(100f, TestWorld.HealthOf(behind), 0.01f);
        }

        [Test]
        public void DamageInsideAHealthChangedHandler_KeepsTheKillingBlow()
        {
            var enemy = Enemy(3f);
            enemy.TryGet<IHealth>(out var health);
            bool nested = false;
            GameEventHandler<ResourceChangedEvent> onChanged = (in ResourceChangedEvent evt) =>
            {
                if (nested) return;
                nested = true;
                health.ApplyDamage(new DamageRequest(5f, null, default, DamageFlags.None));
            };
            enemy.Events.Subscribe(onChanged);

            var result = health.ApplyDamage(new DamageRequest(500f, null, default, DamageFlags.None));
            enemy.Events.Unsubscribe(onChanged);

            Assert.IsTrue(result.IsKillingBlow);
            Assert.AreEqual(100f, health.LastDeath.Value.FinalBlow.Value.Dealt, 0.01f);
        }

        [Test]
        public void HudUnitBinder_BindsAndUnbindsTheTaggedUnit()
        {
            var tag = world.Assets.Tag("Player");
            var template = world.CreateTemplate("Hero");
            TestAssets.Set(template, "startingTags", new[] { tag });
            var hud = new GameObject("Hud");
            hud.SetActive(false);
            var view = hud.AddComponent<TestView>();
            var binder = TestRecipes.Configure(hud.AddComponent<HudUnitBinder>(), ("unitTag", tag));
            hud.SetActive(true);
            Assert.IsNull(binder.Bound);

            var first = world.Spawn(template);
            var second = world.Spawn(template);
            Assert.AreSame(first, binder.Bound);
            world.Spawner.Despawn(first, DespawnReason.Recycled);
            Assert.AreSame(second, binder.Bound);

            hud.SetActive(false);
            Assert.IsNull(binder.Bound);
            Object.DestroyImmediate(hud);
        }

        private sealed class Throwing : ITickable
        {
            public void Tick(float deltaTime) => throw new InvalidOperationException("tick test");
        }

        private sealed class Counting : ITickable
        {
            public int Count;
            public void Tick(float deltaTime) => Count++;
        }

        [UnityTest]
        public IEnumerator AThrowingTickable_DoesNotStopTheOthers()
        {
            world.Dispose();
            world = new TestWorld(realTicker: true);
            LogAssert.ignoreFailingMessages = true;
            var bad = new Throwing();
            var good = new Counting();
            CombatServices.TickSource.Register(bad);
            CombatServices.TickSource.Register(good);
            yield return null;
            yield return null;
            CombatServices.TickSource.Unregister(bad);
            LogAssert.ignoreFailingMessages = false;
            Assert.Greater(good.Count, 0);
        }

        [Test]
        public void AThrowingUnitComponent_DoesNotStopTheOthersOnThatUnit()
        {
            var unit = (Unit)Enemy(3f);
            var good = new Counting();
            unit.AddUnitComponent(new Throwing());
            unit.AddUnitComponent(good);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: tick test");
            unit.Tick(0.1f);
            Assert.AreEqual(1, good.Count);
        }
    }
}
