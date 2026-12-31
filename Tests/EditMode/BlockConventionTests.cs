using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CG.CombatFramework.Tests
{
    /// <summary>
    /// Every built-in building block, found by reflection so new blocks are covered without new tests here:
    /// it shows in the type picker with a description, and it runs with the settings it starts with.
    /// </summary>
    public class BlockConventionTests
    {
        private static readonly Type[] SlotTypes =
        {
            typeof(IAction), typeof(ICondition), typeof(IDelivery), typeof(ITargeting), typeof(IDamageStep), typeof(IHealStep),
            typeof(IRegenRule), typeof(IValueScaler), typeof(IFireMode), typeof(IFireGate), typeof(IStatusEffectBehavior)
        };

        private static IEnumerable<Type> Blocks() => typeof(IAction).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition && SlotTypes.Any(slot => slot.IsAssignableFrom(t)))
            .OrderBy(t => t.Name);

        private TestAssets assets;
        private ManualTickSource ticks;
        private GameObject poolRoot;
        private FakeUnit source;
        private FakeUnit target;
        private StatusEffectsComponent targetEffects;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            ticks = new ManualTickSource();
            CombatServices.TickSource = ticks;
            CombatServices.Random = new SeededGameRandom(1234);
            poolRoot = new GameObject("[Pools]");
            CombatServices.Spawner = new PooledUnitSpawner(poolRoot.transform);

            source = Unit("Source");
            target = Unit("Target");
            target.Transform.position = new Vector3(0f, 0f, 3f);
            targetEffects = target.AddUnitComponent<StatusEffectsComponent>();
        }

        [TearDown]
        public void TearDown()
        {
            CombatScheduler.Clear();
            source.Dispose();
            target.Dispose();
            Object.DestroyImmediate(poolRoot);
            CombatServices.Spawner = null;
            CombatServices.TickSource = null;
            CombatServices.Random = null;
            assets.Dispose();
        }

        private static FakeUnit Unit(string name)
        {
            var unit = new FakeUnit(name);
            unit.Add(new FakeHealth { Owner = unit });
            unit.Add(new FakeResources());
            return unit;
        }

        [Test]
        public void ThereAreBlocksToCheck() => Assert.Greater(Blocks().Count(), 50);

        [TestCaseSource(nameof(Blocks))]
        public void ShowsInTheTypePicker_WithADescription(Type block)
        {
            Assert.IsTrue(block.IsSerializable, "[SerializeReference] needs [Serializable]");
            Assert.IsNotNull(block.GetConstructor(Type.EmptyTypes), "the type picker needs a public parameterless constructor");
            Assert.IsFalse(string.IsNullOrWhiteSpace(block.GetCustomAttribute<TypeMenuAttribute>(false)?.Path), "needs [TypeMenu]");
            var info = block.GetCustomAttribute<BlockInfoAttribute>(false);
            Assert.IsFalse(string.IsNullOrWhiteSpace(info?.Description), "needs [BlockInfo] with a description");
            Assert.IsFalse(string.IsNullOrWhiteSpace(info.Example), "needs a [BlockInfo] Example");
        }

        [Test]
        public void TypeMenuPaths_AreUniqueInEachSlot()
        {
            foreach (var slot in SlotTypes)
            {
                var clashes = Blocks().Where(slot.IsAssignableFrom)
                    .GroupBy(t => t.GetCustomAttribute<TypeMenuAttribute>(false)?.Path)
                    .Where(g => g.Count() > 1)
                    .Select(g => $"{g.Key}: {string.Join(", ", g.Select(t => t.Name))}");
                CollectionAssert.IsEmpty(clashes, $"two {slot.Name} blocks share a menu path");
            }
        }

        /// <summary>A block fresh from the type picker, with nothing assigned, must not throw when it runs.</summary>
        [TestCaseSource(nameof(Blocks))]
        public void RunsWithTheSettingsItStartsWith(Type block)
        {
            var instance = Activator.CreateInstance(block);
            Assert.DoesNotThrow(() => Run(instance));
        }

        [Test]
        public void Events_AreReadonlyStructs()
        {
            var events = typeof(IAction).Assembly.GetTypes().Where(t => typeof(ICombatEvent).IsAssignableFrom(t) && t != typeof(ICombatEvent)).ToList();
            Assert.Greater(events.Count, 40);
            var mutable = events.Where(t => !t.IsValueType || !t.GetCustomAttributes(false).Any(a => a.GetType().Name == "IsReadOnlyAttribute")).Select(t => t.Name);
            CollectionAssert.IsEmpty(mutable, "events are passed with in, so they must be readonly structs");
        }

        [Test]
        public void Events_ImplementICombatEvent()
        {
            var named = typeof(IAction).Assembly.GetTypes().Where(t => t.IsValueType && !t.IsEnum && t.Name.EndsWith("Event"));
            var unmarked = named.Where(t => !typeof(ICombatEvent).IsAssignableFrom(t)).Select(t => t.Name);
            CollectionAssert.IsEmpty(unmarked, "every event raised on a bus implements ICombatEvent");
        }

        private void Run(object block)
        {
            var ctx = new ActionContext(source, null, target, new HitData(Vector3.zero, Vector3.up, Vector3.forward));
            var shot = DeliveryContext.FromUnit(source, null);

            if (block is IAction action) action.Apply(in ctx);
            if (block is ICondition condition) condition.Evaluate(in ctx);
            if (block is IDelivery delivery) delivery.Deliver(in shot);
            if (block is IValueScaler scaler) new ScalableValue(10f) { Scalers = new[] { scaler } }.Evaluate(in ctx);
            if (block is ITargeting targeting)
            {
                var hits = HitCollector.Rent();
                targeting.FindTargets(in shot, hits);
                HitCollector.Return(hits);
            }
            if (block is IDamageStep step)
            {
                var pipeline = assets.Make<HealthPipeline>();
                pipeline.DamageSteps = new[] { step };
                pipeline.Run(new DamageRequest(10f, null, in ctx, DamageFlags.None), target);
            }
            if (block is IHealStep healStep)
            {
                var pipeline = assets.Make<HealthPipeline>();
                pipeline.HealSteps = new[] { healStep };
                pipeline.Run(new HealRequest(10f, in ctx), target);
            }
            if (block is IRegenRule rule)
            {
                var resource = new Resource(null, 100f, new[] { rule });
                resource.ResetTo(50f);
                resource.Tick(1f);
            }
            if (block is IFireMode mode) Fire(mode, null);
            if (block is IFireGate gate) Fire(null, gate);
            if (block is IStatusEffectBehavior behavior) Wear(behavior, in ctx);
            ticks.Run(2f);
        }

        private void Fire(IFireMode mode, IFireGate gate)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = mode;
            definition.Gates = gate != null ? new[] { gate } : Array.Empty<IFireGate>();
            var ability = new Ability(definition, source);
            ability.Press();
            ability.Tick(0.5f);
            ability.Release();
            ability.Tick(0.5f);
            ability.Reset();
        }

        private void Wear(IStatusEffectBehavior behavior, in ActionContext ctx)
        {
            var effect = assets.Effect("Probe", duration: 1f, tickInterval: 0.25f, maxStacks: 2, behaviors: behavior);
            targetEffects.Apply(effect, source);
            targetEffects.Apply(effect, source);

            var request = new DamageRequest(10f, null, in ctx, DamageFlags.None);
            var result = new DamageResult(in request, HitResult.Hit, 10f, 0f, 0f, false, true);
            var died = new DeathInfo(target, source, in ctx, result);
            var killed = new DeathInfo(source, target, in ctx, result);
            target.Events.Raise(new DamageDealtEvent(target, source, in result));
            target.Events.Raise(new DamageReceivedEvent(target, source, in result));
            target.Events.Raise(new KilledUnitEvent(in killed));
            target.Events.Raise(new DiedEvent(in died));

            for (int i = 0; i < 6; i++) targetEffects.Tick(0.25f);
            targetEffects.RemoveAll(effect);
        }
    }
}
