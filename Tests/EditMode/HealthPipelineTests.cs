using System.Reflection;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class HealthPipelineTests
    {
        private sealed class FlatStep : IHealStep
        {
            public float Delta;
            public int Count;

            public void Process(ref HealCalculation calc)
            {
                Count++;
                calc.Amount += Delta;
            }
        }

        private sealed class DoubleStep : IPipelineStep
        {
            public void Process(ref HealthCalculation calc) => calc.Amount *= 2f;
        }

        private sealed class AmountOnlyHealth : IHealth
        {
            public float Healed;
            public IReadonlyResource Resource => null;
            public bool IsDead => false;
            public DamageResult ApplyDamage(in DamageRequest request) => DamageResult.Ignored(in request);
            public void Kill(in ActionContext ctx) { }
            public void Revive(float normalized = 1f, in ActionContext ctx = default) { }
            public void AddListener(IHealthListener listener) { }
            public void RemoveListener(IHealthListener listener) { }

            public HealResult ApplyHeal(float amount, in ActionContext ctx)
            {
                Healed += amount;
                return new HealResult(amount, 0f, false, in ctx);
            }
        }

        private TestAssets assets;
        private FakeUnit healer;
        private FakeUnit target;
        private HealthPipeline pipeline;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            healer = new FakeUnit("Healer");
            target = new FakeUnit("Target");
            pipeline = assets.Make<HealthPipeline>();
        }

        [TearDown]
        public void TearDown()
        {
            healer.Dispose();
            target.Dispose();
            assets.Dispose();
        }

        private StatType Stat(FakeUnit unit, string name, float value)
        {
            var stat = assets.Stat(name);
            unit.Stats.GetOrCreate(stat).SetBaseValue(value);
            return stat;
        }

        private HealCalculation Run(float amount, HealFlags flags = HealFlags.None)
        {
            var ctx = new ActionContext(healer, null, target, random: new SeededGameRandom(1));
            return pipeline.Run(new HealRequest(amount, in ctx, flags), target);
        }

        private DamageCalculation Damage(float amount, DamageFlags flags = DamageFlags.None, DamageType type = null)
        {
            var ctx = new ActionContext(healer, null, target, random: new SeededGameRandom(1));
            return pipeline.Run(new DamageRequest(amount, type, in ctx, flags), target);
        }

        private void UseInBoth(params IPipelineStep[] steps)
        {
            pipeline.DamageSteps = steps;
            pipeline.HealSteps = steps;
        }

        [Test]
        public void Run_GoesInOrder_SkipsEmptySlots_AndNeverGoesNegative()
        {
            var done = Stat(healer, "Done", 2f);
            pipeline.HealSteps = new IHealStep[] { new FlatStep { Delta = 5f }, null, TestRecipes.Configure(new StatMultiplierStep(), ("sourceStat", done)) };
            Assert.AreEqual(30f, Run(10f).Amount, 0.001f);
            pipeline.HealSteps = new IHealStep[] { new FlatStep { Delta = -50f } };
            Assert.AreEqual(0f, Run(10f).Amount);
            pipeline.HealSteps = null;
            Assert.AreEqual(10f, Run(10f).Amount);
        }

        [Test]
        public void DamageAndHeals_OnlyRunTheirOwnList()
        {
            var both = new DoubleStep();
            pipeline.HealSteps = new IHealStep[] { both };
            Assert.AreEqual(20f, Run(10f).Amount, 0.001f);
            Assert.AreEqual(10f, Damage(10f).Amount, 0.001f);
            pipeline.DamageSteps = new IDamageStep[] { both };
            Assert.AreEqual(20f, Damage(10f).Amount, 0.001f);
        }

        [TestCase(1.5f, 0.5f, 75f)]
        [TestCase(1f, 0f, 0f)]
        [TestCase(-1f, -1f, 0f)]
        public void StatMultiplier_MultipliesBothSides(float source, float received, float expected)
        {
            UseInBoth(TestRecipes.Configure(new StatMultiplierStep(), ("sourceStat", Stat(healer, "Done", source)), ("targetStat", Stat(target, "Received", received))));
            Assert.AreEqual(expected, Run(100f).Amount, 0.001f);
            Assert.AreEqual(expected, Damage(100f).Amount, 0.001f);
        }

        [Test]
        public void StatMultiplier_MissingStatsAndSourceCountAsOne()
        {
            UseInBoth(TestRecipes.Configure(new StatMultiplierStep(), ("sourceStat", assets.Stat("Done")), ("targetStat", assets.Stat("Received"))));
            Assert.AreEqual(100f, Run(100f).Amount, 0.001f);
            Assert.AreEqual(100f, pipeline.Run(new HealRequest(100f, default), target).Amount, 0.001f);
        }

        [TestCase(1f, HealFlags.None, DamageFlags.None, true, 200f)]
        [TestCase(0f, HealFlags.None, DamageFlags.None, true, 100f)]
        [TestCase(1f, HealFlags.CannotCrit, DamageFlags.CannotCrit, true, 100f)]
        [TestCase(1f, HealFlags.Periodic, DamageFlags.Periodic, true, 100f)]
        [TestCase(1f, HealFlags.Periodic, DamageFlags.Periodic, false, 200f)]
        [TestCase(1f, HealFlags.Periodic | HealFlags.CannotCrit, DamageFlags.Periodic | DamageFlags.CannotCrit, false, 100f)]
        public void Crit_WorksTheSameForDamageAndHeals(float chance, HealFlags healFlags, DamageFlags damageFlags, bool ignorePeriodic, float expected)
        {
            UseInBoth(TestRecipes.Configure(new CritStrikeStep(), ("critChanceStat", Stat(healer, "Crit", chance)), ("critMultiplierStat", Stat(healer, "Multiplier", 2f)), ("ignorePeriodic", ignorePeriodic)));
            var heal = Run(100f, healFlags);
            Assert.AreEqual(expected, heal.Amount, 0.001f);
            Assert.AreEqual(expected > 100f, heal.IsCrit);
            var damage = Damage(100f, damageFlags);
            Assert.AreEqual(expected, damage.Amount, 0.001f);
            Assert.AreEqual(expected > 100f, damage.IsCrit);
        }

        [Test]
        public void Crit_OnPeriodicIsOnByDefault() => Assert.IsFalse((bool)typeof(CritStrikeStep).GetField("ignorePeriodic", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(new CritStrikeStep()));

        [Test]
        public void ImmuneWithTag_StopsBoth_UnlessTheyCannotBeBlocked()
        {
            var tag = assets.Tag("State.Immune");
            var after = new FlatStep { Delta = 50f };
            var immune = TestRecipes.Configure(new ImmuneWithTagStep(), ("tag", tag));
            pipeline.HealSteps = new IHealStep[] { immune, after };
            pipeline.DamageSteps = new IDamageStep[] { immune };
            Assert.AreEqual(60f, Run(10f).Amount, 0.001f);

            target.Tags.Add(tag);
            var blocked = Run(10f);
            Assert.AreEqual(HitResult.Immune, blocked.Result);
            Assert.AreEqual(0f, blocked.Amount);
            Assert.AreEqual(1, after.Count);
            Assert.AreEqual(HitResult.Immune, Damage(10f).Result);

            Assert.AreEqual(60f, Run(10f, HealFlags.CannotBlock).Amount, 0.001f);
            Assert.AreEqual(10f, Damage(10f, DamageFlags.CannotBlock).Amount, 0.001f);
        }

        [Test]
        public void CannotBlock_AlsoGoesThroughDamageTypeImmunity()
        {
            var tag = assets.Tag("Immune.Fire");
            var fire = assets.Make<DamageType>("Fire");
            fire.ImmunityTag = tag;
            target.Tags.Add(tag);
            pipeline.DamageSteps = new IDamageStep[] { new ImmuneWithTagStep() };
            Assert.AreEqual(HitResult.Immune, Damage(10f, type: fire).Result);
            Assert.AreEqual(HitResult.Hit, Damage(10f, DamageFlags.CannotBlock, fire).Result);
        }

        [Test]
        public void FlatReduction_LowersHeals_ButNotOverTimeOnes()
        {
            UseInBoth(TestRecipes.Configure(new FlatReductionStep(), ("reduction", Stat(target, "Toughness", 5f))));
            Assert.AreEqual(15f, Run(20f).Amount, 0.001f);
            Assert.AreEqual(20f, Run(20f, HealFlags.Periodic).Amount, 0.001f);
            Assert.AreEqual(0f, Run(2f).Amount);
        }

        [Test]
        public void HealAction_StillHealsACustomHealthThatOnlyTakesAnAmount()
        {
            var health = new AmountOnlyHealth();
            target.Add(health);
            TestRecipes.Configure(new HealAction(), ("flags", HealFlags.Periodic)).Apply(new ActionContext(healer, null, target));
            Assert.AreEqual(10f, health.Healed);
        }

        [Test]
        public void Run_DoesNotAllocate()
        {
            UseInBoth(
                TestRecipes.Configure(new ImmuneWithTagStep(), ("tag", assets.Tag("Block"))),
                TestRecipes.Configure(new StatMultiplierStep(), ("sourceStat", Stat(healer, "Done", 2f)), ("targetStat", Stat(target, "Received", 2f))),
                TestRecipes.Configure(new CritStrikeStep(), ("critChanceStat", Stat(healer, "Crit", 0.5f))));
            var ctx = new ActionContext(healer, null, target);
            var heal = new HealRequest(10f, in ctx);
            var damage = new DamageRequest(10f, null, in ctx, DamageFlags.None);
            pipeline.Run(in heal, target);
            pipeline.Run(in damage, target);
            Assert.That(() =>
            {
                pipeline.Run(in heal, target);
                pipeline.Run(in damage, target);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
