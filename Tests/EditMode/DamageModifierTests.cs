using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class DamageModifierTests
    {
        private sealed class WrappedEffects : IStatusEffects
        {
            private readonly IStatusEffects inner;

            public WrappedEffects(IStatusEffects inner) => this.inner = inner;

            public IReadOnlyList<StatusEffectInstance> Active => inner.Active;
            public StatusEffectHandle Apply(StatusEffectDefinition definition, IUnit source, int stacks = 1, float power = 1f) => inner.Apply(definition, source, stacks, power);
            public bool Remove(StatusEffectHandle handle, EffectRemoveReason reason = EffectRemoveReason.Dispelled) => inner.Remove(handle, reason);
            public int RemoveAll(StatusEffectDefinition definition, EffectRemoveReason reason = EffectRemoveReason.Dispelled) => inner.RemoveAll(definition, reason);
            public int Dispel(CombatTag category, int max = int.MaxValue) => inner.Dispel(category, max);
            public bool Has(StatusEffectDefinition definition) => inner.Has(definition);
            public int GetStacks(StatusEffectDefinition definition) => inner.GetStacks(definition);
        }

        private TestAssets assets;
        private FakeUnit attacker;
        private FakeUnit target;
        private FakeUnit other;
        private HealthPipeline pipeline;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            attacker = Unit("Attacker");
            target = Unit("Target");
            other = Unit("Other");
            pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new StatusModifierStep() };
        }

        [TearDown]
        public void TearDown()
        {
            attacker.Dispose();
            target.Dispose();
            other.Dispose();
            assets.Dispose();
        }

        private static FakeUnit Unit(string name)
        {
            var unit = new FakeUnit(name);
            unit.Add(new FakeHealth { Owner = unit });
            unit.AddUnitComponent<StatusEffectsComponent>();
            return unit;
        }

        private static IStatusEffects Effects(FakeUnit unit) => unit.TryGet<IStatusEffects>(out var effects) ? effects : null;

        private StatusEffectDefinition Modifier(string name, float multiplier, int maxStacks = 1, params (string field, object value)[] fields)
        {
            var behavior = TestRecipes.Configure(new DamageModifierBehavior(), ("multiplier", multiplier));
            return assets.Effect(name, duration: 10f, maxStacks: maxStacks, behaviors: TestRecipes.Configure(behavior, fields));
        }

        private float Hit(FakeUnit from, float amount = 100f, DamageType type = null, FakeUnit on = null)
        {
            on ??= target;
            return pipeline.Run(new DamageRequest(amount, type, new ActionContext(from, null, on), DamageFlags.None), on).Amount;
        }

        [Test]
        public void EachSide_OnlyChangesItsOwnHits()
        {
            Effects(target).Apply(Modifier("Vulnerable", 1.5f), other);
            Assert.AreEqual(150f, Hit(attacker), 0.01f);
            Effects(attacker).Apply(Modifier("Weak", 0.5f, 1, ("side", DamageSide.Outgoing)), other);
            Assert.AreEqual(75f, Hit(attacker), 0.01f);
            Effects(attacker).Apply(Modifier("Own Vulnerable", 3f), other);
            Effects(target).Apply(Modifier("Own Rage", 3f, 1, ("side", DamageSide.Outgoing)), other);
            Assert.AreEqual(75f, Hit(attacker), 0.01f);
        }

        [Test]
        public void DifferentEffectsMultiply_StacksOfOneAdd()
        {
            Effects(target).Apply(Modifier("A", 1.5f), attacker);
            Effects(target).Apply(Modifier("B", 1.5f), attacker);
            Assert.AreEqual(225f, Hit(attacker), 0.01f);
            Effects(target).Apply(Modifier("C", 1.1f, 5, ("perStack", true)), attacker, 3);
            Assert.AreEqual(292.5f, Hit(attacker), 0.01f);
        }

        [Test]
        public void Stacks_AreIgnoredWithoutPerStack_AndNeverGoBelowZero()
        {
            var flat = Modifier("Flat", 1.5f, 5);
            Effects(target).Apply(flat, attacker, 4);
            Assert.AreEqual(150f, Hit(attacker), 0.01f);
            Effects(target).RemoveAll(flat);
            Assert.AreEqual(100f, Hit(attacker), 0.01f);
            Effects(target).Apply(Modifier("Armored", 0.6f, 5, ("perStack", true)), attacker, 5);
            Assert.AreEqual(0f, Hit(attacker));
        }

        [Test]
        public void Applier_IncludesItsOwnerAndSummons()
        {
            using var pet = Unit("Pet");
            pet.Owner = attacker;
            var mark = Modifier("Mark", 2f, 1, ("against", ModifierAgainst.Applier));
            Effects(target).Apply(mark, attacker);
            Assert.AreEqual(200f, Hit(attacker), 0.01f);
            Assert.AreEqual(200f, Hit(pet), 0.01f);
            Assert.AreEqual(100f, Hit(other), 0.01f);
            Assert.AreEqual(100f, Hit(null), 0.01f);
            Effects(target).RemoveAll(mark);
            Effects(target).Apply(mark, pet);
            Assert.AreEqual(200f, Hit(attacker), 0.01f);
        }

        [Test]
        public void OthersThanApplier_IsTheOpposite_AlsoForOutgoing()
        {
            Effects(attacker).Apply(Modifier("Taunt", 0.5f, 1, ("side", DamageSide.Outgoing), ("against", ModifierAgainst.OthersThanApplier)), other);
            Assert.AreEqual(50f, Hit(attacker), 0.01f);
            Effects(attacker).Apply(Modifier("Taunt By Target", 0.1f, 1, ("side", DamageSide.Outgoing), ("against", ModifierAgainst.OthersThanApplier)), target);
            Assert.AreEqual(50f, Hit(attacker), 0.01f);
        }

        [Test]
        public void Types_LimitIt()
        {
            var fire = assets.Make<DamageType>("Fire");
            Effects(target).Apply(Modifier("Oiled", 2f, 1, ("types", new[] { fire })), attacker);
            Assert.AreEqual(200f, Hit(attacker, type: fire), 0.01f);
            Assert.AreEqual(100f, Hit(attacker, type: assets.Make<DamageType>("Frost")), 0.01f);
            Assert.AreEqual(100f, Hit(attacker), 0.01f);
        }

        [Test]
        public void Conditions_SeeTheAttackerAndTheUnitTakingDamage()
        {
            var undead = assets.Tag("Undead");
            Effects(attacker).Apply(Modifier("Slayer", 2f, 1, ("side", DamageSide.Outgoing), ("conditions", new ICondition[] { TestRecipes.HasTag(undead) })), attacker);
            Assert.AreEqual(100f, Hit(attacker), 0.01f);
            target.Tags.Add(undead);
            Assert.AreEqual(200f, Hit(attacker), 0.01f);

            var aimedElsewhere = new DamageRequest(100f, null, new ActionContext(attacker, null, other), DamageFlags.None);
            Assert.AreEqual(200f, pipeline.Run(in aimedElsewhere, target).Amount, 0.01f);
        }

        [Test]
        public void HittingYourself_UsesBothSidesOnce()
        {
            Effects(target).Apply(Modifier("In", 2f), target);
            Effects(target).Apply(Modifier("Out", 3f, 1, ("side", DamageSide.Outgoing)), target);
            Assert.AreEqual(600f, Hit(target), 0.01f);
        }

        [Test]
        public void Run_DoesNotAllocate()
        {
            var tag = assets.Tag("Any");
            for (int i = 0; i < 5; i++)
            {
                Effects(target).Apply(Modifier($"In {i}", 1.1f, 1, ("against", ModifierAgainst.Applier), ("conditions", new ICondition[] { TestRecipes.Not(TestRecipes.HasTag(tag)) })), attacker);
                Effects(attacker).Apply(Modifier($"Out {i}", 1.1f, 1, ("side", DamageSide.Outgoing)), attacker);
            }
            var request = new DamageRequest(10f, null, new ActionContext(attacker, null, target), DamageFlags.None);
            pipeline.Run(in request, target);
            Assert.That(() => { pipeline.Run(in request, target); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ItStopsWhenTheEffectEnds_AndOthersAreUnaffected()
        {
            var mark = Modifier("Mark", 2f);
            var burn = Modifier("Burn", 1.5f);
            Effects(target).Apply(assets.Effect("Unrelated", duration: 0f), attacker);
            Effects(target).Apply(mark, attacker);
            Effects(target).Apply(burn, attacker);
            Assert.AreEqual(300f, Hit(attacker), 0.01f);
            Effects(target).RemoveAll(mark);
            Assert.AreEqual(150f, Hit(attacker), 0.01f);
            Effects(target).Apply(mark, attacker);
            Assert.AreEqual(300f, Hit(attacker), 0.01f);
            Effects(target).RemoveAll(mark);
            Effects(target).RemoveAll(burn);
            Assert.AreEqual(100f, Hit(attacker), 0.01f);
        }

        [Test]
        public void AnotherEffectsComponent_StillWorks()
        {
            using var custom = new FakeUnit("Custom");
            custom.Add(new FakeHealth { Owner = custom });
            custom.Add(new WrappedEffects(Effects(target)));
            Effects(target).Apply(Modifier("Mark", 2f), attacker);
            Assert.AreEqual(200f, Hit(attacker, on: custom), 0.01f);
        }
    }
}
