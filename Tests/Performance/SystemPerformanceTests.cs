using System.Collections.Generic;
using NUnit.Framework;
using Unity.PerformanceTesting;
using UnityEngine;

namespace CG.CombatFramework.Tests
{
    public class SystemPerformanceTests
    {
        private readonly struct Ping : ICombatEvent { }

        private sealed class Nothing : ITickable
        {
            public void Tick(float deltaTime) { }
        }

        private TestAssets assets;
        private readonly List<FakeUnit> units = new();

        [SetUp] public void SetUp() => assets = new TestAssets();

        [TearDown]
        public void TearDown()
        {
            foreach (var unit in units) unit.Dispose();
            units.Clear();
            assets.Dispose();
        }

        private FakeUnit Unit(string name)
        {
            var unit = new FakeUnit(name);
            units.Add(unit);
            return unit;
        }

        private static Resource Pool(ResourceType type, IUnit owner, IRegenRule regen)
        {
            var resource = new Resource(type, 1e9f, new[] { regen }, owner: owner);
            resource.ResetTo(0f);
            return resource;
        }

        [Test, Performance]
        public void Stat_RecalculateWithTenModifiers()
        {
            var stat = new Stat(assets.Stat("Damage"), 10f);
            for (int i = 0; i < 10; i++) stat.AddModifier(new StatModifier(0.1f, (StatModifierType)(i % 3), null));
            var probe = new StatModifier(1f, StatModifierType.Flat, null);
            float sink = 0f;

            Measure.Method(() =>
                {
                    stat.AddModifier(probe);
                    sink += stat.Value;
                    stat.TryRemoveModifier(probe);
                })
                .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(10_000)
                .GC()
                .Run();
            Assert.Greater(sink, 0f); // keeps the reads from being optimised away
        }

        [Test, Performance]
        public void EventBus_RaiseToTenHandlers()
        {
            var bus = new EventBus();
            int count = 0;
            for (int i = 0; i < 10; i++) bus.Subscribe<Ping>((in Ping _) => count++);

            Measure.Method(() => bus.Raise(new Ping()))
                 .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                .WarmupCount(5)
                .MeasurementCount(20)
                .IterationsPerMeasurement(10_000)
                .GC()
                .Run();
        }

        /// <summary>One frame of status effects across a crowd: a ticking burn, a slow and a stun on each unit.</summary>
        [Test, Performance]
        public void StatusEffects_TickACrowd([Values(100, 1000)] int unitCount)
        {
            var speed = assets.Stat("MoveSpeed", 5f);
            var stunned = assets.Tag("State.Stunned");
            var burn = assets.Effect("Burn", duration: 0f, tickInterval: 0.5f, behaviors: TestRecipes.OnTick(new CountingAction()));
            var slow = assets.Effect("Slow", duration: 0f, behaviors: TestRecipes.Modifier(speed, -0.3f, StatModifierType.PercentAdd));
            var stun = assets.Effect("Stun", duration: 0f);
            stun.GrantedTags = new[] { stunned };

            var crowd = new List<StatusEffectsComponent>(unitCount);
            for (int i = 0; i < unitCount; i++)
            {
                var unit = Unit($"Unit {i}");
                var effects = unit.AddUnitComponent<StatusEffectsComponent>();
                effects.Apply(burn, unit);
                effects.Apply(slow, unit);
                effects.Apply(stun, unit);
                crowd.Add(effects);
            }

            Measure.Method(() =>
                {
                    for (int i = 0; i < crowd.Count; i++) crowd[i].Tick(1f / 60f);
                })
                .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                .WarmupCount(10)
                .MeasurementCount(30)
                .GC()
                .Run();
        }

        [Test, Performance]
        public void Abilities_TickAndFireAThousand()
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Gates = new IFireGate[]{ TestRecipes.Cooldown(0.1f) };
            definition.Deliveries = new IDelivery[] { new CountingDelivery() };
            var owner = Unit("Owner");
            var abilities = new List<Ability>(1000);
            for (int i = 0; i < 1000; i++) abilities.Add(new Ability(definition, owner));

            Measure.Method(() =>
                {
                    for (int i = 0; i < abilities.Count; i++)
                    {
                        abilities[i].Tick(1f / 60f);
                        abilities[i].Press();
                    }
                })
                .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                .WarmupCount(10)
                .MeasurementCount(30)
                .GC()
                .Run();
        }

        [Test, Performance]
        public void Regen_TwoHundredUnitsWithGlobalListener([Values(false, true)] bool owned)
        {
            var regen = TestRecipes.Configure(new FlatRegen(), ("perSecond", 1f));
            var shield = assets.Make<ResourceType>("Shield");
            var energy = assets.Make<ResourceType>("Energy");
            var pools = new List<Resource>(400);
            for (int i = 0; i < 200; i++)
            {
                var unit = Unit($"Unit {i}");
                pools.Add(Pool(shield, owned ? unit : null, regen));
                pools.Add(Pool(energy, owned ? unit : null, regen));
            }
            int heard = 0;
            GameEventHandler<ResourceChangedEvent> listener = (in ResourceChangedEvent _) => heard++;
            CombatServices.Events.Subscribe(listener);
            try
            {
                Measure.Method(() =>
                    {
                        for (int i = 0; i < pools.Count; i++)
                        {
                            pools[i].Tick(1f / 60f);
                        }
                    })
                    .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                    .WarmupCount(10)
                    .MeasurementCount(30)
                    .GC()
                    .Run();
            }
            finally
            {
                CombatServices.Events.Unsubscribe(listener);
            }
            Assert.AreEqual(owned, heard > 0);
        }

        [Test, Performance]
        public void Scheduler_FiveHundredWaiting([Values(false, true)] bool cancelIfSourceDies)
        {
            var actions = new IAction[] { new CountingAction() };
            var ctx = new ActionContext(Unit("Source"), null);
            for (int i = 0; i < 500; i++) CombatScheduler.Schedule(1e6f + i, actions, in ctx, cancelIfSourceDies);
            try
            {
                Run(CombatScheduler.RunDue, 100);
            }
            finally
            {
                CombatScheduler.Clear();
            }
        }

        [Test, Performance]
        public void Ticker_StepAThousand()
        {
            var ticker = new GameObject("Ticker").AddComponent<CombatTicker>();
            ticker.enabled = false;
            for (int i = 0; i < 1000; i++) ticker.Register(new Nothing());
            Run(() => ticker.Step(1f / 60f), 20);
            Object.DestroyImmediate(ticker.gameObject);
        }

        [Test, Performance]
        public void HitCollector_AddAndSort([Values(5, 20, 200)] int count)
        {
            var random = new System.Random(5);
            var distances = new float[count];
            for (int i = 0; i < count; i++)
            {
                Unit($"Unit {i}");
                distances[i] = (float)random.NextDouble() * 50f;
            }
            Run(() =>
            {
                var hits = HitCollector.Rent();
                for (int i = 0; i < count; i++) hits.Add(units[i], default, distances[i]);
                hits.SortByDistance();
                HitCollector.Return(hits);
            }, 50);
        }

        [Test, Performance]
        public void StatusModifierStep_TenUnrelatedEffects()
        {
            var attacker = Unit("Attacker");
            var target = Unit("Target");
            var outgoing = attacker.AddUnitComponent<StatusEffectsComponent>();
            var incoming = target.AddUnitComponent<StatusEffectsComponent>();
            for (int i = 0; i < 10; i++)
            {
                var effect = assets.Effect($"Effect {i}", duration: 0f);
                outgoing.Apply(effect, attacker);
                incoming.Apply(effect, target);
            }
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new StatusModifierStep() };
            var request = new DamageRequest(40f, null, new ActionContext(attacker, null, target), DamageFlags.None);
            Run(() => pipeline.Run(in request, target), 1000);
        }

        private static void Run(System.Action body, int iterations)
        {
            Measure.Method(body)
                .SampleGroup(new SampleGroup("System Performance", SampleUnit.Microsecond))
                .WarmupCount(10)
                .MeasurementCount(30)
                .IterationsPerMeasurement(iterations)
                .GC()
                .Run();
        }
    }
}