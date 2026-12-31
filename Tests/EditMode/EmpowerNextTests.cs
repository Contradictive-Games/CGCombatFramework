using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class EmpowerNextTests
    {
        private sealed class AimedDelivery : IDelivery
        {
            public readonly List<IUnit> Targets = new();
            public IAction[] Actions;

            public void Deliver(in DeliveryContext ctx)
            {
                for (int i = 0; i < Targets.Count; i++)
                {
                    var aimed = ctx.Action.Retarget(Targets[i], default);
                    CombatFramework.Actions.ApplyAll(Actions, in aimed);
                }
            }
        }

        private sealed class ContextProbe : IAction
        {
            public readonly List<ActionContext> Seen = new();
            public void Apply(in ActionContext ctx) => Seen.Add(ctx);
        }

        private TestAssets assets;
        private FakeUnit owner;
        private FakeUnit target;
        private FakeHealth health;
        private FakeHealth ownHealth;
        private StatusEffectsComponent effects;
        private HealthPipeline pipeline;
        private AimedDelivery delivery;
        private StatType critChance;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            owner = new FakeUnit("Owner");
            target = new FakeUnit("Target");
            ownHealth = new FakeHealth(10_000_000f) { Owner = owner };
            health = new FakeHealth(10_000_000f) { Owner = target };
            owner.Add(ownHealth);
            target.Add(health);
            effects = owner.AddUnitComponent<StatusEffectsComponent>();
            critChance = assets.Stat("Crit Chance");
            pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new StatusModifierStep(), Crit() };
            pipeline.HealSteps = new IHealStep[] { Crit() };
            delivery = new AimedDelivery { Actions = new IAction[] { TestRecipes.Damage(100f) } };
            delivery.Targets.Add(target);
        }

        [TearDown]
        public void TearDown()
        {
            owner.Dispose();
            target.Dispose();
            assets.Dispose();
        }

        private CritStrikeStep Crit() => TestRecipes.Configure(new CritStrikeStep(), ("critChanceStat", critChance), ("defaultMultiplier", 2f));

        private AbilityDefinition Definition(IFireMode mode = null, params IFireGate[] gates)
        {
            var definition = assets.Make<AbilityDefinition>();
            definition.Mode = mode ?? new SemiAutoFire();
            definition.Gates = gates;
            definition.Deliveries = new IDelivery[] { delivery };
            return definition;
        }

        private Ability Make(IFireMode mode = null, params IFireGate[] gates) => new(Definition(mode, gates), owner);

        private StatusEffectDefinition Empower(float multiplier = 2f, int maxStacks = 5, params (string field, object value)[] fields)
        {
            var behavior = TestRecipes.Configure(new EmpowerNextBehavior(), ("multiplier", multiplier));
            return assets.Effect("Empower", duration: 10f, maxStacks: maxStacks, behaviors: TestRecipes.Configure(behavior, fields));
        }

        private float[] Dealt()
        {
            var amounts = new float[health.Received.Count];
            for (int i = 0; i < amounts.Length; i++) amounts[i] = pipeline.Run(health.Received[i], target).Amount;
            health.Received.Clear();
            return amounts;
        }

        [Test]
        public void OneAttackGetsTheBonus_AndTakesOneStack()
        {
            var empower = Empower();
            effects.Apply(empower, owner, 2);
            var ability = Make();
            ability.Press();
            Assert.AreEqual(1, effects.GetStacks(empower));
            ability.Press();
            Assert.IsFalse(effects.Has(empower));
            ability.Press();
            CollectionAssert.AreEqual(new[] { 200f, 200f, 100f }, Dealt());
        }

        [Test]
        public void Burst_UsesOneStackForEveryShot()
        {
            var empower = Empower();
            effects.Apply(empower, owner, 2);
            var ability = Make(TestRecipes.Configure(new BurstFire(), ("shots", 3), ("interval", 0.1f)));
            ability.Press();
            Assert.AreEqual(1, effects.GetStacks(empower));
            ability.Tick(0.1f);
            ability.Tick(0.1f);
            Assert.AreEqual(1, effects.GetStacks(empower));
            CollectionAssert.AreEqual(new[] { 200f, 200f, 200f }, Dealt());

            ability.Press();
            Assert.IsFalse(effects.Has(empower));
            ability.Tick(1f);
            ability.Press();
            ability.Tick(1f);
            CollectionAssert.AreEqual(new[] { 200f, 200f, 200f, 100f, 100f, 100f }, Dealt());
        }

        [TestCase(ChannelCommit.OnStart)]
        [TestCase(ChannelCommit.EveryPulse)]
        [TestCase(ChannelCommit.OnEnd)]
        public void Channel_UsesOneStackForEveryPulse(ChannelCommit commit)
        {
            var empower = Empower();
            effects.Apply(empower, owner, 2);
            var ability = Make(TestRecipes.Channel(commit: commit));
            ability.Press();
            for (int i = 0; i < 3; i++) ability.Tick(0.25f);
            ability.Release();
            Assert.AreEqual(1, effects.GetStacks(empower));
            CollectionAssert.AreEqual(new[] { 200f, 200f, 200f, 200f }, Dealt());
            ability.Press();
            Assert.IsFalse(effects.Has(empower));
        }

        [Test]
        public void Channel_StartingAfterADirectShot_IsItsOwnAttack()
        {
            var empower = Empower();
            effects.Apply(empower, owner, 2);
            var ability = Make(TestRecipes.Channel());
            ability.TryFire();
            ability.Press();
            Assert.IsFalse(effects.Has(empower));
            CollectionAssert.AreEqual(new[] { 200f, 200f }, Dealt());
        }

        [Test]
        public void FullAuto_UsesOneStackPerShot()
        {
            effects.Apply(Empower(), owner, 2);
            var ability = Make(new FullAutoFire());
            ability.Press();
            ability.Tick(0.1f);
            ability.Tick(0.1f);
            CollectionAssert.AreEqual(new[] { 200f, 200f, 100f }, Dealt());
        }

        [Test]
        public void GainedDuringABurst_WaitsForTheNextAttack()
        {
            var empower = Empower();
            var ability = Make(TestRecipes.Configure(new BurstFire(), ("shots", 3), ("interval", 0.1f)));
            ability.Press();
            effects.Apply(empower, owner);
            ability.Tick(1f);
            Assert.IsTrue(effects.Has(empower));
            CollectionAssert.AreEqual(new[] { 100f, 100f, 100f }, Dealt());
            ability.Press();
            Assert.IsFalse(effects.Has(empower));
        }

        [Test]
        public void BlockedPress_KeepsTheStack()
        {
            var empower = Empower();
            var ability = Make(null, TestRecipes.Cooldown(5f));
            ability.Press();
            effects.Apply(empower, owner);
            ability.Press();
            Assert.IsTrue(effects.Has(empower));
        }

        [Test]
        public void Abilities_LimitWhoUsesIt()
        {
            var listed = Definition();
            var empower = Empower(2f, 1, ("abilities", new[] { listed }));
            effects.Apply(empower, owner);
            Make().Press();
            Assert.IsTrue(effects.Has(empower));
            new Ability(listed, owner).Press();
            Assert.IsFalse(effects.Has(empower));
            CollectionAssert.AreEqual(new[] { 100f, 200f }, Dealt());
        }

        [Test]
        public void TwoEffects_AreUsedOneAttackAtATime()
        {
            effects.Apply(Empower(2f), owner);
            effects.Apply(Empower(3f), owner);
            var ability = Make();
            ability.Press();
            ability.Press();
            CollectionAssert.AreEqual(new[] { 200f, 300f }, Dealt());
        }

        [Test]
        public void EveryTargetHit_GetsTheBonus()
        {
            effects.Apply(Empower(), owner);
            delivery.Targets.Add(target);
            Make().Press();
            CollectionAssert.AreEqual(new[] { 200f, 200f }, Dealt());
        }

        [Test]
        public void ForceCrit_AlwaysCrits_UnlessTheHitCannot()
        {
            delivery.Actions = new IAction[] { TestRecipes.Damage(100f), TestRecipes.Damage(100f, DamageFlags.CannotCrit) };
            effects.Apply(Empower(1f, 1, ("forceCrit", true)), owner);
            var ability = Make();
            ability.Press();
            ability.Press();
            CollectionAssert.AreEqual(new[] { 200f, 100f, 100f, 100f }, Dealt());
        }

        [Test]
        public void ForceCrit_WorksOnHeals_WhichIgnoreTheMultiplier()
        {
            var probe = new ContextProbe();
            delivery.Actions = new IAction[] { probe };
            effects.Apply(Empower(5f, 1, ("forceCrit", true)), owner);
            Make().Press();
            var heal = pipeline.Run(new HealRequest(100f, probe.Seen[0]), target);
            Assert.IsTrue(heal.IsCrit);
            Assert.AreEqual(200f, heal.Amount, 0.01f);
        }

        [Test]
        public void Flags_AreAddedToTheHit()
        {
            delivery.Actions = new IAction[] { TestRecipes.Damage(100f, DamageFlags.CannotEvade) };
            effects.Apply(Empower(1f, 1, ("flags", DamageFlags.IgnoreArmor)), owner);
            var ability = Make();
            ability.Press();
            ability.Press();
            Assert.AreEqual(DamageFlags.CannotEvade | DamageFlags.IgnoreArmor, health.Received[0].Flags);
            Assert.AreEqual(DamageFlags.CannotEvade, health.Received[1].Flags);
        }

        [Test]
        public void OnHit_RunsAfterEachLandedHit_WithoutTheBonus()
        {
            var probe = new ContextProbe();
            effects.Apply(Empower(2f, 1, ("onHit", new IAction[] { probe, TestRecipes.Damage(10f) })), owner);
            delivery.Targets.Add(target);
            var ability = Make();
            ability.Press();
            Assert.AreEqual(2, probe.Seen.Count);
            Assert.AreSame(target, probe.Seen[0].TargetUnit);
            Assert.IsNull(probe.Seen[0].Empower);
            CollectionAssert.AreEqual(new[] { 200f, 10f, 200f, 10f }, Dealt());
            ability.Press();
            Assert.AreEqual(2, probe.Seen.Count);
        }

        [Test]
        public void OnHit_SkipsHitsThatDontLand()
        {
            var probe = new ContextProbe();
            effects.Apply(Empower(2f, 1, ("onHit", new IAction[] { probe })), owner);
            health.Kill(default);
            Make().Press();
            Assert.AreEqual(0, probe.Seen.Count);
        }

        [Test]
        public void DamageToYourself_DoesntGetTheBonus()
        {
            var probe = new ContextProbe();
            delivery.Actions = new IAction[] { TestRecipes.Configure(TestRecipes.Damage(100f), ("subject", Subject.Source)) };
            effects.Apply(Empower(2f, 1, ("flags", DamageFlags.IgnoreArmor), ("onHit", new IAction[] { probe })), owner);
            Make().Press();
            Assert.AreEqual(100f, pipeline.Run(ownHealth.Received[0], owner).Amount, 0.01f);
            Assert.AreEqual(DamageFlags.None, ownHealth.Received[0].Flags);
            Assert.AreEqual(0, probe.Seen.Count);
        }

        [Test]
        public void Context_KeepsItThroughEveryCopy()
        {
            var behavior = new EmpowerNextBehavior();
            var ctx = new ActionContext(owner, null, target, empower: behavior);
            Assert.AreSame(behavior, ctx.Retarget(owner, default).Empower);
            Assert.AreSame(behavior, ctx.Nested(owner).Empower);
            Assert.AreSame(behavior, ctx.ForStacks(3).Empower);
            Assert.IsNull(ctx.WithoutEmpower().Empower);
        }

        [Test]
        public void RemoveStacks_TakesSome_ThenTheEffect()
        {
            var changes = new List<int>();
            var removed = new List<EffectRemoveReason>();
            GameEventHandler<StatusEffectStacksChangedEvent> onChanged = (in StatusEffectStacksChangedEvent evt) => changes.Add(evt.Effect.Stacks);
            GameEventHandler<StatusEffectRemovedEvent> onRemoved = (in StatusEffectRemovedEvent evt) => removed.Add(evt.Reason);
            owner.Events.Subscribe(onChanged);
            owner.Events.Subscribe(onRemoved);

            var handle = effects.Apply(assets.Effect("Stacks", maxStacks: 5), owner, 5);
            Assert.IsFalse(effects.RemoveStacks(handle, 0));
            Assert.IsTrue(effects.RemoveStacks(handle, 2));
            Assert.AreEqual(3, handle.Get().Stacks);
            Assert.IsTrue(effects.RemoveStacks(handle, 9, EffectRemoveReason.Expired));
            Assert.IsFalse(effects.RemoveStacks(handle));
            CollectionAssert.AreEqual(new[] { 3 }, changes);
            CollectionAssert.AreEqual(new[] { EffectRemoveReason.Expired }, removed);
        }

        [Test]
        public void RemoveStacks_OnIndependentStacks_TakesTheOldest()
        {
            var effect = assets.Effect("Independent", duration: 4f, stacking: EffectStackingMode.Independent, maxStacks: 5);
            effects.Apply(effect, owner);
            effects.Tick(2f);
            var handle = effects.Apply(effect, owner);
            Assert.IsTrue(effects.RemoveStacks(handle));
            effects.Tick(3f);
            Assert.AreEqual(1, effects.GetStacks(effect));
            effects.Tick(1.5f);
            Assert.IsFalse(effects.Has(effect));
        }

        [Test]
        public void Firing_DoesNotAllocate()
        {
            delivery.Actions = System.Array.Empty<IAction>();
            effects.Apply(Empower(2f, 100), owner, 100);
            var ability = Make();
            ability.Press();
            Assert.That(() => { ability.Press(); }, Is.Not.AllocatingGCMemory());
        }
    }
}
