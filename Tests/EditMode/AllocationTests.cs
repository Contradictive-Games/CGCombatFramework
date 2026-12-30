using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    /// <summary>The hot paths that run every frame or every hit must make zero garbage once warm.</summary>
    public class AllocationTests
    {
        private readonly struct Ping : ICombatEvent { }

        private static int pings;
        private static void OnPing(in Ping _) => pings++;

        private static int heard;
        private static void OnResource(in ResourceChangedEvent _) => heard++;
        private static void OnStat(in StatChangedEvent _) => heard++;
        private static void OnPhase(in FiringPhaseChangedEvent _) => heard++;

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

        [Test]
        public void EventBus_Raise()
        {
            var bus = new EventBus();
            bus.Subscribe<Ping>(OnPing);
            bus.Raise(new Ping());
            Assert.That(() => bus.Raise(new Ping()), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void GameEvents_RaiseToAUnitAndTheGlobalBus()
        {
            var unit = Unit("Listener");
            unit.Events.Subscribe<Ping>(OnPing);
            CombatServices.Events.Subscribe<Ping>(OnPing);
            try
            {
                GameEvents.Raise(unit, new Ping());
                Assert.That(() => GameEvents.Raise(unit, new Ping()), Is.Not.AllocatingGCMemory());
            }
            finally
            {
                CombatServices.Events.Unsubscribe<Ping>(OnPing);
            }
        }

        [Test]
        public void Tags_AddQueryAndRemove()
        {
            var unit = Unit("Tagged");
            var state = assets.Tag("State");
            var stunned = assets.Tag("State.Stunned", state);
            var blockedBy = new[] { assets.Tag("State.Silenced", state), assets.Tag("Immune") };
            unit.Tags.Add(stunned);
            unit.Tags.Remove(stunned);
            Assert.That(() =>
            {
                unit.Tags.Add(stunned);
                _ = unit.Tags.Has(state);
                _ = unit.Tags.HasAny(blockedBy);
                unit.Tags.Remove(stunned);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Stat_ChangeAndRead()
        {
            var stat = new Stat(assets.Stat("Damage"), 10f);
            var modifier = new StatModifier(0.5f, StatModifierType.PercentAdd, null);
            stat.AddModifier(modifier);
            stat.TryRemoveModifier(modifier);
            Assert.That(() =>
            {
                stat.AddModifier(modifier);
                _ = stat.Value;
                stat.TryRemoveModifier(modifier);
                _ = stat.Value;
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void DamagePipeline_AllTenSteps()
        {
            var attacker = Unit("Attacker");
            var target = Unit("Target");
            var pipeline = TestRecipes.FullPipeline(assets, target);
            var request = new DamageRequest(40f, null, new ActionContext(attacker, null, target), DamageFlags.None);
            pipeline.Run(in request, target);
            Assert.That(() => { pipeline.Run(in request, target); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void AbilityLoadout_Tick()
        {
            var owner = Unit("Owner");
            var loadout = owner.AddUnitComponent<AbilityLoadout>();
            var definition = assets.Make<AbilityDefinition>();
            definition.Gates = new IFireGate[] { TestRecipes.Cooldown(0.1f), TestRecipes.Charges(2, 1f) };
            for (int i = 0; i < 3; i++) loadout.Equip(assets.Make<AbilitySlot>(), definition);
            loadout.Tick(0.1f);
            Assert.That(() => loadout.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Ability_HeldFullAutoWithResourceCost()
        {
            var owner = Unit("Owner");
            var mana = assets.Make<ResourceType>("Mana");
            var resources = new FakeResources();
            owner.Add(resources);
            resources.Add(mana, 1e9f, 1e9f);
            var cost = TestRecipes.Configure(new ResourceCostGate(), ("resource", mana));
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = new FullAutoFire();
            definition.Gates = new IFireGate[] { cost };
            definition.Deliveries = new IDelivery[] { new CountingDelivery() };
            var ability = new Ability(definition, owner);
            ability.Press();
            ability.Tick(0.1f);
            Assert.That(() => ability.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Ability_TickAndFire()
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Gates = new IFireGate[] { TestRecipes.Cooldown(0.1f) };
            definition.Deliveries = new IDelivery[] { new CountingDelivery() };
            var ability = new Ability(definition, Unit("Owner"));
            for (int i = 0; i < 2; i++)
            {
                ability.Tick(0.2f);
                ability.Press();
            }
            Assert.That(() =>
            {
                ability.Tick(0.2f);
                ability.Press();
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void StatusEffects_SteadyTick()
        {
            var host = Unit("Host");
            var effects = host.AddUnitComponent<StatusEffectsComponent>();
            var speed = assets.Stat("MoveSpeed", 5f);
            for (int i = 0; i < 20; i++)
            {
                var effect = assets.Effect($"Effect {i}", duration: 0f, tickInterval: 0.05f, behaviors: new IStatusEffectBehavior[]
                {
                    TestRecipes.Modifier(speed, -0.01f, StatModifierType.PercentAdd),
                    TestRecipes.OnTick(new CountingAction())
                });
                effects.Apply(effect, host);
            }
            effects.Tick(0.1f);
            Assert.That(() => effects.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Resource_RegenTickRaisingToAListener()
        {
            var owner = Unit("Owner");
            owner.Events.Subscribe<ResourceChangedEvent>(OnResource);
            var regen = TestRecipes.Configure(new FlatRegen(), ("perSecond", 1f));
            var shield = new Resource(assets.Make<ResourceType>("Shield"), 1e9f, new IRegenRule[] { regen }, owner: owner);
            shield.ResetTo(0f);
            shield.Tick(0.1f);
            Assert.That(() => shield.Tick(0.1f), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Stat_OwnedChangeRaisingToAListener()
        {
            var owner = Unit("Owner");
            owner.Events.Subscribe<StatChangedEvent>(OnStat);
            var stat = owner.Stats.GetOrCreate(assets.Stat("Damage", 10f));
            var modifier = new StatModifier(0.5f, StatModifierType.PercentAdd, null);
            stat.AddModifier(modifier);
            stat.TryRemoveModifier(modifier);
            Assert.That(() =>
            {
                stat.AddModifier(modifier);
                stat.TryRemoveModifier(modifier);
            }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Ability_PhaseChangesRaisingToAListener()
        {
            var owner = Unit("Owner");
            owner.Events.Subscribe<FiringPhaseChangedEvent>(OnPhase);
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = new FullAutoFire();
            definition.Deliveries = new IDelivery[] { new CountingDelivery() };
            var ability = new Ability(definition, owner);
            ability.Press();
            ability.Tick(0.1f);
            ability.Release();
            Assert.That(() =>
            {
                ability.Press();
                ability.Tick(0.1f);
                ability.Release();
            }, Is.Not.AllocatingGCMemory());
        }
    }
}