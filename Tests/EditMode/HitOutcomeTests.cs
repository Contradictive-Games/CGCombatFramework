using NUnit.Framework;

namespace CG.CombatFramework.Tests
{
    public class HitOutcomeTests
    {
        private sealed class ScriptedHealth : IHealth
        {
            public HitResult Next;
            public IReadonlyResource Resource => null;
            public bool IsDead => false;
            public DamageResult ApplyDamage(in DamageRequest request) =>
                new(in request, Next, 0f, Next == HitResult.Hit ? request.Amount : 0f, 0f, false, false);
            public HealResult ApplyHeal(float amount, in ActionContext ctx) => HealResult.Ignored();
            public void Kill(in ActionContext ctx) { }
            public void Revive(float normalized = 1f, in ActionContext ctx = default) { }
            public void AddListener(IHealthListener listener) { }
            public void RemoveListener(IHealthListener listener) { }
        }

        private TestAssets assets;
        private FakeUnit attacker;
        private FakeUnit defender;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            attacker = new FakeUnit("Attacker");
            defender = new FakeUnit("Defender");
        }

        [TearDown]
        public void TearDown()
        {
            attacker.Dispose();
            defender.Dispose();
            assets.Dispose();
        }

        [TestCase(HitResult.Hit, 1, 0)]
        [TestCase(HitResult.Evaded, 0, 1)]
        [TestCase(HitResult.Missed, 0, 1)]
        [TestCase(HitResult.Blocked, 0, 0)]
        [TestCase(HitResult.Immune, 0, 0)]
        public void DamageAction_RunsTheListThatMatchesTheOutcome(HitResult outcome, int hit, int avoided)
        {
            defender.Add(new ScriptedHealth { Next = outcome });
            var onHit = new CountingAction();
            var onAvoided = new CountingAction();
            var action = TestRecipes.Configure(TestRecipes.Damage(10f), ("onHit", new IAction[] { onHit }), ("onAvoided", new IAction[] { onAvoided }));
            action.Apply(new ActionContext(attacker, null, defender));
            Assert.AreEqual(hit, onHit.Count);
            Assert.AreEqual(avoided, onAvoided.Count);
        }

        private DamageCalculation Run(IDamageStep step, DamageFlags flags = DamageFlags.None, IUnit source = null)
        {
            var pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new[] { step };
            return pipeline.Run(new DamageRequest(10f, null, new ActionContext(source ?? attacker, null, defender), flags), defender);
        }

        [Test]
        public void HitChance_AtZero_CancelsAsMissed_ButNotPeriodic()
        {
            var stat = assets.Stat("Chance");
            attacker.Stats.GetOrCreate(stat).SetBaseValue(0f);
            var step = TestRecipes.Configure(new HitChanceStep(), ("hitChanceStat", stat));
            Assert.AreEqual(HitResult.Missed, Run(step).Result);
            Assert.AreEqual(HitResult.Hit, Run(step, DamageFlags.Periodic).Result);
        }

        [Test]
        public void HitChance_WithoutTheStat_AlwaysHits()
        {
            var step = TestRecipes.Configure(new HitChanceStep(), ("hitChanceStat", assets.Stat("Chance")));
            Assert.AreEqual(HitResult.Hit, Run(step).Result);
            Assert.AreEqual(HitResult.Hit, Run(new HitChanceStep()).Result);
        }

        [Test]
        public void Evade_IsBypassedByTheAttackersTag()
        {
            var stat = assets.Stat("Chance");
            var tag = assets.Tag("State.Focused");
            defender.Stats.GetOrCreate(stat).SetBaseValue(1f);
            var step = TestRecipes.Configure(new EvadeStep(), ("evadeChance", stat), ("cap", 1f), ("bypassTag", tag));
            Assert.AreEqual(HitResult.Evaded, Run(step).Result);
            attacker.Tags.Add(tag);
            Assert.AreEqual(HitResult.Hit, Run(step).Result);
        }
    
        private int Fired(IStatusEffectBehavior trigger, CountingAction probe, HitResult outcome, DamageType type = null, bool crit = false, DamageFlags flags = DamageFlags.None)
        {
            probe.Count = 0;
            var effects = attacker.TryGet<StatusEffectsComponent>(out var found) ? found : attacker.AddUnitComponent<StatusEffectsComponent>();
            var handle = effects.Apply(assets.Effect("Item", duration: 0f, behaviors: trigger), attacker);
            var request = new DamageRequest(10f, type, new ActionContext(attacker, null, defender), flags);
            var result = new DamageResult(in request, outcome, outcome == HitResult.Hit ? 10f : 0f, 0f, 0f, crit, false);
            attacker.Events.Raise(new DamageDealtEvent(attacker, defender, in result));
            attacker.Events.Raise(new DamageReceivedEvent(attacker, defender, in result));
            effects.Remove(handle);
            return probe.Count;
        }

        [Test]
        public void Triggers_FilterByOutcome([Values] TakenWhen when, [Values] HitResult outcome, [Values] bool dealt)
        {
            var probe = new CountingAction();
            var settings = new (string, object)[] { ("when", when), ("actions", new IAction[] { probe }) };
            IStatusEffectBehavior trigger = dealt ? TestRecipes.Configure(new OnDamageDealtTrigger(), settings) : TestRecipes.Configure(new OnDamageTakenTrigger(), settings);
            bool landed = outcome == HitResult.Hit;
            bool avoided = outcome == HitResult.Evaded || outcome == HitResult.Missed;
            bool expected = when switch
            {
                TakenWhen.Landed => landed,
                TakenWhen.Avoided => avoided,
                _ => landed || avoided
            };
            Assert.AreEqual(expected ? 1 : 0, Fired(trigger, probe, outcome));
        }

        [Test]
        public void Triggers_FilterByTypeAndCrit([Values] bool dealt)
        {
            var fire = assets.Make<DamageType>("Fire");
            var probe = new CountingAction();
            var settings = new (string, object)[] { ("types", new[] { fire }), ("critsOnly", true), ("actions", new IAction[] { probe }) };
            IStatusEffectBehavior trigger = dealt ? TestRecipes.Configure(new OnDamageDealtTrigger(), settings) : TestRecipes.Configure(new OnDamageTakenTrigger(), settings);
            Assert.AreEqual(1, Fired(trigger, probe, HitResult.Hit, fire, true));
            Assert.AreEqual(0, Fired(trigger, probe, HitResult.Hit, fire, false));
            Assert.AreEqual(0, Fired(trigger, probe, HitResult.Hit, null, true));
        }
    
        [Test]
        public void Triggers_MinimumDamage_OnlyAppliesToLandedHits([Values] bool dealt)
        {
            var probe = new CountingAction();
            var settings = new (string, object)[] { ("when", TakenWhen.Either), ("minimumDamage", 50f), ("actions", new IAction[] { probe }) };
            IStatusEffectBehavior trigger = dealt ? TestRecipes.Configure(new OnDamageDealtTrigger(), settings) : TestRecipes.Configure(new OnDamageTakenTrigger(), settings);
            Assert.AreEqual(0, Fired(trigger, probe, HitResult.Hit));
            Assert.AreEqual(1, Fired(trigger, probe, HitResult.Evaded));
            Assert.AreEqual(0, Fired(trigger, probe, HitResult.Evaded, flags: DamageFlags.Periodic));
        }
    }
}
