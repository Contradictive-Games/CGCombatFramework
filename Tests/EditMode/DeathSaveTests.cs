using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CG.CombatFramework.Tests
{
    public class DeathSaveTests
    {
        private TestAssets assets;
        private FakeUnit attacker;
        private FakeUnit host;
        private Resource pool;
        private HealthComponent health;
        private StatusEffectsComponent effects;
        private HealthPipeline pipeline;
        private int deaths;

        [SetUp]
        public void SetUp()
        {
            assets = new TestAssets();
            attacker = new FakeUnit("Attacker");
            host = new FakeUnit("Host");
            var type = assets.Make<ResourceType>("Health");
            var resources = new FakeResources { Owner = host };
            pool = resources.Add(type, 100f, 100f);
            host.Add(resources);
            pipeline = assets.Make<HealthPipeline>();
            pipeline.DamageSteps = new IDamageStep[] { new DeathSaveStep() };

            health = host.Transform.gameObject.AddComponent<HealthComponent>();
            TestAssets.Set(health, "healthType", type);
            TestAssets.Set(health, "pipeline", pipeline);
            ((IUnitComponent)health).Initialize(host);
            ((IUnitComponent)health).Bind();
            host.Add(health);
            effects = host.AddUnitComponent<StatusEffectsComponent>();
            deaths = 0;
            host.Events.Subscribe<DiedEvent>((in DiedEvent evt) => deaths++);
        }

        [TearDown]
        public void TearDown()
        {
            ((IUnitComponent)health).Unbind();
            attacker.Dispose();
            host.Dispose();
            assets.Dispose();
        }

        private StatusEffectDefinition Save(float healTo = 0.1f, float cooldown = 0f, float duration = 0f, params IAction[] actions)
        {
            return assets.Effect("Save", duration: duration, behaviors: TestRecipes.Configure(new DeathSaveBehavior(), ("healTo", healTo), ("cooldown", cooldown), ("actions", actions)));
        }

        private DamageResult Hit(float amount) => health.ApplyDamage(new DamageRequest(amount, null, new ActionContext(attacker, null, host), DamageFlags.None));

        [Test]
        public void AKillingHit_DoesNothing_AndSetsHealth()
        {
            var save = Save();
            effects.Apply(save, host);
            var result = Hit(500f);
            Assert.AreEqual(10f, pool.Current, 0.001f);
            Assert.AreEqual(0f, result.Dealt);
            Assert.AreEqual(0f, result.Overkill);
            Assert.IsFalse(result.IsKillingBlow);
            Assert.IsFalse(health.IsDead);
            Assert.AreEqual(0, deaths);
            Assert.IsTrue(effects.Has(save));
        }

        [Test]
        public void ItRaisesHealth_WhenItWasLower()
        {
            effects.Apply(Save(0.5f), host);
            Hit(95f);
            Assert.AreEqual(5f, pool.Current, 0.001f);
            Hit(5f);
            Assert.AreEqual(50f, pool.Current, 0.001f);
        }

        [Test]
        public void ASurvivableHit_DoesNotUseIt()
        {
            effects.Apply(Save(cooldown: 40f), host);
            Hit(99f);
            Assert.AreEqual(1f, pool.Current, 0.001f);
            Hit(50f);
            Assert.AreEqual(10f, pool.Current, 0.001f);
        }

        [Test]
        public void Cooldown_LetsTheNextKillThrough_ThenSavesAgain()
        {
            var save = Save(cooldown: 40f);
            effects.Apply(save, host);
            var behavior = (DeathSaveBehavior)save.Behaviors[0];
            Hit(500f);
            Assert.AreEqual(40f, behavior.CooldownRemaining(effects.Active[0]), 0.001f);
            effects.Tick(20f);
            effects.Tick(20.1f);
            Assert.IsTrue(behavior.IsReady(effects.Active[0]));
            Hit(500f);
            Assert.IsFalse(health.IsDead);
            Hit(500f);
            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(1, deaths);
        }

        [Test]
        public void ANewEffect_DoesNotInheritTheCooldown()
        {
            var save = Save(cooldown: 40f);
            effects.Apply(save, host);
            Hit(500f);
            effects.RemoveAll(save);
            effects.Apply(save, host);
            Hit(500f);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void TwoSaves_AreUsedOneAtATime()
        {
            effects.Apply(Save(0.1f, 40f), host);
            effects.Apply(Save(0.3f, 40f), host);
            Hit(500f);
            Assert.AreEqual(10f, pool.Current, 0.001f);
            Hit(500f);
            Assert.AreEqual(30f, pool.Current, 0.001f);
            Hit(500f);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Actions_GetTheHost_TheApplier_AndTheStoppedDamage()
        {
            var probe = new CountingAction();
            effects.Apply(Save(actions: probe), attacker);
            int triggered = 0;
            host.Events.Subscribe<StatusEffectTriggeredEvent>((in StatusEffectTriggeredEvent evt) =>
            {
                triggered++;
                Assert.AreSame(attacker, evt.Target);
            });
            Hit(500f);
            Assert.AreEqual(1, probe.Count);
            Assert.AreSame(attacker, probe.Last.SourceUnit);
            Assert.AreSame(host, probe.Last.TargetUnit);
            Assert.AreEqual(500f, probe.Last.Amount, 0.001f);
            Assert.AreEqual(1, probe.Last.ProcDepth);
            Assert.AreEqual(1, triggered);
        }

        [Test]
        public void KillActions_CannotBeSavedFrom()
        {
            effects.Apply(Save(), host);
            new KillAction().Apply(new ActionContext(attacker, null, host));
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void AnActionCanApplyATimerThatKills()
        {
            var kill = new ActionsBehavior();
            TestAssets.Set(kill, "when", ActionEvent.Expired);
            TestAssets.Set(kill, "actions", new IAction[] { new KillAction() });
            var doom = assets.Effect("Doom", duration: 10f, behaviors: kill);
            effects.Apply(Save(0.2f, 10f, 3f, TestRecipes.Configure(new ApplyStatusEffectAction(), ("effect", doom))), host);
            Hit(500f);
            Assert.IsTrue(effects.Has(doom));
            Assert.AreEqual(20f, pool.Current, 0.001f);
            effects.Tick(9f);
            Assert.IsFalse(health.IsDead);
            effects.Tick(1.1f);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void WithoutTheStep_TheHostDies()
        {
            pipeline.DamageSteps = new IDamageStep[0];
            effects.Apply(Save(), host);
            Hit(500f);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void ACancelledHit_DoesNotUseIt()
        {
            var immune = assets.Tag("Immune");
            pipeline.DamageSteps = new IDamageStep[] { TestRecipes.Configure(new ImmuneWithTagStep(), ("tag", immune)), new DeathSaveStep() };
            effects.Apply(Save(cooldown: 40f), host);
            host.Tags.Add(immune);
            Hit(500f);
            Assert.AreEqual(100f, pool.Current, 0.001f);
            Assert.IsTrue(((DeathSaveBehavior)effects.Active[0].Definition.Behaviors[0]).IsReady(effects.Active[0]));
        }

        [Test]
        public void Saving_MakesNoGarbage()
        {
            effects.Apply(Save(cooldown: 1f), host);
            Hit(500f);
            effects.Tick(2f);
            Assert.That(() => { Hit(500f); }, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(10f, pool.Current, 0.001f);
        }
    }
}
