using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class HealAbsorbTests
    {
        private TestAssets assets;
        private FakeUnit host;
        private FakeUnit caster;
        private StatusEffectsComponent effects;
        private HealthPipeline pipeline;
        private readonly List<(float previous, float current)> changes = new();

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            caster = new FakeUnit("Caster");
            host = new FakeUnit("Host");
            host.Add(new FakeHealth { Owner = host });
            effects = host.AddUnitComponent<StatusEffectsComponent>();
            pipeline = assets.Make<HealthPipeline>();
            pipeline.HealSteps = new IHealStep[] { new HealAbsorbStep() };
            changes.Clear();
            host.Events.Subscribe<HealAbsorbChangedEvent>((in HealAbsorbChangedEvent evt) => changes.Add((evt.Previous, evt.Current)));
        }

        [TearDown]
        public void TearDown()
        {
            host.Dispose();
            caster.Dispose();
            assets.Dispose();
        }

        private static HealAbsorbBehavior Behavior(float amount, bool removeWhenEmpty = true)
        {
            return TestRecipes.Configure(new HealAbsorbBehavior(), ("amount", new ScalableValue(amount)), ("removeWhenEmpty", removeWhenEmpty));
        }

        private StatusEffectDefinition Absorb(string name, float amount, bool removeWhenEmpty = true) => assets.Effect(name, duration: 10f, behaviors: Behavior(amount, removeWhenEmpty));

        private HealCalculation Heal(float amount, HealFlags flags = HealFlags.None)
        {
            return pipeline.Run(new HealRequest(amount, new ActionContext(caster, null, host), flags), host);
        }

        [Test]
        public void SoaksHeals_UntilUsedUp_ThenTheEffectEnds()
        {
            var wound = Absorb("Wound", 50f);
            effects.Apply(wound, caster);
            Assert.AreEqual(50f, host.GetHealAbsorb(), 0.001f);

            var first = Heal(30f);
            Assert.AreEqual(0f, first.Amount, 0.001f);
            Assert.AreEqual(30f, first.Absorbed, 0.001f);
            Assert.AreEqual(20f, host.GetHealAbsorb(), 0.001f);
            Assert.IsTrue(effects.Has(wound));

            var second = Heal(30f);
            Assert.AreEqual(10f, second.Amount, 0.001f);
            Assert.AreEqual(20f, second.Absorbed, 0.001f);
            Assert.IsFalse(effects.Has(wound));
            Assert.AreEqual(10f, Heal(10f).Amount, 0.001f);
            CollectionAssert.AreEqual(new[] { (0f, 50f), (50f, 20f), (20f, 0f) }, changes);
        }

        [Test]
        public void SeveralEffects_AreUsedOldestFirst()
        {
            var first = Absorb("First", 20f);
            var second = Absorb("Second", 30f);
            effects.Apply(first, caster);
            effects.Apply(second, caster);
            Assert.AreEqual(50f, host.GetHealAbsorb(), 0.001f);
            Assert.AreEqual(0f, Heal(25f).Amount, 0.001f);
            Assert.IsFalse(effects.Has(first));
            Assert.IsTrue(effects.Has(second));
            Assert.AreEqual(25f, host.GetHealAbsorb(), 0.001f);
        }

        [Test]
        public void NoAbsorb_AndMissingStep_LeaveItAlone()
        {
            effects.Apply(Absorb("Wound", 50f), caster);
            Assert.AreEqual(30f, Heal(30f, HealFlags.NoAbsorb).Amount, 0.001f);
            pipeline.HealSteps = null;
            Assert.AreEqual(30f, Heal(30f).Amount, 0.001f);
            Assert.AreEqual(50f, host.GetHealAbsorb(), 0.001f);
        }

        [Test]
        public void Reapplying_RefillsIt()
        {
            var wound = Absorb("Wound", 50f);
            effects.Apply(wound, caster);
            Heal(40f);
            effects.Apply(wound, caster);
            Assert.AreEqual(50f, host.GetHealAbsorb(), 0.001f);
        }

        [Test]
        public void RemovingTheEffect_ClearsWhatWasLeft()
        {
            var wound = Absorb("Wound", 50f);
            effects.Apply(wound, caster);
            effects.RemoveAll(wound);
            Assert.AreEqual(0f, host.GetHealAbsorb());
            Assert.AreEqual((50f, 0f), changes[^1]);
        }

        [Test]
        public void KeepingTheEffect_LeavesItsOtherBehaviorsRunning()
        {
            var wound = Absorb("Wound", 10f, false);
            effects.Apply(wound, caster);
            Assert.AreEqual(10f, Heal(20f).Amount, 0.001f);
            Assert.IsTrue(effects.Has(wound));
            Assert.AreEqual(20f, Heal(20f).Amount, 0.001f);
        }

        [Test]
        public void TwoHosts_KeepSeparateAmounts()
        {
            using var other = new FakeUnit("Other");
            other.Add(new FakeHealth { Owner = other });
            var otherEffects = other.AddUnitComponent<StatusEffectsComponent>();
            var wound = Absorb("Wound", 50f);
            effects.Apply(wound, caster);
            otherEffects.Apply(wound, caster);
            Heal(40f);
            Assert.AreEqual(10f, host.GetHealAbsorb(), 0.001f);
            Assert.AreEqual(50f, other.GetHealAbsorb(), 0.001f);
        }

        [Test]
        public void EndingInsideTheChangeEvent_IsSafe()
        {
            var wound = Absorb("Wound", 50f);
            effects.Apply(wound, caster);
            host.Events.Subscribe<HealAbsorbChangedEvent>((in HealAbsorbChangedEvent evt) =>
            {
                if (evt.Current < evt.Previous) effects.RemoveAll(wound);
            });
            Assert.AreEqual(0f, Heal(30f).Amount, 0.001f);
            Assert.AreEqual(0f, host.GetHealAbsorb());
        }

        [Test]
        public void Absorbing_DoesNotAllocate()
        {
            effects.Apply(Absorb("Wound", 100000f), caster);
            changes.Capacity = 64;
            var request = new HealRequest(1f, new ActionContext(caster, null, host));
            pipeline.Run(in request, host);
            Assert.That(() => { pipeline.Run(in request, host); }, Is.Not.AllocatingGCMemory());
        }
    }
}
