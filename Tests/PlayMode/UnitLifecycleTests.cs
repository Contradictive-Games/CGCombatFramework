using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class UnitLifecycleTests
    {
        private TestWorld world;

        [SetUp] public void SetUp() => world = new TestWorld();
        [TearDown] public void TearDown() => world.Dispose();

        [Test]
        public void TryGet_FindsCapabilities_AndOnesAddedAfterAMiss()
        {
            var unit = (Unit)world.Spawn(world.CreateTemplate());
            Assert.IsTrue(unit.TryGet<IHealth>(out var health));
            Assert.IsTrue(unit.TryGet<HealthComponent>(out var component));
            Assert.AreSame(health, component);
            Assert.IsTrue(unit.TryGet<SphereCollider>(out _), "plain Unity components are found too");

            Assert.IsFalse(unit.TryGet<IKnockbackReceiver>(out _));
            var probe = new KnockbackProbe();
            unit.AddUnitComponent(probe);
            Assert.IsTrue(unit.TryGet<IKnockbackReceiver>(out var receiver), "adding a capability clears the remembered miss");
            Assert.AreSame(probe, receiver);
            Assert.IsTrue(unit.TryGet<IHealth>(out var again));
            Assert.AreSame(health, again);
        }

        [Test]
        public void Find_GivesTheSameAsTryGet()
        {
            var unit = world.Spawn(world.CreateTemplate());
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(unit.Find<IHealth>(out var health));
                Assert.IsTrue(unit.TryGet<IHealth>(out var expected));
                Assert.AreSame(expected, health);
                Assert.IsTrue(unit.Find<HealthComponent>(out var component));
                Assert.AreSame(expected, component);
                Assert.IsFalse(unit.Find<IKnockbackReceiver>(out var missing));
                Assert.IsNull(missing);
            }
            var probe = new KnockbackProbe();
            ((Unit)unit).AddUnitComponent(probe);
            Assert.IsTrue(unit.Find<IKnockbackReceiver>(out var receiver));
            Assert.AreSame(probe, receiver);
            Assert.That(() =>
            {
                unit.Find<IStatProvider>(out _);
                unit.Find<AbilityLoadout>(out _);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void TryGet_AndGetStat_AllocateNothing()
        {
            var unit = world.Spawn(world.CreateTemplate());
            unit.TryGet<IStatProvider>(out _);
            unit.TryGet<IKnockbackReceiver>(out _);
            unit.GetStat(world.Armor);
            Assert.That(() =>
            {
                unit.TryGet<IStatProvider>(out _);
                unit.TryGet<IKnockbackReceiver>(out _);
                unit.GetStat(world.Armor);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void PooledRespawn_AllocatesNothing_WithAQuietGlobalBus()
        {
            var template = world.CreateTemplate();
            world.Spawner.Prewarm(template, 1);
            world.Spawner.Despawn(world.Spawn(template), DespawnReason.Recycled);
            CombatServices.Events.Clear();
            Assert.That(() => world.Spawner.Despawn(world.Spawn(template), DespawnReason.Recycled), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Spawn_AssignsAnId_AndRegisters()
        {
            var unit = world.Spawn(world.CreateTemplate());
            Assert.IsTrue(unit.Id.IsValid);
            Assert.IsTrue(CombatServices.Units.TryGet(unit.Id, out var found));
            Assert.AreSame(unit, found);
            Assert.IsTrue(unit.IsAlive);
        }

        [Test]
        public void Despawn_InvalidatesHandles_AndTheReusedObjectGetsANewId()
        {
            var template = world.CreateTemplate();
            var first = world.Spawn(template);
            var handle = first.ToHandle();
            var firstId = first.Id;
            world.Spawner.Despawn(first, DespawnReason.Killed);
            Assert.IsFalse(handle.IsValid);

            var second = world.Spawn(template);
            Assert.AreSame(first, second, "the pool should hand back the same object");
            Assert.AreNotEqual(firstId, second.Id);
            Assert.IsFalse(handle.IsValid, "an old handle must never resolve to the next life");
        }

        [Test]
        public void Despawn_ClearsTagsAndEffects_ForTheNextLife()
        {
            var stunned = world.Assets.Tag("State.Stunned");
            var stun = world.Assets.Effect("Stun", duration: 5f);
            stun.GrantedTags = new[] { stunned };
            var template = world.CreateTemplate();
            var unit = world.Spawn(template);
            unit.TryGet<IStatusEffects>(out var effects);
            effects.Apply(stun, unit);

            world.Spawner.Despawn(unit, DespawnReason.Recycled);
            var again = world.Spawn(template);
            Assert.AreSame(unit, again);
            Assert.IsFalse(again.Tags.Has(stunned));
            Assert.AreEqual(0, effects.Active.Count);
        }

        [Test]
        public void EndSession_DespawnsEverything()
        {
            var template = world.CreateTemplate();
            int idle = world.Ticks.Count;
            for (int i = 0; i < 5; i++) world.Spawn(template);
            CombatServices.EndSession();
            Assert.AreEqual(0, CombatServices.Units.Count);
            Assert.AreEqual(idle, world.Ticks.Count, "despawned units stop ticking");
        }

        [Test]
        public void DespawnAction_SendsTheSubjectBackToItsPool()
        {
            var template = world.CreateTemplate();
            var totem = world.Spawn(template);
            new DespawnAction().Apply(new ActionContext(null, null, totem));
            Assert.IsFalse(totem.IsSpawned);
            Assert.AreEqual(0, CombatServices.Units.Count);
            Assert.AreSame(totem, world.Spawn(template), "pooled, not destroyed");
        }

        [Test]
        public void SpawnUnitAction_SpawnsAtTheTarget_OwnedByTheSource()
        {
            var player = world.Spawn(world.CreateTemplate("Player", faction: world.Players));
            var enemy = world.Spawn(world.CreateTemplate("Enemy", faction: world.Enemies), new Vector3(4f, 0f, 2f));
            var turret = world.CreateTemplate("Turret");
            TestRecipes.Configure(new SpawnUnitAction(), ("prefab", turret)).Apply(new ActionContext(player, null, enemy));

            IUnit spawned = null;
            foreach (var unit in CombatServices.Units.All)
                if (!ReferenceEquals(unit, player) && !ReferenceEquals(unit, enemy)) spawned = unit;
            Assert.IsNotNull(spawned, "nothing was spawned");
            Assert.That(Vector3.Distance(new Vector3(4f, 0f, 2f), spawned.Transform.position), Is.LessThan(0.001f));
            Assert.AreSame(player, spawned.Owner);
            Assert.AreSame(world.Players, spawned.Faction);
        }
    }
}
